import os
import re
import tkinter as tk
from tkinter import filedialog
from datetime import datetime
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkScrollableFrame, CTkCheckBox

from src.database.db_manager import DatabaseManager
from src.generators.vie_majeur_generator import VieMajeurGenerator


class VieMajeurCreatePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        scroll = CTkScrollableFrame(self, width=600, height=550)
        scroll.grid(row=0, column=0, sticky="nswe")

        title = CTkLabel(scroll, text="Creer un Certificat de Vie - Majeur",
                         font=ctk.CTkFont(size=18, weight="bold"))
        title.pack(pady=(10, 20))

        # --- Dossier de sortie ---
        frame_dir = CTkFrame(scroll, fg_color="transparent")
        frame_dir.pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(frame_dir, text="Dossier de sortie :", anchor="w").pack(fill="x")

        self.entry_dir = CTkEntry(frame_dir, width=360, height=35)
        self.entry_dir.pack(side="left", padx=(0, 10), pady=5)

        btn_browse = CTkButton(frame_dir, text="📁", width=40, command=self.on_browse)
        btn_browse.pack(side="left", pady=5)

        # --- Checkbox ouvrir PDF ---
        self.var_open_pdf = tk.BooleanVar(value=False)
        self.chk_open_pdf = CTkCheckBox(
            scroll,
            text="Ouvrir le PDF apres generation",
            variable=self.var_open_pdf,
            onvalue=True,
            offvalue=False
        )
        self.chk_open_pdf.pack(anchor="w", padx=10, pady=(0, 15))

        # --- Champs du formulaire ---
        self.entries = {}

        # Nom
        CTkLabel(scroll, text="Nom :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom"].pack(fill="x", padx=10, pady=(0, 10))

        # Prenom(s)
        CTkLabel(scroll, text="Prenom(s) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["prenom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["prenom"].pack(fill="x", padx=10, pady=(0, 10))

        # Date de naissance - JJ/MM/AAAA
        CTkLabel(scroll, text="Date de naissance (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["date_naissance"] = CTkEntry(scroll, width=400, height=35, placeholder_text="JJ/MM/AAAA")
        self.entries["date_naissance"].pack(fill="x", padx=10, pady=(0, 10))

        # Lieu de naissance
        CTkLabel(scroll, text="Lieu de naissance :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["lieu_naissance"] = CTkEntry(scroll, width=400, height=35)
        self.entries["lieu_naissance"].pack(fill="x", padx=10, pady=(0, 10))

        # Nom & Prenom du pere (optionnel)
        CTkLabel(scroll, text="Nom & Prenom du pere (optionnel) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom_prenom_pere"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom_prenom_pere"].pack(fill="x", padx=10, pady=(0, 10))

        # Nom & Prenom de la mere (optionnel)
        CTkLabel(scroll, text="Nom & Prenom de la mere (optionnel) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom_prenom_mere"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom_prenom_mere"].pack(fill="x", padx=10, pady=(0, 10))

        # Profession
        CTkLabel(scroll, text="Profession :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["profession"] = CTkEntry(scroll, width=400, height=35)
        self.entries["profession"].pack(fill="x", padx=10, pady=(0, 10))

        # Date d'emission - MASQUEE (auto generee)

        self.btn_generate = CTkButton(scroll, text="Generer le Certificat", command=self.on_generate,
                                      width=250, height=40, font=ctk.CTkFont(size=14, weight="bold"))
        self.btn_generate.pack(pady=20)

        self.load_defaults()

    def _validate_date(self, date_str, field_name):
        """Valide le format JJ/MM/AAAA."""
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

    def on_generate(self):
        data = {k: v.get().strip() for k, v in self.entries.items()}

        # Validations champs obligatoires
        if not data["nom"] or not data["prenom"]:
            self.controller.update_status("Erreur : Nom et Prenom sont obligatoires.", "red")
            return

        ok, msg = self._validate_date(data["date_naissance"], "Date de naissance")
        if not ok:
            self.controller.update_status(f"Erreur : {msg}", "red")
            return

        if not data["lieu_naissance"]:
            self.controller.update_status("Erreur : Lieu de naissance est obligatoire.", "red")
            return

        if not data["profession"]:
            self.controller.update_status("Erreur : Profession est obligatoire.", "red")
            return

        output_dir = self.entry_dir.get().strip()
        if not output_dir or not os.path.exists(output_dir):
            self.controller.update_status("Erreur : Dossier de sortie invalide.", "red")
            return

        # Date d'emission auto = aujourd'hui JJ/MM/AAAA
        data["date_emission"] = datetime.now().strftime("%d/%m/%Y")

        self.set_buttons_enabled(False)
        self.controller.update_status("Initialisation...", "orange")

        gen = VieMajeurGenerator(
            self.controller,
            data,
            mode="create",
            output_dir=output_dir,
            auto_open_pdf=self.var_open_pdf.get()
        )
        gen.start()

    def set_buttons_enabled(self, enabled: bool):
        self.btn_generate.configure(state="normal" if enabled else "disabled")