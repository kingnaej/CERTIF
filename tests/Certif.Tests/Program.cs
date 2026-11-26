using Certif.Core;
using System.IO.Compression;
using System.Xml.Linq;

var cs=Environment.GetEnvironmentVariable("CERTIF_TEST_MYSQL");if(string.IsNullOrWhiteSpace(cs)){Console.WriteLine("IGNORÉ — définir CERTIF_TEST_MYSQL vers une base MariaDB/MySQL de test vide.");return;}
DatabaseSettings.UseConnectionString(cs);
var keepRoot=args.Length>0;var root=keepRoot?Path.GetFullPath(args[0]):Path.Combine(Path.GetTempPath(),"certif-tests-"+Guid.NewGuid().ToString("N"));
var assertions=0;
void Check(bool condition,string message){if(!condition)throw new Exception(message);assertions++;}
string Sample(string key,Field f)=>key switch{"date_fin_validite"=>"30/06/2027","date_mariage"=>"10/02/2010","jour_deces"=>"04/01/2022",_ when f.Date=>"12/03/1992","nom"=>"KOUASSI","prenom"=>"Aminata","date_naissance"=>"12/03/1992","lieu_naissance"=>"Abidjan","profession"=>"Commerçante","domicile"=>"Treichville, Abidjan","nationalite"=>"Ivoirienne","periode_residence"=>"2004","motif"=>"Démarche administrative","nom_prenom_pere"=>"KOUASSI Moussa","nom_prenom_mere"=>"KOUASSI Akissi","nom_prenom_temoin_1"=>"Témoin Alpha","nom_prenom_temoin_2"=>"Témoin Bêta","lieu_mariage"=>"Abidjan","lieu_deces"=>"Abidjan",_=>f.Label+" exemple"};
try
{
    Store.InitializeEmptyDatabase(cs);Directory.CreateDirectory(root);var store=new Store(root);Check(store.NeedsSetup(),"initialisation admin requise");store.Setup("admin.demo","Administrateur Démo","Ab12");var admin=store.Login("admin.demo","Ab12");Check(admin.Admin,"connexion admin");
    Check(Passwords.Verify("Ab12",Passwords.Hash("Ab12")),"hachage mot de passe");Check(!Passwords.Verify("faux",Passwords.Hash("Ab12")),"refus mauvais mot de passe");
    try{store.Setup("autre.admin","Autre","Long-Mot-De-Passe-2026");throw new Exception("second bootstrap accepté");}catch(InvalidOperationException){assertions++;}
    long sec=store.CreateSecretary("agent.demo","Agent de démonstration","Secretaire-Securisee-2026");Check(store.Users().Count==2,"gestion utilisateurs");store.Logout();var secretary=store.Login("agent.demo","Secretaire-Securisee-2026");Check(!secretary.Admin,"rôle secrétaire");
    try{store.CreateSecretary("agent.deux","Deuxième","Long-Mot-De-Passe-2026");throw new Exception("droits admin attribués au secrétaire");}catch(UnauthorizedAccessException){assertions++;}
    foreach(var kind in Catalog.Kinds)
    {
        var data=new CertificateData{Kind=kind.Key};foreach(var f in kind.Fields)data.Values[f.Key]=Sample(f.Key,f);
        if(kind.Children)data.Children=[new("KOUASSI","Aya","12/06/2014","Abidjan"),new("KOUASSI","Ibrahim","09/09/2017","Treichville")];
        Check(Catalog.Validate(data).Count==0,$"validation {kind.Key}");var rel=store.Save(data);if(kind.Children)Check(rel.Data.Children.Count==2,"enfants relationnels "+kind.Key);var doc=store.Versions(rel.Id).Single();var output=store.Resolve(doc.Docx);Documents.MakeDocx(Catalog.Get(kind.Key),store.DocumentData(doc.Id),rel.Number.Split('/')[0],output);Check(File.Exists(output),"création Word "+kind.Key);
        using var z=ZipFile.OpenRead(output);var xml=z.Entries.Where(x=>x.FullName.StartsWith("word/")&&x.FullName.EndsWith(".xml")).Select(x=>{using var s=x.Open();return XDocument.Load(s);}).ToArray();var content=string.Concat(xml.SelectMany(x=>x.Descendants().Where(e=>e.Name.LocalName=="t").Select(e=>e.Value)));Check(!System.Text.RegularExpressions.Regex.IsMatch(content,@"\{[^{}]+\}"),"balise résiduelle "+kind.Key);if(kind.Children){Check(content.Contains("Aya")&&content.Contains("Ibrahim"),"enfants répétés "+kind.Key);Check(content.Contains("KOUASSI Aya née le 12/06/2014 à Abidjan")&&content.Contains("KOUASSI Ibrahim née le 09/09/2017 à Treichville"),"espaces et contenu des enfants "+kind.Key);}if(kind.Key is "residence" or "non_remariage")Check(content.Contains("KOUASSI Aminata"),"séparation nom/prénoms "+kind.Key);
    }
    store.Logout();store.Login("admin.demo","Ab12");
    var res=store.Search(kind:"residence");Check(res.Total==1,"recherche catégorie");var first=res.Items[0];Check(first.Number.EndsWith(DateTime.Today.Year.ToString()),"numérotation annuelle");
    var edit=first.Data;edit.Values["motif"]="Modification contrôlée";store.Save(edit,first.Id,first.Version);
    try{store.Save(first.Data,first.Id,first.Version);throw new Exception("conflit de version non détecté");}catch(InvalidOperationException e)when(e.Message.Contains("modifié")){assertions++;}
    store.Draft(new CertificateData{Kind="residence",Values=new(){{"nom","Brouillon"}}});Check(store.Draft("residence")?.Values["nom"]=="Brouillon","sauvegarde brouillon");
    var stats=store.Stats(DateTime.Today.Year);Check(stats.Total==6,"statistiques 6 types");Check(store.Audits().Count>5,"audit métier");
    try{using var c=new MySqlConnector.MySqlConnection(DatabaseSettings.ConnectionString);c.Open();using var q=c.CreateCommand();q.CommandText="UPDATE audit SET action='altérée'";q.ExecuteNonQuery();throw new Exception("journal modifiable");}catch(MySqlConnector.MySqlException){assertions++;}
    var tooMany = new CertificateData { Kind="entretien", Children=Enumerable.Repeat(new Child("N","P","01/01/2020","A"),8).ToList() };
    Check(Catalog.Validate(tooMany).ContainsKey("children"),"limite applicative de sept enfants");
    try { store.ChangePassword("Ab12","abc"); throw new Exception("mot de passe trop court accepté"); } catch(InvalidOperationException){assertions++;}
    store.ChangePassword("Ab12","Cd34");var recovery = store.ChangePassword("Cd34","Ab12");
    Check(recovery.Length==32 && store.EnrollRecoveryCode()==null,"remise du code une seule fois");
    var replacement=store.EnrollRecoveryCode(true)!;
    try { store.RecoverPassword("admin.demo",recovery,"5678"); throw new Exception("ancien code accepté"); } catch(UnauthorizedAccessException){assertions++;}
    replacement=store.ChangePassword("Ab12","Cd34");
    try { store.VerifyRecoveryCode("admin.demo",recovery); throw new Exception("vérification avec ancien code"); } catch(UnauthorizedAccessException){assertions++;}
    store.VerifyRecoveryCode("admin.demo",replacement);
    try { store.RecoverPassword("admin.demo",replacement,"123"); throw new Exception("réinitialisation à trois caractères"); } catch(InvalidOperationException){assertions++;}
    var renewed=store.RecoverPassword("admin.demo",replacement,"5678");
    store.VerifyRecoveryCode("admin.demo",renewed);
    Check(renewed!=replacement,"nouveau code après récupération");
    try { store.Current(); throw new Exception("session encore valide"); } catch(UnauthorizedAccessException){assertions++;}
    try { store.RecoverPassword("admin.demo",replacement,"Ab12"); throw new Exception("code réutilisé"); } catch(UnauthorizedAccessException){assertions++;}
    try { store.Login("admin.demo","Cd34"); throw new Exception("ancien mot de passe accepté"); } catch(UnauthorizedAccessException){assertions++;}
    store.Login("admin.demo","5678");store.ChangePassword("5678","Ab12");
    var generated=store.Versions(first.Id).First();
    Check(store.Claim(generated.Id),"prise en charge du document");
    store.Finish(generated.Id,true,true,"");
    Check(store.Document(generated.Id).Xps==Path.ChangeExtension(generated.Docx,".xps") && store.Get(first.Id).State=="ready","aperçu XPS et état");
    store.SetActive(sec,false);try{store.Login("agent.demo","Secretaire-Securisee-2026");throw new Exception("compte désactivé connecté");}catch(UnauthorizedAccessException){assertions++;}
    string backup=Path.Combine(Path.GetTempPath(),"certif-test-"+Guid.NewGuid().ToString("N")+".zip");store.Backup(backup);string restored=Path.Combine(Path.GetTempPath(),"certif-restored-"+Guid.NewGuid().ToString("N"));Store.Restore(backup,restored);Check(DatabaseSettings.Load(Path.Combine(restored,"database.json")),"profil DB restauré");var copy=new Store(restored);Check(copy.NeedsSetup()==false,"restauration admin");copy.Login("admin.demo","Ab12");Check(copy.Search().Total==6,"restauration des six dossiers");copy.Logout();File.Delete(backup);Directory.Delete(restored,true);
    Console.WriteLine($"OK — {assertions} contrôles ; six DOCX, sécurité, journal, conflits, brouillon, recherche et sauvegarde.");
}
finally{if(!keepRoot&&Directory.Exists(root))Directory.Delete(root,true);}
