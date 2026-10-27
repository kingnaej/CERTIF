using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
namespace Certif.Core;

public static class Documents
{
    static readonly XNamespace W="http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    public static string MakeDocx(Kind kind,CertificateData data,string number,string output)
    {
        string source=Path.Combine(AppContext.BaseDirectory,"templates",kind.Template);
        if(!File.Exists(source))throw new FileNotFoundException("Le modèle Word est introuvable.",source);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        using var input=ZipFile.OpenRead(source);using var result=new MemoryStream();
        using(var zip=new ZipArchive(result,ZipArchiveMode.Create,true,Encoding.UTF8))
        foreach(var entry in input.Entries)
        {
            var target=zip.CreateEntry(entry.FullName,CompressionLevel.Optimal);
            using var from=entry.Open();using var to=target.Open();
            if(!Regex.IsMatch(entry.FullName,@"^word/(document|header\d+|footer\d+)\.xml$")){from.CopyTo(to);continue;}
            var xml=XDocument.Load(from);foreach(var paragraph in xml.Descendants(W+"p").ToArray())
            {
                string paragraphText=string.Concat(paragraph.Descendants(W+"t").Select(x=>x.Value));
                if(kind.Children&&paragraphText.Contains("{nomFamilleEnfant}"))
                {
                    var clones=data.Children.Select(c=>{var clone=new XElement(paragraph);Replace(clone,Replacements(kind,data,number,c));return clone;}).ToArray();
                    paragraph.ReplaceWith(clones);
                }
                else Replace(paragraph,Replacements(kind,data,number));
            }
            xml.Save(to);
        }
        File.WriteAllBytes(output,result.ToArray());return output;
    }
    static Dictionary<string,string> Replacements(Kind k,CertificateData d,string number,Child? child=null)
    {
        string V(string key)=>d.Values.GetValueOrDefault(key,"");
        var r=new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["{dateEmission}"]=V("date_emission"),["{prenomClient}"]=V("prenom"),["{nomClient}"]=V("nom"),
            ["{nom&PrenomClient}"]=d.Name.Trim(),["{nomDuClient}"]=V("nom"),["{prenomDuClient}"]=V("prenom"),
            ["{dateNaissance}"]=V("date_naissance"),["{lieuNaissance}"]=V("lieu_naissance"),
            ["{prenomduParentSouhaite}"]=V("prenom"),["{nomduParentSouhaite}"]=V("nom"),
            ["{profession}"]=V("profession"),["{domicile}"]=V("domicile"),["{nationalite}"]=V("nationalite"),
            ["{periodeResidenceTreichville}"]=V("periode_residence"),["{motif}"]=V("motif"),
            ["{niemeClient}"]=V("nieme_client"),["{anneeActuelle}"]=V("annee"),
            ["{dateFinValidite}"]=V("date_fin_validite"),["{nom&PrenomPere}"]=V("nom_prenom_pere") is {Length:>0} p?p:"........................",
            ["{nom&PrenomMere}"]=V("nom_prenom_mere") is {Length:>0} m?m:"........................",
            ["{nom&Prenom1erTemoin}"]=V("nom_prenom_temoin_1"),["{nom&Prenom2eTemoin}"]=V("nom_prenom_temoin_2"),
            ["{dateMariage}"]=V("date_mariage"),["{lieuMariage}"]=V("lieu_mariage"),
            ["{nom&PrenomPersonneMorte}"]=V("nom_prenom_personne_morte"),["{jourDeces}"]=V("jour_deces"),["{lieuDeces}"]=V("lieu_deces")
        };
        if(child!=null){r["{nomFamilleEnfant}"]=child.Nom;r["{prenomEnfant}"]=child.Prenom;r["{dateNaissance}"]=child.Naissance;r["{lieuNaissance}"]=child.Lieu;}
        return r;
    }
    static void Replace(XElement paragraph,Dictionary<string,string> replacements)
    {
        var nodes=paragraph.Descendants(W+"t").ToArray();var source=nodes.Select(x=>x.Value).ToArray();string all=string.Concat(source);if(all.Length==0)return;
        var starts=new int[nodes.Length];for(int i=1;i<nodes.Length;i++)starts[i]=starts[i-1]+source[i-1].Length;
        var output=nodes.Select(_=>new StringBuilder()).ToArray();var keys=replacements.Keys.OrderByDescending(x=>x.Length).ToArray();
        int pos=0,node=0;
        while(pos<all.Length)
        {
            while(node<nodes.Length&&pos>=starts[node]+source[node].Length)node++;
            if(node>=nodes.Length)break;
            string? key=keys.FirstOrDefault(x=>all.AsSpan(pos).StartsWith(x.AsSpan(),StringComparison.Ordinal));
            if(key is not null){output[node].Append(replacements[key]);pos+=key.Length;continue;}
            output[node].Append(source[node][pos-starts[node]]);pos++;
        }
        XName space=XNamespace.Xml+"space";
        for(int i=0;i<nodes.Length;i++)
        {
            string value=output[i].ToString();nodes[i].Value=value;
            bool preserve=value.Length>0&&(char.IsWhiteSpace(value[0])||char.IsWhiteSpace(value[^1]));
            nodes[i].SetAttributeValue(space,preserve?"preserve":null);
        }
    }
}
