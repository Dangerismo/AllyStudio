using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

internal sealed partial class Studio4 {
    const string SettingsKey=@"Software\AllyStudio";
    const string SelectionName="LoginControls";
    const int FanFlag=1,WattFlag=2;
    readonly DispatcherTimer loginTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
    int loginTries,loginMask,stableSlot=-1,remembered=-1;
    static int ReadMask(){
        using(var key=Registry.CurrentUser.OpenSubKey(SettingsKey)){
            var mask=key==null?null:key.GetValue(SelectionName);
            return mask is int&&((int)mask)>=0&&((int)mask)<=3?(int)mask:0;
        }
    }
    static void WriteMask(int mask){
        using(var key=Registry.CurrentUser.CreateSubKey(SettingsKey))key.SetValue(SelectionName,mask,RegistryValueKind.DWord);
    }
    static int ConfirmedFlags(bool fans,bool power){return (fans?FanFlag:0)|(power?WattFlag:0);}
    // Persist the global switches only after the hardware process confirms
    // either a saved override or the native limits for this profile.
    int ConfirmedSelection(){
        if(session==null||Status!="on")return -1;
        var r=session.PowerAt(activeSlot);
        if(r==null||FansRequested!=(r[2]=="1"))return -1;
        if(PowerRequested && !ConfirmsPower(r))return -1;
        if(!PowerRequested && r[3]=="active")return -1;
        return ConfirmedFlags(FansRequested,PowerRequested);
    }
    void Remember(int flags){
        if(offline||!autoStart||flags==remembered||exiting)return;
        try{WriteMask(flags);remembered=flags;}
        catch{note="Startoptionen konnten nicht gespeichert werden.";}
    }
    void ConfirmControls(){
        int flags=ConfirmedSelection();
        if(flags>=0)Remember(flags);
    }
    static bool LegacyLogin(){
        using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
            return key!=null&&String.Equals(key.GetValue(RunName) as string,LoginCommand(),StringComparison.OrdinalIgnoreCase);
    }
    static void SetLogin(bool enabled){
        if(enabled){
            Aufgaben.Register(false);
            if(!Aufgaben.LoginActive())throw new IOException("Anmeldeaufgabe konnte nicht überprüft werden.");
        }else Aufgaben.Remove(false);
        if(LegacyLogin())using(var key=Registry.CurrentUser.OpenSubKey(RunKey,true))key.DeleteValue(RunName,false);
    }
    static void EnsureHardware(bool silent){
        if(Aufgaben.Installed())return;
        if(!VerifyDevice())throw new IOException(T("Gerät oder BIOS nicht unterstützt."));
        if(silent)throw new IOException("Bitte die Hardware-Einrichtung in AllyStudio bestätigen.");
        var file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AllyStudio.Setup.exe");
        if(!File.Exists(file))throw new IOException("AllyStudio.Setup.exe fehlt. Bitte das vollständige Paket entpacken.");
        if(!Aufgaben.HasPawn()&&MessageBox.Show(T("AllyStudio benötigt den signierten PawnIO-Treiber. Den Treiber und die Windows-Aufgabe für den Hardwarezugriff einrichten?"),
                "AllyStudio",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)
            throw new IOException("Einrichtung abgebrochen.");
        PrepareHelper();
        RunInstaller(file,false);
        if(!Aufgaben.Installed())throw new IOException("Hardware-Einrichtung prüfen.");
    }
    static void RunInstaller(string file,bool remove){
        using(var install=Process.Start(new ProcessStartInfo(file,(remove?"--remove ":"--install ")+Aufgaben.Sid){
           WorkingDirectory=Path.GetDirectoryName(file),UseShellExecute=true,Verb="runas"
        })){
            if(!install.WaitForExit(150000)||install.ExitCode!=0)throw new IOException("Hardware-Einrichtung prüfen.");
        }
    }
    void BeginLogin(){
        if(offline||!autoStart||broken)return;
        try{
            remembered=ReadMask();
            loginMask=AllowedAtLogin(remembered,ReadNoticeMask());
            if(loginMask==0)return;
            EnsureHardware(true);
            loginTimer.Tick+=TryLogin;
            loginTimer.Start();
            TryLogin(null,EventArgs.Empty);
        }catch(Exception e){error=e.GetBaseException().Message;PauseIdle();}
    }
    void TryLogin(object sender,EventArgs args){
        if(exiting||session!=null||starting||!autoStart){loginTimer.Stop();return;}
        if(++loginTries>30){
            loginTimer.Stop();error="ASUS-Profil oder Sensoren noch nicht bereit. Bitte AllyStudio öffnen.";PauseIdle();return;
        }
        try{
            if(!verified)verified=VerifyDevice();
            if(amd==null){amd=new X20AMD();amd.Start();}
            ReadSensors();
        }catch{EndAMD();ready=false;}
        if(manualMode){
            loginTimer.Stop();PauseForMode(loginMask);Draw();return;
        }
        if(!ready||sensors==null||Math.Min(sensors[1],sensors[2])<1300){
            stableSlot=-1;
            if(chip=="—")EndAMD();
            return;
        }
        if(stableSlot!=activeSlot){stableSlot=activeSlot;return;}
        loginTimer.Stop();
        // A fresh profile uses ASUS limits. It must not clear the global watt switch.
        int flags=loginMask;
        if(flags==0){PauseIdle();return;}
        SelectActive();
        timer.Start();
        StartControl((flags&FanFlag)!=0,flags);
    }
}
