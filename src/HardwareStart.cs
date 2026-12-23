// Windowless task entry point. No input arguments, profile paths or commands
// are accepted from the caller. Install together with the protected runtime.
using System;
using System.IO;
using System.Diagnostics;
using System.Security.Principal;

internal static class HardwareStart {
    static int Main(string[] args){
        try{
            if(args.Length!=0)return 2;
            var user=WindowsIdentity.GetCurrent();
            if(!new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator))return 3;
            string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"AllyStudio",user.User.Value);
            if(!String.Equals(AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),root,StringComparison.OrdinalIgnoreCase))return 4;
            string host=Path.Combine(root,"Motor","Runtime","dotnet.exe");
            var start=new ProcessStartInfo(host,"\""+Path.Combine(root,"AllyStudio.Motor.dll")+"\" --scheduled"){
              WorkingDirectory=root,CreateNoWindow=true,UseShellExecute=false
            };
            var env=start.EnvironmentVariables;
            env.Clear();
            string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            env["SystemRoot"]=env["windir"]=windows;
            env["SystemDrive"]=Path.GetPathRoot(windows).TrimEnd('\\');
            env["PATH"]=Environment.SystemDirectory+";"+windows;
            env["ProgramFiles"]=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            env["ProgramData"]=Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            env["TEMP"]=env["TMP"]=Path.Combine(windows,"Temp");
            env["DOTNET_MULTILEVEL_LOOKUP"]="0";
            env["DOTNET_EnableDiagnostics"]="0";
            using(var p=Process.Start(start)){p.WaitForExit();return p.ExitCode;}
        }catch{return 5;}
    }
}
