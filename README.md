# CERTIF pour Windows

CERTIF 4.4.0 permet aux agents de la mairie de Treichville de gérer six certificats administratifs (résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce). L’application de bureau utilise C#, WPF, .NET 10 et MariaDB.

**[Guide local des 35 fonctionnalités pour le mémoire (PDF)](GUIDE_CAPTURES.pdf)** · [Compilation, tests et installation](COMPILATION.md) · [Conception MERISE](MERISE.md)

![Accueil de CERTIF avec un dossier fictif](assets/certif-dashboard.png)

[35 fiches illustrées pour le mémoire (PDF)](CAPTURES_UI_CODE.pdf) · [Version Word modifiable](CAPTURES_UI_CODE.docx)

## Où est le code ?

- **Interfaces/** contient les fenêtres et les formulaires. Commencer par **MainWindow.xaml.cs**.
- **Fonctionnalites/** contient les règles, les requêtes MariaDB et la génération des documents. Commencer par **Store.cs**.
- **CERTIF.slnx** ouvre toute la solution dans Visual Studio.

[Télécharger l’installateur Windows x64 (4.4.0)](https://github.com/kingnaej/CERTIF/releases/download/v4.4.0/CERTIF-4.4.0-Setup-x64.exe)

## Démarrer

Lancer MySQL dans XAMPP, puis ouvrir CERTIF. Au premier démarrage, configurer la connexion à la base (par défaut `certif_demo`) et créer le compte administrateur. Les exemples fictifs se préparent depuis la vue d’ensemble. Les documents utilisent les six modèles Word dans `templates/`. La conversion PDF/XPS requiert Microsoft Word.

## Ouvrir les sources

Ouvrir [CERTIF.slnx](CERTIF.slnx) dans Visual Studio avec le SDK .NET 10 et la charge de travail de développement de bureau .NET. Choisir **Certif.Desktop** comme projet de démarrage. L’installeur Windows x64 se construit avec [Inno Setup](installer.iss) dans `installer_output/csharp/`.

## Mot de passe oublié

À la première connexion avec cette version, chaque agent reçoit un code de secours personnel à conserver. Depuis la connexion, choisir **Mot de passe oublié ?**, saisir son identifiant et continuer. Après vérification du code de secours, choisir le nouveau mot de passe (4 caractères minimum). Si le code est perdu, le bouton **Je n’ai plus mon code** indique la démarche pour un secrétaire. Le code est à usage unique. Après chaque changement ou récupération, CERTIF affiche immédiatement le nouveau code. Utilisez **Enregistrer une copie personnelle** pour garder le fichier texte dans un emplacement privé. À la vérification, **Ouvrir ma copie du code** permet de le relire. Un compte créé ou réinitialisé par l’administrateur reçoit son code à sa première connexion. Le bouton **Renouveler mon code de secours** est accessible dans la session. Un administrateur peut aussi réinitialiser le mot de passe d’un secrétaire depuis **Équipe**.
