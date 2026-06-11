import os
import shutil
from tkinter import filedialog, messagebox
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkButton, CTkScrollableFrame
from src.database.db_manager import DatabaseManager
from src.utils.file_utils import open_file_safe

class NonDivorceListPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(1, weight=1)

        # --- Header ---
        header = CTkFrame(self, fg_color="transparent")
        header.grid(row=0, column=0, sticky="ew", pady=(10, 10), padx=20)

        title = CTkLabel(header, text="📋 Liste des Certificats de Non Divorce / Separation de Corps",
                         font=ctk.CTkFont(size=18, weight="bold"))
        title.pack(side="left")

        refresh_btn = CTkButton(header, text="🔄 Rafraichir", width=100, command=self.load_data)
        refresh_btn.pack(side="right", padx=5)

        # --- Tableau ---
        self.scroll = CTkScrollableFrame(self, width=750, height=450)
        self.scroll.grid(row=1, column=0, sticky="nswe", padx=20, pady=10)

        # En-tetes
        self.headers = CTkFrame(self.scroll, fg_color="transparent")
        self.headers.pack(fill="x", pady=(0, 5))

        CTkLabel(self.headers, text="Nom", font=ctk.CTkFont(weight="bold"), width=100).pack(side="left", padx=5)
        CTkLabel(self.headers, text="Prenom", font=ctk.CTkFont(weight="bold"), width=100).pack(side="left", padx=5)
        CTkLabel(self.headers, text="Epoux(se) decede(e)", font=ctk.CTkFont(weight="bold"), width=150).pack(side="left", padx=5)
        CTkLabel(self.headers, text="Date creation", font=ctk.CTkFont(weight="bold"), width=120).pack(side="left", padx=5)
        CTkLabel(self.headers, text="Actions", font=ctk.CTkFont(weight="bold"), width=200).pack(side="left", padx=5)

        self.rows_frame = CTkFrame(self.scroll, fg_color="transparent")
        self.rows_frame.pack(fill="x", expand=True)

        # --- Chargement initial ---
        self.load_data()

    def load_data(self):
        for widget in self.rows_frame.winfo_children():
            widget.destroy()

        db = DatabaseManager()
        rows = db.get_non_divorces_list()

        if not rows:
            CTkLabel(self.rows_frame, text="Aucun certificat trouve.", text_color="gray").pack(pady=20)
            return

        for row in rows:
            self._create_row(row)

    def _create_row(self, row_data):
        cert_id, date_gen, nom, prenom, personne_morte, doc_path, pdf_path = row_data

        row = CTkFrame(self.rows_frame, fg_color=("gray85", "gray25"), corner_radius=6)
        row.pack(fill="x", pady=3, padx=2)

        CTkLabel(row, text=nom or "-", width=100).pack(side="left", padx=5, pady=8)
        CTkLabel(row, text=prenom or "-", width=100).pack(side="left", padx=5, pady=8)
        CTkLabel(row, text=personne_morte or "-", width=150).pack(side="left", padx=5, pady=8)
        CTkLabel(row, text=date_gen or "-", width=120).pack(side="left", padx=5, pady=8)

        actions = CTkFrame(row, fg_color="transparent")
        actions.pack(side="left", padx=5, pady=8)

        # Visionner
        if pdf_path and os.path.exists(pdf_path):
            btn_view = CTkButton(actions, text="👁️", width=40, height=28,
                                 command=lambda p=pdf_path: self.on_view(p))
            btn_view.pack(side="left", padx=2)
        else:
            CTkLabel(actions, text="—", width=40).pack(side="left", padx=2)

        # Telecharger
        if pdf_path and os.path.exists(pdf_path):
            btn_dl = CTkButton(actions, text="⬇️", width=40, height=28, fg_color="green",
                               command=lambda p=pdf_path: self.on_download(p))
            btn_dl.pack(side="left", padx=2)
        else:
            CTkLabel(actions, text="—", width=40).pack(side="left", padx=2)

        # Supprimer
        btn_del = CTkButton(actions, text="🗑️", width=40, height=28, fg_color="red",
                            command=lambda cid=cert_id, dp=doc_path, pp=pdf_path: self.on_delete(cid, dp, pp))
        btn_del.pack(side="left", padx=2)

    def on_view(self, pdf_path):
        try:
            open_file_safe(pdf_path)
            self.controller.update_status("PDF ouvert.", "green")
        except Exception as e:
            self.controller.update_status(f"Erreur ouverture : {e}", "red")

    def on_download(self, pdf_path):
        try:
            dest = filedialog.asksaveasfilename(
                defaultextension=".pdf",
                filetypes=[("Fichier PDF", "*.pdf")],
                initialfile=os.path.basename(pdf_path)
            )
            if dest:
                shutil.copy2(pdf_path, dest)
                self.controller.update_status("PDF telecharge avec succes.", "green")
        except Exception as e:
            self.controller.update_status(f"Erreur telechargement : {e}", "red")

    def on_delete(self, cert_id, doc_path, pdf_path):
        if not messagebox.askyesno("Confirmation", "Supprimer definitivement ce certificat ?"):
            return

        try:
            if doc_path and os.path.exists(doc_path):
                os.remove(doc_path)
            if pdf_path and os.path.exists(pdf_path):
                os.remove(pdf_path)

            db = DatabaseManager()
            db.delete_non_divorce(cert_id)

            self.controller.update_status("Certificat supprime.", "green")
            self.load_data()
        except Exception as e:
            self.controller.update_status(f"Erreur suppression : {e}", "red")
            
        