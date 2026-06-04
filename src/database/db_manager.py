import os
import sqlite3
import json
import hashlib
from datetime import datetime
from src.utils.paths import DB_PATH, CONFIG_PATH, OUTPUT_DIR


class DatabaseManager:
    def __init__(self):
        os.makedirs(os.path.dirname(DB_PATH), exist_ok=True)
        os.makedirs(OUTPUT_DIR, exist_ok=True)
        self._init_db()
        self._init_default_user()
        self._init_admin_config()

    def _init_db(self):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()

        # Table users
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS users (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                admin BOOLEAN DEFAULT 0,
                derniere_activite DATETIME
            )
        """)

        # Table settings
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS settings (
                key TEXT PRIMARY KEY,
                value TEXT
            )
        """)

        # Table certificats_residence
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_residence (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                numero_enregistrement TEXT UNIQUE,
                nieme_client TEXT,
                annee TEXT,
                date_fin_validite TEXT,
                nom_client TEXT,
                prenom_client TEXT,
                date_naissance TEXT,
                lieu_naissance TEXT,
                profession TEXT,
                domicile TEXT,
                nationalite TEXT,
                periode_residence TEXT,
                motif TEXT,
                date_emission TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        # Table certificats_vie_majeur
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_vie_majeur (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nom_client TEXT,
                prenom_client TEXT,
                date_naissance TEXT,
                lieu_naissance TEXT,
                nom_prenom_pere TEXT,
                nom_prenom_mere TEXT,
                profession TEXT,
                date_emission TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        # Table certificats_entretien
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_entretien (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nom_client TEXT,
                prenom_client TEXT,
                date_emission TEXT,
                nombre_enfants INTEGER,
                enfants_json TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        # Table certificats_vie_mineur
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_vie_mineur (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nom_client TEXT,
                prenom_client TEXT,
                date_emission TEXT,
                nombre_enfants INTEGER,
                enfants_json TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        # Table certificats_non_remariage
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_non_remariage (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nom_client TEXT,
                prenom_client TEXT,
                nom_prenom_temoin_1 TEXT,
                nom_prenom_temoin_2 TEXT,
                date_emission TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        # Table certificats_non_divorce
        cursor.execute("""
            CREATE TABLE IF NOT EXISTS certificats_non_divorce (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                nom_client TEXT,
                prenom_client TEXT,
                date_mariage TEXT,
                lieu_mariage TEXT,
                nom_prenom_personne_morte TEXT,
                jour_deces TEXT,
                lieu_deces TEXT,
                nom_prenom_temoin_1 TEXT,
                nom_prenom_temoin_2 TEXT,
                date_emission TEXT,
                doc_path TEXT,
                pdf_path TEXT,
                modified BOOLEAN DEFAULT 0,
                date_heure_generation DATETIME,
                date_heure_modification DATETIME
            )
        """)

        conn.commit()
        conn.close()

    def _init_default_user(self):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM users")
        if cursor.fetchone()[0] == 0:
            cursor.execute(
                "INSERT INTO users (admin, derniere_activite) VALUES (?, ?)",
                (False, datetime.now().strftime("%Y-%m-%d %H:%M:%S"))
            )
            conn.commit()
        conn.close()

    def _init_admin_config(self):
        if not os.path.exists(CONFIG_PATH):
            default_password = "admin1234"
            hashed = hashlib.sha256(default_password.encode()).hexdigest()
            with open(CONFIG_PATH, "w", encoding="utf-8") as f:
                json.dump({"password_hash": hashed}, f)

    def verify_admin_password(self, password: str) -> bool:
        hashed_input = hashlib.sha256(password.encode()).hexdigest()
        with open(CONFIG_PATH, "r", encoding="utf-8") as f:
            config = json.load(f)
        return hashed_input == config.get("password_hash")

    def get_default_user_id(self) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT id FROM users LIMIT 1")
        result = cursor.fetchone()
        conn.close()
        return result[0] if result else 1

    def update_user_activity(self, user_id: int):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute(
            "UPDATE users SET derniere_activite = ? WHERE id = ?",
            (datetime.now().strftime("%Y-%m-%d %H:%M:%S"), user_id)
        )
        conn.commit()
        conn.close()

    # ============================================================
    # SETTINGS
    # ============================================================

    def get_setting(self, key: str, default=None):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT value FROM settings WHERE key = ?", (key,))
        row = cursor.fetchone()
        conn.close()
        return row[0] if row else default

    def set_setting(self, key: str, value: str):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("INSERT OR REPLACE INTO settings (key, value) VALUES (?, ?)", (key, value))
        conn.commit()
        conn.close()

    def get_default_output_dir(self) -> str:
        from src.utils.paths import OUTPUT_DIR
        saved = self.get_setting("default_output_dir")
        if saved and os.path.exists(saved):
            return saved
        return OUTPUT_DIR

    # ============================================================
    # CERTIFICATS RESIDENCE
    # ============================================================

    def insert_residence(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        numero = f"{data['nieme_client']}/{data['annee']}"

        cursor.execute("""
            INSERT INTO certificats_residence (
                numero_enregistrement, nieme_client, annee, date_fin_validite,
                nom_client, prenom_client, date_naissance, lieu_naissance,
                profession, domicile, nationalite, periode_residence, motif,
                date_emission, doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            numero, data['nieme_client'], data['annee'], data['date_fin_validite'],
            data['nom'], data['prenom'], data['date_naissance'], data['lieu_naissance'],
            data['profession'], data['domicile'], data['nationalite'], data['periode_residence'],
            data['motif'], data['date_emission'], data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_residence(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")
        numero = f"{data['nieme_client']}/{data['annee']}"

        cursor.execute("""
            UPDATE certificats_residence SET
                numero_enregistrement = ?, nieme_client = ?, annee = ?,
                date_fin_validite = ?, nom_client = ?, prenom_client = ?,
                date_naissance = ?, lieu_naissance = ?, profession = ?,
                domicile = ?, nationalite = ?, periode_residence = ?, motif = ?,
                date_emission = ?, doc_path = ?, pdf_path = ?,
                modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            numero, data['nieme_client'], data['annee'], data['date_fin_validite'],
            data['nom'], data['prenom'], data['date_naissance'], data['lieu_naissance'],
            data['profession'], data['domicile'], data['nationalite'], data['periode_residence'],
            data['motif'], data['date_emission'], data['doc_path'], data['pdf_path'], now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_residence_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_residence WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_residences_by_year(self, year: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nieme_client, nom_client, prenom_client, numero_enregistrement
            FROM certificats_residence
            WHERE annee = ?
            ORDER BY CAST(nieme_client AS INTEGER)
        """, (year,))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_residences_list(self, year: str = None) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        if year:
            cursor.execute("""
                SELECT id, date_heure_generation, nom_client, prenom_client, numero_enregistrement, doc_path, pdf_path
                FROM certificats_residence WHERE annee = ? ORDER BY date_heure_generation DESC
            """, (year,))
        else:
            cursor.execute("""
                SELECT id, date_heure_generation, nom_client, prenom_client, numero_enregistrement, doc_path, pdf_path
                FROM certificats_residence ORDER BY date_heure_generation DESC
            """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_residence(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_residence WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_residence WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_residence_years(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT DISTINCT annee FROM certificats_residence ORDER BY annee DESC")
        years = [r[0] for r in cursor.fetchall()]
        conn.close()
        return years

    def get_residence_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_residence")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT annee, COUNT(*) FROM certificats_residence WHERE modified = 1 GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall()}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_residence WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # CERTIFICATS VIE MAJEUR
    # ============================================================

    def insert_vie_majeur(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            INSERT INTO certificats_vie_majeur (
                nom_client, prenom_client, date_naissance, lieu_naissance,
                nom_prenom_pere, nom_prenom_mere, profession,
                date_emission, doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            data['nom'], data['prenom'], data['date_naissance'], data['lieu_naissance'],
            data.get('nom_prenom_pere', ''), data.get('nom_prenom_mere', ''),
            data['profession'], data['date_emission'], data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_vie_majeur(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            UPDATE certificats_vie_majeur SET
                nom_client = ?, prenom_client = ?, date_naissance = ?,
                lieu_naissance = ?, nom_prenom_pere = ?, nom_prenom_mere = ?,
                profession = ?, date_emission = ?, doc_path = ?, pdf_path = ?,
                modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            data['nom'], data['prenom'], data['date_naissance'], data['lieu_naissance'],
            data.get('nom_prenom_pere', ''), data.get('nom_prenom_mere', ''),
            data['profession'], data['date_emission'], data['doc_path'], data['pdf_path'],
            now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_vie_majeur_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_vie_majeur WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_vie_majeurs_by_name(self, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nom_client, prenom_client, date_naissance, date_heure_generation
            FROM certificats_vie_majeur
            WHERE LOWER(nom_client) LIKE ?
            ORDER BY date_heure_generation DESC
        """, (f"%{name.lower()}%",))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_vie_majeurs_by_year_and_name(self, year: str, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        if year and name:
            cursor.execute("""
                SELECT id, nom_client, prenom_client, date_naissance, date_heure_generation
                FROM certificats_vie_majeur
                WHERE strftime('%Y', date_heure_generation) = ? AND LOWER(nom_client) LIKE ?
                ORDER BY date_heure_generation DESC
            """, (year, f"%{name.lower()}%"))
        elif year:
            cursor.execute("""
                SELECT id, nom_client, prenom_client, date_naissance, date_heure_generation
                FROM certificats_vie_majeur
                WHERE strftime('%Y', date_heure_generation) = ?
                ORDER BY date_heure_generation DESC
            """, (year,))
        elif name:
            return self.get_vie_majeurs_by_name(name)
        else:
            return []
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_vie_majeurs_list(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, date_heure_generation, nom_client, prenom_client, date_naissance, doc_path, pdf_path
            FROM certificats_vie_majeur
            ORDER BY date_heure_generation DESC
        """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_vie_majeur(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_vie_majeur WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_vie_majeur WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_vie_majeur_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_vie_majeur")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT strftime('%Y', date_heure_modification) as annee, COUNT(*) FROM certificats_vie_majeur WHERE modified = 1 AND date_heure_modification IS NOT NULL GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall() if r[0]}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_vie_majeur WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # CERTIFICATS ENTRETIEN
    # ============================================================

    def insert_entretien(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            INSERT INTO certificats_entretien (
                nom_client, prenom_client, date_emission,
                nombre_enfants, enfants_json,
                doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            data['nom'], data['prenom'], data['date_emission'],
            data['nombre_enfants'], data['enfants_json'],
            data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_entretien(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            UPDATE certificats_entretien SET
                nom_client = ?, prenom_client = ?, date_emission = ?,
                nombre_enfants = ?, enfants_json = ?,
                doc_path = ?, pdf_path = ?,
                modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            data['nom'], data['prenom'], data['date_emission'],
            data['nombre_enfants'], data['enfants_json'],
            data['doc_path'], data['pdf_path'],
            now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_entretien_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_entretien WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_entretiens_by_name(self, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nom_client, prenom_client, date_heure_generation
            FROM certificats_entretien
            WHERE LOWER(nom_client) LIKE ?
            ORDER BY date_heure_generation DESC
        """, (f"%{name.lower()}%",))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_entretiens_list(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, date_heure_generation, nom_client, prenom_client, nombre_enfants, doc_path, pdf_path
            FROM certificats_entretien
            ORDER BY date_heure_generation DESC
        """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_entretien(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_entretien WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_entretien WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_entretien_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_entretien")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT strftime('%Y', date_heure_modification) as annee, COUNT(*) FROM certificats_entretien WHERE modified = 1 AND date_heure_modification IS NOT NULL GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall() if r[0]}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_entretien WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # CERTIFICATS VIE MINEUR
    # ============================================================

    def insert_vie_mineur(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            INSERT INTO certificats_vie_mineur (
                nom_client, prenom_client, date_emission,
                nombre_enfants, enfants_json,
                doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            data['nom'], data['prenom'], data['date_emission'],
            data['nombre_enfants'], data['enfants_json'],
            data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_vie_mineur(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            UPDATE certificats_vie_mineur SET
                nom_client = ?, prenom_client = ?, date_emission = ?,
                nombre_enfants = ?, enfants_json = ?,
                doc_path = ?, pdf_path = ?,
                modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            data['nom'], data['prenom'], data['date_emission'],
            data['nombre_enfants'], data['enfants_json'],
            data['doc_path'], data['pdf_path'],
            now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_vie_mineur_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_vie_mineur WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_vie_mineurs_by_name(self, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nom_client, prenom_client, date_heure_generation
            FROM certificats_vie_mineur
            WHERE LOWER(nom_client) LIKE ?
            ORDER BY date_heure_generation DESC
        """, (f"%{name.lower()}%",))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_vie_mineurs_list(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, date_heure_generation, nom_client, prenom_client, nombre_enfants, doc_path, pdf_path
            FROM certificats_vie_mineur
            ORDER BY date_heure_generation DESC
        """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_vie_mineur(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_vie_mineur WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_vie_mineur WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_vie_mineur_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_vie_mineur")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT strftime('%Y', date_heure_modification) as annee, COUNT(*) FROM certificats_vie_mineur WHERE modified = 1 AND date_heure_modification IS NOT NULL GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall() if r[0]}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_vie_mineur WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # CERTIFICATS NON REMARIAGE
    # ============================================================

    def insert_non_remariage(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            INSERT INTO certificats_non_remariage (
                nom_client, prenom_client, nom_prenom_temoin_1, nom_prenom_temoin_2,
                date_emission, doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            data['nom'], data['prenom'], data['nom_prenom_temoin_1'], data['nom_prenom_temoin_2'],
            data['date_emission'], data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_non_remariage(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            UPDATE certificats_non_remariage SET
                nom_client = ?, prenom_client = ?, nom_prenom_temoin_1 = ?,
                nom_prenom_temoin_2 = ?, date_emission = ?, doc_path = ?,
                pdf_path = ?, modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            data['nom'], data['prenom'], data['nom_prenom_temoin_1'], data['nom_prenom_temoin_2'],
            data['date_emission'], data['doc_path'], data['pdf_path'], now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_non_remariage_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_non_remariage WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_non_remarriages_by_name(self, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nom_client, prenom_client, date_heure_generation
            FROM certificats_non_remariage
            WHERE LOWER(nom_client) LIKE ?
            ORDER BY date_heure_generation DESC
        """, (f"%{name.lower()}%",))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_non_remarriages_list(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, date_heure_generation, nom_client, prenom_client, nom_prenom_temoin_1, doc_path, pdf_path
            FROM certificats_non_remariage
            ORDER BY date_heure_generation DESC
        """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_non_remariage(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_non_remariage WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_non_remariage WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_non_remariage_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_non_remariage")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT strftime('%Y', date_heure_modification) as annee, COUNT(*) FROM certificats_non_remariage WHERE modified = 1 AND date_heure_modification IS NOT NULL GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall() if r[0]}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_non_remariage WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # CERTIFICATS NON DIVORCE
    # ============================================================

    def insert_non_divorce(self, data: dict) -> int:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            INSERT INTO certificats_non_divorce (
                nom_client, prenom_client, date_mariage, lieu_mariage,
                nom_prenom_personne_morte, jour_deces, lieu_deces,
                nom_prenom_temoin_1, nom_prenom_temoin_2,
                date_emission, doc_path, pdf_path, date_heure_generation
            ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            data['nom'], data['prenom'], data['date_mariage'], data['lieu_mariage'],
            data['nom_prenom_personne_morte'], data['jour_deces'], data['lieu_deces'],
            data['nom_prenom_temoin_1'], data['nom_prenom_temoin_2'],
            data['date_emission'], data['doc_path'], data['pdf_path'], now
        ))
        cert_id = cursor.lastrowid
        conn.commit()
        conn.close()
        return cert_id

    def update_non_divorce(self, cert_id: int, data: dict):
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        now = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

        cursor.execute("""
            UPDATE certificats_non_divorce SET
                nom_client = ?, prenom_client = ?, date_mariage = ?, lieu_mariage = ?,
                nom_prenom_personne_morte = ?, jour_deces = ?, lieu_deces = ?,
                nom_prenom_temoin_1 = ?, nom_prenom_temoin_2 = ?,
                date_emission = ?, doc_path = ?, pdf_path = ?,
                modified = 1, date_heure_modification = ?
            WHERE id = ?
        """, (
            data['nom'], data['prenom'], data['date_mariage'], data['lieu_mariage'],
            data['nom_prenom_personne_morte'], data['jour_deces'], data['lieu_deces'],
            data['nom_prenom_temoin_1'], data['nom_prenom_temoin_2'],
            data['date_emission'], data['doc_path'], data['pdf_path'], now, cert_id
        ))
        conn.commit()
        conn.close()

    def get_non_divorce_by_id(self, cert_id: int) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM certificats_non_divorce WHERE id = ?", (cert_id,))
        cols = [desc[0] for desc in cursor.description]
        row = cursor.fetchone()
        conn.close()
        return dict(zip(cols, row)) if row else {}

    def get_non_divorces_by_name(self, name: str) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, nom_client, prenom_client, date_heure_generation
            FROM certificats_non_divorce
            WHERE LOWER(nom_client) LIKE ?
            ORDER BY date_heure_generation DESC
        """, (f"%{name.lower()}%",))
        rows = cursor.fetchall()
        conn.close()
        return rows

    def get_non_divorces_list(self) -> list:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("""
            SELECT id, date_heure_generation, nom_client, prenom_client, nom_prenom_personne_morte, doc_path, pdf_path
            FROM certificats_non_divorce
            ORDER BY date_heure_generation DESC
        """)
        rows = cursor.fetchall()
        conn.close()
        return rows

    def delete_non_divorce(self, cert_id: int) -> tuple:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT doc_path, pdf_path FROM certificats_non_divorce WHERE id = ?", (cert_id,))
        row = cursor.fetchone()
        if row:
            cursor.execute("DELETE FROM certificats_non_divorce WHERE id = ?", (cert_id,))
            conn.commit()
            conn.close()
            return row
        conn.close()
        return None, None

    def get_non_divorce_stats(self) -> dict:
        conn = sqlite3.connect(DB_PATH)
        cursor = conn.cursor()
        cursor.execute("SELECT COUNT(*) FROM certificats_non_divorce")
        total = cursor.fetchone()[0]
        cursor.execute("SELECT strftime('%Y', date_heure_modification) as annee, COUNT(*) FROM certificats_non_divorce WHERE modified = 1 AND date_heure_modification IS NOT NULL GROUP BY annee")
        modified_by_year = {r[0]: r[1] for r in cursor.fetchall() if r[0]}
        cursor.execute("SELECT strftime('%m', date_heure_generation) as mois, COUNT(*) FROM certificats_non_divorce WHERE strftime('%Y', date_heure_generation) = strftime('%Y', 'now') GROUP BY mois ORDER BY mois")
        monthly = {r[0]: r[1] for r in cursor.fetchall()}
        conn.close()
        return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}

    # ============================================================
    # STATS AGREGÉES (Dashboard)
    # ============================================================

    def get_stats_by_type(self, cert_type: str) -> dict:
        if cert_type == "tous":
            res = self.get_residence_stats()
            vie = self.get_vie_majeur_stats()
            ent = self.get_entretien_stats()
            vm = self.get_vie_mineur_stats()
            nr = self.get_non_remariage_stats()
            nd = self.get_non_divorce_stats()
            total = res["total"] + vie["total"] + ent["total"] + vm["total"] + nr["total"] + nd["total"]
            modified_by_year = {}
            for d in [res["modified_by_year"], vie["modified_by_year"], ent["modified_by_year"], vm["modified_by_year"], nr["modified_by_year"], nd["modified_by_year"]]:
                for k, v in d.items():
                    modified_by_year[k] = modified_by_year.get(k, 0) + v
            monthly = {}
            for d in [res["monthly"], vie["monthly"], ent["monthly"], vm["monthly"], nr["monthly"], nd["monthly"]]:
                for k, v in d.items():
                    monthly[k] = monthly.get(k, 0) + v
            return {"total": total, "modified_by_year": modified_by_year, "monthly": monthly}
        elif cert_type == "residence":
            return self.get_residence_stats()
        elif cert_type == "vie_majeur":
            return self.get_vie_majeur_stats()
        elif cert_type == "vie_mineur":
            return self.get_vie_mineur_stats()
        elif cert_type == "entretien":
            return self.get_entretien_stats()
        elif cert_type == "non_remariage":
            return self.get_non_remariage_stats()
        elif cert_type == "non_divorce":
            return self.get_non_divorce_stats()
        else:
            return {"total": 0, "modified_by_year": {}, "monthly": {}}