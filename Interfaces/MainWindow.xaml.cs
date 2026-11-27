using Certif.Core;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using IOPath=System.IO.Path;
using System.IO.Compression;
using System.IO.Packaging;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Xps.Packaging;

namespace Certif.Desktop;

public partial class MainWindow:Window
{
    readonly Store store;
    User? user;
    string page="Accueil",kind="residence",query="",filterKind="";
    long? editingId,selectedId,selectedDocumentId;
    int editingVersion,listPage,auditPage;
    bool dirty,busy;
    DispatcherTimer? draftTimer;
    Dictionary<string,TextBox> inputs=[];
    List<ChildEditor> children=[];
    StackPanel? childHost;
    bool showArchived;
    List<Certificate> currentRows=[];
    List<DocumentVersion> versions=[];
    TextBlock? formError;
    static Brush B(string s)=>(Brush)new BrushConverter().ConvertFromString(s)!;
    record ChildEditor(TextBox Nom,TextBox Prenom,TextBox Date,TextBox Lieu,Border Card,TextBlock Heading,Button Remove);

    public MainWindow(bool? firstRun=null)
    {
        InitializeComponent();
        store=new Store(App.DataRoot);if(firstRun==null)store.RecoverInterrupted();
        var work = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, work.Width); MinHeight = Math.Min(MinHeight, work.Height);
        Width = Math.Min(Width, work.Width); Height = Math.Min(Height, work.Height);
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty, typeof(ContentControl)).AddValueChanged(PageHost, (_,_) => AnimatePage());
        Icon=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Certif;component/Assets/certif.png"));
        ShowLogin(firstRun??store.NeedsSetup());
        Closed+=(_,_)=>{draftTimer?.Stop();try{if(store.Token!=null)store.Logout();}catch{}};
    }

    Button Btn(string text,RoutedEventHandler action,bool primary=false){var b=new Button{Content=text,Style=(Style)FindResource(primary?"Primary":"Secondary"),Margin=new Thickness(0,0,8,0),MinHeight=39,Padding=new Thickness(14,9,14,9),Command=null};b.Click+=action;return b;}
    TextBlock Txt(string text,double size=13,string? color=null,bool bold=false)=>new(){Text=text,FontSize=size,Foreground=color==null?B("#152B3D"):B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap};
    Border Card(UIElement child,double padding=20)=>new(){Background=Brushes.White,CornerRadius=new CornerRadius(14),BorderBrush=B("#E6EBEF"),BorderThickness=new Thickness(1),Padding=new Thickness(padding),Child=child};
    StackPanel Col(double spacing=10)=>new(){Orientation=Orientation.Vertical,Margin=new Thickness(0,0,0,spacing)};
    void SetPage(string title,string subtitle,string key)
    {
        page=key;BuildNavigation();SectionTitle.Text=title;SectionSubtitle.Text=subtitle;Status.Text="Prêt · MySQL/XAMPP";dirty=false;
    }
    void BuildNavigation()
    {
        Nav.Children.Clear();
        RecoveryButton.Visibility=LogoutButton.Visibility=user==null?Visibility.Collapsed:Visibility.Visible;
        Sidebar.Visibility = user == null ? Visibility.Collapsed : Visibility.Visible;
        SideColumn.Width = new GridLength(user == null ? 0 : 220);
        if(user==null)return;
        AddNav("Accueil",()=>Home());
        AddNav("Dossiers",()=>ListPage()); AddCertificateMenu();
        if(user?.Admin==true)
        {
            var head=Txt("ADMINISTRATION",10,"#8EA6B7",true);head.Margin=new Thickness(13,18,0,7);Nav.Children.Add(head);
            AddNav("Vue d’ensemble",()=>Dashboard());
            AddNav("Équipe",()=>Team());
            AddNav("Journal",()=>AuditPage());
            AddNav("Paramètres",()=>Settings());
        }
        UserName.Text=user?.Name??"";UserRole.Text=user?.RoleLabel??"";
    }
    void AddNav(string label,Action go)
    {
        var active=page==label;
        var b=new Button{HorizontalContentAlignment=HorizontalAlignment.Left,Background=active?B("#22475D"):Brushes.Transparent,Foreground=active?Brushes.White:B("#D4E0E8"),BorderThickness=new Thickness(0),Padding=new Thickness(14,10,8,10),Margin=new Thickness(0,2,0,2),FontSize=13,FontWeight=active?FontWeights.SemiBold:FontWeights.Normal,Cursor=Cursors.Hand,Content=label};
        b.Style=(Style)FindResource("NavButton");
        b.Tag=label; b.Click+=(_,_)=>Navigate(go);Nav.Children.Add(b);
    }
    void Navigate(Action go)
    {
        if(busy || user==null)return;
        if (dirty)
        {
            var choice = MessageBox.Show("Enregistrer ce brouillon avant de changer d’écran ?", "Brouillon", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (choice == MessageBoxResult.Cancel) return;
            if (choice == MessageBoxResult.Yes && inputs.Count > 0 && !PersistDraft()) return;
        }
        try { store.Current(); go(); }
        catch (UnauthorizedAccessException) { ShowLogin(false); Status.Text="Session expirée. Reconnectez-vous."; }
        catch (Exception ex) { Status.Text=ex.Message; }
    }
    void ShowLogin(bool setup)
    {
        ClearSessionView();user=null;UserName.Text="";UserRole.Text="";BuildNavigation();SectionTitle.Text=setup?"Bienvenue dans CERTIF":"Connexion";SectionSubtitle.Text=setup?"Créez le compte administrateur de cet espace.":"Connectez-vous à votre espace de travail.";
        var root=new Grid{MaxWidth=800};
        root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1.04,GridUnitType.Star)});root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        var brand=new Border{Background=B("#102B42"),CornerRadius=new CornerRadius(18,0,0,18),Padding=new Thickness(38),Child=new StackPanel{VerticalAlignment=VerticalAlignment.Center}};
        var bp=(StackPanel)brand.Child;
        bp.Children.Add(new Image { Width=72, Height=72, HorizontalAlignment=HorizontalAlignment.Left,
            Source=new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Certif;component/Assets/certif.png")) });
        bp.Children.Add(Txt("CERTIF",36,"White",true));
        bp.Children.Add(Txt("Mairie de Treichville",16,"#C0E3E1"));
        var purpose=Txt("Gestion des certificats administratifs",20,"White");purpose.Margin=new Thickness(0,36,0,0);bp.Children.Add(purpose);
        root.Children.Add(brand);
        var form=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(38,30,38,30)};Grid.SetColumn(form,1);root.Children.Add(form);
        form.Children.Add(Txt(setup?"Créer l’administrateur":"Accéder à mon compte",25,null,true));
        TextBox? name=null;if(setup){name=AddInput(form,"Nom complet");}
        var login=AddInput(form,"Identifiant");
        form.Children.Add(Txt(setup?"Mot de passe (4 caractères minimum)":"Mot de passe",12,"#526A7B",true));
        var password=new PasswordBox{Padding=new Thickness(12),Height=44,FontSize=14,BorderBrush=B("#DCE4EA"),BorderThickness=new Thickness(1),Margin=new Thickness(0,5,0,12)};form.Children.Add(password);
        PasswordBox? confirm=null;if(setup){form.Children.Add(Txt("Confirmer le mot de passe",12,"#526A7B",true));confirm=new PasswordBox{Padding=new Thickness(12),Height=44,FontSize=14,BorderBrush=B("#DCE4EA"),BorderThickness=new Thickness(1),Margin=new Thickness(0,5,0,12)};form.Children.Add(confirm);}
        var error=Txt("",12,"#B42318");error.Margin=new Thickness(0,0,0,12);form.Children.Add(error);
        var submit=new Button{Content=setup?"Créer le compte":"Se connecter",IsDefault=true,Style=(Style)FindResource("Primary"),Height=46};
        form.Children.Add(submit);
        submit.Click+=async (_,_)=>{
            if(busy)return;
            string id=login.Text, secret=password.Password, fullName=name?.Text??"";
            if(setup && secret!=confirm!.Password){error.Text="Les mots de passe ne correspondent pas.";return;}
            try{
                user=await WorkAsync("Connexion à votre espace…",()=>{
                    if(setup)store.Setup(id,fullName,secret);
                    return store.Login(id,secret);
                });
                Home();OfferRecoveryCode();
            }catch(Exception ex){error.Text=ex.Message;}
        };
        if(!setup)form.Children.Add(Btn("Mot de passe oublié ?",(_,_)=>ShowRecovery(login.Text)));
        var loginCard=Card(root,0);loginCard.MaxWidth=800;loginCard.VerticalAlignment=VerticalAlignment.Center;
        PageHost.Content=new ScrollViewer{Content=loginCard,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalContentAlignment=VerticalAlignment.Center};Status.Text="Vos données restent sur cet ordinateur.";Dispatcher.BeginInvoke(()=>(name??login).Focus());
    }
    TextBox AddInput(Panel parent,string hint,string value="")
    {
        parent.Children.Add(new TextBlock{Text=hint,FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=B("#526A7B"),Margin=new Thickness(0,0,0,5)});
        var x=new TextBox{Text=value,Height=44,Margin=new Thickness(0,0,0,12),Tag=hint};x.ToolTip=hint;parent.Children.Add(x);return x;
    }
    Grid SearchField(TextBox input, string prompt)
    {
        var host = new Grid();
        host.Children.Add(input);
        var hint = Txt(prompt, 12, "#526A7B");
        hint.IsHitTestVisible = false;
        hint.Margin = new Thickness(12,0,12,0);
        hint.VerticalAlignment = VerticalAlignment.Center;
        void Update() => hint.Visibility = input.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Update();
        input.TextChanged += (_,_) => Update();
        System.Windows.Automation.AutomationProperties.SetName(input, prompt);
        host.Children.Add(hint);
        return host;
    }
    void EnsureUser(){if(user==null)throw new UnauthorizedAccessException("Connectez-vous pour continuer.");store.Current();}
    void Home()
    {
        EnsureUser();SetPage("Bonjour "+user!.Name.Split(' ')[0],"Votre espace de travail · " + DateTime.Now.ToString("dddd d MMMM yyyy",new System.Globalization.CultureInfo("fr-FR")),"Accueil");
        var root=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};var stack=new StackPanel();root.Content=stack;
        stack.Children.Add(Txt("Créer une attestation",19,null,true));var sub=Txt("Choisissez une démarche pour commencer.",12,"#6B7F90");sub.Margin=new Thickness(0,4,0,13);stack.Children.Add(sub);
        var grid=new UniformGrid{Columns=3,Margin=new Thickness(0,0,0,20)};foreach(var k in Catalog.Kinds)
        {
            var panel=new StackPanel();var name=Txt(k.Label,15,null,true);name.Margin=new Thickness(0,0,0,6);panel.Children.Add(name);panel.Children.Add(Txt(k.Description,11,"#6B7F90"));
            var card=Card(panel,17);card.Margin=new Thickness(0,0,12,12);var button=new Button{Content=card,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Stretch,Cursor=Cursors.Hand};button.Click+=(_,_)=>Navigate(()=>Editor(k.Key,null));grid.Children.Add(button);
        }stack.Children.Add(grid);
        var recent=Section("Activité récente");var list=store.Search(page:0).Items.Take(5).ToArray();if(list.Length==0)recent.Children.Add(Empty("Vos derniers dossiers apparaîtront ici.","Les dossiers créés aujourd’hui seront visibles sur cet écran."));else foreach(var c in list){var row=new DockPanel{Margin=new Thickness(0,4,0,4)};var text=new StackPanel();text.Children.Add(Txt(c.Name.Trim(),13,null,true));text.Children.Add(Txt(c.Type+"  ·  "+c.Number,11,"#6B7F90"));var status=Txt(c.Status,11,c.State=="ready"?"#178561":"#A06517",true);DockPanel.SetDock(status,Dock.Right);row.Children.Add(status);row.Children.Add(text);recent.Children.Add(row);recent.Children.Add(new Border{Height=1,Background=B("#ECF0F3"),Margin=new Thickness(0,8,0,0)});}stack.Children.Add(Card(recent));
        PageHost.Content=root;
    }
    StackPanel Section(string title){var p=new StackPanel();p.Children.Add(Txt(title,17,null,true));return p;}
    UIElement Empty(string title,string sub){var p=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(25)};var t=Txt(title,14,null,true);t.HorizontalAlignment=HorizontalAlignment.Center;t.Margin=new Thickness(0,5,0,0);p.Children.Add(t);var s=Txt(sub,12,"#6B7F90");s.HorizontalAlignment=HorizontalAlignment.Center;p.Children.Add(s);return p;}
    void ListPage(int pageNumber=0,(List<Certificate> Items,int Total)? loaded=null)
    {
        EnsureUser();SetPage("Dossiers","Retrouvez, ouvrez ou modifiez les certificats de l’équipe.","Dossiers");listPage=Math.Max(0,pageNumber);
        var root=new Grid();root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var bar=new WrapPanel{Margin=new Thickness(0,0,0,12)};var search=new TextBox{Text=query,Width=230,Height=42,VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,8,0)};search.ToolTip="Nom, numéro officiel ou numéro de dossier";DockPanel.SetDock(search,Dock.Left);bar.Children.Add(SearchField(search,"Nom ou numéro du dossier"));
        var type=new ComboBox{Width=190,Height=42,Margin=new Thickness(0,0,8,0),ItemsSource=new[]{"Tous les certificats"}.Concat(Catalog.Kinds.Select(x=>x.Label)).ToArray(),SelectedIndex=filterKind==""?0:Math.Max(0,Array.IndexOf(Catalog.Kinds.Select(x=>x.Key).ToArray(),filterKind)+1)};DockPanel.SetDock(type,Dock.Left);bar.Children.Add(type);
        async void Search(){
            if(busy)return;
            string term=search.Text, category=type.SelectedIndex<=0?"":Catalog.Kinds[type.SelectedIndex-1].Key;
            try{
                var result=await WorkAsync("Recherche des dossiers…",()=>store.Search(term,category,0,showArchived));
                query=term;filterKind=category;ListPage(0,result);Status.Text=$"{result.Total} dossier(s) trouvé(s).";
            }catch(Exception ex){Status.Text=ex.Message;}
        }
        search.KeyDown+=(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;Search();}};
        bar.Children.Add(Btn("Rechercher",(_,_)=>Search(),true));
        var archivedToggle=new CheckBox{Content="Dossiers archivés",IsChecked=showArchived,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(12,0,0,0),Foreground=B("#526A7B")};archivedToggle.Checked+=(_,_)=>{showArchived=true;ListPage();};archivedToggle.Unchecked+=(_,_)=>{showArchived=false;ListPage();};bar.Children.Add(archivedToggle);
        var fresh=Btn("+  Nouveau certificat",(_,_)=>Editor("residence",null),true);DockPanel.SetDock(fresh,Dock.Right);bar.Children.Add(fresh);Grid.SetRow(bar,0);root.Children.Add(bar);
        var action=new WrapPanel{IsEnabled=false,Margin=new Thickness(0,0,0,11)};action.Children.Add(Btn("Modifier",(_,_)=>{if(selectedId!=null)Editor(null,selectedId.Value);},true));action.Children.Add(Btn("Ouvrir / aperçu",(_,_)=>OpenSelected()));action.Children.Add(Btn("Exporter",(_,_)=>ExportSelected()));action.Children.Add(Btn("Historique",(_,_)=>ShowVersions()));action.Children.Add(Btn("Reprendre la génération",async(_,_)=>{if(selectedDocumentId!=null)await Generate(selectedDocumentId.Value);ListPage(listPage);}));
        if(user!.Admin)action.Children.Add(Btn("Archiver / réactiver",(_,_)=>ArchiveSelected()));Grid.SetRow(action,1);root.Children.Add(action);
        var rows=loaded??store.Search(query,filterKind,listPage,showArchived);currentRows=rows.Items;selectedId=null;selectedDocumentId=null;
        var dg=new DataGrid{ItemsSource=currentRows,SelectionMode=DataGridSelectionMode.Single,AutoGenerateColumns=false,CanUserSortColumns=true};dg.Columns.Add(new DataGridTextColumn{Header="DOSSIER",Binding=new System.Windows.Data.Binding("Name"),MinWidth=165,Width=new DataGridLength(1.2,DataGridLengthUnitType.Star)});dg.Columns.Add(new DataGridTextColumn{Header="CERTIFICAT",Binding=new System.Windows.Data.Binding("Type"),Width=170});dg.Columns.Add(new DataGridTextColumn{Header="NUMÉRO",Binding=new System.Windows.Data.Binding("Number"),Width=150});dg.Columns.Add(new DataGridTextColumn{Header="MODIFIÉ LE",Binding=new System.Windows.Data.Binding("UpdatedForDisplay"),Width=170});dg.Columns.Add(new DataGridTextColumn{Header="DOCUMENTS",Binding=new System.Windows.Data.Binding("Status"),Width=180});dg.SelectionChanged+=(_,_)=>{selectedId=(dg.SelectedItem as Certificate)?.Id;action.IsEnabled=selectedId.HasValue;selectedDocumentId=selectedId.HasValue?store.Versions(selectedId.Value).FirstOrDefault()?.Id:null;};dg.MouseDoubleClick+=(_,_)=>{if(selectedId!=null)OpenSelected();};var results=Card(currentRows.Count==0?Empty("Aucun dossier trouvé",query.Length>0||filterKind.Length>0?"Modifiez les critères de recherche.":showArchived?"Les dossiers archivés apparaîtront ici.":"Choisissez Nouveau certificat pour créer le premier dossier."):dg,0);Grid.SetRow(results,2);root.Children.Add(results);
        var foot=new DockPanel{Margin=new Thickness(0,9,0,0)};foot.Children.Add(Txt($"{rows.Total} dossier{(rows.Total==1?"":"s")} · page {listPage+1} sur {Math.Max(1,(rows.Total+24)/25)}",11,"#6B7F90"));var next=new StackPanel{Orientation=Orientation.Horizontal};var previous=Btn("Précédent",(_,_)=>ListPage(listPage-1));previous.IsEnabled=listPage>0;next.Children.Add(previous);
        var forward=Btn("Suivant",(_,_)=>ListPage(listPage+1));forward.IsEnabled=(listPage+1)*25<rows.Total;next.Children.Add(forward);
        foot.LastChildFill=false;DockPanel.SetDock(next,Dock.Right);foot.Children.Add(next);Grid.SetRow(foot,3);root.Children.Add(foot);PageHost.Content=root;
    }
    void OpenSelected(){try{if(selectedDocumentId==null)throw new InvalidOperationException("Sélectionnez une fiche.");var d=store.Versions(selectedId!.Value).First();if(d.Pdf==null||!File.Exists(store.Resolve(d.Pdf)))throw new FileNotFoundException("Le PDF est indisponible. Vous pouvez ouvrir le document Word ou relancer la génération.");store.RecordAccess(d.Id,"pdf","Aperçu");Preview(d);}catch(Exception ex){MessageBox.Show(ex.Message,"Documents",MessageBoxButton.OK,MessageBoxImage.Information);}}
    void Preview(DocumentVersion d)
    {
        var docx=store.Resolve(d.Docx);string temp=IOPath.Combine(IOPath.GetTempPath(),"CERTIF-preview-"+Guid.NewGuid().ToString("N"));string pdf=temp+".pdf",xps=temp+".xps";
        Busy(true,"Préparation de l’aperçu…");Task.Run(async()=>{try{await WordWorker.RenderAsync(docx,pdf,xps);Dispatcher.Invoke(()=>{Busy(false,"Aperçu prêt");if(File.Exists(xps))ShowXps(xps,d,delete:true);else OpenFile(store.Resolve(d.Pdf!));});}catch(Exception e){Dispatcher.Invoke(()=>{Busy(false,"");MessageBox.Show(e.Message,"Aperçu",MessageBoxButton.OK,MessageBoxImage.Warning);});}}); // Rendering uses a temporary PDF so stored version is never overwritten.
    }
    void ShowXps(string path,DocumentVersion d,bool delete)
    {
        try
        {
            var w=new Window{Owner=this,Title="Aperçu · "+d.Label,Width=1000,Height=820,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("#E9EDF1")};var grid=new DockPanel();var top=new StackPanel{Orientation=Orientation.Horizontal,Background=Brushes.White,Margin=new Thickness(0,0,0,8)};top.Children.Add(Txt(d.Label+" · PDF prêt à imprimer",13,null,true));top.Children.Add(Btn("Ouvrir le PDF",(_,_)=>OpenFile(store.Resolve(d.Pdf!)),true));top.Children.Add(Btn("Imprimer",(_,_)=>{store.RecordAccess(d.Id,"pdf","Impression");OpenFile(store.Resolve(d.Pdf!));Status.Text="Le PDF est ouvert dans votre lecteur, choisissez Imprimer.";}));DockPanel.SetDock(top,Dock.Top);grid.Children.Add(top);var viewer=new DocumentViewer{Margin=new Thickness(15),Zoom=100};var package=Package.Open(path,FileMode.Open,FileAccess.Read);var uri=new Uri("memorystream://"+Guid.NewGuid().ToString("N")+".xps");PackageStore.AddPackage(uri,package);var xdoc=new XpsDocument(package,CompressionOption.NotCompressed,uri.AbsoluteUri);viewer.Document=xdoc.GetFixedDocumentSequence();grid.Children.Add(viewer);w.Content=grid;w.Closed+=(_,_)=>{try{xdoc.Close();PackageStore.RemovePackage(uri);package.Close();if(delete){File.Delete(path);File.Delete(IOPath.ChangeExtension(path,".pdf"));}}catch{}};w.ShowDialog();
        }
        catch(Exception ex){MessageBox.Show("Impossible d’afficher l’aperçu : "+ex.Message,"Aperçu",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void OpenFile(string path){if(!File.Exists(path))throw new FileNotFoundException("Fichier introuvable.",path);Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    async void ExportSelected()
    {
        try{if(selectedId==null)throw new InvalidOperationException("Sélectionnez un dossier.");var d=store.Versions(selectedId.Value).First();string? source=d.Pdf!=null&&File.Exists(store.Resolve(d.Pdf))?store.Resolve(d.Pdf):File.Exists(store.Resolve(d.Docx))?store.Resolve(d.Docx):null;if(source==null)throw new FileNotFoundException("Aucun document n’est disponible.");var dialog=new SaveFileDialog{FileName=IOPath.GetFileName(source),Filter=IOPath.GetExtension(source).ToLowerInvariant()==".pdf"?"Document PDF (*.pdf)|*.pdf":"Document Word (*.docx)|*.docx"};if(dialog.ShowDialog(this)==true){var destination=dialog.FileName;await WorkAsync("Export du document…",()=>{File.Copy(source,destination,true);store.RecordAccess(d.Id,IOPath.GetExtension(source)[1..],"Export");return true;});Status.Text="Document exporté.";}}catch(Exception ex){MessageBox.Show(ex.Message,"Export",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void ShowVersions()
    {
        try{if(selectedId==null)throw new InvalidOperationException("Sélectionnez un dossier.");versions=store.Versions(selectedId.Value);var list=new ListBox{ItemsSource=versions,DisplayMemberPath="Label",Height=220,MinWidth=470};list.SelectedIndex=0;var body=new StackPanel();body.Children.Add(Txt("Versions du document",18,null,true));body.Children.Add(Txt("Chaque modification conserve les fichiers précédents.",12,"#6B7F90"));var eb=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,0)};eb.Children.Add(Btn("Ouvrir Word",(_,_)=>{if(list.SelectedItem is DocumentVersion d){store.RecordAccess(d.Id,"docx","Ouverture");OpenFile(store.Resolve(d.Docx));}}));eb.Children.Add(Btn("Ouvrir PDF",(_,_)=>{if(list.SelectedItem is DocumentVersion d&&d.Pdf!=null&&File.Exists(store.Resolve(d.Pdf))){store.RecordAccess(d.Id,"pdf","Ouverture");OpenFile(store.Resolve(d.Pdf));}}));body.Children.Add(list);body.Children.Add(eb);var w=new Window{Owner=this,Content=Card(body),SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner,Title="Historique documentaire"};w.ShowDialog();}catch(Exception ex){MessageBox.Show(ex.Message,"Historique");}
    }
    void ArchiveSelected(){try{if(selectedId==null)throw new InvalidOperationException("Sélectionnez un dossier.");var cert=store.Get(selectedId.Value);bool arch=cert.State!="archived";if(MessageBox.Show(arch?"Archiver cette fiche ? Elle restera consultable dans les dossiers archivés.":"Réactiver cette fiche ?","Dossier",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes){store.Archive(cert.Id,arch);ListPage(listPage);}}catch(Exception ex){MessageBox.Show(ex.Message,"Dossier");}}
    void Editor(string? requestedKind,long? id)
    {
        EnsureUser();Certificate? existing=id.HasValue?store.Get(id.Value):null;kind=existing?.Kind??requestedKind??"residence";editingId=id;editingVersion=existing?.Version??0;selectedId=id;selectedDocumentId=null;
        CertificateData data=existing?.Data??new CertificateData{Kind=kind};
        if(!id.HasValue&&data.Children.Count==0&&Catalog.Get(kind).Children)data.Children.Add(new("","","",""));
        if(!id.HasValue)
        {
            var draft=store.Draft(kind);
            if(draft!=null&&MessageBox.Show("Un brouillon de ce formulaire existe. Voulez-vous le reprendre ?","Brouillon sauvegardé",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)data=draft;
        }
        dirty=false;inputs=[];children=[];draftTimer?.Stop();
        var k=Catalog.Get(kind);SetPage(id.HasValue?"Modifier · "+k.Label:"Nouveau certificat · "+k.Label,id.HasValue?"Les versions précédentes du document seront conservées.":"Saisissez les informations puis vérifiez le récapitulatif avant la génération.",k.Label);
        var shell=new Grid();shell.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});shell.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(230)});shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});shell.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Margin=new Thickness(0,0,18,0)};var body=new StackPanel();scroll.Content=body;
        if(kind=="residence"){var number=existing?.Number??"Attribué lors de la création";var info=new Border{Background=B("#EAF6F5"),CornerRadius=new CornerRadius(10),Padding=new Thickness(14),Margin=new Thickness(0,0,0,12),Child=Txt("N° de dossier : "+number+"    ·    Année : "+(existing?.Data.Values.GetValueOrDefault("annee")??DateTime.Today.Year.ToString()),13,"#087E8B",true)};body.Children.Add(info);}
        foreach(var group in k.Fields.GroupBy(x=>x.Group))
        {
            var g=Section(group.Key);var grid=new UniformGrid{Columns=2};
            foreach(var field in group)
            {
                var cell=new StackPanel{Margin=new Thickness(0,0,14,11)};
                var label=new TextBlock{Text=field.Label+(field.Required?"  *":""),FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=B("#526A7B"),Margin=new Thickness(0,0,0,5)};
                cell.Children.Add(label);
                var value=field.Key=="date_emission"?DateTime.Today.ToString("dd/MM/yyyy"):data.Values.GetValueOrDefault(field.Key,"");
                var input=new TextBox{Text=value,Height=42,Padding=new Thickness(11,8,11,8),Tag=field.Key,ToolTip=field.Date?"Format attendu : JJ/MM/AAAA":field.Label};
                if(field.Date)input.InputScope=new InputScope{Names={new InputScopeName(InputScopeNameValue.Number)}};
                input.TextChanged+=(_,_)=>MarkDirty();cell.Children.Add(input);inputs[field.Key]=input;
                if(field.Key=="motif"||field.Key.Contains("temoin")||field.Key.Contains("personne_morte"))input.AcceptsReturn=field.Key=="motif";
                grid.Children.Add(cell);
            }
            g.Children.Add(grid);var border=Card(g,15);border.Margin=new Thickness(0,0,0,13);body.Children.Add(border);
        }
        if(k.Children)
        {
            var childStack=new StackPanel();var header=new DockPanel();var add=Btn("+ Ajouter un enfant",(_,_)=>AddChild(),true);DockPanel.SetDock(add,Dock.Right);header.Children.Add(add);header.Children.Add(Txt("Enfants à charge",17,null,true));childStack.Children.Add(header);childStack.Children.Add(Txt("De 1 à 7 enfants · les informations suivent dans le certificat.",11,"#6B7F90"));
            var host=new StackPanel{Margin=new Thickness(0,10,0,0)};childHost=host;childStack.Children.Add(host);
            var border=Card(childStack,16);border.Margin=new Thickness(0,0,0,14);body.Children.Add(border);
            foreach(var child in data.Children)BuildChild(host,child);
        }
        formError=Txt("",12,"#B42318");formError.Margin=new Thickness(3,0,3,10);body.Children.Add(formError);
        var right=new StackPanel{Margin=new Thickness(0,0,0,0)};
        right.Children.Add(Card(new StackPanel{Children={Txt("Avant de continuer",17,null,true),Txt("Vérifiez l’orthographe des noms, les dates et les champs indiqués.",12,"#6B7F90"),Txt("Les champs marqués * sont obligatoires.",11,"#6B7F90")}},17));
        var help=Section("Le parcours");help.Margin=new Thickness(0,15,0,0);help.Children.Add(Txt("01   Saisir les informations",12));help.Children.Add(Txt("02   Générer et vérifier le Word/PDF",12));help.Children.Add(Txt("03   Retrouver le dossier dans la liste",12));right.Children.Add(Card(help,16));
        if(id.HasValue){var history=new StackPanel{Margin=new Thickness(0,14,0,0)};history.Children.Add(Txt("Historique documentaire",14,null,true));foreach(var v in store.Versions(id.Value).Take(3))history.Children.Add(Txt(v.Label+" · "+v.State,11,"#6B7F90"));history.Children.Add(Btn("Voir toutes les versions",(_,_)=>ShowVersions()));right.Children.Add(Card(history,15));}
        Grid.SetColumn(scroll,0);Grid.SetRowSpan(scroll,1);shell.Children.Add(scroll);Grid.SetColumn(right,1);shell.Children.Add(right);
        var footer=new WrapPanel{Margin=new Thickness(0,12,0,0)};
        var cancel=Btn("Annuler",(_,_)=>{if(dirty&&MessageBox.Show("Quitter le formulaire ? Le brouillon sera conservé.","Annuler",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;if(dirty&&!PersistDraft())return;ListPage();});
        DockPanel.SetDock(cancel,Dock.Left);footer.Children.Add(cancel);
        var helpStatus=Txt(id.HasValue?$"Dernière version : v{editingVersion}":"Le brouillon est enregistré automatiquement",11,"#6B7F90");helpStatus.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(helpStatus,Dock.Left);footer.Children.Add(helpStatus);
        var save=Btn(id.HasValue?"Enregistrer et générer":"Créer le certificat",async(_,_)=>await SaveForm(),true);DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
        var saveDraft=Btn("Enregistrer le brouillon",(_,_)=>{if(!PersistDraft())return;dirty=false;Status.Text="Brouillon enregistré sur cet ordinateur.";});DockPanel.SetDock(saveDraft,Dock.Right);footer.Children.Add(saveDraft);
        Grid.SetRow(footer,1);Grid.SetColumnSpan(footer,2);shell.Children.Add(footer);PageHost.Content=shell;
        draftTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.2)};draftTimer.Tick+=(_,_)=>{draftTimer.Stop();if(dirty&&inputs.Count>0){helpStatus.Text=PersistDraft()?"Brouillon enregistré · "+DateTime.Now.ToString("HH:mm"):"Échec de la sauvegarde";}};
    }
    void BuildChild(Panel host,Child c)
    {
        var card=new Border{Background=B("#F7F9FA"),BorderBrush=B("#E6EBEF"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(12),Margin=new Thickness(0,5,0,5)};var panel=new StackPanel();
        var head=new DockPanel{LastChildFill=false};DockPanel.SetDock(head,Dock.Top);
        var title=Txt("",12,"#087E8B",true);head.Children.Add(title);
        var remove=Btn("Retirer",(_,_)=>RemoveChild(card,host));DockPanel.SetDock(remove,Dock.Right);head.Children.Add(remove);panel.Children.Add(head);
        var grid=new UniformGrid{Columns=2};var entries=new List<TextBox>();
        foreach(var item in new[]{("Nom de famille",c.Nom),("Prénoms",c.Prenom),("Date de naissance",c.Naissance),("Lieu de naissance",c.Lieu)})
        {var p=new StackPanel{Margin=new Thickness(0,8,10,0)};p.Children.Add(Txt(item.Item1,11,"#526A7B",true));var tb=new TextBox{Text=item.Item2,Height=39,Margin=new Thickness(0,4,0,0)};tb.TextChanged+=(_,_)=>MarkDirty();p.Children.Add(tb);grid.Children.Add(p);entries.Add(tb);}
        panel.Children.Add(grid);card.Child=panel;host.Children.Add(card);children.Add(new(entries[0],entries[1],entries[2],entries[3],card,title,remove));UpdateChildHeadings();
    }
    void AddChild(){if(children.Count>=7){SetError("Le maximum de 7 enfants est atteint.");return;}var host=FindChildHost();BuildChild(host,new("","","",""));MarkDirty();}
    StackPanel FindChildHost()=>childHost??throw new InvalidOperationException("Formulaire enfants introuvable.");
    void UpdateChildHeadings()
    {
        for(int i=0;i<children.Count;i++)
        {
            children[i].Heading.Text=$"Enfant {i+1}";
            children[i].Remove.Visibility=children.Count==1?Visibility.Collapsed:Visibility.Visible;
        }
    }
    void RemoveChild(Border card,Panel host){if(children.Count<=1){SetError("Au moins un enfant est obligatoire.");return;}host.Children.Remove(card);children.RemoveAll(x=>ReferenceEquals(x.Card,card));UpdateChildHeadings();MarkDirty();}
    CertificateData ReadForm()
    {
        var d=new CertificateData{Kind=kind,Values=inputs.ToDictionary(x=>x.Key,x=>x.Value.Text.Trim()),Children=children.Select(x=>new Child(x.Nom.Text.Trim(),x.Prenom.Text.Trim(),x.Date.Text.Trim(),x.Lieu.Text.Trim())).ToList()};
        return d;
    }
    void MarkDirty(){if(!IsLoaded||user==null)return;dirty=true;if(draftTimer!=null){draftTimer.Stop();draftTimer.Start();}}
    bool PersistDraft(){try{store.Draft(ReadForm());return true;}catch(Exception ex){Status.Text="Brouillon non sauvegardé : "+ex.Message;return false;}}
    void SetError(string message){if(formError!=null)formError.Text=message;Status.Text=message;}
    async Task SaveForm()
    {
        if(busy)return;CertificateData data=ReadForm();var errors=Catalog.Validate(data);
        if(errors.Count>0){SetError(string.Join("  ",errors.Values.Distinct()));string first=errors.Keys.First();if(inputs.TryGetValue(first,out var tb)){tb.Focus();tb.BorderBrush=B("#CF4545");}if(first.StartsWith("child")){var index=int.TryParse(first.Replace("child",""),out var n)?n:0;if(index<children.Count)children[index].Nom.Focus();}return;}
        if(formError!=null)formError.Text="";Busy(true,"Enregistrement du dossier…");SetInputs(false);draftTimer?.Stop();
        try
        {
            var cert=await Task.Run(()=>store.Save(data,editingId,editingVersion));Busy(false,"Prêt");SetInputs(true);editingId=cert.Id;editingVersion=cert.Version;dirty=false;draftTimer?.Stop();
            var doc=store.Versions(cert.Id).First();selectedId=cert.Id;selectedDocumentId=doc.Id;await Generate(doc.Id);var final=store.Get(cert.Id);
            if(final.State=="ready")MessageBox.Show($"Le certificat {final.Number} est prêt.\n\nLe PDF et le Word sont enregistrés.","Document prêt",MessageBoxButton.OK,MessageBoxImage.Information);

            busy=false;if(final.State=="ready"){ListPage();selectedId=cert.Id;selectedDocumentId=doc.Id;Preview(store.Document(doc.Id));}else ListPage();
        }
        catch(Exception ex){Busy(false,"Prêt");SetInputs(true);SetError(ex.Message);MessageBox.Show(ex.Message,"Enregistrement",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
    void SetInputs(bool enabled){foreach(var x in inputs.Values)x.IsEnabled=enabled;foreach(var c in children)foreach(var x in new[]{c.Nom,c.Prenom,c.Date,c.Lieu})x.IsEnabled=enabled;}
    async Task Generate(long documentId)
    {
        if(busy)return;Busy(true,"Préparation du modèle Word…");bool word=false,pdf=false;string error="";
        try
        {
            bool claimed=await Task.Run(()=>store.Claim(documentId));if(!claimed){Busy(false,"Ce document est déjà en cours de traitement.");return;}
            var d=await Task.Run(()=>store.DocumentData(documentId));var v=await Task.Run(()=>store.Document(documentId));
            string docx=store.Resolve(v.Docx),pdfPath=IOPath.ChangeExtension(docx,".pdf"),xps=v.Xps==null?IOPath.ChangeExtension(docx,".xps"):store.Resolve(v.Xps);
            Directory.CreateDirectory(IOPath.GetDirectoryName(docx)!);
            await Task.Run(()=>Documents.MakeDocx(Catalog.Get(d.Kind),d,d.Values.GetValueOrDefault("nieme_client",""),docx));word=true;
            WaitTitle.Text="Conversion du document en PDF…";
            await WordWorker.RenderAsync(docx,pdfPath,xps);pdf=true;
        }
        catch(Exception ex){error=ex.GetBaseException().Message;}
        try{await Task.Run(()=>store.Finish(documentId,word,pdf,error));}catch(Exception ex){error=error.Length==0?ex.Message:error+"; "+ex.Message;}
        Busy(false,pdf?"Word et PDF générés.":word?"Word conservé. PDF à reprendre.":"Génération échouée.");
        if(!pdf&&word)MessageBox.Show("Le Word a été généré et conservé.\n\nLe PDF n’a pas pu être créé. Vous pouvez réessayer depuis Dossiers.\n\n"+error,"PDF à reprendre",MessageBoxButton.OK,MessageBoxImage.Warning);
        else if(!word)MessageBox.Show("La génération a échoué.\n\n"+error,"Génération",MessageBoxButton.OK,MessageBoxImage.Error);
    }
    void Busy(bool value,string message)
    {
        busy=value;Status.Text=message;WaitTitle.Text=message;
        Sidebar.IsEnabled=PageHost.IsEnabled=!value;
        WaitLayer.Visibility=value?Visibility.Visible:Visibility.Collapsed;
        Activity.IsIndeterminate=value && SystemParameters.ClientAreaAnimation;
    }
    async Task<T> WorkAsync<T>(string label,Func<T> operation)
    {
        Busy(true,label);
        try{
            var work=Task.Run(operation);
            await Task.WhenAll(work,Task.Delay(700));
            return await work;
        }finally{Busy(false,"Prêt");}
    }
    void AnimatePage()
    {
        if(!SystemParameters.ClientAreaAnimation)return;
        var duration=TimeSpan.FromMilliseconds(180);
        var ease=new System.Windows.Media.Animation.QuadraticEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
        var slide=new TranslateTransform(); PageHost.RenderTransform=slide;
        slide.BeginAnimation(TranslateTransform.YProperty,new System.Windows.Media.Animation.DoubleAnimation(6,0,duration){EasingFunction=ease});
        PageHost.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.6,1,duration));
    }
    async void Logout_Click(object sender,RoutedEventArgs e)
    {
        if(busy||user==null || (dirty&&!PersistDraft()))return;
        draftTimer?.Stop();
        try {await WorkAsync("Fermeture de la session…",()=>{store.Logout();return true;});ShowLogin(false);Status.Text="Vous êtes déconnecté.";}
        catch(Exception ex){Status.Text=ex.Message;}
    }
    void Window_PreviewKeyDown(object sender,KeyEventArgs e)
    {
        if(!busy&&Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.S&&dirty){if(PersistDraft())Status.Text="Brouillon enregistré.";e.Handled=true;}
        if(!busy&&e.Key==Key.Escape&&dirty){if(PersistDraft())Status.Text="Brouillon conservé sur cet ordinateur.";}
    }
    void Dashboard()
    {
        EnsureUser();SetPage("Vue d’ensemble","L’activité de votre service · données de CERTIF sur cet ordinateur","Vue d’ensemble");
        var root=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};var body=new StackPanel();root.Content=body;
        var top=new DockPanel{LastChildFill=false,Margin=new Thickness(0,0,0,14)};DockPanel.SetDock(top,Dock.Top);var year=new ComboBox{Width=112,Height=40,ItemsSource=Enumerable.Range(0,8).Select(i=>(DateTime.Today.Year-i).ToString()).ToArray(),SelectedIndex=0,Margin=new Thickness(0,0,9,0)};DockPanel.SetDock(year,Dock.Left);top.Children.Add(year);top.Children.Add(Btn("Actualiser",(_,_)=>LoadDashboard(body,int.Parse((string)year.SelectedItem!)),true));var sample=Btn("Préparer les exemples fictifs",async(_,_)=>await SeedDemo());DockPanel.SetDock(sample,Dock.Right);top.Children.Add(sample);body.Children.Add(top);LoadDashboard(body,DateTime.Today.Year);PageHost.Content=root;
    }
    void LoadDashboard(Panel body,int year)
    {
        while(body.Children.Count>1)body.Children.RemoveAt(1);var stats=store.Stats(year);
        var cards=new UniformGrid{Columns=4,Margin=new Thickness(0,0,0,15)};
        AddMetric(cards,"Certificats créés",stats.Total.ToString(),"sur "+year);AddMetric(cards,"PDF disponibles",(stats.Total-stats.PdfMissing).ToString(),stats.PdfMissing+" à reprendre");AddMetric(cards,"Secrétaires actifs",stats.ActiveUsers.ToString(),"comptes nominatifs");AddMetric(cards,"Dossiers archivés",stats.Archived.ToString(),"conservés dans l’historique");body.Children.Add(cards);
        var graphPanel=new StackPanel();var chartHead=new DockPanel{LastChildFill=false,Margin=new Thickness(0,0,0,10)};chartHead.Children.Add(Txt("Production mensuelle",16,null,true));var count=Txt($"{stats.Total} document{(stats.Total==1?"":"s")} · {year}",11,"#6B7F90");DockPanel.SetDock(count,Dock.Right);chartHead.Children.Add(count);graphPanel.Children.Add(chartHead);var canvas=new Canvas{Height=220,Background=Brushes.Transparent,ClipToBounds=true};canvas.SizeChanged+=(_,_)=>DrawChart(canvas,stats);graphPanel.Children.Add(stats.Total==0 ? Empty("Aucun certificat pour cette année","Choisissez une autre année pour consulter sa production.") : canvas);body.Children.Add(Card(graphPanel));
        var types=Section("Répartition des certificats");var grid=new UniformGrid{Columns=3};foreach(var k in Catalog.Kinds){var num=Txt(stats.Types.GetValueOrDefault(k.Key).ToString(),24,"#087E8B",true);var panel=new StackPanel();panel.Children.Add(Txt(k.Label,12,"#6B7F90"));panel.Children.Add(num);var b=Card(panel,13);b.Margin=new Thickness(0,0,9,9);grid.Children.Add(b);}types.Children.Add(grid);var button=Btn("Consulter les dossiers",(_,_)=>ListPage(),true);button.HorizontalAlignment=HorizontalAlignment.Left;types.Children.Add(button);var typeCard=Card(types,18);typeCard.Margin=new Thickness(0,14,0,0);body.Children.Add(typeCard);
        var logs=store.Audits().Take(8).ToArray();var recent=Section("Dernières opérations");if(logs.Length==0)recent.Children.Add(Empty("Aucune opération à afficher","Les actions de l’équipe apparaîtront ici."));foreach(var a in logs){var line=new DockPanel{Margin=new Thickness(0,7,0,7)};line.Children.Add(Txt(a.At.Substring(0,Math.Min(16,a.At.Length)).Replace('T',' '),11,"#6B7F90"));var eventText=Txt(a.Actor+" · "+a.Action,12,null,true);DockPanel.SetDock(eventText,Dock.Right);line.Children.Add(eventText);recent.Children.Add(line);recent.Children.Add(new Border{Height=1,Background=B("#E9EEF1")});}var rc=Card(recent,18);rc.Margin=new Thickness(0,14,0,0);body.Children.Add(rc);
    }
    void AddMetric(Panel host,string title,string value,string foot)
    {
        var p=new StackPanel();p.Children.Add(Txt(title,11,"#6B7F90",true));var v=Txt(value,30,"#152B3D",true);v.Margin=new Thickness(0,8,0,3);p.Children.Add(v);p.Children.Add(Txt(foot,10,"#6B7F90"));var c=Card(p,17);c.Margin=new Thickness(0,0,9,0);host.Children.Add(c);
    }
    void DrawChart(Canvas canvas,Dashboard data)
    {
        canvas.Children.Clear();double w=canvas.ActualWidth,h=canvas.ActualHeight;if(w<50)return;double left=34,right=10,top=16,bottom=34,plot=h-top-bottom,step=(w-left-right)/12;int max=Math.Max(1,data.Monthly.Max());
        for(int i=0;i<12;i++){double barH=plot*data.Monthly[i]/max;var rect=new Rectangle{Width=step*.48,Height=Math.Max(3,barH),RadiusX=4,RadiusY=4,Fill=data.Monthly[i]>0?B("#16A6A0"):B("#E7EEF1")};Canvas.SetLeft(rect,left+i*step+step*.26);Canvas.SetTop(rect,top+plot-barH);canvas.Children.Add(rect);var label=Txt(new[]{"Jan","Fév","Mar","Avr","Mai","Juin","Juil","Août","Sep","Oct","Nov","Déc"}[i],10,"#6B7F90");label.Width=step;label.TextAlignment=TextAlignment.Center;Canvas.SetLeft(label,left+i*step);Canvas.SetTop(label,top+plot+8);canvas.Children.Add(label);if(data.Monthly[i]>0){var value=Txt(data.Monthly[i].ToString(),10,"#087E8B",true);Canvas.SetLeft(value,left+i*step+step*.26);Canvas.SetTop(value,Math.Max(0,top+plot-barH-18));canvas.Children.Add(value);}}
    }
    async Task SeedDemo()
    {
        if(MessageBox.Show("Créer six exemples avec des personnes fictives ? Ces fiches seront enregistrées dans la base MySQL locale de démonstration et pourront être archivées ensuite.","Exemples de démonstration",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        if(store.Search().Total>0){MessageBox.Show("Cette base contient déjà des dossiers. Les exemples restent disponibles après création manuelle.","Exemples",MessageBoxButton.OK,MessageBoxImage.Information);return;}
        string[] people={"KOUASSI","KOFFI","YAO","TRAORÉ","DIALLO","N’GUESSAN"};int index=0;
        try
        {
            foreach(var k in Catalog.Kinds){var d=new CertificateData{Kind=k.Key};foreach(var f in k.Fields)d.Values[f.Key]=f.Date?"12/03/1992":f.Key=="nom"?people[index]:f.Key=="prenom"?new[]{"Aminata","Jean","Aya","Mariam","Ibrahim","Estelle"}[index]:f.Key=="periode_residence"?"2004":f.Key.Contains("temoin")?"Témoin "+(f.Key.EndsWith("1")?"A":"B"):f.Key.Contains("pere")?"KOUASSI Moussa":f.Key.Contains("mere")?"KOUASSI Akissi":f.Key=="profession"?"Commerçante":f.Key=="domicile"?"Treichville, Abidjan":f.Key=="nationalite"?"Ivoirienne":f.Key=="motif"?"Démarche administrative":f.Key.Contains("lieu")?"Abidjan":$"{f.Label} démonstration";if(k.Children)d.Children.Add(new("KOUASSI","Aya","12/06/2014","Abidjan"));var cert=await WorkAsync($"Création de l’exemple {index+1} sur {people.Length}…",()=>store.Save(d));var doc=store.Versions(cert.Id).First();await Generate(doc.Id);index++;}
            MessageBox.Show("Les exemples ont été créés avec des données fictives. Vous pouvez maintenant parcourir les six certificats.","Démo prête",MessageBoxButton.OK,MessageBoxImage.Information);Dashboard();
        }catch(Exception ex){MessageBox.Show(ex.Message,"Démonstration",MessageBoxButton.OK,MessageBoxImage.Warning);Dashboard();}
    }
    void Team()
    {
        EnsureUser();SetPage("Équipe","Comptes nominatifs · désactivation avec révocation immédiate des sessions","Équipe");
        var root=new DockPanel();var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12)};actions.Children.Add(Btn("+ Ajouter un secrétaire",(_,_)=>CreateUser(),true));var grid=new DataGrid{AutoGenerateColumns=false,ItemsSource=store.Users(),SelectionMode=DataGridSelectionMode.Single};
        grid.Columns.Add(new DataGridTextColumn{Header="NOM COMPLET",Binding=new System.Windows.Data.Binding("Name"),MinWidth=165,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});grid.Columns.Add(new DataGridTextColumn{Header="IDENTIFIANT",Binding=new System.Windows.Data.Binding("Login"),Width=180});grid.Columns.Add(new DataGridTextColumn{Header="RÔLE",Binding=new System.Windows.Data.Binding("RoleLabel"),Width=170});grid.Columns.Add(new DataGridTextColumn{Header="ÉTAT",Binding=new System.Windows.Data.Binding("State"),Width=130});
        actions.Children.Add(Btn("Réinitialiser le mot de passe",(_,_)=>{if(grid.SelectedItem is User u)ResetUser(u);else MessageBox.Show("Sélectionnez un secrétaire.");}));
        actions.Children.Add(Btn("Activer / désactiver",(_,_)=>{if(grid.SelectedItem is User u&&u.Role=="secretary"){store.SetActive(u.Id,!u.Active);Team();}else MessageBox.Show("Sélectionnez un compte secrétaire.");}));
        DockPanel.SetDock(actions,Dock.Top);root.Children.Add(actions);root.Children.Add(Card(grid,0));PageHost.Content=root;
    }
    void CreateUser()
    {
        var f=UserDialog("Créer un compte secrétaire","Créer le compte",false);if(f==null)return;try{store.CreateSecretary(f.Value.Login,f.Value.Name,f.Value.Password);Team();Status.Text="Compte secrétaire créé.";}catch(Exception ex){MessageBox.Show(ex.Message,"Équipe",MessageBoxButton.OK,MessageBoxImage.Warning);}
    }
    void ResetUser(User u)
    {
        if(u.Role!="secretary"){MessageBox.Show("Sélectionnez un secrétaire.");return;}var p=PasswordDialog("Réinitialiser le mot de passe",true);if(p==null)return;try{store.ResetPassword(u.Id,p);MessageBox.Show("Mot de passe réinitialisé. Les autres sessions du compte ont été fermées.","Équipe",MessageBoxButton.OK,MessageBoxImage.Information);Team();}catch(Exception ex){MessageBox.Show(ex.Message,"Équipe");}
    }
    (string Login,string Name,string Password)? UserDialog(string title,string action,bool change)
    {
        var panel=new StackPanel{Width=390};panel.Children.Add(Txt(title,19,null,true));panel.Children.Add(Txt("L’identifiant est personnel et ne peut pas être partagé.",12,"#6B7F90"));var name=AddInput(panel,"Nom complet");var login=AddInput(panel,"Identifiant");var password=new PasswordBox{Height=43,Padding=new Thickness(11),Margin=new Thickness(0,0,0,11),ToolTip="4 caractères minimum"};panel.Children.Add(Txt("Mot de passe (4 caractères minimum)",12));panel.Children.Add(password);var error=Txt("",12,"#B42318");panel.Children.Add(error);var ok=Btn(action,(_,_)=>{},true);panel.Children.Add(ok);var w=new Window{Owner=this,Title=title,Content=Card(panel),SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};(string,string,string)? result=null;ok.Click+=(_,_)=>{if(password.Password.Length<Passwords.MinimumLength){error.Text="Utilisez 4 caractères minimum.";return;}if(name.Text.Length==0||login.Text.Length==0){error.Text="Saisissez le nom et l’identifiant.";return;}result=(login.Text,name.Text,password.Password);w.DialogResult=true;w.Close();};w.ShowDialog();return result;
    }
    string? PasswordDialog(string title,bool reset)
    {
        var p=new StackPanel{Width=350};p.Children.Add(Txt(title,18,null,true));var pass=new PasswordBox{Height=44,Padding=new Thickness(11),Margin=new Thickness(0,14,0,9),ToolTip="4 caractères minimum"};p.Children.Add(Txt("Nouveau mot de passe (4 caractères minimum)",12));p.Children.Add(pass);var error=Txt("",12,"#B42318");p.Children.Add(error);var ok=Btn("Confirmer",(_,_)=>{},true);p.Children.Add(ok);var w=new Window{Owner=this,Title=title,Content=Card(p),SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize};string? result=null;ok.Click+=(_,_)=>{if(pass.Password.Length<Passwords.MinimumLength){error.Text="4 caractères minimum.";return;}result=pass.Password;w.DialogResult=true;w.Close();};w.ShowDialog();return result;
    }
    void AuditPage()
    {
        EnsureUser();SetPage("Journal des actions","Historique des opérations · filtre par agent, action ou dossier","Journal");
        var root=new DockPanel();var top=new DockPanel{LastChildFill=false,Margin=new Thickness(0,0,0,12)};var input=new TextBox{Width=290,Height=41,Text="",ToolTip="Nom, action ou numéro de dossier"};DockPanel.SetDock(input,Dock.Left);top.Children.Add(SearchField(input,"Agent, action ou dossier"));top.Children.Add(Btn("Filtrer",(_,_)=>{auditPage=0;FillAudit(input.Text,root);},true));DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);FillAudit("",root);PageHost.Content=root;
    }
    void FillAudit(string text,DockPanel root)
    {
        root.Children.RemoveRange(1,Math.Max(0,root.Children.Count-1));var list=store.Audits(text,auditPage);var grid=new DataGrid{AutoGenerateColumns=false,ItemsSource=list,MinHeight=300};
        grid.Columns.Add(new DataGridTextColumn{Header="DATE / HEURE",Binding=new System.Windows.Data.Binding("AtForDisplay"),Width=170});grid.Columns.Add(new DataGridTextColumn{Header="UTILISATEUR",Binding=new System.Windows.Data.Binding("Actor"),Width=230});grid.Columns.Add(new DataGridTextColumn{Header="OPÉRATION",Binding=new System.Windows.Data.Binding("Action"),MinWidth=165,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});grid.Columns.Add(new DataGridTextColumn{Header="DOSSIER",Binding=new System.Windows.Data.Binding("CertificateId"),Width=130});grid.MouseDoubleClick+=(_,_)=>{if(grid.SelectedItem is Audit a)AuditDetails(a);};var table=Card(grid,0);var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,8,0,0)};foot.Children.Add(Btn("‹ Précédent",(_,_)=>{auditPage=Math.Max(0,auditPage-1);FillAudit(text,root);}));foot.Children.Add(Btn("Suivant ›",(_,_)=>{if(list.Count==50)auditPage++;FillAudit(text,root);}));DockPanel.SetDock(foot,Dock.Bottom);root.Children.Add(foot);root.Children.Add(table);
    }
    void AuditDetails(Audit a)
    {
        var p=new StackPanel{Width=620};p.Children.Add(Txt(a.Action,20,null,true));p.Children.Add(Txt(a.Actor+" · "+a.At,12,"#6B7F90"));var details=new TextBox{Text=JsonSerializer.Serialize(JsonDocument.Parse(a.Details).RootElement,new JsonSerializerOptions{WriteIndented=true}),IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=410,FontFamily=new FontFamily("Consolas"),FontSize=12,Margin=new Thickness(0,16,0,0)};p.Children.Add(details);var w=new Window{Owner=this,Title="Détail de l’opération",Content=Card(p),Width=690,Height=570,WindowStartupLocation=WindowStartupLocation.CenterOwner};w.ShowDialog();
    }
    void Settings()
    {
        EnsureUser();SetPage("Paramètres","Sécurité, documents et sauvegarde de cet espace de démonstration","Paramètres");
        var stack=new StackPanel();var account=new StackPanel();account.Children.Add(Txt("Votre compte",17,null,true));account.Children.Add(Txt(user!.Name+"  ·  "+user.Login+"  ·  "+user.RoleLabel,12,"#6B7F90"));account.Children.Add(Btn("Changer mon mot de passe",(_,_)=>ChangeMyPassword()));stack.Children.Add(Card(account));stack.Children.Add(new Border{Height=12,Background=Brushes.Transparent});
        var files=new StackPanel();files.Children.Add(Txt("Documents générés",17,null,true));files.Children.Add(Txt(store.Documents,11,"#6B7F90"));var open=Btn("Ouvrir le dossier de documents",(_,_)=>Process.Start(new ProcessStartInfo(store.Documents){UseShellExecute=true}));files.Children.Add(open);files.Children.Add(Btn("Exporter une sauvegarde",(_,_)=>MakeBackup(),true));files.Children.Add(Btn("Restaurer dans un nouvel espace",(_,_)=>RestoreBackup()));stack.Children.Add(Card(files));
        PageHost.Content=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=stack};
    }
    void ChangeMyPassword()
    {
        var panel=new StackPanel{Width=370};panel.Children.Add(Txt("Changer le mot de passe",18,null,true));var current=new PasswordBox{Height=42,Padding=new Thickness(10),Margin=new Thickness(0,12,0,9)};var next=new PasswordBox{Height=42,Padding=new Thickness(10),Margin=new Thickness(0,0,0,9),ToolTip="4 caractères minimum"};var confirm=new PasswordBox{Height=42,Padding=new Thickness(10),Margin=new Thickness(0,0,0,10)};panel.Children.Add(Txt("Mot de passe actuel",12));panel.Children.Add(current);panel.Children.Add(Txt("Nouveau mot de passe (4 caractères minimum)",12));panel.Children.Add(next);panel.Children.Add(Txt("Confirmer le nouveau mot de passe",12));panel.Children.Add(confirm);var err=Txt("",12,"#B42318");panel.Children.Add(err);var ok=Btn("Enregistrer",(_,_)=>{},true);panel.Children.Add(ok);var w=new Window{Owner=this,Title="Sécurité",Content=Card(panel),SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterOwner};ok.Click+=(_,_)=>{try{if(next.Password!=confirm.Password)throw new InvalidOperationException("Les mots de passe ne correspondent pas.");var newCode=store.ChangePassword(current.Password,next.Password);w.DialogResult=true;ShowIssuedCode(newCode);}catch(Exception ex){err.Text=ex.Message;}};w.ShowDialog();
    }
    async void MakeBackup()
    {
        var dialog=new SaveFileDialog{FileName="CERTIF-Sauvegarde-"+DateTime.Today.ToString("yyyy-MM-dd")+".zip",Filter="Sauvegarde CERTIF (*.zip)|*.zip"};if(dialog.ShowDialog(this)!=true)return;try{var file=dialog.FileName;await WorkAsync("Sauvegarde des dossiers et documents…",()=>store.Backup(file));MessageBox.Show("La base MySQL et les documents ont été sauvegardés.","Sauvegarde",MessageBoxButton.OK,MessageBoxImage.Information);}catch(Exception ex){MessageBox.Show(ex.Message,"Sauvegarde",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
    async void RestoreBackup()
    {
        var open=new OpenFileDialog{Filter="Sauvegarde CERTIF (*.zip)|*.zip"};if(open.ShowDialog(this)!=true)return;
        try
        {
            var folder=new OpenFolderDialog{Title="Choisir où restaurer la sauvegarde",Multiselect=false};if(folder.ShowDialog(this)!=true)return;string target=IOPath.Combine(folder.FolderName,"CERTIF-restauree-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            var file=open.FileName;await WorkAsync("Restauration dans un nouvel espace…",()=>{Store.Restore(file,target);return true;});Directory.CreateDirectory(App.DefaultRoot);File.WriteAllText(IOPath.Combine(App.DefaultRoot,"active-data.txt"),target);
            if(MessageBox.Show("La sauvegarde est restaurée et vérifiée. Redémarrer CERTIF sur cette copie ?","Restauration terminée",MessageBoxButton.YesNo,MessageBoxImage.Information)==MessageBoxResult.Yes){var p=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true};p.ArgumentList.Add("--data");p.ArgumentList.Add(target);Process.Start(p);Close();}
        }catch(Exception ex){MessageBox.Show(ex.Message,"Restauration",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
    protected override void OnClosing(CancelEventArgs e){if(busy){e.Cancel=true;return;}if(dirty&&MessageBox.Show("Un brouillon est ouvert. Quitter l’application ? Le brouillon sera conservé.","Quitter CERTIF",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes){e.Cancel=true;return;}if(dirty&&!PersistDraft()){e.Cancel=true;return;}base.OnClosing(e);}
}
