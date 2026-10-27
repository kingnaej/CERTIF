using MySqlConnector;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO.Compression;
namespace Certif.Core;

public sealed class Store
{
    sealed record DumpRow(string Table,string[] Columns,JsonElement[] Values);
    readonly string connectionString;
    public string Root {get;}
    public string Documents=>Path.Combine(Root,"documents");
    public string? Token{get;private set;}
    static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    public Store(string root,string? connectionOverride=null){Root=Path.GetFullPath(root);connectionString=connectionOverride??DatabaseSettings.ConnectionString;Directory.CreateDirectory(Root);Directory.CreateDirectory(Documents);using var c=Open();foreach(var statement in Schema.Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))Execute(c,null,statement);using var trigger=Cmd(c,null,"SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA=DATABASE() AND TRIGGER_NAME=@p0","audit_no_update");if(Convert.ToInt32(trigger.ExecuteScalar())==0)Execute(c,null,"CREATE TRIGGER audit_no_update BEFORE UPDATE ON audit FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Journal non modifiable'");using var triggerDelete=Cmd(c,null,"SELECT COUNT(*) FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA=DATABASE() AND TRIGGER_NAME=@p0","audit_no_delete");if(Convert.ToInt32(triggerDelete.ExecuteScalar())==0)Execute(c,null,"CREATE TRIGGER audit_no_delete BEFORE DELETE ON audit FOR EACH ROW SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT='Journal non supprimable'");}
    MySqlConnection Open(){var c=new MySqlConnection(connectionString);c.Open();return c;}
    static MySqlCommand Cmd(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){var q=c.CreateCommand();q.Transaction=tx;q.CommandText=sql;for(int i=0;i<args.Length;i++)q.Parameters.AddWithValue("@p"+i,args[i]??DBNull.Value);return q;}
    static int Execute(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteNonQuery();}
    static object? Scalar(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteScalar();}
    static string Now=>DateTime.UtcNow.ToString("O");
    static string TokenHash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    static User ReadUser(MySqlDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt64(4)==1);
    User Require(MySqlConnection c,MySqlTransaction? tx,bool admin=false)
    {
        using var q=Cmd(c,tx,"SELECT u.id,u.login,u.name,u.role,u.active FROM sessions s JOIN users u ON u.id=s.user_id WHERE s.token=@p0 AND s.expires>@p1 AND u.active=1",TokenHash(Token??""),Now);using var r=q.ExecuteReader();
        if(!r.Read())throw new UnauthorizedAccessException("Votre session a expiré ou a été désactivée. Reconnectez-vous.");var user=ReadUser(r);if(admin&&!user.Admin)throw new UnauthorizedAccessException("Cette action est réservée à l’administrateur.");return user;
    }
    static void Log(MySqlConnection c,MySqlTransaction tx,User u,string action,long? id=null,object? details=null)=>Execute(c,tx,"INSERT INTO audit(at,actor,action,certificate_id,details) VALUES(@p0,@p1,@p2,@p3,@p4)",Now,u.Name+" ("+u.Login+")",action,id,JsonSerializer.Serialize(details??new{},Json));
    public bool NeedsSetup(){using var c=Open();return Convert.ToInt64(Scalar(c,null,"SELECT COUNT(*) FROM users"))==0;}
    public User Current(){using var c=Open();return Require(c,null);}
    public void Setup(string login,string name,string password)
    {
        Passwords.Validate(login,name,password);var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();
        if(Convert.ToInt64(Scalar(c,t,"SELECT COUNT(*) FROM users"))!=0)throw new InvalidOperationException("L’administrateur est déjà configuré.");
        Execute(c,t,"INSERT INTO users(login,name,password,role) VALUES(@p0,@p1,@p2,'admin')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));Log(c,t,new(id,login,name,"admin",true),"Création de l’administrateur");t.Commit();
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
        Execute(c,t,"INSERT INTO users(login,name,password,role) VALUES(@p0,@p1,@p2,'secretary')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));Log(c,t,actor,"Création d’un secrétaire",null,new{login,name});t.Commit();return id;
    }
    public void SetActive(long id,bool active){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET active=@p0,failures=0,locked='' WHERE id=@p1 AND role='secretary'",active?1:0,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0",id);Log(c,t,u,active?"Réactivation du compte":"Désactivation du compte",null,new{id});t.Commit();}
    public void ResetPassword(long id,string password){if(password.Length<12)throw new InvalidOperationException("12 caractères minimum.");var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET password=@p0,failures=0,locked='' WHERE id=@p1 AND role='secretary'",hash,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0",id);Log(c,t,u,"Réinitialisation du mot de passe",null,new{id});t.Commit();}
    public void ChangePassword(string old,string password){if(password.Length<12)throw new InvalidOperationException("12 caractères minimum.");using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);if(!Passwords.Verify(old,(string)Scalar(c,t,"SELECT password FROM users WHERE id=@p0",u.Id)!))throw new InvalidOperationException("Mot de passe actuel incorrect.");Execute(c,t,"UPDATE users SET password=@p0 WHERE id=@p1",Passwords.Hash(password),u.Id);Execute(c,t,"DELETE FROM sessions WHERE user_id=@p0 AND token<>@p1",u.Id,TokenHash(Token!));Log(c,t,u,"Changement du mot de passe");t.Commit();}
    const string SelectCert="SELECT c.id,c.kind,c.name,c.number,c.version,c.state,c.created,c.updated,u.name,c.data FROM certificates c JOIN users u ON u.id=c.created_by ";
    static Certificate ReadCert(MySqlDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetString(5),r.GetString(6),r.GetString(7),r.GetString(8),r.GetString(9));
    public Certificate Get(long id){using var c=Open();Require(c,null);return Get(c,null,id);}
    static Certificate Get(MySqlConnection c,MySqlTransaction? t,long id){Certificate result;using(var q=Cmd(c,t,SelectCert+"WHERE c.id=@p0",id))using(var r=q.ExecuteReader()){if(!r.Read())throw new InvalidOperationException("Dossier introuvable.");result=ReadCert(r);}return AttachChildren(c,t,result);}
    static Certificate AttachChildren(MySqlConnection c,MySqlTransaction? t,Certificate cert){if(!Catalog.Get(cert.Kind).Children)return cert;var data=cert.Data;using var q=Cmd(c,t,"SELECT nom,prenom,naissance,lieu FROM certificate_children WHERE certificate_id=@p0 ORDER BY position",cert.Id);using var r=q.ExecuteReader();while(r.Read())data.Children.Add(new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3)));return cert with{Json=JsonSerializer.Serialize(data)};}
    public (List<Certificate> Items,int Total) Search(string text="",string kind="",int page=0,bool archived=false)
    {
        using var c=Open();Require(c,null);string filter="WHERE (c.name LIKE @p0 OR c.number LIKE @p0 OR CAST(c.id AS CHAR)=@p3) AND (@p1='' OR c.kind=@p1) AND ((c.state='archived')=@p2) ";
        string term="%"+text.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";object?[] args=[term,kind,archived?1:0,text,Math.Max(0,page)*25];
        int count=Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM certificates c "+filter,args));var raw=new List<Certificate>();using(var q=Cmd(c,null,SelectCert+filter+"ORDER BY c.id DESC LIMIT 25 OFFSET @p4",args))using(var r=q.ExecuteReader()){while(r.Read())raw.Add(ReadCert(r));}return(raw.Select(row=>AttachChildren(c,null,row)).ToList(),count);
    }
    public Certificate Save(CertificateData input,long? id=null,int expectedVersion=0)
    {
        var errors=Catalog.Validate(input);if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors.Values));
        var data=JsonSerializer.Deserialize<CertificateData>(JsonSerializer.Serialize(input))!;
        using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);string now=Now;Certificate? before=null;int version=1;string number;
        if(id!=null){before=Get(c,t,id.Value);if(before.State=="archived")throw new InvalidOperationException("Ce dossier est archivé.");if(before.Version!=expectedVersion)throw new InvalidOperationException("Ce dossier a été modifié. Rechargez-le pour éviter d’écraser les changements.");if(before.Kind!=data.Kind)throw new InvalidOperationException("Le type de certificat ne peut pas changer.");version=before.Version+1;number=before.Number;foreach(var key in new[]{"nieme_client","annee"})if(before.Data.Values.TryGetValue(key,out var v))data.Values[key]=v;}
        else {var year=DateTime.Today.Year.ToString();string sequence=data.Kind+"_"+year;Execute(c,t,"INSERT INTO sequences(seq_key,value) VALUES(@p0,1) ON DUPLICATE KEY UPDATE value=value+1",sequence);var n=Convert.ToInt32(Scalar(c,t,"SELECT value FROM sequences WHERE seq_key=@p0",sequence));number=data.Kind=="residence"?$"{n}/{year}":$"{data.Kind.ToUpperInvariant()}-{year}-{n:0000}";data.Values["nieme_client"]=n.ToString();data.Values["annee"]=year;}
        data.Values["date_emission"]=DateTime.Today.ToString("dd/MM/yyyy");string json=JsonSerializer.Serialize(data);string databaseJson=JsonSerializer.Serialize(new CertificateData{Kind=data.Kind,Values=data.Values});
        if(id==null){Execute(c,t,"INSERT INTO certificates(kind,name,number,version,state,created,updated,created_by,data) VALUES(@p0,@p1,@p2,1,'pending',@p3,@p3,@p4,@p5)",data.Kind,data.Name.Trim(),number,now,u.Id,databaseJson);id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));}
        else Execute(c,t,"UPDATE certificates SET name=@p0,version=@p1,state='pending',updated=@p2,data=@p3 WHERE id=@p4",data.Name.Trim(),version,now,databaseJson,id);
        Execute(c,t,"DELETE FROM certificate_children WHERE certificate_id=@p0",id);
        for(int i=0;i<data.Children.Count;i++){var child=data.Children[i];Execute(c,t,"INSERT INTO certificate_children(certificate_id,position,nom,prenom,naissance,lieu) VALUES(@p0,@p1,@p2,@p3,@p4,@p5)",id,i+1,child.Nom.Trim(),child.Prenom.Trim(),child.Naissance,child.Lieu.Trim());}
        string rel=Path.Combine("documents",id.Value.ToString(),$"v{version}_{Guid.NewGuid():N}.docx"),xps=Path.ChangeExtension(rel,".xps");
        Execute(c,t,"INSERT INTO documents(certificate_id,version,docx,xps,state,created,data) VALUES(@p0,@p1,@p2,@p3,'pending',@p4,@p5)",id,version,rel,xps,now,json);
        Log(c,t,u,before==null?"Création du certificat":"Modification du certificat",id,new{before=before?.Data,after=data,version});Execute(c,t,"DELETE FROM drafts WHERE user_id=@p0 AND kind=@p1",u.Id,data.Kind);t.Commit();return Get(id.Value);
    }
    static DocumentVersion ReadDocument(MySqlDataReader r)=>new(r.GetInt64(0),r.GetInt64(1),r.GetInt32(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),r.IsDBNull(5)?null:r.GetString(5),r.GetString(6),r.GetString(7),r.GetString(8));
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
    public List<Audit> Audits(string query="",int page=0){using var c=Open();Require(c,null,true);using var q=Cmd(c,null,"SELECT id,at,actor,action,certificate_id,details FROM audit WHERE actor LIKE @p0 OR action LIKE @p0 OR CAST(certificate_id AS CHAR)=@p1 ORDER BY id DESC LIMIT 50 OFFSET @p2","%"+query+"%",query,Math.Max(page,0)*50);using var r=q.ExecuteReader();var result=new List<Audit>();while(r.Read())result.Add(new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetInt64(4),r.GetString(5)));return result;}
    public Dashboard Stats(int year){using var c=Open();Require(c,null,true);int[] monthly=new int[12];var types=Catalog.Kinds.ToDictionary(x=>x.Key,x=>0);int total=0,missing=0,archived=0;using(var q=Cmd(c,null,"SELECT kind,state,created FROM certificates WHERE LEFT(created,4)=@p0",year.ToString()))using(var r=q.ExecuteReader()){while(r.Read()){if(r.GetString(1)=="archived"){archived++;continue;}total++;types[r.GetString(0)]++;if(r.GetString(1)!="ready")missing++;monthly[DateTime.Parse(r.GetString(2)).Month-1]++;}}return new(total,missing,Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM users WHERE active=1 AND role='secretary'")),archived,monthly,types);}
    public void Draft(CertificateData data){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);Execute(c,t,"INSERT INTO drafts(user_id,kind,data) VALUES(@p0,@p1,@p2) ON DUPLICATE KEY UPDATE data=VALUES(data)",u.Id,data.Kind,JsonSerializer.Serialize(data));t.Commit();}
    public CertificateData? Draft(string kind){using var c=Open();var u=Require(c,null);var raw=Scalar(c,null,"SELECT data FROM drafts WHERE user_id=@p0 AND kind=@p1",u.Id,kind) as string;return raw==null?null:JsonSerializer.Deserialize<CertificateData>(raw);}
    public string Backup(string destination)
    {
        User u;
        using(var c=Open()){u=Require(c,null,true);if(Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM documents WHERE state='running'"))>0)throw new InvalidOperationException("Attendez la fin de la génération.");}
        string staging=Path.Combine(Path.GetTempPath(),"certif-backup-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
        try
        {
            using(var source=Open())
            using(var dump=new StreamWriter(Path.Combine(staging,"database.jsonl")))
            {
                foreach(var table in new[]{"users","sessions","sequences","certificates","certificate_children","documents","audit","drafts"})
                {
                    using var q=source.CreateCommand();q.CommandText=$"SELECT * FROM `{table}`";using var r=q.ExecuteReader();
                    var cols=Enumerable.Range(0,r.FieldCount).Select(r.GetName).ToArray();
                    while(r.Read()){var values=Enumerable.Range(0,r.FieldCount).Select(i=>JsonSerializer.SerializeToElement(r.IsDBNull(i)?null:r.GetValue(i))).ToArray();dump.WriteLine(JsonSerializer.Serialize(new DumpRow(table,cols,values)));}
                }
            }
            foreach(var f in Directory.EnumerateFiles(Documents,"*",SearchOption.AllDirectories)){string to=Path.Combine(staging,Path.GetRelativePath(Root,f));Directory.CreateDirectory(Path.GetDirectoryName(to)!);File.Copy(f,to);}
            File.WriteAllText(Path.Combine(staging,"backup.json"),JsonSerializer.Serialize(new{format="CERTIF-4",created=Now}));ZipFile.CreateFromDirectory(staging,destination);
            using var c=Open();using var t=c.BeginTransaction();Log(c,t,u,"Sauvegarde créée");t.Commit();return destination;
        }
        finally{Directory.Delete(staging,true);}
    }
    public static void Restore(string zip,string emptyDestination)
    {
        if(Directory.Exists(emptyDestination)&&Directory.EnumerateFileSystemEntries(emptyDestination).Any())throw new InvalidOperationException("La restauration exige un nouveau dossier vide.");
        using(var archive=ZipFile.OpenRead(zip)){if(archive.GetEntry("backup.json")==null||archive.GetEntry("database.jsonl")==null)throw new InvalidOperationException("Sauvegarde CERTIF invalide.");foreach(var e in archive.Entries){string p=Path.GetFullPath(Path.Combine(emptyDestination,e.FullName));if(!p.StartsWith(Path.GetFullPath(emptyDestination)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Archive invalide.");}}
        Directory.CreateDirectory(emptyDestination);ZipFile.ExtractToDirectory(zip,emptyDestination,true);
        string name="certif_restore_"+DateTime.Now.ToString("yyyyMMddHHmmss")+Guid.NewGuid().ToString("N")[..6];string restored=DatabaseSettings.CreateRestoreDatabase(name,Path.Combine(emptyDestination,"database.json"));
        var s=new Store(emptyDestination,restored);using var c=s.Open();using var tx=c.BeginTransaction();int lineNumber=0;foreach(var line in File.ReadLines(Path.Combine(emptyDestination,"database.jsonl"))){lineNumber++;var row=JsonSerializer.Deserialize<DumpRow>(line)??throw new InvalidOperationException("Sauvegarde JSON invalide.");if(row.Table is not("users" or "sessions" or "sequences" or "certificates" or "certificate_children" or "documents" or "audit" or "drafts"))throw new InvalidOperationException("Table inconnue dans la sauvegarde.");using var q=c.CreateCommand();q.Transaction=tx;q.CommandText=$"INSERT INTO `{row.Table}` ({string.Join(',',row.Columns.Select(x=>$"`{x}`"))}) VALUES ({string.Join(',',row.Columns.Select((_,i)=>$"@p{i}"))})";for(int i=0;i<row.Values.Length;i++)q.Parameters.AddWithValue("@p"+i,FromJson(row.Values[i]));try{q.ExecuteNonQuery();}catch(Exception ex){throw new InvalidOperationException($"Restauration MySQL échouée à l’enregistrement {lineNumber}.",ex);}}tx.Commit();Execute(c,null,"DELETE FROM sessions");s.RecoverInterrupted();
    }
    static object FromJson(JsonElement value)=>value.ValueKind switch{JsonValueKind.Null=>DBNull.Value,JsonValueKind.String=>value.GetString()!,JsonValueKind.Number when value.TryGetInt64(out var n)=>n,JsonValueKind.Number=>value.GetDecimal(),JsonValueKind.True=>1,JsonValueKind.False=>0,_=>throw new InvalidOperationException("Valeur de sauvegarde invalide.")};
    const string Schema="""
    CREATE TABLE IF NOT EXISTS users(id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,login VARCHAR(120) NOT NULL UNIQUE,name VARCHAR(255) NOT NULL,password VARCHAR(255) NOT NULL,role VARCHAR(20) NOT NULL CHECK(role IN ('admin','secretary')),active TINYINT NOT NULL DEFAULT 1 CHECK(active IN (0,1)),failures INT NOT NULL DEFAULT 0,locked VARCHAR(40) NOT NULL DEFAULT '') ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS sessions(token CHAR(64) PRIMARY KEY,user_id BIGINT NOT NULL,expires VARCHAR(40) NOT NULL,FOREIGN KEY(user_id) REFERENCES users(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS sequences(seq_key VARCHAR(120) PRIMARY KEY,value BIGINT NOT NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS certificates(id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,kind VARCHAR(80) NOT NULL CHECK(kind IN ('residence','vie_majeur','vie_mineur','entretien','non_remariage','non_divorce')),name VARCHAR(255) NOT NULL,number VARCHAR(120) NOT NULL UNIQUE,version INT NOT NULL CHECK(version>0),state VARCHAR(30) NOT NULL CHECK(state IN ('pending','ready','partial','failed','archived')),created VARCHAR(40) NOT NULL,updated VARCHAR(40) NOT NULL,created_by BIGINT NOT NULL,data LONGTEXT NOT NULL,INDEX ix_cert_kind(kind,state,id),FOREIGN KEY(created_by) REFERENCES users(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS certificate_children(id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,certificate_id BIGINT NOT NULL,position TINYINT UNSIGNED NOT NULL CHECK(position BETWEEN 1 AND 7),nom VARCHAR(255) NOT NULL,prenom VARCHAR(255) NOT NULL,naissance VARCHAR(10) NOT NULL,lieu VARCHAR(255) NOT NULL,UNIQUE KEY uq_certificate_child_position(certificate_id,position),FOREIGN KEY(certificate_id) REFERENCES certificates(id) ON DELETE CASCADE) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS documents(id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,certificate_id BIGINT NOT NULL,version INT NOT NULL CHECK(version>0),docx VARCHAR(500) NOT NULL,pdf VARCHAR(500),xps VARCHAR(500),state VARCHAR(30) NOT NULL CHECK(state IN ('pending','running','ready','partial','failed')),error TEXT NOT NULL,created VARCHAR(40) NOT NULL,data LONGTEXT NOT NULL,UNIQUE KEY uq_document_version(certificate_id,version),FOREIGN KEY(certificate_id) REFERENCES certificates(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS audit(id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,at VARCHAR(40) NOT NULL,actor VARCHAR(255) NOT NULL,action VARCHAR(255) NOT NULL,certificate_id BIGINT,details LONGTEXT NOT NULL,FOREIGN KEY(certificate_id) REFERENCES certificates(id) ON DELETE SET NULL) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    CREATE TABLE IF NOT EXISTS drafts(user_id BIGINT NOT NULL,kind VARCHAR(80) NOT NULL,data LONGTEXT NOT NULL,PRIMARY KEY(user_id,kind),FOREIGN KEY(user_id) REFERENCES users(id)) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
    """;
}
