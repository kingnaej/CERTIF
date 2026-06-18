import os
import re
import tkinter as tk
from tkinter import filedialog
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkScrollableFrame, CTkCheckBox

from src.database.db_manager import DatabaseManager
from src.generators.residence_generator import ResidenceGenerator


class ResidenceEditPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller
        self.selected_cert_id = None
        self.old_paths = (None, None)

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        scroll = CTkScrollableFrame(self, width=600, height=550)
        scroll.grid(row=0, column=0, sticky="nswe")

        title = CTkLabel(scroll, text="Modifier un Certificat de Residence",
                         font=ctk.CTkFont(size=18, weight="bold"))
        title.pack(pady=(10, 20))

        # --- Recherche ---
        CTkLabel(scroll, text="Recherche par annee :", anchor="w").pack(fill="x", padx=10)
        self.year_entry = CTkEntry(scroll, width=200, height=35)
        self.year_entry.pack(padx=10, pady=5, anchor="w")

        self.btn_search = CTkButton(scroll, text="Rechercher", command=self.on_search, width=150)
        self.btn_search.pack(padx=10, pady=5, anchor="w")

        self.results_frame = CTkFrame(scroll, fg_color="transparent")
        self.results_frame.pack(fill="x", padx=10, pady=10)

        # --- Dossier de sortie ---
        frame_dir = CTkFrame(scroll, fg_color="transparent")
        frame_dir.pack(fill="x", padx=10, pady=(10, 5))

        CTkLabel(frame_dir, text="Dossier de sortie :", anchor="w").pack(fill="x")
        self.entry_dir = CTkEntry(frame_dir, width=360, height=35)
        self.entry_dir.pack(side="left", padx=(0, 10), pady=5)
        CTkButton(frame_dir, text="📁", width=40, command=self.on_browse).pack(side="left", pady=5)

        self.var_open_pdf = tk.BooleanVar(value=False)
        self.chk_open_pdf = CTkCheckBox(
            scroll, text="Ouvrir le PDF apres generation",
            variable=self.var_open_pdf, onvalue=True, offvalue=False
        )
        self.chk_open_pdf.pack(anchor="w", padx=10, pady=(0, 10))

        # --- Formulaire ---
        self.form_frame = CTkFrame(scroll, fg_color="transparent")
        self.entries = {}

        # ============================================================
        # NUMEROTATION EN LECTURE SEULE (non modifiable)
        # ============================================================
        CTkLabel(self.form_frame, text="--- NUMEROTATION (NON MODIFIABLE) ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(10, 5))

        # Annee (lecture seule)
        CTkLabel(self.form_frame, text="Annee :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.lbl_annee_edit = CTkLabel(self.form_frame, text="", font=ctk.CTkFont(size=14, weight="bold"), text_color="gray")
        self.lbl_annee_edit.pack(anchor="w", padx=10, pady=(0, 5))

        # Nieme client (lecture seule)
        CTkLabel(self.form_frame, text="Numero d'enregistrement (nieme) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.lbl_nieme_edit = CTkLabel(self.form_frame, text="", font=ctk.CTkFont(size=14, weight="bold"), text_color="gray")
        self.lbl_nieme_edit.pack(anchor="w", padx=10, pady=(0, 10))

        # ============================================================
        # Champs modifiables
        # ============================================================
        CTkLabel(self.form_frame, text="--- INFORMATIONS MODIFIABLES ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(10, 5))

        # Date de fin de validite - JJ/MM/AAAA
        CTkLabel(self.form_frame, text="Date de fin de validite (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["date_fin_validite"] = CTkEntry(self.form_frame, width=400, height=35, placeholder_text="JJ/MM/AAAA")
        self.entries["date_fin_validite"].pack(fill="x", padx=10, pady=(0, 10))

        # Nom
        CTkLabel(self.form_frame, text="Nom :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["nom"].pack(fill="x", padx=10, pady=(0, 10))

        # Prenom
        CTkLabel(self.form_frame, text="Prenom :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["prenom"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["prenom"].pack(fill="x", padx=10, pady=(0, 10))

        # Date de naissance - JJ/MM/AAAA
        CTkLabel(self.form_frame, text="Date de naissance (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["date_naissance"] = CTkEntry(self.form_frame, width=400, height=35, placeholder_text="JJ/MM/AAAA")
        self.entries["date_naissance"].pack(fill="x", padx=10, pady=(0, 10))

        # Lieu de naissance
        CTkLabel(self.form_frame, text="Lieu de naissance :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["lieu_naissance"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["lieu_naissance"].pack(fill="x", padx=10, pady=(0, 10))

        # Profession
        CTkLabel(self.form_frame, text="Profession :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["profession"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["profession"].pack(fill="x", padx=10, pady=(0, 10))

        # Domicile - FIXE "Treichville", readonly
        CTkLabel(self.form_frame, text="Domicile :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["domicile"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["domicile"].insert(0, "Treichville")
        self.entries["domicile"].configure(state="disabled")
        self.entries["domicile"].pack(fill="x", padx=10, pady=(0, 10))

        # Nationalite
        CTkLabel(self.form_frame, text="Nationalite :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nationalite"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["nationalite"].pack(fill="x", padx=10, pady=(0, 10))

        # Periode de residence - chiffres uniquement (annee)
        CTkLabel(self.form_frame, text="Periode de residence (annee) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["periode_residence"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["periode_residence"].pack(fill="x", padx=10, pady=(0, 10))
        self.entries["periode_residence"].bind("<KeyRelease>", lambda e: self._only_digits(e, "periode_residence", max_len=4))

        # Motif
        CTkLabel(self.form_frame, text="Motif du dossier :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["motif"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["motif"].pack(fill="x", padx=10, pady=(0, 10))

        # Date d'emission - MASQUEE (auto generee)

        self.btn_modify = CTkButton(self.form_frame, text="Modifier et Regenerer", command=self.on_modify,
                                    width=250, height=40, font=ctk.CTkFont(size=14, weight="bold"))
        self.btn_modify.pack(pady=20)

        self.load_defaults()

    def _only_digits(self, event, key, max_len=None):
        widget = self.entries[key]
        value = widget.get()
        filtered = "".join(c for c in value if c.isdigit())
        if max_len and len(filtered) > max_len:
            filtered = filtered[:max_len]
        if value != filtered:
            widget.delete(0, "end")
            widget.insert(0, filtered)

    def _validate_date(self, date_str, field_name):
        if not date_str:
            return False, f"{field_name} est obligatoire."
        pattern = r"^\d{2}/\d{2}/\d{4}$"
        if not re.match(pattern, date_str):
            return False, f"{field_name} doit etre au format JJ/MM/AAAA."
        return True, ""

    def load_defaults(self):
        db = DatabaseManager()
        default_dir = db.get_default_output_dir()
        self.entry_dir.insert(0, default_dir)
        auto_open = db.get_setting("auto_open_pdf")
        if auto_open == "1":
            self.var_open_pdf.set(True)

    def on_browse(self):
        folder = filedialog.askdirectory(title="Choisir le dossier de sortie")
        if folder:
            self.entry_dir.delete(0, "end")
            self.entry_dir.insert(0, folder)

    def on_search(self):
        year = self.year_entry.get().strip()
        if not year:
            self.controller.update_status("Veuillez saisir une annee.", "red")
            return

        db = DatabaseManager()
        results = db.get_residences_by_year(year)

        for widget in self.results_frame.winfo_children():
            widget.destroy()

        if not results:
            CTkLabel(self.results_frame, text="Aucun certificat trouve pour cette annee.", text_color="gray").pack()
            return

        for cert_id, nieme, nom, prenom, numero in results:
            row = CTkFrame(self.results_frame, fg_color="transparent")
            row.pack(fill="x", pady=2)
            text = f"{numero} - {nom} {prenom}"
            CTkLabel(row, text=text, anchor="w").pack(side="left", padx=5)
            CTkButton(row, text="Selectionner", width=100, height=28,
                      command=lambda cid=cert_id: self.load_certificate(cid)).pack(side="right", padx=5)

    def load_certificate(self, cert_id: int):
        db = DatabaseManager()
        cert = db.get_residence_by_id(cert_id)
        if not cert:
            return

        self.selected_cert_id = cert_id
        self.old_paths = (cert.get("doc_path"), cert.get("pdf_path"))

        # Afficher la numerotation en lecture seule (non modifiable)
        self.lbl_annee_edit.configure(text=cert.get("annee", ""))
        self.lbl_nieme_edit.configure(text=cert.get("nieme_client", ""))

        mapping = {
            "date_fin_validite": "date_fin_validite",
            "nom": "nom_client",
            "prenom": "prenom_client",
            "date_naissance": "date_naissance",
            "lieu_naissance": "lieu_naissance",
            "profession": "profession",
            "domicile": "domicile",
            "nationalite": "nationalite",
            "periode_residence": "periode_residence",
            "motif": "motif",
        }

        for key, db_key in mapping.items():
            self.entries[key].delete(0, "end")
            self.entries[key].insert(0, cert.get(db_key, ""))

        self.form_frame.pack(fill="x", padx=10, pady=10)
        self.controller.update_status("Certificat charge. Vous pouvez modifier.", "green")

    def on_modify(self):
        data = {k: v.get().strip() for k, v in self.entries.items()}

        # Recuperer la numerotation depuis les labels (non modifiables)
        data["annee"] = self.lbl_annee_edit.cget("text")
        data["nieme_client"] = self.lbl_nieme_edit.cget("text")

        if not data["nom"] or not data["prenom"] or not self.selected_cert_id:
            self.controller.update_status("Erreur : Champs obligatoires manquants.", "red")
            return

        ok, msg = self._validate_date(data["date_fin_validite"], "Date de fin de validite")
        if not ok:
            self.controller.update_status(f"Erreur : {msg}", "red")
            return

        ok, msg = self._validate_date(data["date_naissance"], "Date de naissance")
        if not ok:
            self.controller.update_status(f"Erreur : {msg}", "red")
            return

        if not data["periode_residence"] or len(data["periode_residence"]) != 4:
            self.controller.update_status("Erreur : Periode de residence doit etre une annee a 4 chiffres.", "red")
            return

        output_dir = self.entry_dir.get().strip()
        if not output_dir or not os.path.exists(output_dir):
            self.controller.update_status("Erreur : Dossier de sortie invalide.", "red")
            return

        # Date d'emission auto = aujourd'hui JJ/MM/AAAA
        from datetime import datetime
        data["date_emission"] = datetime.now().strftime("%d/%m/%Y")

        self.set_buttons_enabled(False)
        self.controller.update_status("Modification en cours...", "orange")

        gen = ResidenceGenerator(
            self.controller, data, mode="update",
            cert_id=self.selected_cert_id, old_paths=self.old_paths,
            output_dir=output_dir, auto_open_pdf=self.var_open_pdf.get()
        )
        gen.start()

    def set_buttons_enabled(self, enabled: bool):
        self.btn_search.configure(state="normal" if enabled else "disabled")
        self.btn_modify.configure(state="normal" if enabled else "disabled")