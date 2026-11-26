using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace Certif.Core;

public sealed partial class Store
{
    // La colonne existante conserve le hachage du mot de passe et l’empreinte facultative du code.
    static string NewRecoveryCode() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    public string? EnrollRecoveryCode(bool replace = false)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        var current = Require(db, tx);
        var credential = (string)Scalar(db, tx, "SELECT user_password FROM users WHERE id_user=@p0 FOR UPDATE", current.Id)!;
        if (credential.Contains('|') && !replace) return null;
        var code = NewRecoveryCode();
        Execute(db, tx, "UPDATE users SET user_password=@p0 WHERE id_user=@p1",
            credential.Split('|')[0] + "|" + TokenHash(code), current.Id);
        tx.Commit();
        return code;
    }

    public string RecoverPassword(string login, string code, string password)
    {
        if (password.Length < Passwords.MinimumLength)
            throw new InvalidOperationException("Utilisez au moins 4 caractères.");
        using var db = Open();
        using var tx = db.BeginTransaction();
        var account = VerifyRecoveryCode(db, tx, login, code);
        var replacement = NewRecoveryCode();
        Execute(db, tx, "UPDATE users SET user_password=@p0,failures=0,locked='' WHERE id_user=@p1", Passwords.Hash(password) + "|" + TokenHash(replacement), account.Id);
        Execute(db, tx, "DELETE FROM sessions WHERE userID=@p0", account.Id);
        Log(db, tx, account, "Récupération du mot de passe");
        tx.Commit();
        return replacement;
    }

    public void VerifyRecoveryCode(string login, string code)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        VerifyRecoveryCode(db, tx, login, code);
        tx.Commit();
    }

    static User VerifyRecoveryCode(MySqlConnection db, MySqlTransaction tx, string login, string code)
    {
        using var query = Cmd(db, tx, "SELECT id_user,user_login,user_name,user_role,active,user_password FROM users WHERE user_login=@p0 FOR UPDATE", login.Trim().ToLowerInvariant());
        User account;
        string[] credential;
        using (var reader = query.ExecuteReader())
        {
            if (!reader.Read()) throw InvalidCode();
            account = ReadUser(reader);
            credential = reader.GetString(5).Split('|');
        }
        string digest = TokenHash(code.Trim().ToUpperInvariant());
        if (!account.Active || credential.Length != 2 ||
            !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(credential[1]), Encoding.ASCII.GetBytes(digest)))
            throw InvalidCode();
        return account;
    }

    static UnauthorizedAccessException InvalidCode() => new("Identifiant ou code de secours invalide.");
}
