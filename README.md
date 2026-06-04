# Guide de Compilation et d'Installation

## Prerequis

1. **Python 3.10+** installe sur Windows
2. **Dependances Python** : `pip install customtkinter python-docx docx2pdf matplotlib pillow pyinstaller`
3. **Inno Setup** (gratuit) : https://jrsoftware.org/isdl.php
4. **Logo** : Placez votre `logo.png` dans `/assets/`

---

## Architecture attendue avant build

```
/mon_projet/
├── main.py
├── build.spec
├── build.bat
├── installer.iss
├── convert_icon.py
├── LICENSE.txt
├── /src/
│   ├── __init__.py
│   ├── /database/
│   │   ├── __init__.py
│   │   └── db_manager.py
│   ├── /generators/
│   │   ├── __init__.py
│   │   └── certificate_generator.py
│   ├── /ui/
│   │   ├── __init__.py
│   │   ├── app.py
│   │   ├── base_page.py
│   │   ├── home_page.py
│   │   ├── dashboard_page.py
│   │   ├── residence_page.py
│   │   ├── residence_create_page.py
│   │   ├── residence_edit_page.py
│   │   ├── residence_list_page.py
│   │   ├── vie_page.py
│   │   ├── vie_create_page.py
│   │   ├── vie_edit_page.py
│   │   ├── vie_list_page.py
│   │   └── settings_page.py
│   └── /utils/
│       ├── __init__.py
│       └── paths.py
├── /templates/
│   └── Certificat de residence Template.docx
├── /assets/
│   ├── logo.png
│   └── logo.ico (genere par convert_icon.py)
├── /base_donnees/ (vide, cree automatiquement)
└── /sorties/ (vide, cree automatiquement)
```

---

## Etape 0 : Convertir le logo PNG en ICO

```bash
python convert_icon.py
```

Cree automatiquement `assets/logo.ico` avec les resolutions 16x16 a 256x256.

---

## Etape 1 : Remplacer paths.py

Remplacez `src/utils/paths.py` par celui fourni.
Gere automatiquement :
- **Mode developpement** : donnees dans le dossier projet
- **Mode installe** : donnees dans `AppData/Local/CommuneTreichville/`

---

## Etape 2 : Compiler avec PyInstaller

### Methode A - Ligne de commande
```bash
pyinstaller build.spec --clean --noconfirm
```

### Methode B - Script batch (recommande)
Double-cliquez sur `build.bat`.

Resultat : dossier `dist/CommuneTreichville/` avec l'executable et dependances.

---

## Etape 3 : Creer l'installeur Windows (style VS Code)

1. Installez **Inno Setup 6** : https://jrsoftware.org/isdl.php
2. Ouvrez `installer.iss` dans Inno Setup
3. Appuyez sur **F9** (Build)

Le fichier `Setup_CommuneTreichville.exe` est genere dans `installer_output/`.

---

## Distribution

Distribuez le fichier :
```
Setup_CommuneTreichville.exe
```

L'utilisateur double-clique, accepte la licence, choisit le dossier d'installation.
Les donnees (base de donnees et certificats) sont stockees dans `AppData/Local/CommuneTreichville/`.

---

## Notes importantes

- **Base de donnees** : Creee automatiquement au premier lancement
- **Mot de passe admin** : Par defaut `TreichvilleAdmin`
- **Microsoft Word** : Necessaire pour la conversion PDF. Si absent, le `.docx` est genere et un message invite a installer Word ou LibreOffice
- **Domicile** : Fixe a "Treichville", non modifiable
- **Date d'emission** : Generee automatiquement (JJ/MM/AAAA du jour)
- **Validation** : Annee et periode = 4 chiffres, dates = JJ/MM/AAAA
