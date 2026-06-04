import os
import sys

# ==============================================================================
# GESTION DES CHEMINS - MODE DEV vs MODE INSTALLÉ (PyInstaller)
# ==============================================================================

if getattr(sys, 'frozen', False):
    # Mode PyInstaller / .exe compilé
    if hasattr(sys, '_MEIPASS'):
        INTERNAL_DIR = sys._MEIPASS
    else:
        INTERNAL_DIR = os.path.dirname(sys.executable)

    APP_DATA_DIR = os.path.join(
        os.environ.get('LOCALAPPDATA', os.path.expanduser('~')), 
        'CommuneTreichville'
    )
    os.makedirs(APP_DATA_DIR, exist_ok=True)
    os.makedirs(os.path.join(APP_DATA_DIR, "sorties"), exist_ok=True)
    os.makedirs(os.path.join(APP_DATA_DIR, "base_donnees"), exist_ok=True)

    OUTPUT_DIR = os.path.join(APP_DATA_DIR, "sorties")
    DB_DIR = os.path.join(APP_DATA_DIR, "base_donnees")
    DB_PATH = os.path.join(DB_DIR, "certificats.db")
    CONFIG_PATH = os.path.join(DB_DIR, "admin_config.json")

    TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificat de residence Template.docx")
    VIE_MAJEUR_TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificats de vie majeur template.docx")
    ENTRETIEN_TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificats d'entretien template.docx")
    VIE_MINEUR_TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificats de vie mineur template.docx")
    NON_REMARIAGE_TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificats de non remariage template.docx")
    NON_DIVORCE_TEMPLATE_PATH = os.path.join(INTERNAL_DIR, "templates", "Certificats de non divorce non separation de corps template.docx")
    ASSETS_DIR = os.path.join(INTERNAL_DIR, "assets")
    LOGO_PATH = os.path.join(ASSETS_DIR, "logo.jpg")
else:
    # Mode développement (python main.py)
    BASE_DIR = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

    TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificat de residence Template.docx")
    VIE_MAJEUR_TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificats de vie majeur template.docx")
    ENTRETIEN_TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificats d'entretien template.docx")
    VIE_MINEUR_TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificats de vie mineur template.docx")
    NON_REMARIAGE_TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificats de non remariage template.docx")
    NON_DIVORCE_TEMPLATE_PATH = os.path.join(BASE_DIR, "templates", "Certificats de non divorce non separation de corps template.docx")
    OUTPUT_DIR = os.path.join(BASE_DIR, "sorties")
    DB_DIR = os.path.join(BASE_DIR, "base_donnees")
    DB_PATH = os.path.join(DB_DIR, "certificats.db")
    ASSETS_DIR = os.path.join(BASE_DIR, "assets")
    LOGO_PATH = os.path.join(ASSETS_DIR, "logo.jpg")
    CONFIG_PATH = os.path.join(DB_DIR, "admin_config.json")