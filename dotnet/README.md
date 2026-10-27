# CERTIF pour Windows

Version C# destinée à une démonstration autonome et hors ligne sur un seul poste. Le projet Python/MariaDB d’origine reste séparé et intact : aucune donnée de production n’est importée dans cette version.

## Choix techniques

- **C# / .NET 10 et WPF/XAML** pour une application Windows native, clavier compatible et distribuable sans serveur web.
- **SQLite local** via `Microsoft.Data.Sqlite` pour cette démonstration monoposte hors ligne. La base et les documents sont stockés dans `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4`.
- **Word installé** est nécessaire pour la conversion fidèle des modèles DOCX en PDF/XPS. La génération DOCX modifie les modèles Word existants sans reconstruire leur mise en page. La conversion s’exécute dans un processus isolé, avec une limite de 90 secondes.
- Le moteur métier et la persistance restent en C#. Il n’y a pas de composant C++ développé pour CERTIF : aucune opération ne le justifie ici.

Ce choix ne transforme pas la base MariaDB de l’ancienne application. Si CERTIF doit redevenir partagé entre plusieurs postes ou reprendre les données existantes, il faudra spécifier et tester une migration dédiée avant tout usage réel.

## Première utilisation

Au premier lancement, créez le compte administrateur (aucun mot de passe par défaut). Les exemples fictifs peuvent ensuite être créés depuis **Vue d’ensemble → Préparer les exemples fictifs**. Ils ne sont générés que si la base est vide.

Les sauvegardes incluent la base SQLite et les documents. La restauration crée un nouvel espace et conserve la base actuelle. La désinstallation n’efface pas les données de `%LOCALAPPDATA%`.

## Compiler et tester

Avec le SDK .NET 10 et les dépendances NuGet présentes dans le cache local :

```powershell
dotnet restore CERTIF.slnx
dotnet build src/Certif.Desktop/Certif.Desktop.csproj -c Release --no-restore
dotnet run --project tests/Certif.Tests/Certif.Tests.csproj --no-restore
```

Le test automatisé couvre les six modèles DOCX, les remplacements de balises, la validation des enfants, les comptes et droits, les conflits d’édition, le journal non modifiable, la recherche, les brouillons et la sauvegarde/restauration. Il utilise un dossier temporaire et des données fictives.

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

- La base est locale à un utilisateur Windows et n’est pas synchronisée.
- Aucun import depuis MariaDB ou l’application Python n’est inclus.
- La fidélité PDF est déléguée à Microsoft Word. Sans Word, le DOCX reste disponible mais l’export PDF est signalé comme indisponible.
- Les essais de compilation et de conversion ne remplacent pas la recette métier de l’administration avant toute mise en production.
