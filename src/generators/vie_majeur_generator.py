from src.generators.base_generator import BaseGenerator
from src.utils.paths import VIE_MAJEUR_TEMPLATE_PATH
from src.database.db_manager import DatabaseManager

class VieMajeurGenerator(BaseGenerator):
    """Generateur specifique pour les certificats de vie (majeur)."""

    @property
    def template_path(self) -> str:
        return VIE_MAJEUR_TEMPLATE_PATH

    @property
    def cert_type(self) -> str:
        return "vie_majeur"

    def get_replacements(self) -> dict:
        nom_pere = self.data.get("nom_prenom_pere", "").strip()
        nom_mere = self.data.get("nom_prenom_mere", "").strip()

        if not nom_pere:
            nom_pere = "........................"
        if not nom_mere:
            nom_mere = "........................"

        return {
            "{dateEmission}": self.data.get("date_emission", ""),
            "{prenomClient}": self.data.get("prenom", ""),
            "{nomClient}": self.data.get("nom", ""),
            "{dateNaissance}": self.data.get("date_naissance", ""),
            "{lieuNaissance}": self.data.get("lieu_naissance", ""),
            "{nom&PrenomPere}": nom_pere,
            "{nom&PrenomMere}": nom_mere,
            "{profession}": self.data.get("profession", ""),
        }

    def get_filename_suffix(self) -> str:
        return "Certificat_Vie_Majeur"

    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        return db.insert_vie_majeur(data)

    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        db.update_vie_majeur(cert_id, data)