# CERTIF — Mémoire de travail entre sessions

Dernière mise à jour : 27 octobre 2026.

À lire au début des prochaines sessions CERTIF et à mettre à jour après une avancée importante. Ce fichier aide à reprendre le projet ; il ne garantit pas son chargement automatique. Ne jamais y stocker de secrets ou de données personnelles.

## Objectif en cours

L’utilisateur veut moderniser CERTIF en C# pour sa soutenance, avec une interface soignée et fonctionnelle. L’objectif immédiat est désormais une version installable et testable sur son PC. Il a précisé que la démonstration se fera sur **ce PC, hors ligne**, et qu’il installera lui-même l’installateur fourni.

Il avait demandé de poursuivre le développement jusqu’à l’aboutissement de la roadmap et d’obtenir un installateur testable. Il a ensuite précisé que la démonstration sera hors ligne sur son propre PC et que la base attendue est MySQL via XAMPP. La version 4.0.0 SQLite est donc obsolète pour sa soutenance. Développer et tester la version MySQL, puis refaire l’installateur. La recette interactive sur son profil et la répétition de soutenance restent à faire.

## Livrable actuel

- Installateur de démonstration 4.1.0 : `D:\Tech Projects\Certif_App\installer_output\csharp\CERTIF-4.1.0-Setup-x64.exe`.
- Taille : 46 325 674 octets (~44,2 Mio). SHA-256 : `5E792674F55528A100072C9428DBA3CD7644C73EE9DB1A52693E98DDC94F387D`.
- L’ancien installateur 4.0.0 SQLite est obsolète pour la soutenance.
- Script : `D:\Tech Projects\Certif_App\dotnet\installer.iss`.
- Instructions de reconstruction : `D:\Tech Projects\Certif_App\dotnet\README.md`.
- Roadmap actualisée : `D:\Tech Projects\Certif_App\ROADMAP_REFONTE_CSHARP.md`.
- UI d’accueil capturée : `D:\Tech Projects\Certif_App\dotnet\certif-dashboard.png` (1775 × 1025).
- Installation utilisateur, dossier par défaut `%LOCALAPPDATA%\Programs\CERTIF`; pas de droits administrateur requis. Au premier lancement, créer un nouveau compte admin ; aucun identifiant/mot de passe par défaut.

## Décisions techniques et portée

- Version de démonstration locale monoposte, sans Internet, toute logique applicative en C#.
- .NET 10, WPF/XAML, MySQL/MariaDB local via MySqlConnector. Le cœur métier est `dotnet/src/Certif.Core`, le client est `dotnet/src/Certif.Desktop`, les tests sont `dotnet/tests/Certif.Tests`.
- XAMPP doit être démarré ; base par défaut `certif_demo`, créée au premier paramétrage. Les documents et la configuration sont sous `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4` ; mot de passe protégé via DPAPI Windows.
- L’application génère DOCX en remplaçant les balises des six modèles réels et utilise Word installé pour exporter PDF/XPS via un processus isolé (limite 90 secondes). **Microsoft Word est nécessaire pour le PDF fidèle.** Word LTSC 2024 est présent sur le poste de développement qui a servi aux essais.
- Publication autonome x64 : le PC cible n’a besoin ni du SDK/runtime .NET, ni d’Internet. Windows cible : Windows 10 version 1809 ou ultérieure, x64.
- Aucun C++/Rust développé : non justifié par la charge du projet. Aucun plugin UI/UX installé ; WPF natif couvre le besoin actuel.
- L’application Python/MariaDB historique reste inchangée et isolée. La version C# utilise maintenant son propre schéma MySQL ; aucun import des données, partage entre postes, connexion Internet, mise en production ou migration des comptes/documents n’est inclus.
- Désinstallation Inno conserve les données de l’application. La candidate est produite localement sans certificat de signature de code connu ; Windows peut afficher un avertissement d’éditeur non vérifié.

## État vérifié le 27 octobre 2026

- Compilation Release réussie après remplacement de SQLite par MySqlConnector.
- Les **46 contrôles** ont été exécutés avec succès sur une base MariaDB 10.4/XAMPP de test dédiée et vide. Ils couvrent les six DOCX, les comptes/droits, conflits, audit non modifiable, bornes SQL des enfants, recherche, brouillons, statistiques, sauvegarde et restauration dans une base distincte.
- Le serveur local XAMPP est accessible sur le port 3306 pendant la recette. Les bases temporaires utilisées ont été supprimées après les tests.
- Publication réussie de `Certif.exe` autonome x64 depuis le cache local .NET.
- Les six vrais DOCX ont été convertis par le binaire publié avec Word en PDF et XPS. Vérification des PDF avec `pdfplumber` : six fichiers, un seul feuillet par PDF, plus de 600 caractères extraits, identité fictive attendue, aucune balise `{...}` résiduelle. Une planche des six rendus a été inspectée visuellement.
- Capture WPF de l’accueil vérifiée par rendu hors écran : 1775 × 1025, page de création du premier administrateur.
- Inno Setup 7.1.0 compile `CERTIF-4.1.0-Setup-x64.exe` avec le hash et la taille ci-dessus.
- Le smoke test isolé de 4.1.0 a installé l’application (code 0) puis désinstallé (code 0), sans laisser le dossier temporaire. Le démarrage interactif et la connexion XAMPP dans le profil normal restent à valider avec l’utilisateur.
- Pas de mesure comparative de performance ni de recette interactive complète de toutes les fonctions sur le poste cible à ce stade.

## Prochaine étape après la remise de l’installateur

1. L’utilisateur installe le nouveau setup et connecte XAMPP ; vérifier la création du schéma et l’apparition de la base dans phpMyAdmin.
2. Créer son administrateur et réaliser la recette installée : six certificats, enfant, PDF, recherche, versions, audit, statistiques, sauvegarde et restauration.
3. Corriger tout blocage observé sans changer le périmètre fonctionnel C#.
4. Remettre à jour la roadmap et ce fichier memory selon les retours.
5. Préparer la répétition chronométrée et le secours hors ligne après validation utilisateur.

## Fichiers de travail utiles

- Racine : `D:\Tech Projects\Certif_App`.
- Solution : `dotnet/CERTIF.slnx`.
- Conception MERISE pour mémoire : `dotnet/MERISE.md`.
- Application : `dotnet/src/Certif.Desktop`.
- Logique / stockage : `dotnet/src/Certif.Core`.
- Tests : `dotnet/tests/Certif.Tests` (46 contrôles MariaDB/XAMPP) ; test de capture de l’écran : `dotnet/tests/Certif.Snapshot`.
- Exécutable autonome : `dotnet/publish-self-contained/Certif.exe`.
- Installateur : `installer_output/csharp/CERTIF-4.1.0-Setup-x64.exe` (ignoré par Git, remettre le fichier directement à l’utilisateur).
- Inno Setup : `C:\Program Files\Inno Setup 7\ISCC.exe`, version 7.1.0.
- SDK .NET : `D:\Tech Projects\SAEPP\.tools\dotnet\dotnet.exe` (n’est pas configuré globalement dans PATH).

## Précautions

- Ne pas annuler les nombreuses modifications Python/Git préexistantes ; les fichiers C# ajoutés sont sous `dotnet/` et le nouvel installateur est dans `installer_output/csharp/`.
- L’utilisateur rédige le mémoire de Licence dans `D:\ME\Memoire\Memoire Licence.docx`. `D:\ME\Memoire\Memoire Reference.pdf` donne la structure à suivre : présentation structure, étude préalable (existant/critique/solution), étude détaillée (modèles futurs de données et traitements), réalisation/déploiement. Les documents MERISE fournis servent de méthodologie et d’analyse de l’existant ; ne pas imposer les fonctionnalités de l’ancienne application à la nouvelle app C#.
- La soutenance porte uniquement sur l’application construite en C#. Le mandat actuel est d’améliorer autant que possible sa base MySQL/XAMPP et la modélisation MERISE, sans changer les fonctionnalités, les écrans ou le parcours utilisateur de l’application.
- Le sujet soutenance est l’application CERTIF. Garder distinct le modèle physique historique Python/MySQL (8 tables sans clés étrangères dans le script observé) et le schéma futur C# / MySQL XAMPP.
- Ne pas copier des données réelles dans les jeux de tests ni dans le mémoire.
- Garder l’ancienne version en secours et ne pas la faire écrire simultanément dans la base MySQL de démonstration.
- Ne jamais présenter la candidate installable comme migrée depuis MariaDB.
- Ne pas déclarer J4/J5 de la roadmap terminés avant la recette installée par l’utilisateur et une répétition réussie.

## Journal

| Date | Avancée | Suite |
|---|---|---|
| 25/10/2026 | Analyse technique, recommandations, roadmap et mémoire initiale ; 19 anciens tests réussis, 12 intégrations MariaDB ignorées | Construire une version C# isolée pour la démo locale |
| 27/10/2026 | V4.0.0 C# initiale SQLite remplacée pour le besoin soutenance ; migration vers MariaDB/XAMPP, enfants normalisés, contraintes, profil DPAPI et modèles MCD/MLD/MPD/MCT/MOT ; 46 contrôles et smoke test Inno 4.1.0 réussis. Références du mémoire consultées sans imposer les fonctions de l’ancien programme. | L’utilisateur installe le setup et valide le parcours XAMPP ; pousser les seuls changements CERTIF ciblés |
