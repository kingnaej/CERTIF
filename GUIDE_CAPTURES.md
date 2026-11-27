# Guide local de CERTIF 4.4.0

Ouvrir `D:\Tech Projects\Certif_App` dans l’Explorateur Windows, puis `CERTIF.slnx` dans Visual Studio. Utiliser Ctrl + G pour rejoindre une ligne et Ctrl + F pour rechercher un repère.

[Guide complet en PDF](GUIDE_CAPTURES.pdf) · [Dossier illustré](CAPTURES_UI_CODE.pdf) · [Version Word](CAPTURES_UI_CODE.docx)

## 01. Démarrage de CERTIF

Lancer CERTIF depuis le raccourci Windows. Le logo et le témoin de démarrage restent visibles pendant la préparation de la session.

Le programme affiche le splash, charge le profil actif, contrôle la base et ouvre la fenêtre principale. Un traitement Word lancé en arrière-plan suit un chemin séparé.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\App.xaml.cs`, ligne 18. Repère : `var splash=new StartupWindow()`.

## 02. Connexion à MariaDB

Au premier lancement, démarrer MySQL dans XAMPP. Saisir le serveur, le port, certif_demo et les accès MariaDB, puis choisir Tester et connecter.

CERTIF teste la connexion à la base existante. Le profil est enregistré pour le compte Windows avec un mot de passe protégé par DPAPI.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\DatabaseSetupWindow.cs`, ligne 24. Repère : `var profile=new DatabaseProfile`.

## 03. Premier administrateur

Sur une base sans compte, saisir le nom, le login et deux fois le mot de passe. Cliquer sur Créer le compte.

Le premier compte reçoit le rôle administrateur. Le login est personnel. La règle de quatre caractères s’applique à la création et à la réinitialisation.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 32. Repère : `public void Setup(`.

## 04. Connexion et contrôle de session

Saisir le login et le mot de passe, puis appuyer sur Entrée ou Se connecter. Attendre la confirmation et l’accueil.

La vérification s’exécute en arrière-plan. Le compte doit être actif. Les échecs répétés déclenchent un verrouillage temporaire et le serveur contrôle l’expiration de la session.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 129. Repère : `user=await WorkAsync("Connexion`.

## 05. Accueil et navigation

L’accueil propose les six démarches et les dossiers récents. Cliquer sur une carte ou choisir le certificat dans le menu latéral.

Le menu reflète la page ouverte. Les commandes d’administration dépendent du rôle. Un changement de page utilise une transition courte lorsque les animations Windows sont activées.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 69. Repère : `AddNav("Accueil"`.

## 06. Vérification de l’identité

Depuis Mot de passe oublié ?, saisir le login, puis le code ou choisir Ouvrir ma copie du code. Cliquer sur Vérifier.

Les champs du nouveau mot de passe apparaissent après la vérification du code personnel. La démarche fonctionne sans e-mail.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.Session.cs`, ligne 137. Repère : `store.VerifyRecoveryCode`.

## 07. Récupération et renouvellement

Choisir un mot de passe d’au moins quatre caractères, le confirmer et enregistrer. Conserver le nouveau code dans un fichier personnel.

La récupération remplace le mot de passe, invalide le code utilisé et révoque les sessions. À la première connexion et après un changement, la remise du code permet d’en enregistrer une copie.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.Recovery.cs`, ligne 33. Repère : `var replacement = NewRecoveryCode()`.

## 08. Copie personnelle du code

Après la remise d’un code, choisir Enregistrer une copie personnelle. Lors de la vérification, Ouvrir ma copie du code relit ce fichier texte.

L’utilisateur choisit où conserver sa copie. Depuis une session active, Renouveler mon code invalide l’ancien après confirmation. La capture montre la commande de relecture.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.Session.cs`, ligne 88. Repère : `var save = new SaveFileDialog`.

## 09. Code de secours perdu

Choisir Je n’ai plus mon code. Utiliser la copie enregistrée, renouveler le code depuis une session ouverte ou, pour un secrétaire, demander une réinitialisation à l’administrateur.

Le login seul ne permet pas de réinitialiser un compte. Un administrateur déconnecté qui a aussi perdu son code et sa copie ne dispose pas d’une récupération autonome.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.Session.cs`, ligne 177. Repère : `void LostCode(`.

## 10. Résidence

Accueil → Résidence. Renseigner l’état civil, la profession, le domicile, la nationalité, l’année de début de résidence, le motif et la fin de validité.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 15. Repère : `new("residence"`.

## 11. Vie d’une personne majeure

Accueil → Vie d’une personne majeure. Renseigner l’identité et la naissance du demandeur. Les champs de filiation et de profession complètent le certificat.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 16. Repère : `new("vie_majeur"`.

## 12. Vie des enfants mineurs

Accueil → Vie des enfants mineurs. Saisir le parent et un à sept enfants. Pour chaque enfant, compléter le nom, les prénoms, la date et le lieu de naissance.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 17. Repère : `new("vie_mineur"`.

## 13. Entretien des enfants

Accueil → Entretien des enfants. Saisir l’identité du déclarant et les enfants à charge. Utiliser Ajouter un enfant ou Retirer pour ajuster la liste.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 18. Repère : `new("entretien"`.

## 14. Non remariage

Accueil → Non remariage. Saisir l’identité du demandeur et les noms des deux témoins.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 19. Repère : `new("non_remariage"`.

## 15. Non divorce

Accueil → Non divorce. Renseigner l’identité, les informations sur le mariage et le décès et les deux témoins.

Le catalogue associe ce formulaire à ses champs et à son propre modèle Word. L’écran de saisie et la génération réutilisent cette définition.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 20. Repère : `new("non_divorce"`.

## 16. Validation et brouillons

Vérifier les champs obligatoires et les dates JJ/MM/AAAA. La saisie déclenche un brouillon automatique. Enregistrer le brouillon ou Ctrl+S le conserve aussi.

La reprise est proposée à la réouverture du même type de formulaire. Échap conserve la saisie. Une erreur de validation ramène au champ concerné et bloque l’enregistrement.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 278. Repère : `draftTimer=new DispatcherTimer`.

## 17. Contrôle des champs obligatoires

Vérifier la saisie avant de créer la fiche. Saisir les dates au format JJ/MM/AAAA et une année de début de résidence valide.

La validation couvre les champs obligatoires, les longueurs, les dates, le nombre d’enfants et la période de résidence. L’enregistrement est suspendu tant que les erreurs persistent.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Models.cs`, ligne 23. Repère : `public static Dictionary<string,string> Validate`.

## 18. Ajout et retrait des enfants

Dans les formulaires Vie mineur et Entretien, ajouter les enfants puis corriger leur liste avant de valider.

Les rubriques sont renumérotées après le retrait. Le dernier enfant est conservé et le formulaire accepte sept enfants au maximum.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 293. Repère : `void UpdateChildHeadings()`.

## 19. Création et écriture en base

Sur un nouveau formulaire, cliquer sur Créer le certificat. Pour la soutenance, ouvrir certif_demo → certificates dans phpMyAdmin et actualiser après la création.

La transaction attribue un numéro, enregistre les données, les enfants éventuels et la version documentaire. Relier documents.certificate_id à certificates.certif_id. La modification conserve le numéro.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 76. Repère : `INSERT INTO certificates(`.

## 20. Génération et reprise

Après l’enregistrement, suivre la préparation du Word puis la conversion PDF. Si nécessaire, sélectionner le dossier et cliquer sur Reprendre la génération.

Le modèle DOCX est rempli puis Microsoft Word produit le PDF et l’aperçu XPS. CERTIF conserve le Word si la conversion échoue et indique la reprise nécessaire.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 335. Repère : `await Task.Run(()=>Documents.MakeDocx`.

## 21. Recherche et pagination

Dans Dossiers, chercher par nom, numéro officiel ou identifiant. Choisir un type puis appuyer sur Entrée ou Rechercher. Parcourir les pages avec Précédent et Suivant.

Les dossiers sont filtrés et triés par identifiant décroissant. Une page contient au plus 25 lignes. Le compteur et l’état vide distinguent une liste sans résultat.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 62. Repère : `public (List<Certificate> Items,int Total) Search`.

## 22. Modification et versions

Sélectionner une ligne. Modifier recharge la fiche. Historique affiche les versions et permet d’ouvrir le Word ou le PDF d’une version sélectionnée.

L’enregistrement crée une nouvelle version. Un contrôle de version signale les modifications concurrentes. L’historique permet de consulter les documents précédents.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 221. Repère : `void ShowVersions()`.

## 23. Aperçu et impression

Double-cliquer sur un dossier ou choisir Ouvrir / aperçu. Examiner les pages. Ouvrir le PDF ou choisir Imprimer pour utiliser le lecteur PDF.

L’aperçu utilise le visualiseur XPS. Les ouvertures et impressions passent par le journal d’accès. L’impression du PDF s’effectue dans le lecteur associé à Windows.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 208. Repère : `void ShowXps(`.

## 24. Export et classement

Sélectionner un dossier et choisir Exporter pour copier son PDF ou son Word. Un administrateur peut archiver la fiche, afficher Dossiers archivés puis la réactiver.

L’export laisse le document du dossier en place. L’archivage change son état et l’écarte de la liste active tout en conservant sa trace.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 219. Repère : `await WorkAsync("Export du document`.

## 25. Archivage et réactivation

Avec un compte administrateur, sélectionner le dossier, choisir Archiver / réactiver et confirmer. Cocher Dossiers archivés pour le retrouver.

Le numéro du dossier et ses documents sont conservés. L’action et le changement de version sont enregistrés dans le journal.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 102. Repère : `public void Archive(`.

## 26. Statistiques et exemples fictifs

Ouvrir Vue d’ensemble comme administrateur. Choisir l’année et Actualiser. Consulter les indicateurs, la production mensuelle, les six catégories et les dernières opérations.

Consulter les dossiers ouvre la liste. Préparer les exemples fictifs demande confirmation et prépare un exemple de chaque type pour une démonstration. Utiliser une base de démonstration vide.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 390. Repère : `var stats=store.Stats(year)`.

## 27. Préparation des données fictives

Sur une base réservée à la démonstration, cliquer sur Préparer les exemples fictifs puis confirmer.

L’application vérifie la présence de dossiers actifs avant de proposer six exemples, un par type. Les données de la soutenance peuvent également être saisies à la main.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 409. Repère : `if(store.Search().Total>0)`.

## 28. Comptes et droits

Dans Équipe, ajouter un secrétaire avec nom, identifiant et mot de passe. Sélectionner un secrétaire pour réinitialiser son mot de passe, le désactiver ou le réactiver.

L’administrateur gère les comptes. La désactivation et la réinitialisation révoquent les sessions du secrétaire. Un secrétaire conserve l’accès aux démarches et aux dossiers.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 422. Repère : `actions.Children.Add(Btn("Réinitialiser`.

## 29. Création du compte secrétaire

Dans Équipe → Ajouter un secrétaire, saisir le nom complet, un identifiant unique et le premier mot de passe.

L’opération vérifie les droits de l’administrateur et l’unicité du login. Le secrétaire pourra conserver son code de secours à sa première connexion.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 48. Repère : `public long CreateSecretary(`.

## 30. Journal des actions

Ouvrir Journal, filtrer par agent, action ou dossier. Parcourir les pages et double-cliquer sur un événement pour lire les détails.

Le journal présente la date, l’auteur, l’action et le dossier associé. Le détail permet de consulter les informations structurées de l’opération.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 449. Repère : `var list=store.Audits(text,auditPage)`.

## 31. Consultation du détail d’audit

Double-cliquer sur un événement pour ouvrir son détail. Le contenu dépend de l’opération sélectionnée.

Les détails structurés sont affichés en lecture seule. Selon l’événement, ils peuvent contenir l’état avant et après la modification.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 452. Repère : `void AuditDetails(`.

## 32. Paramètres et sécurité du compte

Dans Paramètres, choisir Changer mon mot de passe. Saisir l’ancien mot de passe et confirmer deux fois le nouveau. Renouveler mon code est aussi accessible dans la barre latérale.

Le changement vérifie l’ancien mot de passe et remet un nouveau code. Les autres sessions du compte sont fermées. Le nouveau mot de passe doit compter au moins quatre caractères.

Fichier local : `D:\Tech Projects\Certif_App\Fonctionnalites\Store.cs`, ligne 56. Repère : `public string ChangePassword(`.

## 33. Documents et sauvegarde

Ouvrir le dossier de documents depuis Paramètres. Exporter une sauvegarde crée une archive ZIP des données et des pièces générées.

La sauvegarde requiert les droits administrateur. Choisir la destination et attendre la confirmation. Une génération en cours peut empêcher la sauvegarde.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 469. Repère : `await WorkAsync("Sauvegarde`.

## 34. Restauration séparée

Choisir Restaurer dans un nouvel espace, sélectionner le ZIP et un dossier vide. Après vérification, accepter le redémarrage pour ouvrir la copie.

La restauration crée une base distincte et un espace documentaire séparé. Pour la soutenance sur certif_demo, garder son profil actif car le redémarrage sur la copie change la base utilisée.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 477. Repère : `await WorkAsync("Restauration`.

## 35. Déconnexion et fermeture

Cliquer sur Se déconnecter. En cas de brouillon ouvert, CERTIF tente sa sauvegarde. Attendre le retour à la connexion.

La session est révoquée et les commandes privées disparaissent. La fermeture de la fenêtre protège aussi le brouillon et attend la fin des opérations en cours.

Fichier local : `D:\Tech Projects\Certif_App\Interfaces\MainWindow.xaml.cs`, ligne 374. Repère : `await WorkAsync("Fermeture`.
