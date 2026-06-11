import os
import sys
import json

# ==============================================================================
# UN SEUL FICHIER DE CONFIG - UN SEUL ENDROIT
# ==============================================================================

if getattr(sys, 'frozen', False):
    # Mode EXE compile : dans AppData
    BASE_DIR = os.path.join(
        os.environ.get('LOCALAPPDATA', os.path.expanduser('~')), 
        'CommuneTreichville'
    )
else:
    # Mode developpement : dans le dossier du projet
    BASE_DIR = os.path.join(
        os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 
        'base_donnees'
    )

os.makedirs(BASE_DIR, exist_ok=True)

# UN SEUL fichier de config
CONFIG_PATH = os.path.join(BASE_DIR, "mysql_config.json")

# ==============================================================================
# VALEURS PAR DEFAUT (configurable pour reseau local)
# ==============================================================================

DEFAULT_CONFIG = {
    "host": "192.168.2.63",      # IP du serveur MySQL (modifiable)
    "port": 3306,
    "database": "certificats",
    "user": "certif_user",       # Utilisateur avec droits reseau (%)
    "password": "admin1234"
}

# ==============================================================================
# FONCTIONS
# ==============================================================================

def load_db_config():
    """
    Charge la config MySQL.
    Si le fichier n'existe pas, le cree avec les valeurs par defaut.
    """
    if os.path.exists(CONFIG_PATH):
        with open(CONFIG_PATH, "r", encoding="utf-8") as f:
            return json.load(f)

    # Fichier n'existe pas -> le creer
    save_db_config(DEFAULT_CONFIG)
    return DEFAULT_CONFIG.copy()


def save_db_config(config):
    """Sauvegarde la config dans le fichier JSON."""
    with open(CONFIG_PATH, "w", encoding="utf-8") as f:
        json.dump(config, f, indent=2, ensure_ascii=False)


def get_db_config():
    """Retourne la config actuelle."""
    return load_db_config()