import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkButton

from src.ui.vie_mineur_create_page import VieMineurCreatePage
from src.ui.vie_mineur_edit_page import VieMineurEditPage
from src.ui.vie_mineur_list_page import VieMineurListPage


class VieMineurPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        container = CTkFrame(self, fg_color="transparent")
        container.grid(row=0, column=0)

        title = CTkLabel(container, text="Certificat de Vie - Mineur",
                         font=ctk.CTkFont(size=20, weight="bold"))
        title.pack(pady=30)

        btn_create = CTkButton(container, text="➕  Creer un certificat", width=280, height=45,
                               command=lambda: controller.show_page(VieMineurCreatePage))
        btn_create.pack(pady=15)

        btn_edit = CTkButton(container, text="✏️  Modifier un certificat", width=280, height=45,
                             command=lambda: controller.show_page(VieMineurEditPage))
        btn_edit.pack(pady=15)

        btn_list = CTkButton(container, text="📋  Liste des certificats", width=280, height=45,
                             command=lambda: controller.show_page(VieMineurListPage))
        btn_list.pack(pady=15)
