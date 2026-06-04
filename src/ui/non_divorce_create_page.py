import os
import re
import tkinter as tk
from tkinter import filedialog
from datetime import datetime
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkScrollableFrame, CTkCheckBox
from src.database.db_manager import DatabaseManager
from src.generators.non_divorce_generator import NonDivorceGenerator


class NonDivorceCreatePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        scroll = CTkScrollableFrame(self, width=650, height=550)
        scroll.grid(row=0, column=0, sticky="nswe")

        title = CTkLabel(scroll, text="Creer un Certificat de Non Divorce / Separation de Corps",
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

        # --- DEMANDEUR ---
        CTkLabel(scroll, text="--- DEMANDEUR ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(10, 5))

        CTkLabel(scroll, text="Nom du demandeur :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(scroll, text="Prenom(s) du demandeur :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["prenom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["prenom"].pack(fill="x", padx=10, pady=(0, 10))

        # --- MARIAGE ---
        CTkLabel(scroll, text="--- MARIAGE ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(15, 5))

        CTkLabel(scroll, text="Date du mariage (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["date_mariage"] = CTkEntry(scroll, width=400, height=35, placeholder_text="JJ/MM/AAAA")
        self.entries["date_mariage"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(scroll, text="Lieu du mariage :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["lieu_mariage"] = CTkEntry(scroll, width=400, height=35)
        self.entries["lieu_mariage"].pack(fill="x", padx=10, pady=(0, 10))

        # --- EPOUX(SE) DECEDE(E) ---
        CTkLabel(scroll, text="--- EPOUX(SE) DECEDE(E) ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(15, 5))

        CTkLabel(scroll, text="Nom & Prenom de l'epoux(se) decede(e) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom_prenom_personne_morte"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom_prenom_personne_morte"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(scroll, text="Date du deces (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["jour_deces"] = CTkEntry(scroll, width=400, height=35, placeholder_text="JJ/MM/AAAA")
        self.entries["jour_deces"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(scroll, text="Lieu du deces :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["lieu_deces"] = CTkEntry(scroll, width=400, height=35)
        self.entries["lieu_deces"].pack(fill="x", padx=10, pady=(0, 10))

        # --- TEMOINS ---
        CTkLabel(scroll, text="--- TEMOINS ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(15, 5))

        CTkLabel(scroll, text="Nom & Prenom du 1er temoin :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom_prenom_temoin_1"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom_prenom_temoin_1"].pack(fill="x", padx=10, pady=(0, 10))

        CTkLabel(scroll, text="Nom & Prenom du 2e temoin :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom_prenom_temoin_2"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom_prenom_temoin_2"].pack(fill="x", padx=10, pady=(0, 10))

        # Date d'emission - MASQUEE (auto generee)

        self.btn_generate = CTkButton(scroll, text="Generer le Certificat", command=self.on_generate,
                                      width=250, height=40, font=ctk.CTkFont(size=14, weight="bold"))
        self.btn_generate.pack(pady=20)

        self.load_defaults()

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

    def on_generate(self):
        data = {k: v.get().strip() for k, v in self.entries.items()}

        # Validations
        if not data["nom"] or not data["prenom"]:
            self.controller.update_status("Erreur : Nom et Prenom du demandeur sont obligatoires.", "red")
            return

        ok, msg = self._validate_date(data["date_mariage"], "Date du mariage")
        if not ok:
            self.controller.update_status(f"Erreur : {msg}", "red")
            return

        if not data["lieu_mariage"]:
            self.controller.update_status("Erreur : Lieu du mariage est obligatoire.", "red")
            return

        if not data["nom_prenom_personne_morte"]:
            self.controller.update_status("Erreur : Nom & Prenom de l'epoux(se) decede(e) est obligatoire.", "red")
            return

        ok, msg = self._validate_date(data["jour_deces"], "Date du deces")
        if not ok:
            self.controller.update_status(f"Erreur : {msg}", "red")
            return

        if not data["lieu_deces"]:
            self.controller.update_status("Erreur : Lieu du deces est obligatoire.", "red")
            return

        if not data["nom_prenom_temoin_1"]:
            self.controller.update_status("Erreur : Le 1er temoin est obligatoire.", "red")
            return

        if not data["nom_prenom_temoin_2"]:
            self.controller.update_status("Erreur : Le 2e temoin est obligatoire.", "red")
            return

        output_dir = self.entry_dir.get().strip()
        if not output_dir or not os.path.exists(output_dir):
            self.controller.update_status("Erreur : Dossier de sortie invalide.", "red")
            return

        # Date d'emission auto = aujourd'hui JJ/MM/AAAA
        data["date_emission"] = datetime.now().strftime("%d/%m/%Y")

        self.set_buttons_enabled(False)
        self.controller.update_status("Initialisation...", "orange")

        gen = NonDivorceGenerator(
            self.controller,
            data,
            mode="create",
            output_dir=output_dir,
            auto_open_pdf=self.var_open_pdf.get()
        )
        gen.start()

    def set_buttons_enabled(self, enabled: bool):
        self.btn_generate.configure(state="normal" if enabled else "disabled")