import os
import sys
import threading
import platform
import io
import time
import shutil
import subprocess
from abc import ABC, abstractmethod
from src.utils.file_utils import open_file_safe

if sys.stdout is None:
    sys.stdout = io.StringIO()
if sys.stderr is None:
    sys.stderr = io.StringIO()

from docx import Document
from docx2pdf import convert

from src.database.db_manager import DatabaseManager


class BaseGenerator(threading.Thread, ABC):
    def __init__(self, app, data: dict, mode: str = "create", cert_id: int = None,
                 old_paths: tuple = None, output_dir: str = None, auto_open_pdf: bool = False):
        super().__init__(daemon=True)
        self.app = app
        self.data = data
        self.mode = mode
        self.cert_id = cert_id
        self.old_paths = old_paths or (None, None)
        self.output_dir = output_dir
        self.auto_open_pdf = auto_open_pdf

    @property
    @abstractmethod
    def template_path(self) -> str:
        pass

    @property
    @abstractmethod
    def cert_type(self) -> str:
        pass

    @abstractmethod
    def get_replacements(self) -> dict:
        pass

    @abstractmethod
    def get_filename_suffix(self) -> str:
        pass

    @abstractmethod
    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        pass

    @abstractmethod
    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        pass

    def _kill_word_zombies(self):
        if platform.system() == "Windows":
            try:
                subprocess.run(["taskkill", "/F", "/IM", "WINWORD.EXE"],
                             capture_output=True, timeout=5)
            except Exception:
                pass

    def _convert_with_word(self, docx_path, pdf_path):
        try:
            import pythoncom
            pythoncom.CoInitialize()
            convert(docx_path, pdf_path)
            return True
        except Exception:
            return False
        finally:
            try:
                pythoncom.CoUninitialize()
            except Exception:
                pass

    def _convert_with_libreoffice(self, docx_path, output_dir):
        try:
            libre_paths = [
                r"C:\Program Files\LibreOffice\program\soffice.exe",
                r"C:\Program Files (x86)\LibreOffice\program\soffice.exe",
            ]
            soffice = None
            for path in libre_paths:
                if os.path.exists(path):
                    soffice = path
                    break
            if not soffice:
                return False
            result = subprocess.run(
                [soffice, "--headless", "--convert-to", "pdf", "--outdir", output_dir, docx_path],
                capture_output=True, text=True, timeout=60
            )
            return result.returncode == 0
        except Exception:
            return False

    def _safe_remove(self, path, max_retries=5):
        for i in range(max_retries):
            try:
                if path and os.path.exists(path):
                    os.remove(path)
                return True
            except PermissionError:
                time.sleep(0.5)
            except Exception:
                return False
        return False

    def _normalize_key(self, key: str) -> str:
        """Normalise les apostrophes typographiques (Word) en apostrophes droites."""
        return key.replace("\u2019", "'")

    def _replace_in_paragraph(self, paragraph, replacements: dict):
        """Remplace les balises dans un paragraphe."""
        for key, value in replacements.items():
            if key in paragraph.text:
                paragraph.text = paragraph.text.replace(key, value)

    def _generate_word(self, word_path: str):
        doc = Document(self.template_path)
        replacements = self.get_replacements()

        # Normaliser les clés pour gérer les apostrophes typographiques de Word
        normalized_replacements = {}
        for key, value in replacements.items():
            normalized_key = self._normalize_key(key)
            normalized_replacements[normalized_key] = value
            # Garder aussi l'original au cas où
            normalized_replacements[key] = value

        # --- 1. Paragraphes du document principal ---
        for paragraph in doc.paragraphs:
            self._replace_in_paragraph(paragraph, normalized_replacements)

        # --- 2. Tableaux ---
        for table in doc.tables:
            for row in table.rows:
                for cell in row.cells:
                    for paragraph in cell.paragraphs:
                        self._replace_in_paragraph(paragraph, normalized_replacements)

        # --- 3. En-têtes et pieds de page (toutes les sections) ---
        for section in doc.sections:
            # En-tête
            for paragraph in section.header.paragraphs:
                self._replace_in_paragraph(paragraph, normalized_replacements)
            for table in section.header.tables:
                for row in table.rows:
                    for cell in row.cells:
                        for paragraph in cell.paragraphs:
                            self._replace_in_paragraph(paragraph, normalized_replacements)
            # Pied de page
            for paragraph in section.footer.paragraphs:
                self._replace_in_paragraph(paragraph, normalized_replacements)
            for table in section.footer.tables:
                for row in table.rows:
                    for cell in row.cells:
                        for paragraph in cell.paragraphs:
                            self._replace_in_paragraph(paragraph, normalized_replacements)

        doc.save(word_path)

    def _convert_pdf(self, word_path: str, pdf_path: str) -> bool:
        self._kill_word_zombies()
        time.sleep(0.3)
        try:
            if self._convert_with_word(word_path, pdf_path):
                return True
        except Exception:
            pass

        try:
            if self._convert_with_libreoffice(word_path, self.output_dir):
                lo_pdf = os.path.join(
                    self.output_dir,
                    os.path.splitext(os.path.basename(word_path))[0] + ".pdf"
                )
                if os.path.exists(lo_pdf) and lo_pdf != pdf_path:
                    shutil.move(lo_pdf, pdf_path)
                return True
        except Exception:
            pass

        return False

    def run(self):
        if platform.system() == "Windows":
            try:
                import pythoncom
                pythoncom.CoInitialize()
            except Exception:
                pass

        try:
            self.app.after(0, lambda: self.app.update_status("Generation en cours...", "orange"))

            db = DatabaseManager()

            if self.mode == "update" and self.old_paths:
                old_doc, old_pdf = self.old_paths
                self._kill_word_zombies()
                time.sleep(0.5)
                self._safe_remove(old_doc)
                self._safe_remove(old_pdf)

            os.makedirs(self.output_dir, exist_ok=True)
            suffix = self.get_filename_suffix()
            nom_fichier = f"{suffix}_{self.data['nom']}_{self.data['prenom']}"
            nom_fichier = "".join(c if c.isalnum() or c in (' ', '_', '-') else '_' for c in nom_fichier)
            word_path = os.path.join(self.output_dir, f"{nom_fichier}.docx")
            pdf_path = os.path.join(self.output_dir, f"{nom_fichier}.pdf")

            self.data['doc_path'] = word_path
            self.data['pdf_path'] = pdf_path

            self._generate_word(word_path)

            pdf_success = self._convert_pdf(word_path, pdf_path)
            if not pdf_success:
                self.data['pdf_path'] = None
                pdf_path = None

            if self.mode == "create":
                self.insert_into_db(db, self.data)
            else:
                self.update_in_db(db, self.cert_id, self.data)

            db.update_user_activity(self.app.current_user_id)

            if self.auto_open_pdf and platform.system() == "Windows" and pdf_path and os.path.exists(pdf_path):
                try:
                    open_file_safe(pdf_path)
                except Exception:
                    pass

            if pdf_success:
                msg = f"Succes ! {nom_fichier}.docx et .pdf generes."
                if self.auto_open_pdf:
                    msg += " PDF ouvert."
                self.app.after(0, lambda: self.app.update_status(msg, "green"))
            else:
                msg = "Certificat Word genere. PDF impossible : installez Word ou LibreOffice."
                self.app.after(0, lambda: self.app.update_status(msg, "orange"))

        except Exception as e:
            import traceback
            err_detail = traceback.format_exc()
            err_msg = f"Erreur : {str(e)}"
            self.app.after(0, lambda: self.app.update_status(err_msg, "red"))
            try:
                log_path = os.path.join(self.output_dir, "error_log.txt") if self.output_dir else "error_log.txt"
                with open(log_path, "w", encoding="utf-8") as f:
                    f.write(err_detail)
            except Exception:
                pass

        finally:
            if platform.system() == "Windows":
                try:
                    import pythoncom
                    pythoncom.CoUninitialize()
                except Exception:
                    pass
            self.app.after(0, lambda: self.app.set_buttons_enabled(True))