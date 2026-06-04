import os
from PIL import Image
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkImage

from src.utils.paths import LOGO_PATH


class HomePage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        container = CTkFrame(self, fg_color="transparent")
        container.grid(row=0, column=0)

        # Logo
        if os.path.exists(LOGO_PATH):
            img = Image.open(LOGO_PATH)
            img = img.resize((200, 200), Image.Resampling.LANCZOS)
            self.logo_img = CTkImage(light_image=img, dark_image=img, size=(200, 200))
            logo_label = CTkLabel(container, image=self.logo_img, text="")
            logo_label.pack(pady=20)
        else:
            placeholder = CTkLabel(container, text="[ LOGO COMMUNE ]", font=ctk.CTkFont(size=24, weight="bold"))
            placeholder.pack(pady=20)

        title = CTkLabel(container, text="Bienvenue à la Commune de Treichville",
                         font=ctk.CTkFont(size=22, weight="bold"))
        title.pack(pady=10)

        subtitle = CTkLabel(container, text="Application de gestion des certificats administratifs",
                            font=ctk.CTkFont(size=14))
        subtitle.pack(pady=5)