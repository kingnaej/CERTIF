import os
import io
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from PIL import Image
import customtkinter as ctk
from customtkinter import CTkFrame, CTkLabel, CTkEntry, CTkButton, CTkImage, CTkOptionMenu
from src.database.db_manager import DatabaseManager


class DashboardPage(CTkFrame):
    def __init__(self, parent, controller):
        super().__init__(parent, fg_color="transparent")
        self.controller = controller

        self.grid_columnconfigure(0, weight=1)
        self.grid_rowconfigure(0, weight=1)

        self.container = CTkFrame(self, fg_color="transparent")
        self.container.grid(row=0, column=0, sticky="nswe")

        if not self.controller.is_admin:
            self._build_locked_view()
        else:
            self._build_dashboard_view()

    def _build_locked_view(self):
        lock = CTkLabel(self.container, text="🔒 Fonction reservee aux administrateurs",
                        font=ctk.CTkFont(size=18, weight="bold"), text_color="gray")
        lock.pack(pady=40)

        self.pwd_entry = CTkEntry(self.container, placeholder_text="Mot de passe admin", show="*", width=250)
        self.pwd_entry.pack(pady=10)

        btn = CTkButton(self.container, text="Deverrouiller", command=self._unlock, width=200)
        btn.pack(pady=10)

        self.error_label = CTkLabel(self.container, text="", text_color="red")
        self.error_label.pack(pady=5)

    def _unlock(self):
        pwd = self.pwd_entry.get()
        db = DatabaseManager()
        if db.verify_admin_password(pwd):
            self.controller.is_admin = True
            self.container.destroy()
            self.container = CTkFrame(self, fg_color="transparent")
            self.container.grid(row=0, column=0, sticky="nswe")
            self._build_dashboard_view()
            self.controller.update_status("Dashboard deverrouille", "green")
        else:
            self.error_label.configure(text="Mot de passe incorrect.")

    def _build_dashboard_view(self):
        db = DatabaseManager()

        # --- Filtre par type ---
        filter_frame = CTkFrame(self.container, fg_color="transparent")
        filter_frame.pack(pady=10, padx=20, fill="x")

        CTkLabel(filter_frame, text="Type de certificat :", font=ctk.CTkFont(size=14)).pack(side="left", padx=5)

        self.type_var = ctk.StringVar(value="tous")
        self.type_dropdown = CTkOptionMenu(
            filter_frame,
            variable=self.type_var,
            values=["tous", "residence", "vie_majeur", "vie_mineur", "entretien", "non_remariage", "non_divorce"],
            command=self.on_type_change
        )
        self.type_dropdown.pack(side="left", padx=5)

        # --- Stats textuelles ---
        self.stats_frame = CTkFrame(self.container)
        self.stats_frame.pack(pady=10, padx=20, fill="x")

        self.lbl_total = CTkLabel(self.stats_frame, text="", font=ctk.CTkFont(size=16, weight="bold"))
        self.lbl_total.pack(side="left", padx=20, pady=10)

        self.lbl_modified = CTkLabel(self.stats_frame, text="", font=ctk.CTkFont(size=14))
        self.lbl_modified.pack(side="left", padx=20, pady=10)

        # --- Graphique ---
        self.chart_frame = CTkFrame(self.container, fg_color="transparent")
        self.chart_frame.pack(pady=10, padx=20, fill="both", expand=True)

        self._load_stats()

    def on_type_change(self, _):
        self._load_stats()

    def _load_stats(self):
        cert_type = self.type_var.get()
        db = DatabaseManager()
        stats = db.get_stats_by_type(cert_type)

        # Mise a jour stats textuelles
        type_label = "Tous" if cert_type == "tous" else cert_type.replace("_", " ").title()
        self.lbl_total.configure(text=f"Total {type_label} : {stats['total']}")

        modified_text = "Modifies par annee : " + ", ".join([f"{k} ({v})" for k, v in stats['modified_by_year'].items()]) if stats['modified_by_year'] else "Aucune modification"
        self.lbl_modified.configure(text=modified_text)

        # Mise a jour graphique
        self._build_chart(stats['monthly'])

    def _build_chart(self, monthly_data):
        for widget in self.chart_frame.winfo_children():
            widget.destroy()

        months = [f"{i:02d}" for i in range(1, 13)]
        values = [monthly_data.get(m, 0) for m in months]
        month_labels = ["Jan", "Fev", "Mar", "Avr", "Mai", "Juin", "Juil", "Aout", "Sep", "Oct", "Nov", "Dec"]

        fig, ax = plt.subplots(figsize=(8, 4))
        ax.bar(month_labels, values, color="#3B8ED0")
        ax.set_title(f"Frequence de creation ({self.type_var.get().replace('_', ' ').title()})")
        ax.set_ylabel("Nombre")
        ax.set_xlabel("Mois")
        ax.grid(axis='y', alpha=0.3)

        buf = io.BytesIO()
        plt.tight_layout()
        plt.savefig(buf, format='png', dpi=100, transparent=True)
        plt.close(fig)
        buf.seek(0)

        img = Image.open(buf)
        ctk_img = CTkImage(light_image=img, dark_image=img, size=(700, 350))

        chart_label = CTkLabel(self.chart_frame, image=ctk_img, text="")
        chart_label.pack(pady=10)
        self.chart_image = ctk_img