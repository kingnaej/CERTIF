# CERTIF — Analyse de refonte et choix technologiques

Date : 25 octobre 2026. Analyse du code présent dans le répertoire de travail, y compris les modifications non commitées.

## Décision recommandée

Développer le code applicatif en C# : interface WPF/XAML, services métier .NET, accès aux données et génération documentaire. Pour plusieurs postes, placer les services métier dans une API ASP.NET Core sur le réseau local. Conserver MariaDB pendant la première migration. Ne pas ajouter de backend C++ ou Rust sans besoin mesuré.

« Tout en C# » signifie une seule langue pour le code applicatif ; cela inclut toujours XAML pour les écrans, SQL pour la base et éventuellement un moteur documentaire tiers utilisant du code natif. On peut utiliser une excellente bibliothèque native à travers une API .NET sans développer ni maintenir soi-même un service C++.

Le choix documentaire reste conditionnel : conserver les DOCX modifiables et leur mise en page favorise un moteur DOCX→PDF ; adopter le PDF comme document final principal favorise une bibliothèque de composition PDF. Cette décision dépend du travail réel des agents et du budget de licence.

## Périmètre et limites de la vérification

Lecture du démarrage, de l'application et de la navigation, des listes, des paramètres, du tableau de bord, du journal, des formulaires représentatifs, des générateurs, du gestionnaire SQL, des sessions et autorisations, des migrations, du schéma initial, des utilitaires de mots de passe et récupération, des tests et de l'installation.

Commande exécutée : `.venv/Scripts/python.exe -m unittest discover -s tests -v`. Résultat : 31 tests découverts, 19 réussis, 12 tests MariaDB ignorés par leur condition d'activation. Les tests de régression utilisent notamment les six vrais modèles DOCX. Cela ne vérifie ni leur rendu PDF réel ni le comportement visuel de l'application.

Aucun benchmark, essai réseau multi-poste, conversion PDF réelle ou revue visuelle complète n'a été réalisé pendant cet audit. Les constats UX sont déduits du code. Les recherches web et les consultations directes des documentations officielles ont échoué pour cause de connectivité ; les versions exactes, compatibilités de packages et conditions commerciales devront être vérifiées avant de figer les dépendances.

## Fonctionnalités à préserver

| Domaine | État observé et exigence de reprise |
|---|---|
| Résidence | Identité, naissance, profession, domicile, nationalité, période de résidence, motif, émission, validité ; séquence annuelle réservée sous verrou SQL et numéro conservé en édition |
| Vie majeur | Identité, naissance, filiation, profession et émission |
| Vie mineur | Identité du parent et liste de 1 à 7 enfants dans les formulaires ; paragraphes documentaires répétés |
| Entretien | Identité du parent et liste de 1 à 7 enfants ; duplication de paragraphes dans le modèle |
| Non-remariage | Identité et deux témoins dans l'implémentation actuelle |
| Non-divorce | Identité, mariage, décès et témoins dans l'implémentation actuelle ; sens métier de ces champs à faire confirmer avant de reproduire le formulaire |
| Dossiers | Création, recherche par catégorie, consultation, modification, ouverture Word/PDF, export, suppression administrateur |
| Comptes | Premier administrateur, secrétaires nominatifs, activation/désactivation, réinitialisation et changement de mot de passe |
| Sessions | Jeton aléatoire dont le hachage est stocké, expiration après huit heures, révocation, verrouillage temporaire après échecs |
| Audit | Auteur, opération, certificat, valeurs avant/après ; écriture transactionnelle avec les changements métier |
| Statistiques | Volumes par année et type, répartition mensuelle, secrétaires actifs, PDF manquants et dernières opérations |
| Documents | Six modèles DOCX, remplissage des balises, conservation des fichiers précédents, conversion Word puis LibreOffice en repli |
| Paramètres | Dossier de sortie et ouverture automatique du PDF ; préférence commune conservée en base |
| Distribution | Exécutable PyInstaller, installateur Inno Setup, configuration utilisateur et ressources embarquées |

L'impression actuelle passe par l'application externe ouverte : je n'ai pas identifié de parcours d'impression intégré. Aucun workflow complet de brouillons, reprise automatique des travaux, sauvegarde/restauration guidée ou signature électronique n'a été identifié dans les modules inspectés. Ce sont des évolutions, pas des fonctions déjà acquises.

## Constats qui influencent la refonte

1. **Couplage entre UI, stockage et documents.** Les écrans appellent `controller.db` et le générateur reçoit l'application, modifie son état et écrit en base. Prévoir des services métier indépendants de WPF, testables sans fenêtre.
2. **Réactivité.** Les listes, la connexion et les statistiques exécutent des accès SQL depuis les callbacks de l'interface. La génération possède un thread mais bloque navigation et fermeture via `busy`. Prévoir des opérations asynchrones, états de progression et erreurs récupérables ; une annulation ne doit pas annuler fictivement une écriture déjà validée.
3. **Navigation et saisie.** Le changement de page détruit la précédente ; pas de protection des saisies non enregistrées visible dans `show_page`. La taille minimale est 1200×760 et plusieurs formulaires sont de longues colonnes. Prévoir brouillons, confirmation d'abandon, mise en page adaptable, focus sur erreur et navigation clavier.
4. **Recherche.** La liste commune affiche 200 résultats sans pagination. Le filtre SQL concatène nom, prénom et identifiant interne ; le numéro officiel de résidence n'est pas inclus dans ce filtre. Prévoir pagination et filtres explicites, dont le numéro officiel, puis index adaptés aux requêtes mesurées.
5. **Concurrence d'édition.** Le verrou SQL protège la transaction, mais aucune version de fiche n'est comparée avec celle chargée par l'écran : deux éditions successives peuvent écraser des changements intermédiaires. Ajouter un contrôle de version optimiste et un message de conflit.
6. **Dates et données.** Plusieurs dates métier sont stockées en texte ; les enfants sont stockés en JSON texte. Migrer les dates vers des types date après qualification des valeurs. Conserver des instantanés documentaires ; introduire une table enfants si les recherches et contraintes le justifient. Ne pas fusionner des administrés sur leur seul nom.
7. **Validation.** Le validateur commun vérifie la date calendaire ; beaucoup de validations sont dans les formulaires. Centraliser les règles côté métier, puis vérifier les relations entre dates et les règles majeur/mineur avec le métier. Ne pas inventer de règles administratives.
8. **Documents et base.** Le DOCX et le PDF sont écrits avant la transaction du certificat. Les manifestes permettent une récupération manuelle ; ils ne constituent pas une transaction atomique entre SQL et fichiers. Prévoir des travaux persistants, versions documentaires, états d'échec, relances idempotentes et réconciliation après interruption.
9. **Blocage du moteur Word.** L'appel COM n'a pas de délai maximal comparable aux 60 secondes de LibreOffice. Un processus worker isolé avec supervision est préférable pour une conversion susceptible de rester bloquée.
10. **Disponibilité réelle du PDF.** La génération contrôle existence et taille ; la liste et les KPI utilisent principalement la présence du chemin en base. Un fichier déplacé peut rester annoncé disponible. Stocker l'état documentaire et prévoir une vérification ciblée, sans scanner le disque à chaque ligne.
11. **Chemins et réseau.** Les chemins absolus dépendent des postes et des partages. Un dossier partagé absent peut provoquer un retour au dossier local par défaut. Pour plusieurs postes, le serveur doit posséder le stockage et fournir les documents par identifiant.
12. **Sécurité multi-poste.** Le client détient les paramètres SQL et porte les vérifications applicatives. Une API centrale permet d'appliquer les droits sans distribuer les identifiants de base aux postes. Les contrôles doivent aussi protéger les téléchargements et les versions de documents.
13. **Historique.** Les suppressions retirent effectivement des lignes SQL tout en conservant des traces et fichiers. Un statut d'archivage/annulation faciliterait les recherches historiques et rendrait les statistiques moins dépendantes des suppressions ; cette évolution doit être validée fonctionnellement.
14. **Déploiement des modèles.** L'installateur copie les modèles à côté de l'exécutable, mais le mode empaqueté résout les modèles depuis les ressources internes. Prévoir un emplacement explicite et un numéro de version des modèles pour que leur remplacement soit prévisible.

Les bons acquis sont à conserver : requêtes paramétrées, autorisations dans la couche de données, audit transactionnel, réservation concurrente des numéros, hachage salé des mots de passe, conservation des versions physiques et tests de non-régression.

## Comparaison des langages et architectures

| Option | Intérêt pour CERTIF | Coût et décision |
|---|---|---|
| C# seul pour le code applicatif | UI Windows, métier, API, SQL, fichiers et documents dans un écosystème cohérent | Choix recommandé ; structurer plusieurs modules/projets |
| C# + C++ | Interop avec un SDK natif imposé, matériel particulier, traitement intensif établi par mesure | Aucun besoin identifié ici ; compilation native, échanges de mémoire, débogage et déploiement supplémentaires |
| C# + Rust | Module natif spécifique avec exigences particulières de sûreté et performances | Aucun avantage métier démontré pour cette application ; coût d'intégration similaire sur le plan architectural |
| C# + Python | Réutiliser temporairement les générateurs déjà disponibles | Bonne stratégie transitoire possible ; deux runtimes, protocole d'erreurs et distribution à maintenir ; éviter comme cible permanente sans justification |
| C# + TypeScript/React | Interface navigateur pour plusieurs systèmes ou accès distant | Pertinent si le produit devient une application web ; exige de repenser impression, stockage, accès réseau et éventuellement hors-ligne |
| Backend Java ou Go avec UI C# | Peut correspondre à une équipe ou infrastructure déjà standardisée | Pas de bénéfice identifié face à ASP.NET Core pour CERTIF |

Le temps de génération dépend notamment du démarrage du moteur documentaire, des polices, de la pagination, des accès disque et réseau. Passer le code d'orchestration en C++ ne rend pas ces opérations automatiquement plus rapides. Aucun chiffre de gain de performance ne peut être annoncé sans mesure.

## Choix UI

WPF/XAML est le choix par défaut pour les postes Windows actuels. Utiliser MVVM pour séparer état des écrans et logique métier, avec CommunityToolkit.Mvvm comme candidat. WPF fournit les mécanismes nécessaires à une interface soignée ; il faut concevoir le thème, les états et les parcours. Un changement de framework ne produit pas automatiquement une bonne UX.

WinUI 3 est une alternative si l'intégration visuelle Windows moderne devient prioritaire ; valider les versions Windows réellement installées, les composants nécessaires et la distribution sur les postes cibles. Avalonia est pertinent si macOS ou Linux constitue un besoin réel. Blazor ou React avec ASP.NET Core est pertinent si l'on choisit explicitement un produit accessible dans un navigateur. MAUI n'est pas mon premier choix pour ce périmètre de bureau Windows sans besoin mobile établi.

Parcours cible : accueil orienté actions, liste globale filtrable, formulaire regroupé par thèmes, récapitulatif et aperçu, génération avec état visible, puis ouverture/export/impression. Les détails techniques des dossiers et convertisseurs doivent être dans les paramètres et diagnostics. Le journal doit expliquer les changements en langage métier plutôt qu'afficher seulement du JSON brut.

## Word, PDF, aperçu et impression

Il faut distinguer quatre fonctions : remplir un DOCX, convertir sa mise en page en PDF, composer un PDF directement, afficher/imprimer un PDF. Une bibliothèque peut ne couvrir qu'une partie de ces fonctions.

| Candidat | Rôle | Conséquence pour CERTIF |
|---|---|---|
| Open XML SDK | Lire et modifier la structure DOCX | Candidat pour conserver les modèles ; ne fournit pas à lui seul un moteur de pagination Word→PDF |
| Aspose.Words for .NET | Traitement DOCX et conversion PDF sans automatisation de Word | Candidat principal si DOCX fidèle et budget commercial ; vérifier les six modèles, polices, images, tableaux et longues listes |
| Syncfusion DocIO avec moteur de rendu adapté | Autre solution .NET pour DOCX/PDF | Alternative à comparer sur le même corpus ; vérifier offre, licences et couverture exactes |
| Open XML + LibreOffice headless | Remplissage en .NET et conversion par processus externe | Option économique à prototyper ; installation supplémentaire, différences de mise en page possibles et supervision requise |
| Word Interop | Piloter Word installé sur le poste | Transition possible sur poste interactif ; ne pas en faire le socle d'un service serveur non interactif sans examen des contraintes de support |
| QuestPDF | Composer des PDF depuis du C# | Bon candidat si le PDF devient la référence ; les modèles DOCX doivent être réimplémentés et le DOCX exportable traité séparément |
| PDFsharp/MigraDoc | Autre piste de génération PDF .NET | À comparer si le budget et le contrôle des dépendances dominent ; effort de mise en page à mesurer |
| HTML/CSS + Chromium via Playwright .NET | Produire le PDF d'une mise en page web | Pertinent avec une UI web ou une équipe HTML ; moteur à distribuer, pagination à tester, aucune conversion fidèle des DOCX implicite |
| PDFium via un wrapper .NET ou lecteur commercial | Afficher/rasteriser un PDF pour aperçu et éventuellement impression selon le wrapper | Peut utiliser du C++ interne sans exiger un backend C++ maison ; vérifier maintenance, licence et fonctions du wrapper choisi |

Ne pas considérer QuestPDF, Aspose ou Syncfusion comme gratuits pour une mairie sans vérifier les conditions actuelles. L'éligibilité d'une personne ou d'une petite entreprise n'établit pas celle d'un organisme public. Aucun prix ni éligibilité n'a été confirmé pendant cet audit.

Pour le besoin actuel, qui fournit Word ET PDF, priorité au prototype d'un moteur DOCX→PDF .NET. Si le budget exclut une bibliothèque commerciale, tester Open XML + LibreOffice avec les modèles existants. Si le métier accepte de changer le document de référence, tester QuestPDF ou PDFsharp/MigraDoc sur des modèles reconstruits. Éviter deux compositions indépendantes Word/PDF sans stratégie de contrôle des divergences.

## Architecture cible et fonctionnalités transversales

Projets logiques : `Certif.Desktop` (WPF), `Certif.Application` (cas d'usage), `Certif.Domain` (règles et types), `Certif.Infrastructure` (SQL, fichiers, documents), `Certif.Tests`. Ajouter `Certif.Api` et un worker documentaire pour le multi-poste. Le worker peut être un processus C# séparé sans devenir un microservice indépendant.

Pour un seul poste, les services peuvent être embarqués dans l'application. Pour plusieurs postes : WPF → API ASP.NET Core → MariaDB et stockage serveur. Cela fonctionne sur le réseau local sans hébergement cloud ; l'indisponibilité du serveur reste une indisponibilité du service. Un mode déconnecté synchronisé est un projet supplémentaire, surtout pour la numérotation et les conflits.

MariaDB est à conserver initialement. MySqlConnector et éventuellement Dapper sont des candidats pour porter les requêtes existantes. EF Core reste une option si un fournisseur compatible avec le moteur et la version .NET retenus est confirmé. Éviter de combiner changement de langage, changement de base et refonte complète du schéma dans une seule bascule. SQLite convient à une variante réellement monoposte, pas au remplacement improvisé d'un serveur partagé.

Centraliser les validations et les autorisations. Reprendre les mots de passe PBKDF2 existants avec un vérificateur compatible et rehausser le format au besoin lors de la connexion ; ne pas supposer que le format actuel est directement celui d'ASP.NET Core Identity. Reprendre les rôles, révoquer les anciennes sessions lors de la bascule et conserver les identifiants des auteurs historiques.

Pour les documents : identifiant de travail, instantané des données, version du modèle, fichiers temporaires puis publication, empreinte du fichier, état en base, tentatives et erreurs structurées. SQL et fichiers ne deviennent pas atomiques grâce à une simple transaction SQL : prévoir une procédure de reprise.

Ajouter sauvegarde coordonnée base + documents + modèles/configuration, et un test de restauration. Une copie de la seule base n'est pas une sauvegarde complète de CERTIF. Les logs techniques doivent éviter de recopier inutilement des données personnelles.

Conserver Inno Setup si adapté à la distribution réelle, ou évaluer MSIX selon les contraintes des postes. Prévoir diagnostics des prérequis, mises à jour et retour à la version précédente. Retenir une version .NET LTS encore prise en charge au démarrage du chantier et confirmer la compatibilité de toutes les bibliothèques avant de la figer.

## Plan de migration et critères d'acceptation

1. Établir la matrice des six certificats, droits et règles ; clarifier notamment le contenu du non-divorce, la limite de sept enfants et les besoins Word/impression. Relever versions Windows, nombre de postes, polices, imprimantes et budget documentaire.
2. Réaliser le prototype documentaire avant d'investir dans toute l'UI : six modèles, noms longs et accentués, listes de 1 et 7 enfants, pagination, en-têtes/pieds de page, rendu imprimé et ouverture des DOCX.
3. Construire un parcours résidence complet en C# sur une base de test : connexion, validation, réservation, enregistrement, audit, DOCX/PDF, aperçu et export. Mesurer temps de génération, mémoire et réactivité.
4. Tester les incidents : PDF en échec avec DOCX conservé, conversion bloquée, accès disque refusé, serveur indisponible, interruption entre écriture fichier et SQL, double clic et relance. Vérifier absence de doublon et récupération explicite.
5. Porter les cinq autres catégories puis comptes, journal, paramètres, recherche paginée et statistiques. Tester deux agents modifiant la même fiche et les réservations concurrentes.
6. Répéter la migration sur une copie : volumes par type, numéros uniques, dates converties sans perte, références aux fichiers, utilisateurs, audit et mots de passe. Garder une table des valeurs non convertibles à traiter.
7. Faire valider l'UX sur les postes et imprimantes cibles. Tester la restauration et le retour arrière avant la mise en service. Définir un seul système d'écriture pendant la bascule pour éviter les divergences Python/C#.

La recommandation peut changer si un besoin multiplateforme impose Avalonia ou le web, si un SDK matériel impose du natif, ou si une mesure prouve un traitement intensif isolable. Aucun de ces critères n'est établi dans le périmètre observé.

## Références locales et documents éditeurs à vérifier

Preuves locales principales : `src/ui/app.py`, `src/ui/certificate_list.py`, `src/ui/audit_page.py`, `src/ui/dashboard_page.py`, `src/ui/settings_page.py`, formulaires de création et modification, `src/database/security.py`, `src/database/db_manager.py`, `src/database/schema.py`, `init_mysql.sql`, `src/generators/base_generator.py`, générateurs des six catégories, `src/utils/passwords.py`, `src/utils/paths.py`, tests et installateur.

Liens de référence pour la validation préalable à l'implémentation — contenu non récupéré pendant ce tour :

- [Support .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [Open XML SDK](https://learn.microsoft.com/en-us/office/open-xml/open-xml-sdk)
- [Aspose.Words : conversion PDF](https://docs.aspose.com/words/net/convert-a-document-to-pdf/)
- [Licence QuestPDF](https://www.questpdf.com/license/)
- [MySqlConnector](https://mysqlconnector.net/)
- [Avalonia](https://docs.avaloniaui.net/docs/overview/what-is-avalonia)

Décision proposée : C# pour l'ensemble du code applicatif ; WPF pour Windows ; ASP.NET Core pour le multi-poste ; MariaDB conservée ; moteur DOCX/PDF choisi sur essais réels et licence vérifiée. C++ n'est pas justifié par les besoins actuels.
