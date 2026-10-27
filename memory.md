# CERTIF — Mémoire de travail entre sessions

Dernière mise à jour : 27 octobre 2026.

À lire au début des prochaines sessions CERTIF et à mettre à jour après une avancée importante. Ce fichier aide à reprendre le projet ; il ne garantit pas son chargement automatique. Ne jamais y stocker de secrets ou de données personnelles.

## Objectif en cours

L’utilisateur veut moderniser CERTIF en C# pour sa soutenance, avec une interface soignée et fonctionnelle. L’objectif immédiat est désormais une version installable et testable sur son PC. Il a précisé que la démonstration se fera sur **ce PC, hors ligne**, et qu’il installera lui-même l’installateur fourni.

Il avait demandé de poursuivre le développement jusqu’à la roadmap. La 4.0.0 est une candidate testable, mais la recette interactive sur son profil et la répétition de soutenance restent à faire. Continuer après le test utilisateur en corrigeant les défauts observés ; ne pas prétendre que la soutenance est complètement validée.

## Livrable actuel

- Installateur : `D:\Tech Projects\Certif_App\installer_output\csharp\CERTIF-4.0.0-Setup-x64.exe`
- SHA-256 : `0F5C54AE362584A69E614591BD6A9B33DEBF05CB28FFAFFB256E7209A5BDD976`
- Taille : 46 814 856 octets (~44,6 Mio).
- Script : `D:\Tech Projects\Certif_App\dotnet\installer.iss`.
- Instructions de reconstruction : `D:\Tech Projects\Certif_App\dotnet\README.md`.
- Roadmap actualisée : `D:\Tech Projects\Certif_App\ROADMAP_REFONTE_CSHARP.md`.
- UI d’accueil capturée : `D:\Tech Projects\Certif_App\dotnet\certif-dashboard.png` (1775 × 1025).
- Installation utilisateur, dossier par défaut `%LOCALAPPDATA%\Programs\CERTIF`; pas de droits administrateur requis. Au premier lancement, créer un nouveau compte admin ; aucun identifiant/mot de passe par défaut.

## Décisions techniques et portée

- Version de démonstration locale monoposte, sans Internet, toute logique applicative en C#.
- .NET 10, WPF/XAML, SQLite locale. Le cœur métier est `dotnet/src/Certif.Core`, le client est `dotnet/src/Certif.Desktop`, les tests sont `dotnet/tests/Certif.Tests`.
- Données locales par défaut dans `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4` ; le programme ne stocke pas la base dans son dossier d’installation.
- L’application génère DOCX en remplaçant les balises des six modèles réels et utilise Word installé pour exporter PDF/XPS via un processus isolé (limite 90 secondes). **Microsoft Word est nécessaire pour le PDF fidèle.** Word LTSC 2024 est présent sur le poste de développement qui a servi aux essais.
- Publication autonome x64 : le PC cible n’a besoin ni du SDK/runtime .NET, ni d’Internet. Windows cible : Windows 10 version 1809 ou ultérieure, x64.
- Aucun C++/Rust développé : non justifié par la charge du projet. Aucun plugin UI/UX installé ; WPF natif couvre le besoin actuel.
- L’application Python/MariaDB reste inchangée et isolée. Pas d’import des données, de partage entre postes, de connexion Internet, de mise en production ou de migration de comptes/documents dans ce build.
- Désinstallation Inno conserve les données de l’application. La candidate est produite localement sans certificat de signature de code connu ; Windows peut afficher un avertissement d’éditeur non vérifié.

## État vérifié le 27 octobre 2026

- Suite métier/intégration : **41 contrôles passés**, dont les six documents DOCX, balises, espaces/noms, enfants, rôles et comptes, droits, conflit de version, audit non modifiable, brouillon, recherche, stats et sauvegarde/restauration.
- Publication réussie de `Certif.exe` autonome x64 depuis le cache local .NET.
- Les six vrais DOCX ont été convertis par le binaire publié avec Word en PDF et XPS. Vérification des PDF avec `pdfplumber` : six fichiers, un seul feuillet par PDF, plus de 600 caractères extraits, identité fictive attendue, aucune balise `{...}` résiduelle. Une planche des six rendus a été inspectée visuellement.
- Capture WPF de l’accueil vérifiée par rendu hors écran : 1775 × 1025, page de création du premier administrateur.
- Inno Setup 7.1.0 compile `CERTIF-4.0.0-Setup-x64.exe`, 44,6 Mio, SHA-256 ci-dessus.
- Test d’installation isolé dans le dossier temporaire `CERTIF-Installer-Smoke-*` : installation Inno code 0, exécutable installé génère un PDF via Word code 0, désinstallation code 0. Le répertoire de test est hors du dossier d’installation standard ; ne pas confondre ce test avec la recette du profil normal ou d’une VM propre.
- Pas de mesure comparative de performance ni de recette interactive complète de toutes les fonctions sur le poste cible à ce stade.

## Prochaine étape après la remise de l’installateur

1. L’utilisateur installe `CERTIF-4.0.0-Setup-x64.exe` sur son profil normal.
2. Lui faire créer son propre compte administrateur. Ne jamais proposer les mots de passe fictifs des tests comme accès à l’application.
3. Faire la recette manuelle avec les exemples fictifs : création/consultation des six types, enfants, génération Word/PDF, recherche/pagination, édition/version, brouillons, archivage, comptes/rôles, audit, stats et sauvegarde/restauration.
4. Contrôler les erreurs et la lisibilité sur la résolution/échelle Windows réelle ; corriger puis produire une version `4.0.1` si besoin.
5. Après validation, préparer la répétition chronométrée et le secours hors ligne. Recueillir la date de soutenance lorsqu’elle sera utile.
6. Ne traiter migration ou multi-poste que si l’utilisateur le demande ; ce sont des projets séparés avec une analyse de données et un plan de retour arrière.

## Fichiers de travail utiles

- Racine : `D:\Tech Projects\Certif_App`.
- Solution : `dotnet/CERTIF.slnx`.
- Application : `dotnet/src/Certif.Desktop`.
- Logique / stockage : `dotnet/src/Certif.Core`.
- Tests : `dotnet/tests/Certif.Tests` (41 contrôles) ; test de capture de l’écran : `dotnet/tests/Certif.Snapshot`.
- Exécutable autonome : `dotnet/publish-self-contained/Certif.exe`.
- Installateur : `installer_output/csharp/CERTIF-4.0.0-Setup-x64.exe`.
- Inno Setup : `C:\Program Files\Inno Setup 7\ISCC.exe`, version 7.1.0.
- SDK .NET : `D:\Tech Projects\SAEPP\.tools\dotnet\dotnet.exe` (n’est pas configuré globalement dans PATH).

## Précautions

- Ne pas annuler les nombreuses modifications Python/Git préexistantes ; les fichiers C# ajoutés sont sous `dotnet/` et le nouvel installateur est dans `installer_output/csharp/`.
- Ne pas copier des données réelles dans les jeux de tests ni dans le mémoire.
- Garder l’ancienne version en secours et ne pas la faire écrire simultanément dans la base SQLite.
- Ne jamais présenter la candidate installable comme migrée depuis MariaDB.
- Ne pas déclarer J4/J5 de la roadmap terminés avant la recette installée par l’utilisateur et une répétition réussie.

## Journal

| Date | Avancée | Suite |
|---|---|---|
| 25/10/2026 | Analyse technique, recommandations, roadmap et mémoire initiale ; 19 anciens tests réussis, 12 intégrations MariaDB ignorées | Construire une version C# isolée pour la démo locale |
| 27/10/2026 | Application C# WPF/SQLite, six types de certificats, admin/dossiers, tests (41 contrôles), sortie Word PDF/XPS, installateur autonome Inno 4.0.0 ; essai install/worker/désinstall isolé réussi | L’utilisateur installe sur son profil normal puis effectue la recette interactive ; corriger selon retours |
