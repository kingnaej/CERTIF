using MySqlConnector;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.IO.Compression;
namespace Certif.Core;

public sealed partial class Store
{
    sealed record DumpRow(string Table,string[] Columns,JsonElement[] Values);
    readonly string connectionString;
    public string Root {get;}
    public string Documents=>Path.Combine(Root,"documents");
    public string? Token{get;private set;}
    static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    public Store(string root,string? connectionOverride=null){Root=Path.GetFullPath(root);connectionString=connectionOverride??DatabaseSettings.ConnectionString;Directory.CreateDirectory(Root);Directory.CreateDirectory(Documents);}
    MySqlConnection Open(){var c=new MySqlConnection(connectionString);c.Open();return c;}
    static MySqlCommand Cmd(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){var q=c.CreateCommand();q.Transaction=tx;q.CommandText=sql;for(int i=0;i<args.Length;i++)q.Parameters.AddWithValue("@p"+i,args[i]??DBNull.Value);return q;}
    static int Execute(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteNonQuery();}
    static object? Scalar(MySqlConnection c,MySqlTransaction? tx,string sql,params object?[] args){using var q=Cmd(c,tx,sql,args);return q.ExecuteScalar();}
    static string Now=>DateTime.UtcNow.ToString("O");
    static string TokenHash(string token)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    static User ReadUser(MySqlDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt64(4)==1);
    User Require(MySqlConnection c,MySqlTransaction? tx,bool admin=false)
    {
        using var q=Cmd(c,tx,"SELECT u.id_user,u.user_login,u.user_name,u.user_role,u.active FROM sessions s JOIN users u ON u.id_user=s.userID WHERE s.token=@p0 AND s.expires>@p1 AND u.active=1",TokenHash(Token??""),DateTime.UtcNow);using var r=q.ExecuteReader();
        if(!r.Read())throw new UnauthorizedAccessException("Votre session a expiré ou a été désactivée. Reconnectez-vous.");var user=ReadUser(r);if(admin&&!user.Admin)throw new UnauthorizedAccessException("Cette action est réservée à l’administrateur.");return user;
    }
    static void Log(MySqlConnection c,MySqlTransaction tx,User u,string action,long? id=null,object? details=null)=>Execute(c,tx,"INSERT INTO audit(at,actor,action,certificate_id,details) VALUES(@p0,@p1,@p2,@p3,@p4)",DateTime.UtcNow,u.Name+" ("+u.Login+")",action,id,JsonSerializer.Serialize(details??new{},Json));
    public bool NeedsSetup(){using var c=Open();return Convert.ToInt64(Scalar(c,null,"SELECT COUNT(*) FROM users"))==0;}
    public User Current(){using var c=Open();return Require(c,null);}
    public void Setup(string login,string name,string password)
    {
        Passwords.Validate(login,name,password);var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();
        if(Convert.ToInt64(Scalar(c,t,"SELECT COUNT(*) FROM users"))!=0)throw new InvalidOperationException("L’administrateur est déjà configuré.");
        Execute(c,t,"INSERT INTO users(user_login,user_name,user_password,user_role) VALUES(@p0,@p1,@p2,'admin')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));Log(c,t,new(id,login,name,"admin",true),"Création de l’administrateur");t.Commit();
    }
    public User Login(string login,string password)
    {
        using var c=Open();using var t=c.BeginTransaction();User? user=null;string hash="",locked="";int failures=0;
        using(var q=Cmd(c,t,"SELECT id_user,user_login,user_name,user_role,active,user_password,failures,locked FROM users WHERE user_login=@p0",login.Trim().ToLowerInvariant()))using(var r=q.ExecuteReader()){if(r.Read()){user=ReadUser(r);hash=r.GetString(5);failures=r.GetInt32(6);locked=r.GetString(7);}}
        bool allowed=user is {Active:true}&&(locked==""||string.CompareOrdinal(locked,Now)<=0);
        if(!allowed||!Passwords.Verify(password,hash)){if(allowed){failures++;Execute(c,t,"UPDATE users SET failures=@p0,locked=@p1 WHERE id_user=@p2",failures,failures>=5?DateTime.UtcNow.AddMinutes(5).ToString("O"):"",user!.Id);Log(c,t,user!,"Échec de connexion");}t.Commit();throw new UnauthorizedAccessException("Identifiants incorrects, compte désactivé ou temporairement verrouillé.");}
        var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));Execute(c,t,"INSERT INTO sessions(token,userID,expires) VALUES(@p0,@p1,@p2)",TokenHash(token),user!.Id,DateTime.UtcNow.AddHours(8));Execute(c,t,"UPDATE users SET failures=0,locked='' WHERE id_user=@p0",user.Id);Log(c,t,user,"Connexion");t.Commit();Token=token;return user;
    }
    public void Logout(){using var c=Open();Execute(c,null,"DELETE FROM sessions WHERE token=@p0",TokenHash(Token??""));Token=null;}
    public List<User> Users(){using var c=Open();Require(c,null,true);using var q=Cmd(c,null,"SELECT id_user,user_login,user_name,user_role,active FROM users ORDER BY active DESC,user_name");using var r=q.ExecuteReader();var result=new List<User>();while(r.Read())result.Add(ReadUser(r));return result;}
    public long CreateSecretary(string login,string name,string password)
    {
        Passwords.Validate(login,name,password);var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();var actor=Require(c,t,true);
        if(Scalar(c,t,"SELECT id_user FROM users WHERE user_login=@p0",login.ToLowerInvariant())!=null)throw new InvalidOperationException("Cet identifiant existe déjà.");
        Execute(c,t,"INSERT INTO users(user_login,user_name,user_password,user_role) VALUES(@p0,@p1,@p2,'secretary')",login.ToLowerInvariant(),name.Trim(),hash);var id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));Log(c,t,actor,"Création d’un secrétaire",null,new{login,name});t.Commit();return id;
    }
    public void SetActive(long id,bool active){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET active=@p0,failures=0,locked='' WHERE id_user=@p1 AND user_role='secretary'",active?1:0,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE userID=@p0",id);Log(c,t,u,active?"Réactivation du compte":"Désactivation du compte",null,new{id});t.Commit();}
    public void ResetPassword(long id,string password){if(password.Length<Passwords.MinimumLength)throw new InvalidOperationException("4 caractères minimum.");var hash=Passwords.Hash(password);using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);if(Execute(c,t,"UPDATE users SET user_password=@p0,failures=0,locked='' WHERE id_user=@p1 AND user_role='secretary'",hash,id)!=1)throw new InvalidOperationException("Sélectionnez un secrétaire.");Execute(c,t,"DELETE FROM sessions WHERE userID=@p0",id);Log(c,t,u,"Réinitialisation du mot de passe",null,new{id});t.Commit();}
    public void ChangePassword(string old,string password){if(password.Length<Passwords.MinimumLength)throw new InvalidOperationException("4 caractères minimum.");using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);if(!Passwords.Verify(old,(string)Scalar(c,t,"SELECT user_password FROM users WHERE id_user=@p0",u.Id)!))throw new InvalidOperationException("Mot de passe actuel incorrect.");Execute(c,t,"UPDATE users SET user_password=CONCAT(@p0,SUBSTRING(user_password,IFNULL(NULLIF(LOCATE('|',user_password),0),CHAR_LENGTH(user_password)+1))) WHERE id_user=@p1",Passwords.Hash(password),u.Id);Execute(c,t,"DELETE FROM sessions WHERE userID=@p0 AND token<>@p1",u.Id,TokenHash(Token!));Log(c,t,u,"Changement du mot de passe");t.Commit();}
    const string SelectCert="SELECT c.certif_id,c.certif_kind,c.certif_name,c.certif_number,c.certif_version,c.certif_state,c.created,c.updated,u.user_name,c.data_certif FROM certificates c JOIN users u ON u.id_user=c.created_by ";
    static Certificate ReadCert(MySqlDataReader r)=>new(r.GetInt64(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetInt32(4),r.GetString(5),r.GetDateTime(6).ToString("s"),r.GetDateTime(7).ToString("s"),r.GetString(8),r.GetString(9));
    public Certificate Get(long id){using var c=Open();Require(c,null);return Get(c,null,id);}
    static Certificate Get(MySqlConnection c,MySqlTransaction? t,long id){Certificate result;using(var q=Cmd(c,t,SelectCert+"WHERE c.certif_id=@p0",id))using(var r=q.ExecuteReader()){if(!r.Read())throw new InvalidOperationException("Dossier introuvable.");result=ReadCert(r);}return AttachChildren(c,t,result);}
    static Certificate AttachChildren(MySqlConnection c,MySqlTransaction? t,Certificate cert){if(!Catalog.Get(cert.Kind).Children)return cert;var data=cert.Data;using var q=Cmd(c,t,"SELECT child_nom,child_prenom,child_naissance,child_lieu FROM certificate_children WHERE certificate_id=@p0 ORDER BY child_position",cert.Id);using var r=q.ExecuteReader();while(r.Read())data.Children.Add(new(r.GetString(0),r.GetString(1),r.GetString(2),r.GetString(3)));return cert with{Json=JsonSerializer.Serialize(data)};}
    public (List<Certificate> Items,int Total) Search(string text="",string kind="",int page=0,bool archived=false)
    {
        using var c=Open();Require(c,null);string filter="WHERE (c.certif_name LIKE @p0 OR c.certif_number LIKE @p0 OR CAST(c.certif_id AS CHAR)=@p3) AND (@p1='' OR c.certif_kind=@p1) AND ((c.certif_state='archived')=@p2) ";
        string term="%"+text.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";object?[] args=[term,kind,archived?1:0,text,Math.Max(0,page)*25];
        int count=Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM certificates c "+filter,args));var raw=new List<Certificate>();using(var q=Cmd(c,null,SelectCert+filter+"ORDER BY c.certif_id DESC LIMIT 25 OFFSET @p4",args))using(var r=q.ExecuteReader()){while(r.Read())raw.Add(ReadCert(r));}return(raw.Select(row=>AttachChildren(c,null,row)).ToList(),count);
    }
    public Certificate Save(CertificateData input,long? id=null,int expectedVersion=0)
    {
        var errors=Catalog.Validate(input);if(errors.Count>0)throw new InvalidOperationException(string.Join("\n",errors.Values));
        var data=JsonSerializer.Deserialize<CertificateData>(JsonSerializer.Serialize(input))!;
        using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);var now=DateTime.UtcNow;Certificate? before=null;int version=1;string number;
        if(id!=null){before=Get(c,t,id.Value);if(before.State=="archived")throw new InvalidOperationException("Ce dossier est archivé.");if(before.Version!=expectedVersion)throw new InvalidOperationException("Ce dossier a été modifié. Rechargez-le pour éviter d’écraser les changements.");if(before.Kind!=data.Kind)throw new InvalidOperationException("Le type de certificat ne peut pas changer.");version=before.Version+1;number=before.Number;foreach(var key in new[]{"nieme_client","annee"})if(before.Data.Values.TryGetValue(key,out var v))data.Values[key]=v;}
        else {var year=DateTime.Today.Year.ToString();string sequence=data.Kind+"_"+year;Execute(c,t,"INSERT INTO sequences(seq_key,value) VALUES(@p0,1) ON DUPLICATE KEY UPDATE value=value+1",sequence);var n=Convert.ToInt32(Scalar(c,t,"SELECT value FROM sequences WHERE seq_key=@p0",sequence));number=data.Kind=="residence"?$"{n}/{year}":$"{data.Kind.ToUpperInvariant()}-{year}-{n:0000}";data.Values["nieme_client"]=n.ToString();data.Values["annee"]=year;}
        data.Values["date_emission"]=DateTime.Today.ToString("dd/MM/yyyy");string json=JsonSerializer.Serialize(data);string databaseJson=JsonSerializer.Serialize(new CertificateData{Kind=data.Kind,Values=data.Values});
        if(id==null){Execute(c,t,"INSERT INTO certificates(certif_kind,certif_name,certif_number,certif_version,certif_state,created,updated,created_by,data_certif) VALUES(@p0,@p1,@p2,1,'pending',@p3,@p3,@p4,@p5)",data.Kind,data.Name.Trim(),number,now,u.Id,databaseJson);id=Convert.ToInt64(Scalar(c,t,"SELECT LAST_INSERT_ID()"));}
        else Execute(c,t,"UPDATE certificates SET certif_name=@p0,certif_version=@p1,certif_state='pending',updated=@p2,data_certif=@p3 WHERE certif_id=@p4",data.Name.Trim(),version,now,databaseJson,id);
        Execute(c,t,"DELETE FROM certificate_children WHERE certificate_id=@p0",id);
        for(int i=0;i<data.Children.Count;i++){var child=data.Children[i];Execute(c,t,"INSERT INTO certificate_children(certificate_id,child_position,child_nom,child_prenom,child_naissance,child_lieu) VALUES(@p0,@p1,@p2,@p3,@p4,@p5)",id,i+1,child.Nom.Trim(),child.Prenom.Trim(),child.Naissance,child.Lieu.Trim());}
        string rel=Path.Combine("documents",id.Value.ToString(),$"v{version}_{Guid.NewGuid():N}.docx");
        Execute(c,t,"INSERT INTO documents(certificate_id,version,docx,state,error,created,data) VALUES(@p0,@p1,@p2,'pending','',@p3,@p4)",id,version,rel,now,json);
        Log(c,t,u,before==null?"Création du certificat":"Modification du certificat",id,new{before=before?.Data,after=data,version});Execute(c,t,"DELETE FROM drafts WHERE user_id=@p0 AND draft_certif_kind=@p1",u.Id,data.Kind);t.Commit();return Get(id.Value);
    }
    static DocumentVersion ReadDocument(MySqlDataReader r)=>new(r.GetInt64(0),r.GetInt64(1),r.GetInt32(2),r.GetString(3),r.IsDBNull(4)?null:r.GetString(4),Path.ChangeExtension(r.GetString(3),".xps"),r.GetString(5),r.GetString(6),r.GetDateTime(7).ToString("s"));
    public List<DocumentVersion> Versions(long id){using var c=Open();Require(c,null);using var q=Cmd(c,null,"SELECT document_id,certificate_id,version,docx,pdf,state,error,created FROM documents WHERE certificate_id=@p0 ORDER BY version DESC",id);using var r=q.ExecuteReader();var result=new List<DocumentVersion>();while(r.Read())result.Add(ReadDocument(r));return result;}
    public DocumentVersion Document(long id){using var c=Open();Require(c,null);using var q=Cmd(c,null,"SELECT document_id,certificate_id,version,docx,pdf,state,error,created FROM documents WHERE document_id=@p0",id);using var r=q.ExecuteReader();if(!r.Read())throw new InvalidOperationException("Génération introuvable.");return ReadDocument(r);}
    public CertificateData DocumentData(long documentId){using var c=Open();Require(c,null);return JsonSerializer.Deserialize<CertificateData>((string)Scalar(c,null,"SELECT data FROM documents WHERE document_id=@p0",documentId)!)!;}
    public bool Claim(long documentId){using var c=Open();using var t=c.BeginTransaction();Require(c,t);var changed=Execute(c,t,"UPDATE documents SET state='running',error='' WHERE document_id=@p0 AND state IN ('pending','failed','partial')",documentId);t.Commit();return changed==1;}
    public void Finish(long documentId,bool word,bool pdf,string error)
    {
        using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);long cert=Convert.ToInt64(Scalar(c,t,"SELECT certificate_id FROM documents WHERE document_id=@p0",documentId));string doc=(string)Scalar(c,t,"SELECT docx FROM documents WHERE document_id=@p0",documentId)!;string xps=Path.ChangeExtension(doc,".xps");
        string state=pdf?"ready":word?"partial":"failed";Execute(c,t,"UPDATE documents SET state=@p0,pdf=@p1,error=@p2 WHERE document_id=@p3",state,pdf?Path.ChangeExtension(doc,".pdf"):null,error,documentId);
        if(!pdf)try{File.Delete(Resolve(xps));}catch{}
        Execute(c,t,"UPDATE certificates SET certif_state=@p0 WHERE certif_id=@p1 AND certif_state<>'archived' AND certif_version=(SELECT version FROM documents WHERE document_id=@p2)",state,cert,documentId);Log(c,t,u,pdf?"Documents générés":"Génération à reprendre",cert,new{documentId,state,error});t.Commit();
    }
    public void RecoverInterrupted(){using var c=Open();Execute(c,null,"UPDATE documents SET state='failed',error='Génération interrompue. Utilisez Reprendre.' WHERE state='running'");}
    public string Resolve(string relative){string full=Path.GetFullPath(Path.Combine(Root,relative));if(!full.StartsWith(Root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Chemin documentaire invalide.");return full;}
    public void RecordAccess(long documentId,string format,string action)
    {
        if(format is not("pdf" or "docx")||action is not("Aperçu" or "Ouverture" or "Export" or "Impression"))throw new ArgumentException("Action invalide.");using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);long id=Convert.ToInt64(Scalar(c,t,"SELECT certificate_id FROM documents WHERE document_id=@p0",documentId));Log(c,t,u,action+" "+format.ToUpperInvariant(),id,new{documentId});t.Commit();
    }
    public void Archive(long id,bool archive){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t,true);Get(c,t,id);Execute(c,t,"UPDATE certificates SET certif_state=@p0,certif_version=certif_version+1,updated=@p1 WHERE certif_id=@p2",archive?"archived":"partial",DateTime.UtcNow,id);Log(c,t,u,archive?"Archivage du dossier":"Réactivation du dossier",id);t.Commit();}
    public List<Audit> Audits(string query="",int page=0){using var c=Open();Require(c,null,true);using var q=Cmd(c,null,"SELECT audit_id,at,actor,action,certificate_id,details FROM audit WHERE actor LIKE @p0 OR action LIKE @p0 OR CAST(certificate_id AS CHAR)=@p1 ORDER BY audit_id DESC LIMIT 50 OFFSET @p2","%"+query+"%",query,Math.Max(page,0)*50);using var r=q.ExecuteReader();var result=new List<Audit>();while(r.Read())result.Add(new(r.GetInt64(0),r.GetDateTime(1).ToString("s"),r.GetString(2),r.GetString(3),r.IsDBNull(4)?null:r.GetInt64(4),r.GetString(5)));return result;}
    public Dashboard Stats(int year){using var c=Open();Require(c,null,true);int[] monthly=new int[12];var types=Catalog.Kinds.ToDictionary(x=>x.Key,x=>0);int total=0,missing=0,archived=0;using(var q=Cmd(c,null,"SELECT certif_kind,certif_state,created FROM certificates WHERE LEFT(created,4)=@p0",year.ToString()))using(var r=q.ExecuteReader()){while(r.Read()){if(r.GetString(1)=="archived"){archived++;continue;}total++;types[r.GetString(0)]++;if(r.GetString(1)!="ready")missing++;monthly[r.GetDateTime(2).Month-1]++;}}return new(total,missing,Convert.ToInt32(Scalar(c,null,"SELECT COUNT(*) FROM users WHERE active=1 AND user_role='secretary'")),archived,monthly,types);}
    public void Draft(CertificateData data){using var c=Open();using var t=c.BeginTransaction();var u=Require(c,t);Execute(c,t,"INSERT INTO drafts(user_id,draft_certif_kind,data_draft) VALUES(@p0,@p1,@p2) ON DUPLICATE KEY UPDATE data_draft=VALUES(data_draft)",u.Id,data.Kind,JsonSerializer.Serialize(data));t.Commit();}
    public CertificateData? Draft(string kind){using var c=Open();var u=Require(c,null);var raw=Scalar(c,null,"SELECT data_draft FROM drafts WHERE user_id=@p0 AND draft_certif_kind=@p1",u.Id,kind) as string;return raw==null?null:JsonSerializer.Deserialize<CertificateData>(raw);}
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
        InitializeEmptyDatabase(restored);
        var store = new Store(emptyDestination, restored);
        using var connection = store.Open();
        using var transaction = connection.BeginTransaction();
        foreach (var line in File.ReadLines(Path.Combine(emptyDestination, "database.jsonl")))
        {
            var row = JsonSerializer.Deserialize<DumpRow>(line) ?? throw new InvalidOperationException("Ligne de sauvegarde illisible.");
            RestoreRow(connection, transaction, row);
        }
        Execute(connection, transaction, "DELETE FROM sessions");
        transaction.Commit();
        store.RecoverInterrupted();
    }

    static void RestoreRow(MySqlConnection connection, MySqlTransaction transaction, DumpRow row)
    {
        if (row.Table is not ("users" or "sessions" or "sequences" or "certificates" or "certificate_children" or "documents" or "audit" or "drafts") || row.Columns.Length != row.Values.Length)
            throw new InvalidOperationException("Structure de sauvegarde inconnue.");
        var columns = new List<string>();
        var values = new List<object?>();
        for (int i = 0; i < row.Columns.Length; i++)
        {
            var column = row.Columns[i];
            if (row.Table == "documents" && column == "xps") continue;
            if (column.Length == 0 || column.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch != '_'))
                throw new InvalidOperationException("Nom de colonne invalide.");
            // Les anciennes sauvegardes portent les noms de colonnes antérieurs à certif_demo.
            column = (row.Table, column) switch
            {
                ("users", "id") => "id_user",
                ("users", "login" or "name" or "password" or "role") => "user_" + column,
                ("sessions", "user_id") => "userID",
                ("certificates", "id" or "kind" or "name" or "number" or "version" or "state") => "certif_" + column,
                ("certificates", "data") => "data_certif",
                ("certificate_children", "id" or "position" or "nom" or "prenom" or "naissance" or "lieu") => "child_" + column,
                ("documents", "id") => "document_id",
                ("audit", "id") => "audit_id",
                ("drafts", "kind") => "draft_certif_kind",
                ("drafts", "data") => "data_draft",
                _ => column
            };
            object value = FromJson(row.Values[i]);
            if (column is "created" or "updated" or "at" or "expires" && value is string timestamp)
                value = DateTime.Parse(timestamp, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);
            columns.Add("`" + column + "`");
            values.Add(value);
        }
        var parameters = Enumerable.Range(0, values.Count).Select(i => "@p" + i);
        Execute(connection, transaction, $"INSERT INTO `{row.Table}` ({string.Join(',', columns)}) VALUES ({string.Join(',', parameters)})", values.ToArray());
    }
    static object FromJson(JsonElement value)=>value.ValueKind switch{JsonValueKind.Null=>DBNull.Value,JsonValueKind.String=>value.GetString()!,JsonValueKind.Number when value.TryGetInt64(out var n)=>n,JsonValueKind.Number=>value.GetDecimal(),JsonValueKind.True=>1,JsonValueKind.False=>0,_=>throw new InvalidOperationException("Valeur de sauvegarde invalide.")};
    public static void InitializeEmptyDatabase(string connectionString)
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        if (Convert.ToInt32(Scalar(connection,null,"SELECT COUNT(*) FROM information_schema.TABLES WHERE TABLE_SCHEMA=DATABASE()")) != 0)
            throw new InvalidOperationException("Choisissez une base de test ou de restauration vide.");
        using var stream = typeof(Store).Assembly.GetManifestResourceStream("Certif.Core.certif_demo.sql")!;
        using var reader = new StreamReader(stream);
        foreach (var statement in reader.ReadToEnd().Split(';',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
            Execute(connection,null,statement);
    }
}
