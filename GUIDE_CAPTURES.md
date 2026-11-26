# Où trouver le code de CERTIF pour le mémoire

Ouvre [CERTIF.slnx](dotnet/CERTIF.slnx) dans Visual Studio. Dans **Affichage → Explorateur de solutions**, développe **Certif.Desktop** pour les écrans et **Certif.Core** pour les règles de gestion, les documents et la base. Une *méthode* est un bloc de code qui réalise une action. Utilise **Ctrl+F** pour retrouver son nom dans le fichier ouvert. Sur GitHub, les liens ci-dessous ouvrent directement les extraits.

## Quatre captures pour expliquer la délivrance d’un certificat

| Légende proposée | Extrait à capturer | Ce que tu peux expliquer au jury |
|---|---|---|
| 1. Structure de la fenêtre principale | [MainWindow.xaml, lignes 2 à 10](dotnet/src/Certif.Desktop/MainWindow.xaml#L2-L10) | Le XAML décrit les éléments visuels. `Nav` accueille le menu latéral et `PageHost` affiche la page sélectionnée. |
| 2. Construction du formulaire de saisie | [MainWindow.xaml.cs, méthode Editor](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L172) | La plupart des écrans sont construits en C#. Dans `Editor`, repère la boucle qui crée les champs. Le [catalogue des six types](dotnet/src/Certif.Core/Models.cs#L14-L21) explique pourquoi ils changent selon le certificat. |
| 3. Contrôle et enregistrement du dossier | [MainWindow.xaml.cs, méthode SaveForm](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L246-L254) | `ReadForm` lit la saisie, `Catalog.Validate` contrôle les valeurs et `store.Save` enregistre le dossier. **F12** sur `Save` ouvre [le traitement en base](dotnet/src/Certif.Core/Store.cs#L68). |
| 4. Génération du document à remettre | [MainWindow.xaml.cs, méthode Generate](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L268-L273) | `Documents.MakeDocx` remplit le modèle Word, puis `WordWorker.RenderAsync` lance la conversion PDF/XPS. Le remplissage du modèle se trouve dans [Documents.cs](dotnet/src/Certif.Core/Documents.cs#L10). |

Cadre le nom de la méthode et les quelques lignes que tu expliques. Active le retour à la ligne si une instruction dépasse la largeur de l’écran. Avec **Windows + Maj + S**, sélectionne l’extrait. Pour le formulaire, tu peux placer à côté une capture de l’écran de saisie avec un exemple fictif.

## Retrouver les autres fonctionnalités

| Fonction | Code de l’interface | Code du traitement |
|---|---|---|
| Couleurs et boutons | [App.xaml](dotnet/src/Certif.Desktop/App.xaml#L2), styles `Primary` et `Secondary` | [Btn](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L50) associe le bouton à son action. |
| Connexion et premier administrateur | [ShowLogin](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L89) | [Setup et Login](dotnet/src/Certif.Core/Store.cs#L32) |
| Dossiers et recherche | [ListPage](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L133) | [Search](dotnet/src/Certif.Core/Store.cs#L62) filtre les résultats en base. |
| Brouillons et versions | [PersistDraft](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L244) et [ShowVersions](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L167) | [Draft](dotnet/src/Certif.Core/Store.cs#L105) et [Versions](dotnet/src/Certif.Core/Store.cs#L85) |
| Statistiques | [LoadDashboard](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L293) affiche les indicateurs. | [Stats](dotnet/src/Certif.Core/Store.cs#L104) les calcule. |
| Comptes et droits | [Team](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L322) | [CreateSecretary et SetActive](dotnet/src/Certif.Core/Store.cs#L48) |
| Journal d’audit | [AuditPage](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L347) | [Audits](dotnet/src/Certif.Core/Store.cs#L103) |
| Sauvegarde et restauration | [MakeBackup et RestoreBackup](dotnet/src/Certif.Desktop/MainWindow.xaml.cs#L372) | [Backup](dotnet/src/Certif.Core/Store.cs#L107) et [Restore](dotnet/src/Certif.Core/Store.cs#L130) |
