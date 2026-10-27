using System.Security.Cryptography;
using System.Text.Json;
using MySqlConnector;

namespace Certif.Core;

public sealed record DatabaseProfile(string Host, uint Port, string Database, string User, string Password);

public static class DatabaseSettings
{
    static readonly byte[] Entropy = "CERTIF-4-DB-CONFIG"u8.ToArray();
    public static string ConfigPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CommuneTreichville", "CERTIF-4", "database.json");
    public static string ConnectionString { get; private set; } = "";
    public static bool IsConfigured => !string.IsNullOrEmpty(ConnectionString);
    public static void UseConnectionString(string connectionString) => ConnectionString=new MySqlConnectionStringBuilder(connectionString).ConnectionString;

    public static void Configure(DatabaseProfile profile, string? savePath=null)
    {
        if (string.IsNullOrWhiteSpace(profile.Database) || profile.Database.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '_')))
            throw new InvalidOperationException("Le nom de base doit contenir uniquement des lettres, chiffres et soulignements.");
        var builder = new MySqlConnectionStringBuilder { Server=profile.Host, Port=profile.Port, UserID=profile.User, Password=profile.Password, Database=profile.Database, CharacterSet="utf8mb4", Pooling=false, ConnectionTimeout=5 };
        using (var connection = new MySqlConnection(new MySqlConnectionStringBuilder(builder.ConnectionString) { Database = "" }.ConnectionString))
        {
            connection.Open(); using var cmd = connection.CreateCommand(); cmd.CommandText=$"CREATE DATABASE IF NOT EXISTS `{profile.Database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci"; cmd.ExecuteNonQuery();
        }
        savePath ??= ConfigPath; Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
        var protectedPassword = Convert.ToBase64String(ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(profile.Password), Entropy, DataProtectionScope.CurrentUser));
        File.WriteAllText(savePath, JsonSerializer.Serialize(new Saved(profile.Host,profile.Port,profile.Database,profile.User,protectedPassword)));
        ConnectionString=builder.ConnectionString;
    }

    public static bool Load(string? loadPath=null)
    {
        loadPath ??= ConfigPath;
        if(!File.Exists(loadPath)) return false;
        try { var saved=JsonSerializer.Deserialize<Saved>(File.ReadAllText(loadPath))!; var password=System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved.Password),Entropy,DataProtectionScope.CurrentUser)); ConnectionString=new MySqlConnectionStringBuilder{Server=saved.Host,Port=saved.Port,Database=saved.Database,UserID=saved.User,Password=password,CharacterSet="utf8mb4",Pooling=false,ConnectionTimeout=5}.ConnectionString; return true; }
        catch { return false; }
    }
    public static string CreateRestoreDatabase(string database,string savePath)
    {
        var current=new MySqlConnectionStringBuilder(ConnectionString);var original=current.Database;current.Database="";
        if(database.Any(c=>!(char.IsAsciiLetterOrDigit(c)||c=='_')))throw new InvalidOperationException("Nom de base de restauration invalide.");
        using(var c=new MySqlConnection(current.ConnectionString)){c.Open();using var q=c.CreateCommand();q.CommandText=$"CREATE DATABASE `{database}` CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";q.ExecuteNonQuery();}
        var profile=new DatabaseProfile(current.Server,current.Port,database,current.UserID,current.Password);
        Configure(profile,savePath);var result=ConnectionString;ConnectionString=new MySqlConnectionStringBuilder(result){Database=original}.ConnectionString;return result;
    }
    sealed record Saved(string Host,uint Port,string Database,string User,string Password);
}
