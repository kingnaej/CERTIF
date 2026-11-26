using System.Windows;
using System.Diagnostics;
using Certif.Core;
using System.IO;
namespace Certif.Desktop;
public partial class App:Application
{
    public static string DefaultRoot=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CommuneTreichville","CERTIF-4");
    public static string DataRoot=DefaultRoot;
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var a=e.Args;
            if(a.Length>0&&a[0]=="--render"){int code=WordWorker.Run(a.Skip(1).ToArray());Shutdown(code);return;}
            if(a.Length>1&&a[0]=="--data")DataRoot=Path.GetFullPath(a[1]);
            else{string pointer=Path.Combine(DefaultRoot,"active-data.txt");if(File.Exists(pointer)){var p=File.ReadAllText(pointer).Trim();if(Directory.Exists(p))DataRoot=p;}}
            string dbConfig=Path.Combine(DataRoot,"database.json");if(!DatabaseSettings.Load(dbConfig)&&!DatabaseSettings.Load()){var setup=new DatabaseSetupWindow();if(setup.ShowDialog()!=true){Shutdown(0);return;}}
            MainWindow=new MainWindow();MainWindow.Show();
        }
        catch(Exception ex){MessageBox.Show("CERTIF n’a pas pu démarrer.\n\n"+ex.Message,"CERTIF",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(1);}
    }
}
