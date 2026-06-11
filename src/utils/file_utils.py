import os
import subprocess
import platform

def open_file_safe(file_path: str) -> bool:
    """
    Ouvre un fichier (PDF, Word, etc.) de manière fiable,
    même depuis un chemin réseau UNC (//serveur/partage).
    """
    if not file_path or not os.path.exists(file_path):
        return False
    
    if platform.system() != "Windows":
        return False
    
    # Normaliser le chemin (convertir les / en \ pour Windows)
    file_path = os.path.normpath(file_path)
    
    try:
        # Méthode 1 : os.startfile (fonctionne pour les chemins locaux)
        if not file_path.startswith("\\\\"):
            os.startfile(file_path)
            return True
    except Exception:
        pass
    
    try:
        # Méthode 2 : subprocess avec explorer (meilleure pour UNC)
        subprocess.Popen(["explorer", file_path], shell=False)
        return True
    except Exception:
        pass
    
    try:
        # Méthode 3 : os.system avec start (ultime recours)
        os.system(f'start "" "{file_path}"')
        return True
    except Exception:
        pass
    
    return False