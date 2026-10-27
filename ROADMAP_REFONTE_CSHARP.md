# CERTIF — Roadmap C# / soutenance

Dernière mise à jour : 27 octobre 2026. État de référence après la création de l’installateur candidat 4.0.0.

## Objectif

Fournir une application Windows élégante et réellement utilisable pour une démonstration locale, hors ligne et sur un seul poste. La version Python/MariaDB reste intacte et séparée. La version C# n’importe pas les données de l’ancienne application et ne doit pas être présentée comme une migration de production.

Documents liés : [mémoire intersessions](memory.md), [analyse initiale](ANALYSE_REFONTE_CSHARP.md), [documentation de la version C#](dotnet/README.md).

## État actuel

| Domaine | État au 27/10/2026 | Preuve / limite |
|---|---|---|
| Périmètre | Démo sur un PC, hors ligne | Confirmé par l’utilisateur ; date de soutenance encore inconnue |
| Application | C#/.NET 10, WPF/XAML, métier en C#, SQLite locale | Solution `dotnet/CERTIF.slnx` ; application de démonstration séparée de Python/MariaDB |
| UI/UX | Shell WPF institutionnel bleu/turquoise, premier écran et création sécurisée du premier administrateur | Capture de l’écran d’accueil vérifiée à 1775 × 1025 ; recette interactive clavier/mise à l’échelle encore à faire |
| Fonctionnel | Six catégories, dossiers, rôles, comptes, audit, statistiques, versions, brouillons et sauvegarde/restauration | 41 contrôles métier/intégration automatisés réussis ; recette manuelle complète avec l’utilisateur restante |
| Documents | DOCX générés sur les six modèles existants, PDF/XPS rendus par Word isolé | Six PDF réels, chacun sur une page, contenu extrait, aucune balise restante ; rendu visuel inspecté |
| Déploiement | Inno Setup 7.1.0, application autonome x64 | Installation isolée : installateur 0, worker Word/PDF 0, désinstallation 0 ; installation sur le profil réel de l’utilisateur encore à faire |
| Soutenance | Pas encore prête à présenter comme recette finale | Répétition chronométrée, configuration du projecteur et plan de secours restant à réaliser |

## Choix techniques retenus

- **C# / .NET 10 / WPF-XAML** : application de bureau Windows native ; moteur métier en C#. Aucun composant C++ ou Rust n’est développé : il n’apporte pas de bénéfice justifié à ce périmètre.
- **SQLite locale** : adaptée à la démonstration autonome monoposte. Les données et documents sont conservés dans `%LOCALAPPDATA%\CommuneTreichville\CERTIF-4`, en dehors du répertoire du programme.
- **DOCX + Microsoft Word** : le code C# remplace les balises dans les six vrais modèles Word. Word, déjà présent sur le poste de développement (Office LTSC 2024), produit PDF et XPS dans un processus isolé. Microsoft Word installé est donc un prérequis de l’export PDF fidèle ; l’application et les modèles fonctionnent sans Internet, mais l’export PDF n’est pas garanti sur un poste sans Word.
- **Installateur Inno Setup autonome** : aucun SDK/runtime .NET ni accès Internet ne sont requis sur le poste cible. La cible du script est x64, Windows 10 version 1809 ou ultérieure.
- Aucun plugin UI/UX supplémentaire n’a été installé : l’interface WPF native n’en a pas besoin pour ce livrable et un plugin externe n’améliorerait pas les fonctions testées.

La base MariaDB et l’ancienne application Python ne sont ni modifiées par la version C#, ni migrées. La synchronisation multi-poste, la migration de comptes/documents et la mise en production restent hors périmètre de cette version testable.

## Livrable à tester

- Installateur : `installer_output/csharp/CERTIF-4.0.0-Setup-x64.exe`
- Taille : environ 44,6 Mio.
- SHA-256 : `0F5C54AE362584A69E614591BD6A9B33DEBF05CB28FFAFFB256E7209A5BDD976`
- Compilation reproductible : `dotnet/installer.iss` et `dotnet/README.md`.
- L’installation est utilisateur (dossier par défaut `%LOCALAPPDATA%\Programs\CERTIF`), sans demande de droits administrateur. Elle ne supprime pas les données de l’application à la désinstallation.
- Au premier lancement, créer son propre compte administrateur : aucun mot de passe par défaut n’est fourni. Les données d’exemple sont fictives et ne se créent que sur demande dans une base vide.

## Phases et travaux restants

### Phase 0 — Cadrage et poste cible — en cours

- [x] Confirmer un PC autonome et une démonstration hors ligne.
- [x] Localiser Inno Setup 7.1.0 et le SDK .NET 10 ; relever Word sur le poste de développement.
- [x] Garder les données de test dans un répertoire isolé et les documents d’origine intacts.
- [ ] Noter la date de soutenance, le temps disponible, Windows, le lecteur PDF et l’échelle d’écran du poste de démonstration.
- [ ] Confirmer auprès du métier les règles des champs décès du certificat non-divorce et les limites de saisie des enfants avant de les présenter comme règles officielles.

### Phase 1 — Documents — validée sur l’environnement de développement

- [x] Générer les six DOCX depuis les modèles existants avec des données fictives, accents, noms et enfants.
- [x] Rendre les six PDF/XPS via Word, contrôler le texte, les espaces, les balises et la pagination.
- [x] Lire visuellement une planche des six PDF ; chaque exemple tient sur une page.
- [x] Isoler le worker Word, limiter la conversion à 90 secondes et expliquer l’absence de Word.
- [ ] Vérifier que la licence Office du poste répond à l’usage prévu avant toute utilisation administrative réelle.
- [ ] Compléter des cas limites métier : noms très longs, apostrophes, listes minimale/maximale d’enfants et échec Word.

### Phase 2 — UI/UX — première version construite, recette manuelle restante

- [x] Construire une interface WPF native en français avec navigation, identité de marque, couleurs cohérentes et états de premier démarrage.
- [x] Générer une capture WPF hors écran et inspecter visuellement l’écran de création du premier administrateur.
- [x] Implémenter formulaires, dossiers, vues administration et retours utilisateur dans l’application réelle.
- [ ] Parcourir chaque écran en direct avec l’utilisateur ; vérifier focus, Tab, clavier, contraste, échelle Windows 100/125/150 % et fenêtre réduite.
- [ ] Corriger les défauts visuels ou d’usage trouvés pendant l’installation et le parcours complet.

### Phase 3 — Socle C# — livré, amélioration continue

- [x] Créer `Certif.Core`, `Certif.Desktop` (WPF) et `Certif.Tests` dans `dotnet/`.
- [x] Centraliser les données et validations métier, rôles, mots de passe hachés, journal, numérotation, versions, brouillons et sauvegarde/restauration.
- [x] Publier `Certif.exe` en x64 autonome, avec ressources des six modèles.
- [ ] Stabiliser et consigner les messages d’erreur après le test sur le poste de l’utilisateur.

### Phase 4 — Résidence — implémentée ; scénario utilisateur à vérifier

- [x] Création du premier administrateur et connexion ; numéros, recherche, édition avec contrôle de version.
- [x] Génération DOCX/PDF, versions conservées, ouverture/export/aperçu, brouillon et journal.
- [x] Contrôler l’intégrité des données dans les tests métier.
- [ ] Démontrer création → ouverture PDF/Word → recherche → modification → conservation de l’ancienne version dans l’application installée.

### Phase 5 — Six catégories et dossiers — implémentés ; recettes complètes restantes

- [x] Résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce.
- [x] Enfants dans les deux modèles concernés, liste de dossiers, recherche et pagination.
- [x] Archivage et accès aux versions/documentation associés.
- [ ] Tester manuellement une fiche réelle de démonstration pour chaque type et contrôler les actions autorisées.

### Phase 6 — Administration — implémentée ; recette de rôles restante

- [x] Comptes administrateur/secrétaire, rôles, activation/désactivation et refus d’accès.
- [x] Statistiques, journal métier non modifiable, sauvegarde et restauration.
- [ ] Parcourir tous ces écrans dans l’application installée ; restaurer une sauvegarde de démonstration puis confirmer le retour à l’espace restauré.

### Phase 7 — Migration, partage et fiabilité de production — différée

- [x] Pour la soutenance, isoler cette version dans une base SQLite locale plutôt que toucher MariaDB.
- [ ] Concevoir séparément un import contrôlé depuis Python/MariaDB si demandé : inventaire, mapping, dates, fichiers, historique, répétabilité et retour arrière.
- [ ] Ne pas activer deux applications en écriture sur les mêmes données ; ne pas considérer SQLite comme une base partagée entre postes.

### Phase 8 — Qualité — partiellement validée

- [x] 41 contrôles automatisés passent : six DOCX, validations, rôles, audit, conflit, brouillon, recherche, statistiques et restauration.
- [x] Six PDF réels vérifiés : texte présent, aucune balise de modèle, une page chacun et vérification visuelle.
- [x] Capture réelle de la fenêtre d’accueil inspectée.
- [ ] Faire la recette interactive intégrale sur la machine qui servira à la soutenance.
- [ ] Noter le résultat de chaque parcours et corriger tout blocage avant de figer une version finale.

### Phase 9 — Installateur — candidat produit et essai isolé validé

- [x] Compiler le script Inno Setup sans erreur ni avertissement d’architecture.
- [x] Inclure l’exécutable autonome, les modèles, la licence et la documentation ; stocker les données hors du programme.
- [x] Installer dans un dossier temporaire, lancer l’export PDF avec le worker installé, désinstaller ; codes de retour 0.
- [x] Confirmer l’absence de dépendance au SDK .NET et à Internet dans la distribution.
- [ ] Installer avec cet installateur sur le profil normal de l’utilisateur, vérifier le raccourci et faire le parcours d’accueil avant le jury.
- [ ] Vérifier que les données de démonstration restent présentes après une désinstallation de test, si celle-ci est faite après saisie.
- [ ] Si un défaut impose une correction, incrémenter la version puis reconstruire, retester et recalculer le SHA-256.

### Phase 10 — Répétition de soutenance — à faire

- [ ] Préparer une base de démonstration entièrement fictive reproductible.
- [ ] Répéter connexion, création d’un agent, création de certificats, export, recherche, historique, statistiques, droits et restauration.
- [ ] Tester le scénario sans Internet, avec le réseau désactivé, le Word prêt et les documents d’exemple accessibles.
- [ ] Garder une sauvegarde restaurable, l’installateur et une procédure de secours ; préserver l’ancienne version Python.
- [ ] Geler les fonctions avant la répétition finale et ne publier que des corrections vérifiées.

## Définition de terminé

La candidate 4.0.0 est **testable dès maintenant** sur le PC cible prévu : l’installateur et la chaîne Word ont passé un essai isolé. La soutenance n’est pas encore déclarée « prête » tant que l’utilisateur n’a pas installé la version, parcouru les fonctions à l’écran, vérifié son installation réelle et répété le scénario avec les contraintes de sa salle.
