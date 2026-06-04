import sys
import os
import io

# FIX PyInstaller : sys.stdout est None en mode --windowed
if sys.stdout is None:
    sys.stdout = io.StringIO()
if sys.stderr is None:
    sys.stderr = io.StringIO()

# Ajoute la racine au path pour les imports
if __name__ == "__main__":
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from src.ui.app import App

if __name__ == "__main__":
    app = App()
    app.mainloop()