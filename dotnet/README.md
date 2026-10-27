# CERTIF pour Windows

Version C# destinée à une démonstration hors ligne sur un seul poste, avec le serveur MariaDB local fourni par XAMPP. Le projet Python/MariaDB d’origine reste séparé : aucune donnée de production n’est importée.

## Choix techniques

- **C# / .NET 10 et WPF/XAML** pour une application Windows native, clavier compatible et distribuable sans serveur web.
- **MySQL/MariaDB local XAMPP** via `MySqlConnector`. Au premier démarrage, l’écran de connexion demande l’hôte, le port, le nom de base, l’utilisateur et le mot de passe. CERTIF crée la base si ce compte en a le droit. Le secret est protégé par DPAPI dans la configuration de l’utilisateur Windows. La base est visible dans phpMyAdmin ; les documents restent sous `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4`.
- **Word installé** est nécessaire pour la conversion fidèle des modèles DOCX en PDF/XPS. La génération DOCX modifie les modèles Word existants sans reconstruire leur mise en page. La conversion s’exécute dans un processus isolé, avec une limite de 90 secondes.
- Le moteur métier et la persistance restent en C#. Il n’y a pas de composant C++ développé pour CERTIF : aucune opération ne le justifie ici.

Le choix de MariaDB répond à la contrainte de soutenance et au serveur XAMPP demandé. PostgreSQL serait un moteur relationnel pertinent, mais ajouterait un serveur différent à installer. SQLite conviendrait à un prototype autonome, mais ne permettrait pas de montrer une base MySQL dans phpMyAdmin. Aucune migration de l’ancienne base n’est incluse.

La modélisation MERISE (règles de gestion, MCD, MLD, MPD, MCT et MOT) est décrite dans [`MERISE.md`](MERISE.md).

## Première utilisation

Démarrez **MySQL** dans XAMPP Control Panel, puis ouvrez CERTIF. Configurez la connexion MySQL ; la base `certif_demo` est créée et ses tables apparaissent dans phpMyAdmin. Créez ensuite le compte administrateur (aucun mot de passe par défaut). Les exemples fictifs peuvent ensuite être créés depuis **Vue d’ensemble → Préparer les exemples fictifs**. Ils ne sont générés que si la base est vide.

Les sauvegardes incluent la base MySQL et les documents. La restauration crée une base de données séparée et une copie de l’espace documentaire, en conservant la base actuelle. La désinstallation n’efface pas les données de `%LOCALAPPDATA%`.

## Compiler et tester

Avec le SDK .NET 10 et les dépendances NuGet présentes dans le cache local :

```powershell
dotnet restore CERTIF.slnx
dotnet build src/Certif.Desktop/Certif.Desktop.csproj -c Release --no-restore
$env:CERTIF_TEST_MYSQL = 'Server=127.0.0.1;Port=3306;Database=certif_test;User ID=root;Password=;'
dotnet run --project tests/Certif.Tests/Certif.Tests.csproj --no-restore
```

Le test automatisé couvre les six modèles DOCX, les remplacements de balises, les enfants normalisés en lignes MySQL, les comptes et droits, les conflits d’édition, le journal non modifiable, la recherche, les brouillons et la sauvegarde/restauration dans une base séparée. Il requiert une base MySQL dédiée et vide ; ne l’exécutez pas sur la base de démonstration.

Publication autonome x64 (les options d’analyse de fichier unique sont désactivées pour permettre une publication hors ligne à partir du cache .NET disponible) :

```powershell
dotnet publish src/Certif.Desktop/Certif.Desktop.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:PublishTrimmed=false -p:EnableTrimAnalyzer=false -p:EnableSingleFileAnalyzer=false `
  -o publish-self-contained
```

Compiler l’installateur depuis ce dossier :

```powershell
& 'C:\Program Files\Inno Setup 7\ISCC.exe' installer.iss
```

Le fichier est produit sous `..\installer_output\csharp\`. L’installateur autonome n’a pas besoin d’Internet ni du SDK .NET sur le poste cible ; la création PDF exige toujours Word.

## Limites assumées de la démonstration

- La base MySQL est locale à un utilisateur Windows et n’est pas synchronisée. XAMPP doit être démarré avant CERTIF.
- Aucun import depuis MariaDB ou l’application Python n’est inclus.
- La fidélité PDF est déléguée à Microsoft Word. Sans Word, le DOCX reste disponible mais l’export PDF est signalé comme indisponible.
- Les essais de compilation et de conversion ne remplacent pas la recette métier de l’administration avant toute mise en production.
