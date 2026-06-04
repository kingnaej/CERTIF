from src.generators.base_generator import BaseGenerator
from src.utils.paths import NON_DIVORCE_TEMPLATE_PATH
from src.database.db_manager import DatabaseManager


class NonDivorceGenerator(BaseGenerator):
    """Generateur specifique pour les certificats de non divorce / separation de corps."""

    @property
    def template_path(self) -> str:
        return NON_DIVORCE_TEMPLATE_PATH

    @property
    def cert_type(self) -> str:
        return "non_divorce"

    def get_replacements(self) -> dict:
        return {
            "{dateEmission}": self.data.get("date_emission", ""),
            "{nomClient}": self.data.get("nom", ""),
            "{prenomClient}": self.data.get("prenom", ""),
            "{nom&PrenomClient}": f"{self.data.get('nom', '')} {self.data.get('prenom', '')}".strip(),
            "{dateMariage}": self.data.get("date_mariage", ""),
            "{lieuMariage}": self.data.get("lieu_mariage", ""),
            "{nom&PrenomPersonneMorte}": self.data.get("nom_prenom_personne_morte", ""),
            "{jourDeces}": self.data.get("jour_deces", ""),
            "{lieuDeces}": self.data.get("lieu_deces", ""),
            "{nom&Prenom1erTemoin}": self.data.get("nom_prenom_temoin_1", ""),
            "{nom&Prenom2eTemoin}": self.data.get("nom_prenom_temoin_2", ""),
        }

    def get_filename_suffix(self) -> str:
        return "Certificat_Non_Divorce"

    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        return db.insert_non_divorce(data)

    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        db.update_non_divorce(cert_id, data)