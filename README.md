# CERTIF pour Windows

CERTIF 4.1.0 permet aux agents de la mairie de Treichville de gérer six certificats administratifs (résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce). L’application de bureau utilise C#, WPF, .NET 10 et MariaDB.

**[Mini-guide des captures de code pour le mémoire (PDF)](GUIDE_CAPTURES.pdf)** · [Compilation, tests et installation](dotnet/README.md) · [Conception MERISE](dotnet/MERISE.md)

![Premier démarrage de CERTIF](dotnet/certif-dashboard.png)

## Démarrer

Lancer MySQL dans XAMPP, puis ouvrir CERTIF. Au premier démarrage, configurer la connexion à la base (par défaut `certif_demo`) et créer le compte administrateur. Les exemples fictifs se préparent depuis la vue d’ensemble. Les documents utilisent les six modèles Word dans `templates/`. La conversion PDF/XPS requiert Microsoft Word.

## Ouvrir les sources

Ouvrir [CERTIF.slnx](dotnet/CERTIF.slnx) dans Visual Studio avec le SDK .NET 10 et la charge de travail de développement de bureau .NET. Choisir **Certif.Desktop** comme projet de démarrage. L’installeur Windows x64 se construit avec [Inno Setup](dotnet/installer.iss) dans `installer_output/csharp/`.
