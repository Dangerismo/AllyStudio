using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Security.Cryptography;
using Microsoft.Win32;

internal static class Aufgaben {
    internal static readonly string Sid=WindowsIdentity.GetCurrent().User.Value;
    internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"AllyStudio",Sid);
    internal static readonly string Host=Path.Combine(Root,"AllyStudio.Hardware.exe");
    internal static readonly string App=Assembly.GetExecutingAssembly().Location;
    internal static readonly string LoginTask="AllyStudio - Anmeldung - "+Sid;
    internal static readonly string HardwareTask="AllyStudio - Hardware - "+Sid;
    internal static string Hash(string file){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    static dynamic Connect(){
        dynamic svc=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));
        svc.Connect();return svc;
    }
    static dynamic Find(string name){
        dynamic folder=Connect().GetFolder(@"\");
        try{return folder.GetTask(name);}
        catch(COMException e){if((uint)e.ErrorCode==0x80070002)return null;throw;}
        catch(FileNotFoundException){return null;}
    }
    static bool Matches(dynamic job,string path,string arguments,int level){
        if(job==null)return false;
        dynamic def=job.Definition;
        if(def.Actions.Count!=1 || def.Principal.RunLevel!=level)return false;
        dynamic action=def.Actions.Item(1);
        return String.Equals((string)action.Path,path,StringComparison.OrdinalIgnoreCase)
            && String.Equals(((string)action.Arguments)??"",arguments,StringComparison.Ordinal);
    }
    internal static bool LoginActive(){
        dynamic job=Find(LoginTask);
        return Matches(job,App,"--tray",0)&&job.Enabled&&job.Definition.Triggers.Count==1;
    }
    internal static bool Installed(){
        try{
            if(!File.Exists(Host)||!File.Exists(Path.Combine(Root,"UI.sha256")))return false;
            if(Hash(App)!=File.ReadAllText(Path.Combine(Root,"UI.sha256")))return false;
            dynamic job=Find(HardwareTask);
            return Matches(job,Host,"",1)&&job.Enabled;
        }catch{return false;}
    }
    internal static bool HasPawn(){
        return Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\PawnIO","ImagePath",null)!=null;
    }
    public static void Register(bool hardware){
        dynamic svc=Connect(),def=svc.NewTask(0);
        string name=hardware?HardwareTask:LoginTask;
        string path=hardware?Host:App;
        def.RegistrationInfo.Description=hardware?"AllyStudio · Gerätezugriff nur auf Anforderung der geprüften App":"AllyStudio · bei der Anmeldung im Infobereich starten";
        def.Principal.UserId=Sid;def.Principal.LogonType=3;def.Principal.RunLevel=hardware?1:0;
        def.Settings.Enabled=true;
        def.Settings.DisallowStartIfOnBatteries=false;def.Settings.StopIfGoingOnBatteries=false;
        def.Settings.AllowDemandStart=true;def.Settings.StartWhenAvailable=true;
        def.Settings.ExecutionTimeLimit="PT0S";def.Settings.MultipleInstances=2;
        def.Settings.RunOnlyIfIdle=false;def.Settings.WakeToRun=false;
        if(!hardware){
            dynamic trigger=def.Triggers.Create(9);
            trigger.UserId=Sid;trigger.Enabled=true;
        }
        dynamic action=def.Actions.Create(0);
        action.Path=path;action.WorkingDirectory=Path.GetDirectoryName(path);
        if(!hardware)action.Arguments="--tray";
        dynamic root=svc.GetFolder(@"\");
        if(hardware){
            // The interactive user may start the installed job but cannot modify it.
            string acl="O:BAG:BAD:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;GRGX;;;"+Sid+")";
            root.RegisterTaskDefinition(name,def,6|16,Sid,null,3,acl);
        }else root.RegisterTaskDefinition(name,def,6,Sid,null,3,null);
    }
    public static void Remove(bool hardware){
        string name=hardware?HardwareTask:LoginTask;
        if(Find(name)!=null)Connect().GetFolder(@"\").DeleteTask(name,0);
    }
    internal static void Demand(){
        dynamic task=Find(HardwareTask);
        if(!Matches(task,Host,"",1) || !task.Enabled)throw new IOException("Hardware-Aufgabe fehlt.");
        task.Run(null);
    }
}
