import os
import re
import json
import tkinter as tk
from tkinter import filedialog
from datetime import datetime
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkScrollableFrame, CTkCheckBox

from src.database.db_manager import DatabaseManager
from src.generators.entretien_generator import EntretienGenerator


class EntretienEditPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller
        self.selected_cert_id = None
        self.old_paths = (None, None)
        self.enfant_frames = []
        self.enfant_entries = []

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        scroll = CTkScrollableFrame(self, width=650, height=550)
        scroll.grid(row=0, column=0, sticky="nswe")

        title = CTkLabel(scroll, text="Modifier un Certificat d'Entretien",
                         font=ctk.CTkFont(size=18, weight="bold"))
        title.pack(pady=(10, 20))

        # --- Recherche ---
        CTkLabel(scroll, text="Recherche par nom du parent :", anchor="w").pack(fill="x", padx=10)
        self.name_entry = CTkEntry(scroll, width=200, height=35)
        self.name_entry.pack(padx=10, pady=5, anchor="w")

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

        # --- Champs du parent ---
        CTkLabel(scroll, text="--- INFORMATIONS DU PARENT ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(10, 5))

        self.form_frame = CTkFrame(scroll, fg_color="transparent")
        self.entries = {}

        CTkLabel(self.form_frame, text="Prenom(s) du parent :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["prenom"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["prenom"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(self.form_frame, text="Nom du parent :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom"] = CTkEntry(self.form_frame, width=400, height=35)
        self.entries["nom"].pack(fill="x", padx=10, pady=(0, 10))

        # --- Section Enfants (dynamique) ---
        CTkLabel(self.form_frame, text="--- ENFANTS ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(15, 5))

        frame_nb = CTkFrame(self.form_frame, fg_color="transparent")
        frame_nb.pack(fill="x", padx=10, pady=5)

        CTkLabel(frame_nb, text="Nombre d'enfants :", anchor="w").pack(side="left", padx=(0, 10))

        self.lbl_nb_enfants = CTkLabel(frame_nb, text="1", font=ctk.CTkFont(size=16, weight="bold"))
        self.lbl_nb_enfants.pack(side="left", padx=5)

        btn_moins = CTkButton(frame_nb, text="-", width=35, height=30,
                              command=self._remove_enfant, fg_color="red")
        btn_moins.pack(side="left", padx=5)

        btn_plus = CTkButton(frame_nb, text="+", width=35, height=30,
                             command=self._add_enfant, fg_color="green")
        btn_plus.pack(side="left", padx=5)

        self.enfants_container = CTkFrame(self.form_frame, fg_color="transparent")
        self.enfants_container.pack(fill="x", padx=10, pady=5)

        self.btn_modify = CTkButton(self.form_frame, text="Modifier et Regenerer", command=self.on_modify,
                                    width=250, height=40, font=ctk.CTkFont(size=14, weight="bold"))
        self.btn_modify.pack(pady=20)

        self.load_defaults()

    def _add_enfant(self):
        if len(self.enfant_frames) >= 7:
            self.controller.update_status("Maximum 7 enfants atteint.", "orange")
            return

        idx = len(self.enfant_frames) + 1
        frame = CTkFrame(self.enfants_container, fg_color=("gray85", "gray25"), corner_radius=8)
        frame.pack(fill="x", pady=5, padx=2)

        CTkLabel(frame, text=f"Enfant #{idx}",
                 font=ctk.CTkFont(weight="bold"), text_color="#3B8ED0").pack(anchor="w", padx=10, pady=(5, 0))

        entries = {}

        CTkLabel(frame, text="Nom de famille :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["nom"] = CTkEntry(frame, width=380, height=30)
        entries["nom"].pack(fill="x", padx=10, pady=(0, 5))

        CTkLabel(frame, text="Prenom :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["prenom"] = CTkEntry(frame, width=380, height=30)
        entries["prenom"].pack(fill="x", padx=10, pady=(0, 5))

        CTkLabel(frame, text="Date de naissance (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["date_naissance"] = CTkEntry(frame, width=380, height=30, placeholder_text="JJ/MM/AAAA")
        entries["date_naissance"].pack(fill="x", padx=10, pady=(0, 5))

        CTkLabel(frame, text="Lieu de naissance :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["lieu_naissance"] = CTkEntry(frame, width=380, height=30)
        entries["lieu_naissance"].pack(fill="x", padx=10, pady=(0, 10))

        self.enfant_frames.append(frame)
        self.enfant_entries.append(entries)
        self.lbl_nb_enfants.configure(text=str(len(self.enfant_frames)))

    def _remove_enfant(self):
        if len(self.enfant_frames) <= 1:
            self.controller.update_status("Au moins 1 enfant est obligatoire.", "orange")
            return

        frame = self.enfant_frames.pop()
        self.enfant_entries.pop()
        frame.destroy()
        self.lbl_nb_enfants.configure(text=str(len(self.enfant_frames)))

    def _clear_enfants(self):
        """Supprime tous les blocs enfants (pour rechargement)."""
        while self.enfant_frames:
            frame = self.enfant_frames.pop()
            self.enfant_entries.pop()
            frame.destroy()
        self.lbl_nb_enfants.configure(text="0")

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
        name = self.name_entry.get().strip().lower()
        if not name:
            self.controller.update_status("Veuillez saisir un nom.", "red")
            return

        db = DatabaseManager()
        results = db.get_entretiens_by_name(name)

        for widget in self.results_frame.winfo_children():
            widget.destroy()

        if not results:
            CTkLabel(self.results_frame, text="Aucun certificat trouve.", text_color="gray").pack()
            return

        for cert_id, nom, prenom, date_gen in results:
            row = CTkFrame(self.results_frame, fg_color="transparent")
            row.pack(fill="x", pady=2)
            text = f"{nom} {prenom} - Genere le {date_gen}"
            CTkLabel(row, text=text, anchor="w").pack(side="left", padx=5)
            CTkButton(row, text="Selectionner", width=100, height=28,
                      command=lambda cid=cert_id: self.load_certificate(cid)).pack(side="right", padx=5)

    def load_certificate(self, cert_id: int):
        db = DatabaseManager()
        cert = db.get_entretien_by_id(cert_id)
        if not cert:
            return

        self.selected_cert_id = cert_id
        self.old_paths = (cert.get("doc_path"), cert.get("pdf_path"))

        # Remplir parent
        self.entries["prenom"].delete(0, "end")
        self.entries["prenom"].insert(0, cert.get("prenom_client", ""))
        self.entries["nom"].delete(0, "end")
        self.entries["nom"].insert(0, cert.get("nom_client", ""))

        # Reconstruire les enfants
        self._clear_enfants()
        enfants_str = cert.get("enfants_json", "[]")
        try:
            enfants = json.loads(enfants_str) if isinstance(enfants_str, str) else enfants_str
        except json.JSONDecodeError:
            enfants = []

        for enfant in enfants:
            self._add_enfant()
            entries = self.enfant_entries[-1]
            entries["nom"].insert(0, enfant.get("nom", ""))
            entries["prenom"].insert(0, enfant.get("prenom", ""))
            entries["date_naissance"].insert(0, enfant.get("date_naissance", ""))
            entries["lieu_naissance"].insert(0, enfant.get("lieu_naissance", ""))

        self.form_frame.pack(fill="x", padx=10, pady=10)
        self.controller.update_status("Certificat charge. Vous pouvez modifier.", "green")

    def on_modify(self):
        data = {k: v.get().strip() for k, v in self.entries.items()}

        if not data["nom"] or not data["prenom"] or not self.selected_cert_id:
            self.controller.update_status("Erreur : Champs obligatoires manquants.", "red")
            return

        enfants = []
        for i, entries in enumerate(self.enfant_entries):
            enfant = {
                "nom": entries["nom"].get().strip(),
                "prenom": entries["prenom"].get().strip(),
                "date_naissance": entries["date_naissance"].get().strip(),
                "lieu_naissance": entries["lieu_naissance"].get().strip(),
            }
            if not enfant["nom"] or not enfant["prenom"]:
                self.controller.update_status(f"Erreur : Nom et Prenom obligatoires pour l'enfant #{i+1}.", "red")
                return
            ok, msg = self._validate_date(enfant["date_naissance"], f"Date de naissance enfant #{i+1}")
            if not ok:
                self.controller.update_status(f"Erreur : {msg}", "red")
                return
            if not enfant["lieu_naissance"]:
                self.controller.update_status(f"Erreur : Lieu de naissance obligatoire pour l'enfant #{i+1}.", "red")
                return
            enfants.append(enfant)

        output_dir = self.entry_dir.get().strip()
        if not output_dir or not os.path.exists(output_dir):
            self.controller.update_status("Erreur : Dossier de sortie invalide.", "red")
            return

        data["date_emission"] = datetime.now().strftime("%d/%m/%Y")
        data["nombre_enfants"] = len(enfants)
        data["enfants_json"] = json.dumps(enfants)

        self.set_buttons_enabled(False)
        self.controller.update_status("Modification en cours...", "orange")

        gen = EntretienGenerator(
            self.controller, data, mode="update",
            cert_id=self.selected_cert_id, old_paths=self.old_paths,
            output_dir=output_dir, auto_open_pdf=self.var_open_pdf.get()
        )
        gen.start()

    def set_buttons_enabled(self, enabled: bool):
        self.btn_search.configure(state="normal" if enabled else "disabled")
        self.btn_modify.configure(state="normal" if enabled else "disabled")