using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Certif.Core;
public record Field(string Key,string Label,string Group,bool Required=true,bool Date=false);
public record Kind(string Key,string Label,string Description,string Template,bool Children,Field[] Fields);
public static class Catalog
{
    static Field F(string key,string label,string group="État civil",bool required=true,bool date=false)=>new(key,label,group,required,date);
    static Field[] Identity => [F("nom","Nom de famille"),F("prenom","Prénoms")];
    static Field[] Birth => [F("date_naissance","Date de naissance",date:true),F("lieu_naissance","Lieu de naissance")];
    static Field[] Witnesses => [F("nom_prenom_temoin_1","Premier témoin","Témoins"),F("nom_prenom_temoin_2","Second témoin","Témoins")];
    public static readonly Kind[] Kinds = [
      new("residence","Résidence","Attester le domicile d’un administré","Certificat de residence Template.docx",false,[..Identity,..Birth,F("profession","Profession","Résidence"),F("domicile","Domicile","Résidence"),F("nationalite","Nationalité","Résidence"),F("periode_residence","Année de début de résidence","Résidence"),F("motif","Motif de la demande","Document"),F("date_fin_validite","Fin de validité","Document",date:true)]),
      new("vie_majeur","Vie · majeur","Certifier l’existence d’une personne majeure","Certificats de vie majeur template.docx",false,[..Identity,..Birth,F("nom_prenom_pere","Nom et prénoms du père","Filiation",false),F("nom_prenom_mere","Nom et prénoms de la mère","Filiation",false),F("profession","Profession","Situation")]),
      new("vie_mineur","Vie · mineur","Certifier l’existence des enfants d’un parent","Certificats de vie mineur template.docx",true,Identity),
      new("entretien","Entretien","Déclarer les enfants à charge","Certificats d'entretien template.docx",true,Identity),
      new("non_remariage","Non-remariage","Établir une attestation avec témoins","Certificats de non remariage template.docx",false,[..Identity,..Witnesses]),
      new("non_divorce","Non-divorce","Reprendre les informations du modèle administratif","Certificats de non divorce non separation de corps template.docx",false,[..Identity,F("date_mariage","Date du mariage","Mariage",date:true),F("lieu_mariage","Lieu du mariage","Mariage"),F("nom_prenom_personne_morte","Nom et prénoms du défunt","Décès"),F("jour_deces","Date du décès","Décès",date:true),F("lieu_deces","Lieu du décès","Décès"),..Witnesses])
    ];
    public static Kind Get(string key)=>Kinds.Single(x=>x.Key==key);
    public static Dictionary<string,string> Validate(CertificateData data)
    {
        var errors=new Dictionary<string,string>(); var kind=Get(data.Kind);
        foreach(var f in kind.Fields){var v=data.Values.GetValueOrDefault(f.Key,"").Trim(); if(f.Required&&v.Length==0)errors[f.Key]="Ce champ est obligatoire."; else if(v.Length>255)errors[f.Key]="255 caractères maximum."; else if(f.Date&&v.Length>0&&!DateOnly.TryParseExact(v,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out _))errors[f.Key]="Saisissez une date réelle au format JJ/MM/AAAA.";}
        if(kind.Children){if(data.Children.Count is <1 or >7)errors["children"]="Ajoutez de 1 à 7 enfants.";for(int i=0;i<data.Children.Count;i++){var c=data.Children[i];if(string.IsNullOrWhiteSpace(c.Nom)||string.IsNullOrWhiteSpace(c.Prenom)||string.IsNullOrWhiteSpace(c.Lieu)||!DateOnly.TryParseExact(c.Naissance,"dd/MM/yyyy",CultureInfo.InvariantCulture,DateTimeStyles.None,out _)||new[]{c.Nom,c.Prenom,c.Lieu}.Any(x=>x.Length>255))errors["child"+i]=$"Enfant {i+1} : complétez les noms, le lieu et une date réelle.";}}
        if(data.Kind=="residence"&&(!int.TryParse(data.Values.GetValueOrDefault("periode_residence"),out int year)||year<1800||year>DateTime.Today.Year))errors["periode_residence"]="Saisissez une année entre 1800 et l’année actuelle.";
        return errors;
    }
}
public record Child(string Nom,string Prenom,string Naissance,string Lieu);
public class CertificateData {public string Kind{get;set;}="residence"; public Dictionary<string,string> Values{get;set;}=[];public List<Child> Children{get;set;}=[];public string Name=>Values.GetValueOrDefault("nom","")+" "+Values.GetValueOrDefault("prenom","");}
public record User(long Id,string Login,string Name,string Role,bool Active){public bool Admin=>Role=="admin";public string RoleLabel=>Admin?"Administrateur":"Secrétaire";public string State=>Active?"Actif":"Désactivé";}
public record Certificate(long Id,string Kind,string Name,string Number,int Version,string State,string Created,string Updated,string Author,string Json){public string UpdatedForDisplay=>DisplayDate.Format(Updated);public string Type=>Catalog.Get(Kind).Label; public string Status=>State=="archived"?"Archivé":State=="ready"?"Word + PDF":State=="pending"?"À générer":"Word seul / à reprendre";public CertificateData Data=>JsonSerializer.Deserialize<CertificateData>(Json)!;}
public record DocumentVersion(long Id,long CertificateId,int Version,string Docx,string? Pdf,string? Xps,string State,string Error,string Created){public string Label=>$"Version {Version} · {Created}";}
public record Audit(long Id,string At,string Actor,string Action,long? CertificateId,string Details){public string AtForDisplay=>DisplayDate.Format(At);}
internal static class DisplayDate
{
    internal static string Format(string value) => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : value;
}
public record Dashboard(int Total,int PdfMissing,int ActiveUsers,int Archived,int[] Monthly,Dictionary<string,int> Types);
public static class Passwords
{
    public const int MinimumLength = 4;
    public static string Hash(string password){var salt=RandomNumberGenerator.GetBytes(16);return string.Join('$',"pbkdf2_sha256","600000",Convert.ToHexString(salt),Convert.ToHexString(Rfc2898DeriveBytes.Pbkdf2(password,salt,600000,HashAlgorithmName.SHA256,32)));}
    public static bool Verify(string password,string stored){try{var p=stored.Split('|')[0].Split('$');if(p.Length!=4||p[0]!="pbkdf2_sha256"||!int.TryParse(p[1],out int rounds)||rounds<1||rounds>2000000)return false;return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(p[3]),Rfc2898DeriveBytes.Pbkdf2(password,Convert.FromHexString(p[2]),rounds,HashAlgorithmName.SHA256,32));}catch{return false;}}
    public static void Validate(string login,string name,string password){if(!Regex.IsMatch(login,@"^[a-zA-Z0-9_.-]{3,50}$"))throw new InvalidOperationException("Identifiant : 3 à 50 lettres, chiffres, points ou tirets.");if(string.IsNullOrWhiteSpace(name)||name.Length>180)throw new InvalidOperationException("Indiquez un nom complet de 180 caractères maximum.");if(password.Length<Passwords.MinimumLength)throw new InvalidOperationException("Utilisez un mot de passe d’au moins 4 caractères.");}
}
