import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkButton

from src.ui.vie_majeur_page import VieMajeurPage
from src.ui.vie_mineur_page import VieMineurPage


class ViePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        container = CTkFrame(self, fg_color="transparent")
        container.grid(row=0, column=0)

        title = CTkLabel(container, text="Certificat de Vie",
                         font=ctk.CTkFont(size=20, weight="bold"))
        title.pack(pady=30)

        btn_majeur = CTkButton(container, text="🔞  Pour Majeur", width=280, height=45,
                               command=lambda: controller.show_page(VieMajeurPage))
        btn_majeur.pack(pady=15)

        btn_mineur = CTkButton(container, text="👶  Pour Mineur", width=280, height=45,
                               command=lambda: controller.show_page(VieMineurPage))
        btn_mineur.pack(pady=15)