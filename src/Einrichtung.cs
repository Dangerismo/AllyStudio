using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

// This is the only program that requests elevation. The payload manifest is
// embedded at build time. Copy verified bytes into a fresh, protected directory.
internal static class Einrichtung {
    const string Marker="X20-Installation-1";
    static string Source{get{return AppDomain.CurrentDomain.BaseDirectory;}}
    static void CheckDirectory(string path){
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Umgeleiteter Zielordner.");
        var owner=Directory.GetAccessControl(path).GetOwner(typeof(SecurityIdentifier)).Value;
        if(owner!="S-1-5-32-544"&&owner!="S-1-5-18")throw new IOException("Unerwarteter Eigentümer des Installationsordners.");
    }
    static void CreateProtected(string path){
        var acl=new DirectorySecurity();
        acl.SetSecurityDescriptorSddlForm("O:BAG:BAD:P(A;OICI;FA;;;BA)(A;OICI;FA;;;SY)(A;OICI;GRGX;;;BU)");
        Directory.CreateDirectory(path,acl);CheckDirectory(path);
    }
    static void CheckTarget(string path){
        if(!String.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),Path.GetDirectoryName(Aufgaben.Root),StringComparison.OrdinalIgnoreCase))
            throw new IOException("Invalid installation path.");
        CheckDirectory(path);
    }
    static void RemoveTree(string path){
        CheckTarget(path);
        Directory.Delete(path,true);
    }
    static void CheckInstall(){
        CheckTarget(Aufgaben.Root);
        if(File.ReadAllText(Path.Combine(Aufgaben.Root,"install.id"))!=Marker)throw new IOException("Unbekannter Installationsordner.");
    }
    static void CheckFamily(){
        Ally.RequireFamily();
    }
    // Only the two trusted absolute roots and embedded manifest names reach here.
    static string PayloadPath(string root,string relative){
        string path=root.TrimEnd('\\')+"\\"+relative;
        if(path.Length<240||path.StartsWith(@"\\?\",StringComparison.Ordinal))return path;
        if(path.StartsWith(@"\\",StringComparison.Ordinal))return @"\\?\UNC\"+path.Substring(2);
        return @"\\?\"+path;
    }
    static void CopyVerified(string dir){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload.sha256"))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line=="")continue;
                string hash=line.Substring(0,64),name=line.Substring(65);
                if(Path.IsPathRooted(name)||name.Contains("..")||name.Contains(":"))throw new IOException("Dateiliste");
                string src=PayloadPath(Source,name),dst=PayloadPath(dir,name);
                if(name=="AllyStudio.exe"){
                    if(Aufgaben.Hash(src)!=hash)throw new IOException("App und Einrichtung passen nicht zusammen.");
                    File.WriteAllText(Path.Combine(dir,"UI.sha256"),hash);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                using(var input=File.OpenRead(src))using(var output=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    input.CopyTo(output);
                if(Aufgaben.Hash(dst)!=hash)throw new IOException("Prüfsumme falsch für "+name);
            }
        }
        File.WriteAllText(Path.Combine(dir,"install.id"),Marker);
    }
    static int RunLocal(string path,string args){
        var info=new ProcessStartInfo(path,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(path)};
        foreach(string key in info.EnvironmentVariables.Keys.Cast<string>().ToArray())
            if(key.StartsWith("DOTNET_",StringComparison.OrdinalIgnoreCase)||key.StartsWith("CORECLR_",StringComparison.OrdinalIgnoreCase)||key.StartsWith("COR_",StringComparison.OrdinalIgnoreCase))
                info.EnvironmentVariables.Remove(key);
        info.EnvironmentVariables["DOTNET_EnableDiagnostics"]="0";
        info.EnvironmentVariables["PATH"]=Environment.SystemDirectory+";"+Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        using(var process=Process.Start(info)){
            if(!process.WaitForExit(90000))throw new IOException("Keine Rückmeldung von "+Path.GetFileName(path));
            return process.ExitCode;
        }
    }
    static void Install(string parent){
        CheckFamily();
        string stage=Path.Combine(parent,Guid.NewGuid().ToString("N")),old=stage+".old";
        CreateProtected(stage);
        bool replacing=Directory.Exists(Aufgaben.Root);
        try{
            if(replacing)CheckInstall();
            CopyVerified(stage);
            if(!Aufgaben.HasPawn()){
                var setup=Path.Combine(stage,"PawnIO_setup.exe");
                if(RunLocal(setup,"-install -silent")!=0||!Aufgaben.HasPawn())throw new IOException("PawnIO konnte nicht installiert werden.");
            }
            if(RunLocal(Path.Combine(stage,"Motor","Runtime","dotnet.exe"),"\""+Path.Combine(stage,"AllyStudio.Motor.dll")+"\" --check")!=0)
                throw new IOException("Die Prüfung des PawnIO-Zugriffs ist fehlgeschlagen.");
            CheckTarget(stage);
            if(replacing)Directory.Move(Aufgaben.Root,old);
            try{
                Directory.Move(stage,Aufgaben.Root);
                Aufgaben.Register(true);
            }catch{
                if(Directory.Exists(Aufgaben.Root))Directory.Move(Aufgaben.Root,stage);
                if(replacing)Directory.Move(old,Aufgaben.Root);
                throw;
            }
            if(replacing)RemoveTree(old);
        }finally{if(Directory.Exists(stage))RemoveTree(stage);}
    }
    [STAThread] static int Main(string[] args){
        try{
            if(args.Length<1 || args.Length>2 || (args[0]!="--install"&&args[0]!="--remove")){
                MessageBox.Show("Bitte AllyStudio.exe öffnen und dort die Einrichtung starten.","AllyStudio");
                return 2;
            }
            if(args.Length==2&&args[1]!=Aufgaben.Sid)throw new IOException("Die Einrichtung erfordert ein Administratorkonto mit derselben Windows-Anmeldung.");
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                throw new IOException("Bitte die Einrichtung in AllyStudio bestätigen.");
            string parent=Path.GetDirectoryName(Aufgaben.Root);
            if(!Directory.Exists(parent))CreateProtected(parent);
            CheckDirectory(parent);
            if(args[0]=="--remove"){
                if(Directory.Exists(Aufgaben.Root))CheckInstall();
                Aufgaben.Remove(false);Aufgaben.Remove(true);
                if(Directory.Exists(Aufgaben.Root))RemoveTree(Aufgaben.Root);
            }else Install(parent);
            return 0;
        }catch(Exception e){
            MessageBox.Show(e.GetBaseException().Message,"AllyStudio · Einrichtung",MessageBoxButtons.OK,MessageBoxIcon.Error);
            return 1;
        }
    }
}
