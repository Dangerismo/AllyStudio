using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using F=System.Windows.Forms;

internal sealed partial class Studio4 {
    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName="AllyStudio";
    F.NotifyIcon tray;
    System.Drawing.Icon trayIcon;
    bool autoStart;
    volatile bool hiddenTray;
    static string LoginCommand(){
        return "\""+typeof(Studio4).Assembly.Location+"\" --tray";
    }
    static bool ReadLogin(){
        return Aufgaben.LoginActive();
    }
    void ToggleLogin(){
        bool value=!autoStart;
        if(offline){autoStart=value;Draw();return;}
        try{
            if(value){
                if(!verified)throw new IOException("Gerät oder BIOS nicht unterstützt.");
                starting=true;
                try{EnsureHardware(false);}finally{starting=false;}
            }
            SetLogin(value);
            autoStart=ReadLogin();
            if(autoStart!=value)throw new IOException();
            if(autoStart){
                remembered=-1;Remember(ConfirmedFlags(FansActive,PowerState=="active"));
            }else loginTimer.Stop();
            note=autoStart?"Windows-Start im Tray eingeschaltet.":"Windows-Start ausgeschaltet.";
        }catch(Exception e){note=T("Windows-Start prüfen.")+" "+T(e.GetBaseException().Message);}
        Draw();
    }
    void InitWindow(){
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        WindowState=WindowState.Maximized;
        try{autoStart=ReadLogin();}catch{autoStart=false;}
        StateChanged+=delegate{if(WindowState==WindowState.Minimized&&!hiddenTray)ToTray();};
    }
    void WindowButtons(){
        var min=Key(root,"—   Minimieren",923,16,176,48,ToTray,Tile,16);
        Announce(min,"Minimieren");min.ToolTip=T("Im Infobereich weiterlaufen lassen");
        var close=Key(root,"×",1111,16,61,48,delegate{if(!offline)Close();},Tile,28);
        Announce(close,"Beenden");close.ToolTip=T("AllyStudio beenden");
        LinkKey("Mit Windows starten",autoStart,15,220,ToggleLogin,560);
        languageButton=Key(root,"",15,618,220,46,ShowLanguages,Tile,15);
        var box=new System.Windows.Controls.Canvas{Width=216,Height=44};
        Glyph(box,"\uE774",12,11,18,Soft);
        Text(box,"Sprache",42,10,140,15,White,true);
        Glyph(box,"\uE76C",183,13,14,Soft);
        languageButton.Content=box;Announce(languageButton,"Sprache");
    }
    void PrepareTray(){
        if(tray!=null)return;
        using(var s=typeof(Studio4).Assembly.GetManifestResourceStream("Studio.ico"))
            trayIcon=new System.Drawing.Icon(s,32,32);
        var menu=new F.ContextMenuStrip();
        menu.Items.Add(T("AllyStudio öffnen"),null,delegate{RestoreWindow();});
        menu.Items.Add(T("Beenden"),null,delegate{Close();});
        tray=new F.NotifyIcon{Icon=trayIcon,Text="AllyStudio",ContextMenuStrip=menu};
        tray.MouseClick+=delegate(object sender,F.MouseEventArgs e){if(e.Button==F.MouseButtons.Left)RestoreWindow();};
    }
    void ToTray(){
        if(offline||starting||exiting||hiddenTray)return;
        PrepareTray();
        hiddenTray=true;
        EndHold();SuspendPad();PauseIdle();
        tray.Visible=true;
        Hide();
        ShowInTaskbar=false;
    }
    void RestoreWindow(){
        if(exiting)return;
        bool wasHidden=hiddenTray;
        hiddenTray=false;
        if(wasHidden){
            if(amd==null)try{amd=new X20AMD();amd.Start();}catch{EndAMD();}
            Tick();Draw();timer.Start();
        }
        ShowActivated=true;ShowInTaskbar=true;WindowState=WindowState.Maximized;
        Show();Activate();
        if(tray!=null)tray.Visible=false;
    }
    void PauseIdle(){
        if(!hiddenTray||session!=null)return;
        timer.Stop();EndAMD();
        if(error!=""&&tray!=null)tray.ShowBalloonTip(5000,"AllyStudio",T(error),F.ToolTipIcon.Warning);
    }
    void DisposeTray(){
        if(tray!=null){
            tray.Visible=false;
            tray.ContextMenuStrip.Dispose();
            tray.Dispose();
        }
        if(trayIcon!=null)trayIcon.Dispose();
    }
}
