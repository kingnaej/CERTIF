from src.generators.base_generator import BaseGenerator
from src.utils.paths import NON_REMARIAGE_TEMPLATE_PATH
from src.database.db_manager import DatabaseManager


class NonRemariageGenerator(BaseGenerator):
    """Generateur specifique pour les certificats de non remariage."""

    @property
    def template_path(self) -> str:
        return NON_REMARIAGE_TEMPLATE_PATH

    @property
    def cert_type(self) -> str:
        return "non_remariage"

    def get_replacements(self) -> dict:
        return {
            "{dateEmission}": self.data.get("date_emission", ""),
            "{nomClient}": self.data.get("nom", ""),
            "{prenomClient}": self.data.get("prenom", ""),
            "{nom&Prenom1erTemoin}": self.data.get("nom_prenom_temoin_1", ""),
            "{nom&Prenom2eTemoin}": self.data.get("nom_prenom_temoin_2", ""),
        }

    def get_filename_suffix(self) -> str:
        return "Certificat_Non_Remariage"

    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        return db.insert_non_remariage(data)

    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        db.update_non_remariage(cert_id, data)