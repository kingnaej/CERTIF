# CERTIF pour Windows

CERTIF 4.2.1 permet aux agents de la mairie de Treichville de gérer six certificats administratifs (résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce). L’application de bureau utilise C#, WPF, .NET 10 et MariaDB.

**[Mini-guide des captures de code pour le mémoire (PDF)](GUIDE_CAPTURES.pdf)** · [Compilation, tests et installation](COMPILATION.md) · [Conception MERISE](MERISE.md)

![Premier démarrage de CERTIF](assets/certif-dashboard.png)

## Où est le code ?

- **Interfaces/** contient les fenêtres et les formulaires. Commencer par **MainWindow.xaml.cs**.
- **Fonctionnalites/** contient les règles, les requêtes MariaDB et la génération des documents. Commencer par **Store.cs**.
- **CERTIF.slnx** ouvre toute la solution dans Visual Studio.

## Démarrer

Lancer MySQL dans XAMPP, puis ouvrir CERTIF. Au premier démarrage, configurer la connexion à la base (par défaut `certif_demo`) et créer le compte administrateur. Les exemples fictifs se préparent depuis la vue d’ensemble. Les documents utilisent les six modèles Word dans `templates/`. La conversion PDF/XPS requiert Microsoft Word.

## Ouvrir les sources

Ouvrir [CERTIF.slnx](CERTIF.slnx) dans Visual Studio avec le SDK .NET 10 et la charge de travail de développement de bureau .NET. Choisir **Certif.Desktop** comme projet de démarrage. L’installeur Windows x64 se construit avec [Inno Setup](installer.iss) dans `installer_output/csharp/`.

## Mot de passe oublié

À la première connexion avec cette version, chaque agent reçoit un code de secours personnel à conserver. Depuis la connexion, choisir **Mot de passe oublié ?**, saisir son identifiant, son code et le nouveau mot de passe. Le code est à usage unique. La prochaine connexion fournit un nouveau code. Le bouton **Renouveler mon code de secours** est accessible dans la session. Un administrateur peut aussi réinitialiser le mot de passe d’un secrétaire depuis **Équipe**.
