# CERTIF 4.3.0 | Guide local des captures de code

## Trouver le code sur ton PC

Le projet s’ouvre depuis l’Explorateur Windows. Tous les chemins ci-dessous sont locaux.

### Ouvrir le projet

Appuie sur Windows + E, clique dans la barre d’adresse et colle ce chemin.

`D:\Tech Projects\Certif_App`

Double-clique sur CERTIF.slnx pour ouvrir la solution dans Visual Studio. Dans Affichage, choisis Explorateur de solutions. Les deux dossiers suivants sont visibles dès l’entrée dans le projet.

### Interfaces

`D:\Tech Projects\Certif_App\Interfaces`

Dans Visual Studio, ce projet s’appelle Certif.Desktop. MainWindow.xaml décrit la fenêtre. MainWindow.xaml.cs construit les pages et relie les boutons à leurs actions.

### Fonctionnalites

`D:\Tech Projects\Certif_App\Fonctionnalites`

C’est le projet Certif.Core. Store.cs contient les requêtes MariaDB, Models.cs les règles des certificats et Documents.cs le remplissage des modèles Word.

Accueil de CERTIF 4.3.0 avec un dossier fictif. Pour retrouver cet écran dans le code, ouvre Interfaces\MainWindow.xaml.cs et cherche void Home(.

## Cinq captures pour le mémoire

Les titres proposés peuvent servir de légendes sous tes captures.

### 1. Organisation de la fenêtre

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml`

Ligne 5   |   Ctrl+F   x:Name="Nav"

La colonne de gauche contient la navigation. Plus bas, PageHost accueille la page active.

### 2. Construction du formulaire de certificat

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`

Ligne 224   |   Ctrl+F   foreach(var field in group)

Dans Editor, cette boucle crée un champ de saisie et son libellé pour chaque propriété du certificat. Montre à côté la même portion du formulaire dans l’application.

### 3. Contrôle des données avant enregistrement

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`

Ligne 290   |   Ctrl+F   async Task SaveForm(

Cadre ReadForm, Catalog.Validate et l’appel à store.Save. Ensemble, ils montrent le passage des valeurs saisies au dossier enregistré.

### 4. Insertion du dossier dans certif_demo

`D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`

Ligne 76   |   Ctrl+F   INSERT INTO certificates(

Repère certif_kind, certif_name et certif_number. Les valeurs sont transmises par paramètres. Plus bas, l’insertion dans documents rattache une version du document au dossier.

### 5. Création des fichiers Word et PDF

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`

Ligne 316   |   Ctrl+F   RenderAsync(docx,pdfPath,xps)

Cadre aussi la ligne juste au-dessus. Documents.MakeDocx remplit le modèle Word, puis WordWorker.RenderAsync lance la conversion en PDF et XPS.

Dans Visual Studio, Ctrl+G va à la ligne indiquée. Active le retour à la ligne pour les longues requêtes, puis utilise Windows + Maj + S pour sélectionner l’extrait.

## Préparer la démonstration

Un exemple fictif permet de suivre le même dossier de la saisie jusqu’à la base.

### Montrer l’arrivée d’un dossier dans MariaDB

1. Démarre MySQL dans XAMPP. Dans phpMyAdmin, ouvre certif_demo, puis la table certificates. Choisis Parcourir.

2. Dans CERTIF, choisis Résidence, saisis un exemple fictif, puis clique sur Créer le certificat. Note le numéro attribué.

3. Actualise certificates et retrouve le numéro dans certif_number. Ouvre documents et montre que certificate_id correspond au certif_id du dossier.

### Expliquer « Mot de passe oublié ? »

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.Session.cs`

Cherche void ShowRecovery(. L’application demande le login, IdentityStep vérifie le code de secours, puis PasswordStep affiche les champs du nouveau mot de passe.

`D:\Tech Projects\Certif_App\Fonctionnalites\Store.Recovery.cs`

Cherche public string RecoverPassword(. Le traitement vérifie la preuve, change le mot de passe et remet un nouveau code à usage unique. Fais tes captures avec des données fictives et masque tout code utilisable.

### Retrouver les autres fonctions

`D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`

- Recherche de dossiers   /   void ListPage(   (ligne 163)
- Statistiques   /   void LoadDashboard(   (ligne 337)
- Comptes et journal   /   void Team(   (ligne 366)   /   AuditPage (ligne 391)

`D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`

- Brouillons   /   void Draft(   (ligne 105)
- Historique des versions   /   Versions(long id)   (ligne 85)
- Sauvegarde et restauration   /   string Backup(   (ligne 107)   /   Restore (ligne 130)
