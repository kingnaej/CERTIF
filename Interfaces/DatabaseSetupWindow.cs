using Certif.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Certif.Desktop;

sealed class DatabaseSetupWindow : Window
{
    readonly TextBox host=Field("127.0.0.1"), port=Field("3306"), database=Field("certif_demo"), user=Field("root");
    readonly PasswordBox password=new(){Height=38,Padding=new Thickness(10),FontSize=14};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DarkSlateGray,Margin=new Thickness(0,8,0,0)};
    public DatabaseSetupWindow()
    {
        Title="Connexion à MySQL · CERTIF";Width=520;SizeToContent=SizeToContent.Height;WindowStartupLocation=WindowStartupLocation.CenterScreen;ResizeMode=ResizeMode.NoResize;Background=Brushes.White;
        var panel=new StackPanel{Margin=new Thickness(30)};panel.Children.Add(new TextBlock{Text="Connecter CERTIF à MySQL",FontSize=24,FontWeight=FontWeights.SemiBold,Foreground=Brushes.DarkSlateGray});panel.Children.Add(new TextBlock{Text="Saisissez les accès de votre serveur MySQL/MariaDB XAMPP. La base doit déjà exister et le mot de passe sera protégé dans votre profil Windows.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,20),Foreground=Brushes.DimGray});
        Add(panel,"Serveur",host);Add(panel,"Port",port);Add(panel,"Nom de la base",database);Add(panel,"Utilisateur MySQL",user);Add(panel,"Mot de passe MySQL",password);
        var btn=new Button{Content="Tester et connecter",Height=44,Margin=new Thickness(0,20,0,0),Background=Brushes.Teal,Foreground=Brushes.White,FontWeight=FontWeights.SemiBold};btn.Click+=Connect;panel.Children.Add(btn);panel.Children.Add(status);Content=panel;
    }
    static TextBox Field(string value)=>new(){Text=value,Height=38,Padding=new Thickness(10),FontSize=14};
    static void Add(Panel p,string label,Control control){p.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,7,0,4),FontWeight=FontWeights.SemiBold});p.Children.Add(control);}
    async void Connect(object sender,RoutedEventArgs e)
    {
        try{if(!uint.TryParse(port.Text,out var p)||p==0)throw new InvalidOperationException("Le port doit être un nombre valide.");var profile=new DatabaseProfile(host.Text.Trim(),p,database.Text.Trim(),user.Text.Trim(),password.Password);IsEnabled=false;status.Text="Vérification de la connexion…";await Task.WhenAll(Task.Run(()=>DatabaseSettings.Configure(profile)),Task.Delay(700));_ = new Store(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CommuneTreichville","CERTIF-4"));DialogResult=true;}
        catch(Exception ex){IsEnabled=true;status.Text="Connexion impossible : "+ex.Message+"\nVérifiez que MySQL est démarré dans XAMPP Control Panel.";}
    }
}
