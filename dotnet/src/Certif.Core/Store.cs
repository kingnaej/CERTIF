using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO.Compression;
namespace Certif.Core;

public sealed class Store
{
    public string Root {get;}
    public string DatabasePath=>Path.Combine(Root,"certif.db");
    public string Documents=>Path.Combine(Root,"documents");
    public string? Token{get;private set;}
    static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    public Store(string root){Root=Path.GetFullPath(root);Directory.CreateDirectory(Root);Directory.CreateDirectory(Documents);using var c=Open();Execute(c,null,Schema);}
    SqliteConnection Open(){var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=DatabasePath,ForeignKeys=true,DefaultTimeout=15,Pooling=false}.ToString());c.Open();return c;}
    static SqliteCommand Cmd(SqliteConnection c,SqliteTransaction? tx,string sql,params object?[] args){var q=c.CreateCommand();q.Transaction=tx;q.CommandText=sql;for(int i=0;i<args.Length;i++)q.Parameters.AddWithValue("@p"+i,args[i]??DBNull.Value);return q;}
    static int Execute(SqliteConnection c,SqliteTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteNonQuery();}
    static object? Scalar(SqliteConnection c,SqliteTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteScalar();}
    static string Now=>DateTime.UtcNow.ToString("O");
    static string TokenHash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    static User ReadUser(SqliteDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt64(4)==1);
    User Require(SqliteConnection c,SqliteTransaction? tx,bool admin=false)
    {
        using var q=Cmd(c,tx,"SELECT u.id,u.login,u.name,u.role,u.active FROM sessions s JOIN users u ON u.id=s.user_id WHERE s.token=@p0 AND s.expires>@p1 AND u.active=1",TokenHash(Token??""),Now);using var r=q.ExecuteReader();
        if(!r.Read())throw new UnauthorizedAccessException("Votre session a expiré ou a été désactivée. Reconnectez-vous.");var user=ReadUser(r);if(admin&&!user.Admin)throw new UnauthorizedAccessException("Cette action est réservée à l’administrateur.");return user;
    }
    static void Log(SqliteConnection c,SqliteTransaction tx,User u,string action,long? id=null,object? details=null)=>Execute(c,tx,"INSERT INTO audit(at,actor,action,certificate_id,details) VALUES(@p0,@p1,@p2,@p3,@p4)",Now,u.Name+" ("+u.Login+")",action,id,JsonSerializer.Serialize(details??new{},Json));
    public bool NeedsSetup(){using var c=Open();return Convert.ToInt64(Scalar(c,null,"SELECT COUNT(*) FROM users"))==0;}
    public User Current(){using var c=Open();return Require(c,null);}
    public void Setup(string login,string name,string password)
    {
        Passwords.Validate(login,name,password);var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();
        if(Convert.ToInt64(Scalar(c,t,"SELECT COUNT(*) FROM users"))!=0)throw new InvalidOperationException("L’administrateur est déjà configuré.");
        Execute(c,t,"INSERT INTO users(login,name,password,role) VALUES(@p0,@p1,@p2,'admin')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT last_insert_rowid()"));Log(c,t,new(id,login,name,"admin",true),"Création de l’administrateur");t.Commit();
    }
    public User Login(string login,string password)
    {
        using var c=Open();using var t=c.BeginTransaction();User? user=null;string hash="",locked="";int failures=0;
        using(var q=Cmd(c,t,"SELECT id,login,name,role,active,password,failures,locked FROM users WHERE login=@p0",login.Trim().ToLowerInvariant()))using(var r=q.ExecuteReader()){if(r.Read()){user=ReadUser(r);hash=r.GetString(5);failures=r.GetInt32(6);locked=r.GetString(7);}}
        bool allowed=user is {Active:true}&&(locked==""||string.CompareOrdinal(locked,Now)<=0);
        if(!allowed||!Passwords.Verify(password,hash)){if(allowed){failures++;Execute(c,t,"UPDATE users SET failures=@p0,locked=@p1 WHERE id=@p2",failures,failures>=5?DateTime.UtcNow.AddMinutes(5).ToString("O"):"",user!.Id);Log(c,t,user!,"Échec de connexion");}t.Commit();throw new UnauthorizedAccessException("Identifiants incorrects, compte désactivé ou temporairement verrouillé.");}
        var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));Execute(c,t,"INSERT INTO sessions(token,user_id,expires) VALUES(@p0,@p1,@p2)",TokenHash(token),user!.Id,DateTime.UtcNow.AddHours(8).ToString("O"));Execute(c,t,"UPDATE users SET failures=0,locked='' WHERE id=@p0",user.Id);Log(c,t,user,"Connexion");t.Commit();Token=token;return user;
    }
    public void Logout(){using var c=Open();Execute(c,null,"DELETE FROM sessions WHERE token=@p0",TokenHash(Token??""));Token=null;}
    public List<User> Users(){using var c=Open();Require(c,null,true);using var q=Cmd(c,null,"SELECT id,login,name,role,active FROM users ORDER BY active DESC,name");using var r=q.ExecuteReader();var result=new List<User>();while(r.Read())result.Add(ReadUser(r));return result;}
    public long CreateSecretary(string login,string name,string password)
    {
        Passwords.Validate(login,name,password);var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();var actor=Require(c,t,true);
        if(Scalar(c,t,"SELECT id FROM users WHERE login=@p0",login.ToLowerInvariant())!=null)throw new InvalidOperationException("Cet identifiant existe déjà.");
        Execute(c,t,"INSERT INTO users(login,name,password,role) VALUES(@p0,@p1,@p2,'secretary')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT last_insert_rowid()"));Log(c,t,actor,"Création d’un secrétaire",null,new{login,name});t.Commit();return id;
    }
    public void SetActive(long id,bool active){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET active=@p0,failures=0,locked='' WHERE id=@p1 AND role='secretary'",active?1:0,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0",id);Log(c,t,u,active?"Réactivation du compte":"Désactivation du compte",null,new{id});t.Commit();}
    public void ResetPassword(long id,string password){if(password.Length<12)throw new InvalidOperationException("12 caractères minimum.");var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET password=@p0,failures=0,locked='' WHERE id=@p1 AND role='secretary'",hash,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0",id);Log(c,t,u,"Réinitialisation du mot de passe",null,new{id});t.Commit();}
    public void ChangePassword(string old,string password){if(password.Length<12)throw new InvalidOperationException("12 caractères minimum.");using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);if(!Passwords.Verify(old,(string)Scalar(c,t,"SELECT password FROM users WHERE id=@p0",u.Id)!))throw new InvalidOperationException("Mot de passe actuel incorrect.");Execute(c,t,"UPDATE users SET password=@p0 WHERE id=@p1",Passwords.Hash(password),u.Id);Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0 AND token<>@p1",u.Id,TokenHash(Token!));Log(c,t,u,"Changement du mot de passe");t.Commit();}
    const string SelectCert="SELECT c.id,c.kind,c.name,c.number,c.version,c.state,c.created,c.updated,u.name,c.data FROM certificates c JOIN users u ON u.id=c.created_by ";
    static Certificate ReadCert(SqliteDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetString(5),r.GetString(6),r.GetString(7),r.GetString(8),r.GetString(9));
    public Certificate Get(long id){using var c=Open();Require(c,null);return Get(c,null,id);}
    static Certificate Get(SqliteConnection c,SqliteTransaction? t,long id){using var q=Cmd(c,t,SelectCert+"WHERE c.id=@p0",id);using var r=q.ExecuteReader();if(!r.Read())throw new InvalidOperationException("Dossier introuvable.");return ReadCert(r);}
    public (List<Certificate> Items,int Total) Search(string text="",string kind="",int page=0,bool archived=false)
    {
        using var c=Open();Require(c,null);string filter="WHERE (c.name LIKE @p0 ESCAPE '\\' OR c.number LIKE @p0 ESCAPE '\\' OR CAST(c.id AS TEXT)=@p3) AND (@p1='' OR c.kind=@p1) AND ((c.state='archived')=@p2) ";
        string term="%"+text.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";object?[] args=[term,kind,archived?1:0,text,Math.Max(0,page)*25];
        int count=Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM certificates c "+filter,args));using var q=Cmd(c,null,SelectCert+filter+"ORDER BY c.id DESC LIMIT 25 OFFSET @p4",args);using var r=q.ExecuteReader();var rows=new List<Certificate>();while(r.Read())rows.Add(ReadCert(r));return(rows,count);
    }
    public Certificate Save(CertificateData input,long? id=null,int expectedVersion=0)
    {
        var errors=Catalog.Validate(input);if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors.Values));
        var data=JsonSerializer.Deserialize<CertificateData>(JsonSerializer.Serialize(input))!;
        using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);string now=Now;Certificate? before=null;int version=1;string number;
        if(id!=null){before=Get(c,t,id.Value);if(before.State=="archived")throw new InvalidOperationException("Ce dossier est archivé.");if(before.Version!=expectedVersion)throw new InvalidOperationException("Ce dossier a été modifié. Rechargez-le pour éviter d’écraser les changements.");if(before.Kind!=data.Kind)throw new InvalidOperationException("Le type de certificat ne peut pas changer.");version=before.Version+1;number=before.Number;foreach(var key in new[]{"nieme_client","annee"})if(before.Data.Values.TryGetValue(key,out var v))data.Values[key]=v;}
        else {var year=DateTime.Today.Year.ToString();string sequence=data.Kind+"_"+year;Execute(c,t,"INSERT INTO sequences(key,value) VALUES(@p0,1) ON CONFLICT(key) DO UPDATE SET value=value+1",sequence);var n=Convert.ToInt32(Scalar(c,t,"SELECT value FROM sequences WHERE key=@p0",sequence));number=data.Kind=="residence"?$"{n}/{year}":$"{data.Kind.ToUpperInvariant()}-{year}-{n:0000}";data.Values["nieme_client"]=n.ToString();data.Values["annee"]=year;}
        data.Values["date_emission"]=DateTime.Today.ToString("dd/MM/yyyy");string json=JsonSerializer.Serialize(data);
        if(id==null){Execute(c,t,"INSERT INTO certificates(kind,name,number,version,state,created,updated,created_by,data) VALUES(@p0,@p1,@p2,1,'pending',@p3,@p3,@p4,@p5)",data.Kind,data.Name.Trim(),number,now,u.Id,json);id=Convert.ToInt64(Scalar(c,t,"SELECT last_insert_rowid()"));}
        else Execute(c,t,"UPDATE certificates SET name=@p0,version=@p1,state='pending',updated=@p2,data=@p3 WHERE id=@p4",data.Name.Trim(),version,now,json,id);
        string rel=Path.Combine("documents",id.Value.ToString(),$"v{version}_{Guid.NewGuid():N}.docx"),xps=Path.ChangeExtension(rel,".xps");
        Execute(c,t,"INSERT INTO documents(certificate_id,version,docx,xps,state,created,data) VALUES(@p0,@p1,@p2,@p3,'pending',@p4,@p5)",id,version,rel,xps,now,json);
        Log(c,t,u,before==null?"Création du certificat":"Modification du certificat",id,new{before=before?.Data,after=data,version});Execute(c,t,"DELETE FROM drafts WHERE user_id=@p0 AND kind=@p1",u.Id,data.Kind);t.Commit();return Get(id.Value);
    }
    static DocumentVersion ReadDocument(SqliteDataReader r)=>new(r.GetInt64(0),r.GetInt64(1),r.GetInt32(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.IsDBNull(5)?null:r.GetString(5),r.GetString(6),r.GetString(7),r.GetString(8));
    public List<DocumentVersion> Versions(long id){using var c=Open();Require(c,null);using var q=Cmd(c,null,"SELECT id,certificate_id,version,docx,pdf,xps,state,error,created FROM documents WHERE certificate_id=@p0 ORDER BY version DESC",id);using var r=q.ExecuteReader();var result=new List<DocumentVersion>();while(r.Read())result.Add(ReadDocument(r));return result;}
    public DocumentVersion Document(long id){using var c=Open();Require(c,null);using var q=Cmd(c,null,"SELECT id,certificate_id,version,docx,pdf,xps,state,error,created FROM documents WHERE id=@p0",id);using var r=q.ExecuteReader();if(!r.Read())throw new InvalidOperationException("Génération introuvable.");return ReadDocument(r);}
    public CertificateData DocumentData(long documentId){using var c=Open();Require(c,null);return JsonSerializer.Deserialize<CertificateData>((string)Scalar(c,null,"SELECT data FROM documents WHERE id=@p0",documentId)!)!;}
    public bool Claim(long documentId){using var c=Open();using var t=c.BeginTransaction();Require(c,t);var changed=Execute(c,t,"UPDATE documents SET state='running',error='' WHERE id=@p0 AND state IN ('pending','failed','partial')",documentId);t.Commit();return changed==1;}
    public void Finish(long documentId,bool word,bool pdf,string error)
    {
        using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);long cert=Convert.ToInt64(Scalar(c,t,"SELECT certificate_id FROM documents WHERE id=@p0",documentId));string doc=(string)Scalar(c,t,"SELECT docx FROM documents WHERE id=@p0",documentId)!;string xps=(string)Scalar(c,t,"SELECT xps FROM documents WHERE id=@p0",documentId)!;
        string state=pdf?"ready":word?"partial":"failed";Execute(c,t,"UPDATE documents SET state=@p0,pdf=@p1,error=@p2 WHERE id=@p3",state,pdf?Path.ChangeExtension(doc,".pdf"):null,error,documentId);
        if(!pdf)try{File.Delete(Resolve(xps));}catch{}
        Execute(c,t,"UPDATE certificates SET state=@p0 WHERE id=@p1 AND state<>'archived' AND version=(SELECT version FROM documents WHERE id=@p2)",state,cert,documentId);Log(c,t,u,pdf?"Documents générés":"Génération à reprendre",cert,new{documentId,state,error});t.Commit();
    }
    public void RecoverInterrupted(){using var c=Open();Execute(c,null,"UPDATE documents SET state='failed',error='Génération interrompue. Utilisez Reprendre.' WHERE state='running'");}
    public string Resolve(string relative){string full=Path.GetFullPath(Path.Combine(Root,relative));if(!full.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Chemin documentaire invalide.");return full;}
    public void RecordAccess(long documentId,string format,string action)
    {
        if(format is not("pdf" or "docx")||action is not("Aperçu" or "Ouverture" or "Export" or "Impression"))throw new ArgumentException("Action invalide.");using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);long id=Convert.ToInt64(Scalar(c,t,"SELECT certificate_id FROM documents WHERE id=@p0",documentId));Log(c,t,u,action+" "+format.ToUpperInvariant(),id,new{documentId});t.Commit();
    }
    public void Archive(long id,bool archive){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);Get(c,t,id);Execute(c,t,"UPDATE certificates SET state=@p0,version=version+1,updated=@p1 WHERE id=@p2",archive?"archived":"partial",Now,id);Log(c,t,u,archive?"Archivage du dossier":"Réactivation du dossier",id);t.Commit();}
    public List<Audit> Audits(string query="",int page=0){using var c=Open();Require(c,null,true);using var q=Cmd(c,null,"SELECT id,at,actor,action,certificate_id,details FROM audit WHERE actor LIKE @p0 OR action LIKE @p0 OR CAST(certificate_id AS TEXT)=@p1 ORDER BY id DESC LIMIT 50 OFFSET @p2","%"+query+"%",query,Math.Max(page,0)*50);using var r=q.ExecuteReader();var result=new List<Audit>();while(r.Read())result.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetInt64(4),r.GetString(5)));return result;}
    public Dashboard Stats(int year){using var c=Open();Require(c,null,true);int[] monthly=new int[12];var types=Catalog.Kinds.ToDictionary(x=>x.Key,x=>0);int total=0,missing=0,archived=0;using(var q=Cmd(c,null,"SELECT kind,state,created FROM certificates WHERE substr(created,1,4)=@p0",year.ToString()))using(var r=q.ExecuteReader()){while(r.Read()){if(r.GetString(1)=="archived"){archived++;continue;}total++;types[r.GetString(0)]++;if(r.GetString(1)!="ready")missing++;monthly[DateTime.Parse(r.GetString(2)).Month-1]++;}}return new(total,missing,Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM users WHERE active=1 AND role='secretary'")),archived,monthly,types);}
    public void Draft(CertificateData data){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);Execute(c,t,"INSERT INTO drafts(user_id,kind,data) VALUES(@p0,@p1,@p2) ON CONFLICT(user_id,kind) DO UPDATE SET data=excluded.data",u.Id,data.Kind,JsonSerializer.Serialize(data));t.Commit();}
    public CertificateData? Draft(string kind){using var c=Open();var u=Require(c,null);var raw=Scalar(c,null,"SELECT data FROM drafts WHERE user_id=@p0 AND kind=@p1",u.Id,kind) as string;return raw==null?null:JsonSerializer.Deserialize<CertificateData>(raw);}
    public string Backup(string destination)
    {
        User u;
        using(var c=Open()){u=Require(c,null,true);if(Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM documents WHERE state='running'"))>0)throw new InvalidOperationException("Attendez la fin de la génération.");}
        string staging=Path.Combine(Path.GetTempPath(),"certif-backup-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
        try
        {
            using(var source=Open())
            using(var target=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=Path.Combine(staging,"certif.db"),Pooling=false}.ToString()))
            {target.Open();source.BackupDatabase(target);Execute(target,null,"DELETE FROM sessions");target.Close();}
            foreach(var f in Directory.EnumerateFiles(Documents,"*",SearchOption.AllDirectories)){string to=Path.Combine(staging,Path.GetRelativePath(Root,f));Directory.CreateDirectory(Path.GetDirectoryName(to)!);File.Copy(f,to);}
            File.WriteAllText(Path.Combine(staging,"backup.json"),JsonSerializer.Serialize(new{format="CERTIF-4",created=Now}));ZipFile.CreateFromDirectory(staging,destination);
            using var c=Open();using var t=c.BeginTransaction();Log(c,t,u,"Sauvegarde créée");t.Commit();return destination;
        }
        finally{Directory.Delete(staging,true);}
    }
    public static void Restore(string zip,string emptyDestination)
    {
        if(Directory.Exists(emptyDestination)&&Directory.EnumerateFileSystemEntries(emptyDestination).Any())throw new InvalidOperationException("La restauration exige un nouveau dossier vide.");
        using(var archive=ZipFile.OpenRead(zip)){if(archive.GetEntry("backup.json")==null||archive.GetEntry("certif.db")==null)throw new InvalidOperationException("Sauvegarde CERTIF invalide.");foreach(var e in archive.Entries){string p=Path.GetFullPath(Path.Combine(emptyDestination,e.FullName));if(!p.StartsWith(Path.GetFullPath(emptyDestination)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Archive invalide.");}}
        ZipFile.ExtractToDirectory(zip,emptyDestination);var s=new Store(emptyDestination);using var c=s.Open();if((string?)Scalar(c,null,"PRAGMA integrity_check")!="ok")throw new InvalidOperationException("La sauvegarde est endommagée.");Execute(c,null,"DELETE FROM sessions");s.RecoverInterrupted();
    }
    const string Schema="""
    PRAGMA journal_mode=WAL;
    CREATE TABLE IF NOT EXISTS users(id INTEGER PRIMARY KEY,login TEXT NOT NULL UNIQUE,name TEXT NOT NULL,password TEXT NOT NULL,role TEXT NOT NULL CHECK(role IN ('admin','secretary')),active INTEGER NOT NULL DEFAULT 1,failures INTEGER NOT NULL DEFAULT 0,locked TEXT NOT NULL DEFAULT '');
    CREATE TABLE IF NOT EXISTS sessions(token TEXT PRIMARY KEY,user_id INTEGER NOT NULL REFERENCES users(id),expires TEXT NOT NULL);
    CREATE TABLE IF NOT EXISTS sequences(key TEXT PRIMARY KEY,value INTEGER NOT NULL);
    CREATE TABLE IF NOT EXISTS certificates(id INTEGER PRIMARY KEY,kind TEXT NOT NULL,name TEXT NOT NULL,number TEXT NOT NULL UNIQUE,version INTEGER NOT NULL,state TEXT NOT NULL,created TEXT NOT NULL,updated TEXT NOT NULL,created_by INTEGER NOT NULL REFERENCES users(id),data TEXT NOT NULL);
    CREATE INDEX IF NOT EXISTS ix_cert_kind ON certificates(kind,state,id);
    CREATE TABLE IF NOT EXISTS documents(id INTEGER PRIMARY KEY,certificate_id INTEGER NOT NULL REFERENCES certificates(id),version INTEGER NOT NULL,docx TEXT NOT NULL,pdf TEXT,xps TEXT,state TEXT NOT NULL,error TEXT NOT NULL DEFAULT '',created TEXT NOT NULL,data TEXT NOT NULL,UNIQUE(certificate_id,version));
    CREATE TABLE IF NOT EXISTS audit(id INTEGER PRIMARY KEY,at TEXT NOT NULL,actor TEXT NOT NULL,action TEXT NOT NULL,certificate_id INTEGER,details TEXT NOT NULL);
    CREATE TRIGGER IF NOT EXISTS audit_no_update BEFORE UPDATE ON audit BEGIN SELECT RAISE(ABORT,'Journal non modifiable'); END;
    CREATE TRIGGER IF NOT EXISTS audit_no_delete BEFORE DELETE ON audit BEGIN SELECT RAISE(ABORT,'Journal non supprimable'); END;
    CREATE TABLE IF NOT EXISTS drafts(user_id INTEGER NOT NULL REFERENCES users(id),kind TEXT NOT NULL,data TEXT NOT NULL,PRIMARY KEY(user_id,kind));
    """;
}
