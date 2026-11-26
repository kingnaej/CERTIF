using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.IO;
namespace Certif.Desktop;
internal static class WordWorker
{
    static uint FindNewWord(HashSet<int> existing)
    {
        var until=DateTime.UtcNow.AddSeconds(10);
        do
        {
            foreach(var p in Process.GetProcessesByName("WINWORD"))
            using(p){if(!existing.Contains(p.Id))return (uint)p.Id;}
            Thread.Sleep(100);
        }while(DateTime.UtcNow<until);
        return 0;
    }
    public static async Task RenderAsync(string docx,string pdf,string xps)
    {
        var exe=Environment.ProcessPath??throw new InvalidOperationException("Exécutable CERTIF indisponible.");
        string pidFile=Path.Combine(Path.GetTempPath(),"CERTIF-Word-"+Guid.NewGuid().ToString("N")+".pid");
        var start=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
        start.ArgumentList.Add("--render");start.ArgumentList.Add(docx);start.ArgumentList.Add(pdf);start.ArgumentList.Add(xps);start.ArgumentList.Add(pidFile);
        using var process=Process.Start(start)??throw new InvalidOperationException("Impossible de démarrer la conversion Word.");
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try{await process.WaitForExitAsync(cts.Token);}catch(OperationCanceledException)
        {
            try{if(File.Exists(pidFile)&&uint.TryParse(File.ReadAllText(pidFile),out var pid)){using var word=Process.GetProcessById((int)pid);if(word.ProcessName.Equals("WINWORD",StringComparison.OrdinalIgnoreCase))word.Kill(true);}}catch{}
            try{process.Kill(true);}catch{}throw new TimeoutException("Word n’a pas terminé la conversion en 90 secondes. Vérifiez Word et relancez la génération.");
        }
        finally{try{File.Delete(pidFile);}catch{}}
        if(process.ExitCode!=0){string msg=await process.StandardError.ReadToEndAsync();if(string.IsNullOrWhiteSpace(msg))msg=await process.StandardOutput.ReadToEndAsync();throw new InvalidOperationException("La conversion Word a échoué. "+msg.Trim());}
        if(!File.Exists(pdf)||new FileInfo(pdf).Length<1000)throw new InvalidOperationException("Word n’a pas produit de PDF lisible.");
    }
    public static int Run(string[] args)
    {
        if(args.Length<4)return 2;dynamic? word=null;dynamic? doc=null;uint pid=0;
        try
        {
            var existing=Process.GetProcessesByName("WINWORD");var existingPids=new HashSet<int>();foreach(var p in existing)using(p)existingPids.Add(p.Id);
            Type type=Type.GetTypeFromProgID("Word.Application")??throw new InvalidOperationException("Microsoft Word n’est pas disponible sur ce poste.");
            word=Activator.CreateInstance(type)??throw new InvalidOperationException("Word n’a pas pu démarrer.");
            pid=FindNewWord(existingPids);if(pid==0)throw new InvalidOperationException("Impossible d’identifier le processus Word de conversion.");File.WriteAllText(args[3],pid.ToString());
            word.Visible=false;word.DisplayAlerts=0;
            doc=word.Documents.Open(Path.GetFullPath(args[0]),false,true,false,Type.Missing,Type.Missing,false,Type.Missing,Type.Missing,Type.Missing,false,true,Type.Missing,false,true,Type.Missing);
            doc.ExportAsFixedFormat(Path.GetFullPath(args[1]),17);
            try{doc.ExportAsFixedFormat(Path.GetFullPath(args[2]),18);}catch{}
            return File.Exists(args[1])?0:3;
        }
        catch(Exception ex){Console.Error.Write(ex.GetBaseException().Message);return 1;}
        finally{try{if(doc!=null)doc.Close(false);}catch{}try{if(word!=null)word.Quit(false);}catch{}try{if(doc!=null)Marshal.FinalReleaseComObject(doc);}catch{}try{if(word!=null)Marshal.FinalReleaseComObject(word);}catch{}GC.Collect();GC.WaitForPendingFinalizers();try{if(args.Length>3&&File.Exists(args[3]))File.Delete(args[3]);}catch{}}
    }
}
