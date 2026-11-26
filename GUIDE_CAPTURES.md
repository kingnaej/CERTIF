CERTIF    /    GUIDE LOCAL DU MÉMOIRE

Où se trouve mon code ?

1. Ouvre le dossier du projet

Appuie sur Windows + E. Clique dans la barre d’adresse, colle ce chemin et appuie sur Entrée.

D:\Tech Projects\Certif_App

2. Choisis ce que tu veux voir

D:\Tech Projects\Certif_App\Interfaces

Ce dossier contient les écrans Windows.

MainWindow.xaml place le menu et la zone où chaque page s’affiche.

D:\Tech Projects\Certif_App\Fonctionnalites

Ce dossier contient les traitements de l’application.

Store.cs lit et écrit les dossiers dans certif_demo. Documents.cs remplit les modèles Word.

MainWindow.xaml.cs construit les formulaires et relie les boutons aux actions.

Models.cs décrit les six certificats, leurs champs et les règles de validation.

3. Ouvre le code dans Visual Studio

D:\Tech Projects\Certif_App\CERTIF.slnx

Double-clique sur ce fichier pour ouvrir le projet entier. Dans Affichage, choisis

Explorateur de solutions. Certif.Desktop correspond au dossier Interfaces sur ton disque ;

Certif.Core correspond au dossier Fonctionnalites.

Pour ta première capture

Ouvre Interfaces, puis MainWindow.xaml.cs. Cherche void Editor( avec Ctrl+F.

Descends jusqu’à foreach(var field in group) : cette boucle crée les champs du formulaire.

Active le retour à la ligne si nécessaire, puis utilise Windows + Maj + S pour cadrer le code.

Légende possible : « Construction des champs du formulaire de certificat ».

CERTIF    /    GUIDE LOCAL DU MÉMOIRE

Quels extraits capturer ?

01   La fenêtre et son menu

D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml

Ligne 5   |   Ctrl+F : x:Name="Nav"

Dans le même fichier, PageHost accueille le contenu de la page sélectionnée.

02   Le formulaire et ses champs

D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs

Ligne 194   |   Ctrl+F : foreach(var field in group)

Chaque champ prévu pour le type de certificat choisi reçoit un contrôle de saisie.

03   Le clic sur Enregistrer

D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs

Ligne 250   |   Ctrl+F : async Task SaveForm(

Montre ReadForm, Catalog.Validate puis store.Save pour expliquer le parcours des données.

04   L’enregistrement dans MariaDB

D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs

Ligne 76   |   Ctrl+F : INSERT INTO certificates(

La requête utilise les colonnes de certif_demo, dont certif_kind, certif_name et data_certif.

05   La production du document

D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs

Ligne 276   |   Ctrl+F : RenderAsync(docx,pdfPath,xps)

Juste au-dessus, MakeDocx remplit le modèle. RenderAsync lance la conversion PDF/XPS.

Pour retrouver les autres fonctions avec Ctrl+F

Dans Interfaces\MainWindow.xaml.cs

Connexion : ShowLogin   /   Recherche : ListPage   /   Statistiques : LoadDashboard

Comptes : void Team(   /   Journal : AuditPage   /   Paramètres : void Settings(

Dans Fonctionnalites\Store.cs

Brouillons : void Draft(   /   Historique : Versions(   /   Sauvegarde : string Backup(

Restauration : void Restore(   /   Recherche en base : Search(string

Structure physique des huit tables

D:\Tech Projects\Certif_App\Fonctionnalites\certif_demo.sql
