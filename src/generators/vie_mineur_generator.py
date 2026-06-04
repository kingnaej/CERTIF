from src.generators.base_generator import BaseGenerator
from src.utils.paths import VIE_MINEUR_TEMPLATE_PATH
from src.database.db_manager import DatabaseManager
from docx import Document
import json

class VieMineurGenerator(BaseGenerator):
    """Generateur specifique pour les certificats de vie mineur."""

    @property
    def template_path(self) -> str:
        return VIE_MINEUR_TEMPLATE_PATH

    @property
    def cert_type(self) -> str:
        return "vie_mineur"

    def get_replacements(self) -> dict:
        return {
            "{dateEmission}": self.data.get("date_emission", ""),
            "{nomduParentSouhaite}": self.data.get("nom", ""),
            "{prenomduParentSouhaite}": self.data.get("prenom", ""),
        }

    def _replace_in_paragraph(self, paragraph, replacements):
        """Remplace les balises dans un paragraphe."""
        full_text = "".join(run.text for run in paragraph.runs)
        modified = False
        for key, value in replacements.items():
            if key in full_text:
                full_text = full_text.replace(key, value)
                modified = True
        
        if modified:
            if paragraph.runs:
                paragraph.runs[0].text = full_text
                for run in paragraph.runs[1:]:
                    run.text = ""
            else:
                paragraph.text = full_text

    def _create_enfant_list_paragraph(self, doc, template_para, enfant):
        """Cree un nouveau paragraphe de liste avec les donnees de l'enfant."""
        template_text = "".join(run.text for run in template_para.runs)
        
        text = template_text
        text = text.replace("{nomFamilleEnfant}", enfant.get("nom", ""))
        text = text.replace("{prenomEnfant}", enfant.get("prenom", ""))
        text = text.replace("{dateNaissance}", enfant.get("date_naissance", ""))
        text = text.replace("{lieuNaissance}", enfant.get("lieu_naissance", ""))
        
        new_para = doc.add_paragraph(text, style=template_para.style)
        
        new_para.paragraph_format.left_indent = template_para.paragraph_format.left_indent
        new_para.paragraph_format.first_line_indent = template_para.paragraph_format.first_line_indent
        new_para.paragraph_format.space_before = template_para.paragraph_format.space_before
        new_para.paragraph_format.space_after = template_para.paragraph_format.space_after
        
        if template_para.runs and new_para.runs:
            template_run = template_para.runs[0]
            new_run = new_para.runs[0]
            new_run.bold = template_run.bold
            new_run.italic = template_run.italic
            new_run.underline = template_run.underline
            new_run.font.size = template_run.font.size
            new_run.font.name = template_run.font.name
            new_run.font.color.rgb = template_run.font.color.rgb
        
        return new_para

    def _generate_word(self, word_path: str):
        """Surcharge pour dupliquer les lignes d'enfants."""
        doc = Document(self.template_path)
        
        enfants_str = self.data.get("enfants_json", "[]")
        try:
            enfants = json.loads(enfants_str) if isinstance(enfants_str, str) else enfants_str
        except json.JSONDecodeError:
            enfants = []
        
        nb_enfants = len(enfants)
        
        template_para_index = None
        template_para = None
        for i, para in enumerate(doc.paragraphs):
            full_text = "".join(run.text for run in para.runs)
            if "{nomFamilleEnfant}" in full_text:
                template_para_index = i
                template_para = para
                break
        
        if template_para is None or nb_enfants == 0:
            replacements = self.get_replacements()
            for paragraph in doc.paragraphs:
                self._replace_in_paragraph(paragraph, replacements)
            doc.save(word_path)
            return
        
        parent_replacements = self.get_replacements()
        for i, para in enumerate(doc.paragraphs):
            if i != template_para_index:
                self._replace_in_paragraph(para, parent_replacements)
        
        parent_xml = template_para._element.getparent()
        template_xml = template_para._element
        template_index = parent_xml.index(template_xml)
        
        for idx, enfant in enumerate(enfants):
            new_para = self._create_enfant_list_paragraph(doc, template_para, enfant)
            parent_xml.insert(template_index + 1 + idx, new_para._element)
        
        parent_xml.remove(template_xml)
        
        for section in doc.sections:
            for paragraph in section.header.paragraphs:
                self._replace_in_paragraph(paragraph, parent_replacements)
            for paragraph in section.footer.paragraphs:
                self._replace_in_paragraph(paragraph, parent_replacements)
        
        doc.save(word_path)

    def get_filename_suffix(self) -> str:
        return "Certificat_Vie_Mineur"

    def insert_into_db(self, db: DatabaseManager, data: dict) -> int:
        return db.insert_vie_mineur(data)

    def update_in_db(self, db: DatabaseManager, cert_id: int, data: dict):
        db.update_vie_mineur(cert_id, data)
