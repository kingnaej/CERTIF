import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkButton

from src.ui.non_remariage_create_page import NonRemariageCreatePage
from src.ui.non_remariage_edit_page import NonRemariageEditPage
from src.ui.non_remariage_list_page import NonRemariageListPage


class NonRemariagePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        container = CTkFrame(self, fg_color="transparent")
        container.grid(row=0, column=0)

        title = CTkLabel(container, text="Certificat de Non Remariage",
                         font=ctk.CTkFont(size=20, weight="bold"))
        title.pack(pady=30)

        btn_create = CTkButton(container, text="➕  Creer un certificat", width=280, height=45,
                               command=lambda: controller.show_page(NonRemariageCreatePage))
        btn_create.pack(pady=15)

        btn_edit = CTkButton(container, text="✏️  Modifier un certificat", width=280, height=45,
                             command=lambda: controller.show_page(NonRemariageEditPage))
        btn_edit.pack(pady=15)

        btn_list = CTkButton(container, text="📋  Liste des certificats", width=280, height=45,
                             command=lambda: controller.show_page(NonRemariageListPage))
        btn_list.pack(pady=15)