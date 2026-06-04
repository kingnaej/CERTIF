from src.generators.base_generator import BaseGenerator
from src.utils.paths import TEMPLATE_PATH
from src.database.db_manager import DatabaseManager
class ResidenceGenerator(BaseGenerator):
    """Generateur specifique pour les certificats de residence."""

    @property
    def template_path(self) -> str:
        return TEMPLATE_PATH

    @property
    def cert_type(self) -> str:
        return "residence"

    def get_replacements(self) -> dict:
        return {
            "{niemeClient}": self.data.get("nieme_client", ""),
            "{anneeActuelle}": self.data.get("annee", ""),
            "{dateFinValidite}": self.data.get("date_fin_validite", ""),
            "{nomDuClient}": self.data.get("nom", ""),
            "{prenomDuClient}": self.data.get("prenom", ""),
            "{dateNaissance}": self.data.get("date_naissance", ""),
            "{lieuNaissance}": self.data.get("lieu_naissance", ""),
            "{profession}": self.data.get("profession", ""),
            "{domicile}": self.data.get("domicile", ""),
            "{nationalite}": self.data.get("nationalite", ""),
            "{periodeResidenceTreichville}": self.data.get("periode_residence", ""),
            "{motif}": self.data.get("motif", ""),
            "{dateEmission}": self.data.get("date_emission", ""),
        }

    def get_filename_suffix(self) -> str:
        return "Certificat_Residence"

    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        return db.insert_residence(data)

    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        db.update_residence(cert_id, data)