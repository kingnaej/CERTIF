# Conception MERISE — CERTIF C# / MySQL

Le schéma physique exact de la base utilisée se trouve dans [Fonctionnalites/certif_demo.sql](Fonctionnalites/certif_demo.sql). Le chemin de l’aperçu XPS est déduit du nom du DOCX par l’application.

Ce document accompagne le mémoire de Licence consacré à CERTIF. Il suit la progression de « Memoire Reference.pdf » : étude de l’existant, critique et solution proposée, modèles futurs des données et des traitements, puis réalisation et déploiement. Les documents fournis sur la base existante servent à analyser l’existant et à améliorer la conception. Ils ne dictent pas les fonctionnalités de la nouvelle application : le périmètre futur est celui de CERTIF C# et des besoins de soutenance.

La version cible pour la démonstration utilise **MariaDB, le serveur compatible MySQL livré avec XAMPP**. La base locale reste consultable dans phpMyAdmin. L’application fonctionne sans Internet ; XAMPP doit toutefois être démarré sur le PC de démonstration.

## Partie II — Étude préalable : système existant

Les pièces remises décrivent le MPD Python/MySQL historique. Le script étudié crée huit tables : `users`, `settings` et six tables de certificat. Les familles de certificats y sont séparées en tables ; les certificats entretien et vie mineur contiennent leurs enfants sous forme de JSON. Le script SQL décrit les colonnes et quelques contraintes, mais ne déclare pas de clés étrangères entre les tables. L’identifiant auteur n’est pas porté par toutes les familles de certificats. Les dates représentées en texte doivent être contrôlées par l’application. Ces constats décrivent le schéma fourni : ils ne signifient pas que la version C# doit conserver cette organisation.

L’analyse fonctionnelle détaillée de l’ancien code et la validation des règles administratives restent à confronter aux pièces métier. Les règles de numérotation, les champs obligatoires et les droits d’accès décrits plus bas sont ceux implémentés dans la version C# ; ils ne sont pas présentés comme des règles officielles de la mairie sans validation de son personnel.

### Critique et orientations de conception

Le modèle historique permet de distinguer les familles de documents, mais la séparation en six tables complique une recherche commune, l’historisation, un audit et l’intégrité référentielle. Le stockage des enfants en JSON facilite la saisie, mais ne permet pas de relier ni de contrôler ces enregistrements comme des données relationnelles. L’absence de clés étrangères laisse l’intégrité à la charge du programme. La proposition C# centralise les attributs communs d’un certificat, ajoute des liens relationnels vérifiables et conserve un instantané structuré des données utilisé pour chaque version de document.

### Solution proposée — MySQL/MariaDB

Le besoin de soutenance impose une base relationnelle que l’on peut ouvrir devant le jury. SQLite serait plus simple à distribuer, mais son fichier embarqué n’est ni une base MySQL ni une démonstration XAMPP. PostgreSQL serait également valide techniquement, mais demanderait un second serveur local et une installation distincte. XAMPP fournit déjà MariaDB, compatible avec le protocole MySQL : on conserve donc le choix demandé, l’inspection avec phpMyAdmin et une installation hors ligne sur un seul poste.

Le client C# utilise **MySqlConnector**, fournisseur ADO.NET pour MySQL/MariaDB. Les accès SQL sont paramétrés. L’écran de première connexion demande hôte, port, base et identifiants, crée la base si le compte possède ce droit, puis protège le mot de passe avec DPAPI pour le profil Windows. La configuration n’est pas exportable vers un autre compte Windows sans ressaisir le secret.

## Partie III — Étude détaillée : modèles futurs

## Périmètre fonctionnel et règles de gestion

RG1. Un utilisateur identifié doit posséder une session non expirée et un compte actif pour accéder aux fonctions métier.

RG2. Un seul administrateur initial est créé lors du premier lancement. Il crée et désactive les comptes secrétaires ; un secrétaire ne peut pas administrer les comptes.

RG3. Un dossier concerne un seul type parmi résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce. Son numéro est unique et une séquence distincte produit la numérotation par type et année.

RG4. Une modification augmente la version du dossier et garde un instantané des informations utilisées pour chaque génération documentaire. Un enregistrement concurrent avec une version périmée est refusé.

RG5. Un dossier archivé n’est pas modifiable. Sa réactivation le remet dans un état à traiter.

RG6. Les brouillons sont isolés par utilisateur et type de certificat. Une nouvelle sauvegarde remplace le brouillon antérieur du même couple.

RG7. Les documents générés appartiennent à un dossier et à une version. Les états de traitement distinguent l’attente, le traitement, la réussite, la réussite partielle et l’échec.

RG8. Les actions sensibles sont consignées dans le journal d’audit. Des déclencheurs SQL bloquent la modification et la suppression des lignes du journal par les accès applicatifs ordinaires.

RG9. Les données nominatives sont des données personnelles. Le serveur est limité au poste de démonstration (127.0.0.1) ; les sauvegardes doivent être conservées dans un emplacement maîtrisé.

## Dictionnaire des données cible

| Donnée | Définition | Format physique | Contrainte / règle |
|---|---|---|---|
| `users.id` | Identifiant d’un compte | BIGINT auto-incrémenté | Clé primaire |
| `users.login` | Identifiant de connexion | VARCHAR(120) | Obligatoire, unique |
| `users.role` | Profil applicatif | VARCHAR(20) | `admin` ou `secretary` appliqué par le programme |
| `sessions.token` | Empreinte du jeton de session | CHAR(64) | Clé primaire, expiration vérifiée à chaque action |
| `certificates.id` | Identifiant du dossier | BIGINT auto-incrémenté | Clé primaire |
| `certificates.kind` | Type de certificat | VARCHAR(80) | Une des six catégories de CERTIF |
| `certificates.number` | Numéro imprimé | VARCHAR(120) | Unique ; séquence par type et année |
| `certificates.version` | Version métier courante | INT | Augmente à chaque modification ou archivage |
| `certificates.created_by` | Créateur du dossier | BIGINT | Clé étrangère vers `users.id` |
| `certificates.data` | Champs variables du formulaire (sans enfants) | LONGTEXT JSON | Une structure par type de certificat |
| `certificate_children.position` | Ordre d’affichage de l’enfant | TINYINT | Unique avec l’identifiant du dossier, de 1 à 7 |
| `certificate_children.naissance` | Date de naissance de l’enfant | VARCHAR(10) | Validation applicative au format JJ/MM/AAAA |
| `documents.version` | Numéro de version du document | INT | Unique avec `certificate_id` |
| `documents.data` | Instantané intégral employé pour la génération | LONGTEXT JSON | Conserve les valeurs, y compris les enfants |
| `drafts.data` | Contenu du brouillon | LONGTEXT JSON | Clé composée utilisateur + type |
| `audit.details` | Détails d’une opération | LONGTEXT JSON | Journal non modifiable/supprimable via SQL ordinaire |

## Graphe des dépendances fonctionnelles

```text
users.id ──> login, name, password, role, active, failures, locked
sessions.token ──> user_id, expires
sequences.seq_key ──> value
certificates.id ──> kind, name, number, version, state, created, updated, created_by, data
certificate_children.id ──> certificate_id, position, nom, prenom, naissance, lieu
(certificate_id, position) ──> nom, prenom, naissance, lieu
documents.id ──> certificate_id, version, chemins, état, erreur, création, instantané
(documents.certificate_id, documents.version) ──> document unique de la version
(drafts.user_id, drafts.kind) ──> données du brouillon
audit.id ──> at, actor, action, certificate_id, details
```

## MCD — modèle conceptuel des données

Entités conceptuelles et identifiants :

- **UTILISATEUR** (#id_utilisateur, login, nom, hash_mot_de_passe, rôle, actif, échecs, verrouillage)
- **SESSION** (#jeton, expiration)
- **DOSSIER_CERTIFICAT** (#id_dossier, type, nom, numéro, version, état, dates, données_certificat)
- **ENFANT** (#id_enfant, rang, nom, prénoms, naissance, lieu)
- **VERSION_DOCUMENT** (#id_document, numéro_version, chemins_docx/pdf, état, erreur, date, instantané_certificat)
- **BROUILLON** (données)
- **EVENEMENT_AUDIT** (#id_evenement, date, acteur, action, id_dossier, détails)

Une session est un objet technique du modèle physique et non une donnée métier centrale. La séquence de numérotation est également une structure technique. Elles figurent au MLD/MPD pour expliquer l’implémentation, sans les confondre avec les objets conceptuels du domaine.

Associations et cardinalités (lecture : minimum, maximum) :

```text
UTILISATEUR (0,N) ── crée ─── (1,1) DOSSIER_CERTIFICAT
DOSSIER_CERTIFICAT (0,N) ── possède ── (1,1) VERSION_DOCUMENT
DOSSIER_CERTIFICAT (0,7) ── concerne ── (1,1) ENFANT [types entretien et vie mineur uniquement]
UTILISATEUR (0,N) ── rédige ── (1,1) BROUILLON ; unicité du couple utilisateur/type
UTILISATEUR (0,N) ── réalise ── (1,1) EVENEMENT_AUDIT
```

Dans les cardinalités, un utilisateur peut ne créer aucun dossier ou en créer plusieurs ; chaque dossier possède un seul créateur. Un dossier peut avoir plusieurs versions documentaires ; une version appartient à un seul dossier. Les événements d’audit sont attribués à un acteur. Le lien d’audit au dossier reste facultatif pour les événements portant sur la connexion ou les comptes.

La clé métier du brouillon est le couple *(utilisateur, type de certificat)*. La séquence est identifiée par *(type, année)*. Les enfants sont une entité liée au dossier pour éviter de cacher des enregistrements répétitifs dans une seule valeur JSON. Les attributs spécifiques des six formulaires sont sérialisés dans `certificates.data` afin que le modèle commun n’impose pas une très large table avec des colonnes souvent vides ; les données sont contrôlées par type dans l’application.

## MLD — modèle logique relationnel

```text
UTILISATEUR(id PK, login UQ, nom, hash_mot_de_passe, rôle, actif, échecs, verrouillage)
SESSION(jeton PK, id_utilisateur FK→UTILISATEUR, expiration)
SEQUENCE_NUMEROTATION(clé_type_année PK, valeur)
DOSSIER_CERTIFICAT(id PK, type, nom, numéro UQ, version, état, créé_le, modifié_le,
                   créé_par FK→UTILISATEUR, données_certificat)
ENFANT(id PK, id_dossier FK→DOSSIER_CERTIFICAT, rang, nom, prénoms,
       naissance, lieu, UQ(id_dossier, rang))
VERSION_DOCUMENT(id PK, id_dossier FK→DOSSIER_CERTIFICAT, numéro_version,
                  docx, pdf, état, erreur, créé_le, instantané_certificat,
                  UQ(id_dossier, numéro_version))
EVENEMENT_AUDIT(id PK, date, acteur, action, id_dossier nullable, détails)
BROUILLON(id_utilisateur FK→UTILISATEUR, type, données,
          PK(id_utilisateur, type))
```

## MPD — modèle physique MySQL/MariaDB

Au démarrage, CERTIF se connecte aux tables existantes de `certif_demo`. Les tables utilisent InnoDB, `utf8mb4`, des identifiants `BIGINT AUTO_INCREMENT`, des index uniques sur login, numéro de certificat, rang d’enfant et version documentaire, ainsi que des clés étrangères sur les liens de propriété. Les champs variables propres aux six formulaires et les instantanés documentaires restent du JSON en `LONGTEXT`; les enfants répétés des certificats entretien et vie mineur sont normalisés dans `certificate_children`, rattachés par clé étrangère avec un rang unique au sein du dossier. Cela améliore l’intégrité et l’interrogation de cette collection sans modifier l’écran de saisie ni les documents générés.

La numérotation est atomique : une ligne de séquence est incrémentée avec `INSERT ... ON DUPLICATE KEY UPDATE` dans la même transaction que l’insertion du certificat. Les transactions regroupent donc l’enregistrement métier, la collection d’enfants, la version documentaire et son événement d’audit. Les déclencheurs `audit_no_update` et `audit_no_delete` interdisent les altérations accidentelles du journal.

## MCT — modèle conceptuel des traitements

| Événement déclencheur | Opération conceptuelle | Synchronisation / contrôles | Résultat |
|---|---|---|---|
| Demande de première ouverture | Se connecter à la base existante | Serveur MySQL disponible ; accès autorisé | Base et tables prêtes, puis création du premier administrateur |
| Identifiants transmis | Authentifier l’utilisateur | Compte actif, mot de passe valide, verrouillage absent | Session valable huit heures ou refus journalisé |
| Formulaire de certificat soumis | Créer un dossier et sa version documentaire | Contrôle des champs et du type | Dossier numéroté, données persistées, génération en attente |
| Formulaire modifié | Contrôler et enregistrer la nouvelle version | Rôle autorisé, dossier non archivé, version attendue identique | Nouvelle version et instantané, ou conflit signalé |
| Document demandé/repris | Générer le document | Dossier et modèle disponibles ; Word répond dans le délai prévu | DOCX/PDF/XPS et état de génération mis à jour |
| Demande d’archivage | Modifier l’état du dossier | Administrateur authentifié | Dossier archivé/réactivé et action auditée |
| Demande de sauvegarde | Exporter la base et les pièces jointes | Aucun document en cours de génération | Archive ZIP vérifiable |
| Demande de restauration | Créer un nouvel espace de données et réimporter | Archive valide, compte MySQL autorisé à créer une base | Copie restaurée, base courante conservée |

## MOT — modèle organisationnel des traitements

| Poste / acteur | Rôle, lieu et mode d’exécution |
|---|---|
| Administrateur d’état civil | Utilise l’interface CERTIF sur le poste local ; configure la base, gère les accès, consulte l’audit, les statistiques et les opérations de sauvegarde. |
| Secrétaire d’état civil | Utilise l’interface CERTIF en mode conversationnel ; saisit, recherche et met à jour les dossiers selon son rôle. |
| CERTIF C# WPF | Exécute les contrôles et traitements métier en temps réel sur le PC ; enregistre les transactions et appelle les traitements documentaires. |
| XAMPP / MariaDB | Service local démarré avant l’application ; conserve les données relationnelles sous la base visible dans phpMyAdmin. |
| Microsoft Word | Ressource logicielle locale sollicitée à la génération pour rendre les modèles en PDF/XPS. |
| Stockage Windows | Conserve les documents et archives sous le profil local de l’utilisateur. |

## Limites de la démonstration

La base est locale à ce PC et l’application dépend du démarrage de MySQL dans XAMPP. Aucun partage entre plusieurs postes ni import automatique de l’ancienne base Python n’est inclus. Une migration réelle nécessiterait de cartographier les données, dédoublonner les personnes, reprendre les comptes et contrôler les documents avant transfert. La génération PDF dépend également de Microsoft Word installé.

Pour tester la couche métier, créer une base de test vide dédiée et fournir sa chaîne de connexion via la variable `CERTIF_TEST_MYSQL`. Ne jamais lancer les tests sur la base de démonstration contenant des données à conserver.
