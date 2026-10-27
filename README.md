# CERTIF — Gestion des certificats administratifs

CERTIF aide les agents de la mairie de Treichville à préparer et suivre les certificats administratifs. Le dépôt contient l’ancienne application Python et une nouvelle version Windows en C#.

## Version actuelle : C# 4.1.0

La version C# est destinée à une démonstration hors ligne sur un seul PC. Elle utilise WPF pour l’interface et le serveur MariaDB fourni avec XAMPP pour les données. Elle prend en charge les six types de certificats : résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce.

Elle comprend notamment la création du premier compte administrateur, les comptes et rôles, les dossiers et leur recherche, l’historique des versions, les brouillons, l’audit, les statistiques et la sauvegarde/restauration.

![Écran de premier démarrage de CERTIF](dotnet/certif-dashboard.png)

## Installer et lancer

L’installeur x64 est généré localement ici : `installer_output/csharp/CERTIF-4.1.0-Setup-x64.exe`. Le binaire n’est pas versionné dans Git ; les sources et les instructions pour le reconstruire se trouvent dans [`dotnet/README.md`](dotnet/README.md).

La version installée n’a pas besoin du SDK ni du runtime .NET sur le PC cible. Elle requiert Windows 10 version 1809 ou ultérieure en x64, ainsi que XAMPP démarré localement (MySQL/MariaDB). Au premier lancement, renseigne les accès XAMPP ; CERTIF crée la base `certif_demo`. Crée ensuite ton propre compte administrateur ; aucun mot de passe applicatif par défaut n’est fourni. Les exemples de démonstration sont fictifs et se créent depuis l’application.

**Microsoft Word installé est nécessaire à l’export fidèle en PDF/XPS.** Les DOCX sont produits à partir des six modèles Word du projet. Les données et documents de cette version restent sur le compte Windows courant, dans `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4`.

## Vérifications de la version C#

- La compilation Release passe sans avertissement ; 46 contrôles passent sur MariaDB 10.4/XAMPP avec une base de test vide.
- La génération et le smoke test de l’installeur 4.1.0 restent à effectuer.

Cette version est une candidate de démonstration, pas une migration de production. Elle ne reprend pas automatiquement les données ni les comptes de l’ancienne application et ne synchronise pas plusieurs postes. L’ancienne application Python reste disponible comme référence dans [`README_PYTHON_LEGACY.md`](README_PYTHON_LEGACY.md).

## Compiler et tester la version C#

Les commandes et options complètes de publication autonome et de compilation Inno Setup sont dans [`dotnet/README.md`](dotnet/README.md). Depuis le dossier `dotnet/` avec le SDK .NET 10 :

```powershell
dotnet restore CERTIF.slnx
dotnet run --project tests/Certif.Tests/Certif.Tests.csproj --no-restore
```

L’installeur reconstruit est écrit dans `installer_output/csharp/`. Inno Setup 7 est requis pour cette étape.

## Documentation du projet

- [Roadmap de la refonte C#](ROADMAP_REFONTE_CSHARP.md)
- [Mémoire de continuité entre sessions](memory.md)
- [Analyse technique de l’existant et des choix de technologie](ANALYSE_REFONTE_CSHARP.md)
- [Conception MERISE de la version MySQL](dotnet/MERISE.md)
- [Guide de l’ancienne version Python](README_PYTHON_LEGACY.md)
