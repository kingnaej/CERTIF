# -*- mode: python ; coding: utf-8 -*-
import sys
import os

project_root = os.path.abspath('.')
sys.path.insert(0, project_root)

# =============================================================================
# DONNÉES NON-PYTHON (templates, assets, licence)
# =============================================================================
datas = [
    ('templates', 'templates'),
    ('assets', 'assets'),
    ('LICENSE.txt', '.'),
]

# =============================================================================
# HIDDEN IMPORTS (modules que PyInstaller ne détecte pas automatiquement)
# =============================================================================
hiddenimports = [
    # --- UI : Pages principales ---
    'src.ui.app',
    'src.ui.home_page',
    'src.ui.dashboard_page',
    'src.ui.settings_page',
    'src.ui.vie_page',
    # --- UI : Résidence ---
    'src.ui.residence_page',
    'src.ui.residence_create_page',
    'src.ui.residence_edit_page',
    'src.ui.residence_list_page',
    # --- UI : Vie Majeur ---
    'src.ui.vie_majeur_page',
    'src.ui.vie_majeur_create_page',
    'src.ui.vie_majeur_edit_page',
    'src.ui.vie_majeur_list_page',
    # --- UI : Vie Mineur ---
    'src.ui.vie_mineur_page',
    'src.ui.vie_mineur_create_page',
    'src.ui.vie_mineur_edit_page',
    'src.ui.vie_mineur_list_page',
    # --- UI : Entretien ---
    'src.ui.entretien_page',
    'src.ui.entretien_create_page',
    'src.ui.entretien_edit_page',
    'src.ui.entretien_list_page',
    # --- UI : Non Remariage ---
    'src.ui.non_remariage_page',
    'src.ui.non_remariage_create_page',
    'src.ui.non_remariage_edit_page',
    'src.ui.non_remariage_list_page',
    # --- UI : Non Divorce ---
    'src.ui.non_divorce_page',
    'src.ui.non_divorce_create_page',
    'src.ui.non_divorce_edit_page',
    'src.ui.non_divorce_list_page',
    # --- Database & Generators ---
    'src.database.db_manager',
    'src.generators.base_generator',
    'src.generators.residence_generator',
    'src.generators.vie_majeur_generator',
    'src.generators.vie_mineur_generator',
    'src.generators.entretien_generator',
    'src.generators.non_remariage_generator',
    'src.generators.non_divorce_generator',
    'src.utils.paths',
    # --- CustomTkinter ---
    'customtkinter',
    'customtkinter.windows',
    'customtkinter.windows.widgets',
    'customtkinter.windows.widgets.core_rendering',
    'customtkinter.windows.widgets.theme',
    'customtkinter.windows.widgets.image',
    'customtkinter.windows.widgets.font',
    # --- PIL ---
    'PIL',
    'PIL._imagingtk',
    'PIL._tkinter_finder',
    # --- Matplotlib ---
    'matplotlib',
    'matplotlib.backends.backend_tkagg',
    'matplotlib.backends.backend_agg',
    'matplotlib.pyplot',
    # --- MySQL
    'mysql.connector',
    'mysql.connector.locales',
    'mysql.connector.plugins',
    'mysql.connector.plugins.caching_sha2_password',
    'mysql.connector.locales.eng.client_error',
    'mysql.connector.plugins.mysql_native_password',
    # --- Docx / Word ---
    'docx',
    'docx2pdf',
    'docx.oxml',
    'docx.oxml.ns',
    # --- COM Windows (docx2pdf) ---
    'pythoncom',
]

a = Analysis(
    ['main.py'],
    pathex=[project_root],
    binaries=[],
    datas=datas,
    hiddenimports=hiddenimports,
    hookspath=[],
    hooksconfig={},
    runtime_hooks=[],
    excludes=[],
    win_no_prefer_redirects=False,
    win_private_assemblies=False,
    cipher=None,
    noarchive=False,
)

pyz = PYZ(a.pure, a.zipped_data, cipher=None)

exe = EXE(
    pyz,
    a.scripts,
    a.binaries,
    a.zipfiles,
    a.datas,
    [],
    name='CERTIF',
    debug=False,
    bootloader_ignore_signals=False,
    strip=False,
    upx=False,
    upx_exclude=[],
    runtime_tmpdir=None,
    console=False,
    disable_windowed_traceback=False,
    target_arch=None,
    codesign_identity=None,
    entitlements_file=None,
    icon='assets/logo1.ico',
)