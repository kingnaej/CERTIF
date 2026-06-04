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


class EntretienCreatePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller
        self.enfant_frames = []
        self.enfant_entries = []

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        scroll = CTkScrollableFrame(self, width=650, height=550)
        scroll.grid(row=0, column=0, sticky="nswe")

        title = CTkLabel(scroll, text="Creer un Certificat d'Entretien",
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

        # --- Champs du parent ---
        CTkLabel(scroll, text="--- INFORMATIONS DU PARENT ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(10, 5))

        self.entries = {}

        # Prenom(s) parent
        CTkLabel(scroll, text="Prenom(s) du parent :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["prenom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["prenom"].pack(fill="x", padx=10, pady=(0, 10))

        # Nom parent
        CTkLabel(scroll, text="Nom du parent :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        self.entries["nom"] = CTkEntry(scroll, width=400, height=35)
        self.entries["nom"].pack(fill="x", padx=10, pady=(0, 10))

        # --- Section Enfants (dynamique) ---
        CTkLabel(scroll, text="--- ENFANTS ---",
                 font=ctk.CTkFont(size=14, weight="bold"), text_color="#3B8ED0").pack(fill="x", padx=10, pady=(15, 5))

        # Controle du nombre d'enfants
        frame_nb = CTkFrame(scroll, fg_color="transparent")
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

        # Container des enfants
        self.enfants_container = CTkFrame(scroll, fg_color="transparent")
        self.enfants_container.pack(fill="x", padx=10, pady=5)

        # Ajouter le premier enfant obligatoirement
        self._add_enfant()

        # --- Bouton generer ---
        self.btn_generate = CTkButton(scroll, text="Generer le Certificat", command=self.on_generate,
                                      width=250, height=40, font=ctk.CTkFont(size=14, weight="bold"))
        self.btn_generate.pack(pady=20)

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

        # Nom de famille
        CTkLabel(frame, text="Nom de famille :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["nom"] = CTkEntry(frame, width=380, height=30)
        entries["nom"].pack(fill="x", padx=10, pady=(0, 5))

        # Prenom
        CTkLabel(frame, text="Prenom :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["prenom"] = CTkEntry(frame, width=380, height=30)
        entries["prenom"].pack(fill="x", padx=10, pady=(0, 5))

        # Date de naissance
        CTkLabel(frame, text="Date de naissance (JJ/MM/AAAA) :", anchor="w").pack(fill="x", padx=10, pady=(5, 0))
        entries["date_naissance"] = CTkEntry(frame, width=380, height=30, placeholder_text="JJ/MM/AAAA")
        entries["date_naissance"].pack(fill="x", padx=10, pady=(0, 5))

        # Lieu de naissance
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

        # Validations parent
        if not data["nom"] or not data["prenom"]:
            self.controller.update_status("Erreur : Nom et Prenom du parent sont obligatoires.", "red")
            return

        # Recuperer et valider les enfants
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

        # Date d'emission auto
        data["date_emission"] = datetime.now().strftime("%d/%m/%Y")
        data["nombre_enfants"] = len(enfants)
        data["enfants_json"] = json.dumps(enfants)

        self.set_buttons_enabled(False)
        self.controller.update_status("Initialisation...", "orange")

        gen = EntretienGenerator(
            self.controller,
            data,
            mode="create",
            output_dir=output_dir,
            auto_open_pdf=self.var_open_pdf.get()
        )
        gen.start()

    def set_buttons_enabled(self, enabled: bool):
        self.btn_generate.configure(state="normal" if enabled else "disabled")