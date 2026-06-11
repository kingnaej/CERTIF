import customtkinter as ctk
from customtkinter import CTk, CTkFrame, CTkButton, CTkLabel
from tkinter import messagebox
from src.database.db_manager import DatabaseManager
from src.ui.home_page import HomePage
from src.ui.dashboard_page import DashboardPage
from src.ui.residence_page import ResidencePage
from src.ui.vie_page import ViePage
from src.ui.entretien_page import EntretienPage
from src.ui.non_remariage_page import NonRemariagePage
from src.ui.non_divorce_page import NonDivorcePage
from src.ui.settings_page import SettingsPage

ctk.set_appearance_mode("Dark")
ctk.set_default_color_theme("blue")


class App(CTk):
    def __init__(self):
        super().__init__()

        self.title("Commune de Treichville - Gestion des Certificats")
        self.geometry("900x700")
        self.minsize(800, 600)

        self.db = DatabaseManager()
        self.current_user_id = self.db.get_default_user_id()
        self.is_admin = False

        # Protocol pour confirmation avant fermeture
        self.protocol("WM_DELETE_WINDOW", self.on_closing)

        # Layout principal
        self.grid_columnconfigure(1, weight=1)
        self.grid_rowconfigure(0, weight=1)

        # Sidebar
        self.sidebar = CTkFrame(self, width=200, corner_radius=0)
        self.sidebar.grid(row=0, column=0, sticky="nswe")
        self.sidebar.grid_rowconfigure(11, weight=1)

        self.logo_label = CTkLabel(self.sidebar, text="Commune de Treichville", font=ctk.CTkFont(size=16, weight="bold"))
        self.logo_label.grid(row=0, column=0, padx=20, pady=(20, 10))

        self._create_nav_button("Accueil", HomePage, row=1)
        self._create_nav_button("Dashboard", DashboardPage, row=2)
        self._create_nav_button("Residence", ResidencePage, row=3)
        self._create_nav_button("Vie", ViePage, row=4)
        self._create_nav_button("Entretien", EntretienPage, row=5)
        self._create_nav_button("Non Remariage", NonRemariagePage, row=6)
        self._create_nav_button("Non Divorce", NonDivorcePage, row=7)
        self._create_nav_button("Parametres", SettingsPage, row=8)

        # Bouton quitter
        self.btn_quit = CTkButton(self.sidebar, text="Quitter", command=self.on_closing, fg_color="transparent", border_width=1)
        self.btn_quit.grid(row=12, column=0, padx=20, pady=20, sticky="s")

        # Conteneur de pages
        self.container = CTkFrame(self, fg_color="transparent")
        self.container.grid(row=0, column=1, padx=20, pady=20, sticky="nswe")
        self.container.grid_columnconfigure(0, weight=1)
        self.container.grid_rowconfigure(0, weight=1)

        self.current_page = None
        self.status_label = CTkLabel(self, text="En attente...", anchor="w", font=ctk.CTkFont(size=12))
        self.status_label.grid(row=1, column=0, columnspan=2, padx=20, pady=(0, 10), sticky="we")

        # Afficher l'accueil par defaut
        self.show_page(HomePage)

    def _create_nav_button(self, text, page_class, row):
        btn = CTkButton(self.sidebar, text=text, command=lambda: self.show_page(page_class), anchor="w")
        btn.grid(row=row, column=0, padx=20, pady=10, sticky="we")

    def show_page(self, page_class, **kwargs):
        if self.current_page is not None:
            self.current_page.destroy()
        self.current_page = page_class(self.container, self, **kwargs)
        self.current_page.grid(row=0, column=0, sticky="nswe")

    def update_status(self, message: str, color: str = "white"):
        self.status_label.configure(text=message, text_color=color)

    def set_buttons_enabled(self, enabled: bool):
        if hasattr(self.current_page, 'set_buttons_enabled'):
            self.current_page.set_buttons_enabled(enabled)

    def on_closing(self):
        """Demande confirmation avant de fermer l'application."""
        if messagebox.askyesno("Confirmation", "Voulez-vous vraiment quitter l'application ?"):
            self.destroy()