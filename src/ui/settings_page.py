import os
import tkinter as tk
from tkinter import filedialog
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkCheckBox

from src.database.db_manager import DatabaseManager
from src.utils.paths import OUTPUT_DIR


class SettingsPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        container = CTkFrame(self, fg_color="transparent")
        container.grid(row=0, column=0)

        title = CTkLabel(container, text="⚙️ Paramètres",
                         font=ctk.CTkFont(size=20, weight="bold"))
        title.pack(pady=20)

        # --- Dossier de sortie par défaut ---
        frame_dir = CTkFrame(container, fg_color="transparent")
        frame_dir.pack(fill="x", pady=10, padx=20)

        CTkLabel(frame_dir, text="Dossier de sortie par défaut :", anchor="w").pack(fill="x")

        self.entry_dir = CTkEntry(frame_dir, width=400, height=35)
        self.entry_dir.pack(side="left", padx=(0, 10), pady=5)

        btn_browse = CTkButton(frame_dir, text="Parcourir…", width=100, command=self.on_browse)
        btn_browse.pack(side="left", pady=5)

        # --- Ouvrir PDF automatiquement ---
        self.var_open_pdf = tk.BooleanVar(value=False)

        frame_pdf = CTkFrame(container, fg_color="transparent")
        frame_pdf.pack(fill="x", pady=10, padx=20)

        self.chk_open_pdf = CTkCheckBox(
            frame_pdf,
            text="Ouvrir le PDF automatiquement après génération",
            variable=self.var_open_pdf,
            onvalue=True,
            offvalue=False
        )
        self.chk_open_pdf.pack(anchor="w")

        # --- Bouton Sauvegarder ---
        self.btn_save = CTkButton(container, text="💾 Sauvegarder les paramètres",
                                  command=self.on_save, width=250, height=40)
        self.btn_save.pack(pady=30)

        self.lbl_status = CTkLabel(container, text="", text_color="green")
        self.lbl_status.pack()

        # Chargement des valeurs existantes
        self.load_settings()

    def load_settings(self):
        db = DatabaseManager()
        saved_dir = db.get_setting("default_output_dir")
        self.entry_dir.insert(0, saved_dir if saved_dir else OUTPUT_DIR)

        saved_open = db.get_setting("auto_open_pdf")
        if saved_open is not None:
            self.var_open_pdf.set(saved_open == "1")

    def on_browse(self):
        folder = filedialog.askdirectory(title="Choisir le dossier de sortie")
        if folder:
            self.entry_dir.delete(0, "end")
            self.entry_dir.insert(0, folder)

    def on_save(self):
        db = DatabaseManager()
        db.set_setting("default_output_dir", self.entry_dir.get().strip())
        db.set_setting("auto_open_pdf", "1" if self.var_open_pdf.get() else "0")
        self.lbl_status.configure(text="Paramètres sauvegardés avec succès !")
        self.controller.update_status("Paramètres mis à jour", "green")