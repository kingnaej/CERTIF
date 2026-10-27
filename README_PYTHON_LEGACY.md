# CERTIF 3 — Guide historique de la version Python

> Ce guide documente l’ancienne version Python/CustomTkinter. Pour la version C# actuelle, voir le [README principal](README.md) et le [guide C#](dotnet/README.md). Les informations ci-dessous sont historiques.

Application de bureau pour les certificats administratifs de Treichville, réalisée en Python avec CustomTkinter et MariaDB/MySQL. Les six catégories existantes sont conservées : résidence, vie majeur, vie mineur, entretien, non-remariage et non-divorce.

## Lancer sur ce poste

1. Dans XAMPP, démarrer MySQL si nécessaire. Apache n'est pas utilisé par cette application de bureau.
2. Ouvrir CERTIF.exe, ou Lancer_CERTIF.cmd dans le dossier du projet.
3. Au premier lancement, créer son propre compte administrateur. Aucun identifiant ni mot de passe administrateur par défaut n'est fourni.
4. Depuis Équipe, créer les comptes nominatifs des secrétaires.

La base locale certif_local a été préparée. Les essais ont utilisé des bases séparées et des personnes fictives. La configuration de connexion est privée : base_donnees/mysql_config.json pour les sources, %LOCALAPPDATA%\CommuneTreichville\mysql_config.json pour l'exécutable. Ne pas inclure ces fichiers dans le mémoire ou un dépôt public.

## Ce qui a changé

- Interface claire avec barre latérale, cartes de création, listes recherchables et boutons cohérents.
- Tableau de bord administrateur : indicateurs, répartition mensuelle, filtres par année et catégorie, opérations récentes.
- Comptes administrateur et secrétaires avec login, mot de passe haché et droits vérifiés dans le backend.
- Création des secrétaires, réinitialisation de leur mot de passe, désactivation et réactivation. La suppression fonctionnelle désactive le compte et ferme ses sessions ; elle conserve son identité dans l'historique.
- Journal filtrable : auteur, date, opération, catégorie et identifiant du certificat. Les modifications conservent les valeurs avant et après. Les demandes d'ouverture et d'export sont enregistrées.
- Contrôle des dates réelles, réservation transactionnelle des numéros de résidence et conservation du numéro lors d'une modification.
- Word : remplacement des champs sans détruire la mise en forme, noms de fichiers uniques et conservation des versions précédentes.
- PDF : instance Word dédiée, vérification du fichier produit et repli LibreOffice. Les autres documents Word ouverts par l'utilisateur ne sont plus fermés de force.
- Correction de l'espacement du modèle de non-divorce pour éviter une page isolée contenant seulement le décor de bas de page sur le cas testé.

## Entités à expliquer au jury

| Entité | Rôle |
| --- | --- |
| Utilisateur | Compte nominatif avec rôle administrateur ou secrétaire, état actif et mot de passe haché. Un rôle commun évite de dupliquer l'authentification dans deux tables. |
| Session | Connexion temporaire liée à un utilisateur, avec expiration et révocation. |
| Événement d'audit | Trace d'une opération avec l'acteur et les données utiles à sa compréhension. Écriture dans la même transaction que la modification du certificat. |
| Certificat | Les six tables métier existantes sont enrichies avec l'auteur de création et de dernière modification. |
| Paramètre | Préférences et compteurs de numérotation réservés sous verrou transactionnel. |

L'administrateur gère les comptes, consulte le tableau de bord et le journal, et peut retirer une fiche. Un secrétaire crée, consulte et modifie les certificats. La désactivation d'un compte bloque immédiatement ses sessions. Les traces historiques des anciens certificats ne permettent pas d'inventer un auteur antérieur à cette évolution.

## Parcours conseillé pour la soutenance

1. Se connecter comme administrateur et créer un secrétaire avec un nom fictif.
2. Se déconnecter, puis se connecter avec ce secrétaire.
3. Créer un certificat, vérifier le Word et le PDF, puis modifier une information.
4. Revenir à l'administrateur : montrer les statistiques et retrouver les actions du secrétaire dans le journal.
5. Désactiver le secrétaire et vérifier qu'il ne peut plus se connecter.

## Vérifications réalisées

- 31 tests de régression découverts : 19 réussis et 12 tests d’intégration MariaDB ignorés lors de cet audit.
- Réservation de 12 numéros en concurrence, absence de doublons.
- Vérification du refus des opérations administrateur pour un secrétaire, de la révocation des sessions et du rollback lorsque l'écriture du journal échoue.
- Construction de 22 écrans, chargement des six formulaires d'édition et contrôle du menu secrétaire, sans erreur détectée par le test d'interface.
- Génération réelle des six Word et six PDF avec Microsoft Word ; inspection des pages rendues. Le modèle de non-divorce a été corrigé après cette inspection.

Ces essais ne couvrent pas encore le réseau de la mairie ni toutes les longueurs possibles des noms et listes d'enfants. Les fonds et emblèmes des modèles existants sont conservés ; leur qualité d'image reste celle des fichiers fournis.

## Documents, historique et sauvegarde

Microsoft Word ou LibreOffice est nécessaire à la conversion PDF. Si la conversion échoue, le Word est conservé et l'application signale l'absence du PDF. Une modification produit de nouveaux fichiers et conserve les anciens. Le retrait d'une fiche ne supprime pas les documents du disque.

Le dossier .certif_history contient des fiches techniques de récupération : prepared signifie que la validation en base n'est pas confirmée par cette fiche ; committed signifie qu'elle a réussi. La restauration reste une intervention technique. Sauvegarder ensemble la base et les documents.

Le journal couvre les opérations faites dans CERTIF. Il ne peut pas suivre une modification faite directement dans Word ou un déplacement de fichier dans l'Explorateur. Une ouverture enregistrée correspond à une demande d'ouverture, pas à une preuve de lecture.

Pour plusieurs postes, utiliser un dossier partagé accessible sous le même chemin, et un serveur MySQL commun. Les numéros réservés ne sont pas réutilisés après échec : des trous dans la séquence sont possibles.

## Installation depuis les sources

Dans D:\Tech Projects\Certif_App :

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe scripts/setup_local.py
.\.venv\Scripts\python.exe main.py
```

Le script de préparation nécessite le compte root local XAMPP ; si root a un mot de passe, le passer par CERTIF_SETUP_ROOT_PASSWORD. Il crée une base certif_local, applique les migrations additives et prépare un compte SQL dédié. Ne pas l'utiliser sans sauvegarde sur une base métier existante.

Le compte SQL local de l'application n'a pas les droits UPDATE/DELETE sur audit_events. L'administrateur du serveur SQL conserve naturellement la maîtrise de la base.

## Relancer les tests et construire

```powershell
.\.venv\Scripts\python.exe -m unittest discover -s tests -v
$env:CERTIF_INTEGRATION='1'
.\.venv\Scripts\python.exe -m unittest discover -s tests -v
.\.venv\Scripts\python.exe -m PyInstaller build.spec --noconfirm
```

Les tests d'intégration exigent MariaDB locale et le compte root sans mot de passe dans leur configuration actuelle. Ils créent puis suppriment uniquement leurs bases certif_test_* dédiées. Le résultat de compilation est dist\CERTIF.exe. L'ancien installateur n'est pas automatiquement reconstruit.

Python/CustomTkinter a été conservé pour réutiliser les formulaires et l'intégration Word fonctionnels. Une réécriture en Rust n'était pas nécessaire pour les fonctionnalités demandées.

## État de la livraison

Le compte SQL dédié a également été vérifié : la base locale ne contient aucun compte nominatif précréé, et une tentative de suppression d'événement d'audit est refusée par MariaDB (erreur 1142). Le modèle corrigé de non-divorce a été reconverti et vérifié sur une seule page. Les 19 tests de régression ont été relancés après cet ajustement et réussissent.

Le contrôle visuel des PDF est réalisé. Le contrôle visuel complet de l'interface Windows reste à effectuer : l'outil de capture a expiré lors de l'inspection de la fenêtre. Les tests de construction des écrans ne remplacent pas cette dernière vérification.

La compilation finale a réussi. CERTIF.exe est disponible à côté de ce guide et son démarrage a été vérifié : la fenêtre « CERTIF | Mairie de Treichville » s'ouvre. Lancer_CERTIF.cmd est un autre point d'entrée qui utilise directement les sources présentes sur ce poste. MySQL doit rester démarré dans XAMPP. Lors de la remise, aucun administrateur n'a été précréé : choisissez votre identifiant et votre mot de passe dans l'application.
