// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

internal sealed partial class Studio4 {
    const string FanRiskTitle="Lüftersteuerung aktivieren?",PowerRiskTitle="Wattsteuerung aktivieren?";
    const string RiskDetail="Zu langsame Lüfter oder zu hohe Leistung können zu Überhitzung, Geräteschäden und Datenverlust führen. Getestet wurde nur das Xbox Ally X20.";
    const string RiskAction="Prüfe zuerst im Leerlauf beide Drehzahlen und die Temperatur. Stoppt ein Lüfter unerwartet oder steigt die Temperatur rasch, beende die Last und schalte beide Steuerungen aus.";
    const string RiskConsent="Mit der Bestätigung erkennst du die Risiken und die Microsoft-Lizenz für die mitgelieferte .NET-Laufzeit an.";
    const string RiskCancel="Abbrechen",RiskContinue="Verstanden und weiter";
    const string RiskRequired="Sicherheitshinweis bestätigen.";
    const string RuntimeTerms=@"Motor\Runtime\LICENSE.txt";
    // Persist independently of login switches, profiles, BIOS and app upgrades.
    const string RiskSetting="AcceptedControls";
    static int ReadNoticeMask(){
        using(var key=Registry.CurrentUser.OpenSubKey(SettingsKey)){
            var raw=key==null?null:key.GetValue(RiskSetting);
            return raw is int&&(int)raw>=0&&(int)raw<=3?(int)raw:0;
        }
    }
    static int AllowedAtLogin(int requested,int acknowledged){
        return requested & acknowledged & (FanFlag|WattFlag);
    }
    static void RecordNotice(int flag){
        int next=ReadNoticeMask()|flag;
        using(var key=Registry.CurrentUser.CreateSubKey(SettingsKey))
            key.SetValue(RiskSetting,next,RegistryValueKind.DWord);
    }
    Action afterNotice;
    int noticeIndex,noticeFlag,testAcknowledged;
    ScrollViewer termsView;
    bool ShowNotice(int flag,Action resume){
        if(afterNotice!=null)return true;
        try{if(((offline?testAcknowledged:ReadNoticeMask())&flag)!=0)return false;}
        catch{error=T(RiskRequired);Draw();return true;}
        EndHold();previousKeys=-1;repeatKey=0;noticeIndex=0;
        noticeFlag=flag;afterNotice=resume;Draw();return true;
    }
    void FinishNotice(bool accept){
        var next=afterNotice;
        if(next==null)return;
        afterNotice=null;termsView=null;previousKeys=-1;repeatKey=0;UsePointer();
        if(accept){
            try{
                if(offline)testAcknowledged|=noticeFlag;
                else RecordNotice(noticeFlag);
            }catch{error=T(RiskRequired);Draw();return;}
        }
        Draw();
        if(accept)next();
    }
    static void RiskText(Canvas panel,string text,int top,int height,int size,string color){
        var line=Text(panel,text,38,top,754,size,color);
        line.Height=height;line.TextWrapping=TextWrapping.Wrap;line.TextTrimming=TextTrimming.None;
    }
    void NoticeDialog(){
        foreach(UIElement el in root.Children){
            if(el is Button){el.IsEnabled=false;((Button)el).IsTabStop=false;}
        }
        if(outline!=null)outline.Visibility=Visibility.Hidden;
        var shade=At(root,new Canvas{Background=B("#CC070A0B")},0,0,DesignWidth,DesignHeight);
        Panel.SetZIndex(shade,50);
        var panel=At(shade,new Canvas(),185,80,830,515);
        Box(panel,0,0,830,515,"#202328",24);
        if(termsView!=null){
            Text(panel,"Microsoft .NET",38,28,750,27,White,true);
            var oldPanel=termsView.Parent as Panel;
            if(oldPanel!=null)oldPanel.Children.Remove(termsView);
            At(panel,termsView,38,89,754,311);
            var back=Key(panel,"Zurück",38,425,245,58,CloseTerms);
            if(!offline&&IsActive)back.Focus();
            return;
        }
        Text(panel,noticeFlag==FanFlag?FanRiskTitle:PowerRiskTitle,38,25,754,28,Gold,true);
        RiskText(panel,RiskDetail,87,94,20,White);
        RiskText(panel,RiskAction,186,108,19,White);
        Line(panel,38,304,792,304,Stroke);
        RiskText(panel,RiskConsent,322,84,17,Soft);
        var buttons=new[]{
            Key(panel,RiskCancel,38,425,184,58,delegate{FinishNotice(false);},Tile,17),
            Key(panel,"Microsoft .NET",238,425,218,58,OpenTerms,Tile,17,Sky),
            Key(panel,RiskContinue,472,425,320,58,delegate{FinishNotice(true);},Green,17)
        };
        buttons[1].ToolTip=RuntimeTerms;
        var focused=buttons[noticeIndex];
        focused.BorderBrush=B(Lime);focused.BorderThickness=new Thickness(3);
        if(!offline&&IsActive)focused.Focus();
    }
    void OpenTerms(){
        string body;
        try{body=offline?"Microsoft .NET":File.ReadAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,RuntimeTerms));}
        catch{body=T("Bitte das vollständige Paket entpacken.")+" "+RuntimeTerms;}
        termsView=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            Content=new TextBlock{Text=body,TextWrapping=TextWrapping.Wrap,FontSize=16,Foreground=B(White),Padding=new Thickness(0,0,15,0)}};
        Draw();
    }
    void CloseTerms(){termsView=null;noticeIndex=0;Draw();}
    void NoticeKeyPress(int key){
        if(termsView!=null){
            if(key==A||key==BBack)CloseTerms();
            else if(key==Down)termsView.PageDown();
            else if(key==Up)termsView.PageUp();
            return;
        }
        if(key==BBack){FinishNotice(false);return;}
        if(key==A){if(noticeIndex==1)OpenTerms();else FinishNotice(noticeIndex==2);return;}
        if(key==PadLeft||key==Up)noticeIndex=Math.Max(0,noticeIndex-1);
        else if(key==PadRight||key==Down)noticeIndex=Math.Min(2,noticeIndex+1);
        Draw();
    }
}
