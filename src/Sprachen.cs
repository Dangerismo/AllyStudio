using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

internal sealed partial class Studio4 {
    static readonly string[] Codes={"de","en","fr","es","it","pt-BR","ja","zh-CN"};
    static readonly string[] Languages={"Deutsch","English","Français","Español","Italiano","Português (Brasil)","日本語","简体中文"};
    static readonly Dictionary<string,string[]> Catalog=Translations();
    static int language;
    bool pickingLanguage;
    Button languageButton;
    int selection;
    static Dictionary<string,string[]> Translations(){
        var result=new Dictionary<string,string[]>();
        using(var reader=new StreamReader(typeof(Studio4).Assembly.GetManifestResourceStream("Sprachen.txt"))){
            string line;
            while((line=reader.ReadLine())!=null){
                if(line=="")continue;
                var row=line.Split('|');
                if(row.Length!=Codes.Length||Array.IndexOf(row,"")>=0)throw new InvalidDataException(line);
                result.Add(row[0],row);
            }
        }
        return result;
    }
    static void LoadLanguage(){
        language=1;
        try{
            var value=Registry.GetValue(@"HKEY_CURRENT_USER\"+SettingsKey,"Language","en") as string;
            int index=Array.IndexOf(Codes,value);
            if(index>=0)language=index;
        }catch{}
    }
    static string T(string s){
        if(language==0||String.IsNullOrEmpty(s))return s;
        string[] row;
        if(Catalog.TryGetValue(s,out row))return row[language];
        if(s.EndsWith(" senken"))return T(s.Substring(0,s.Length-7))+" −";
        if(s.EndsWith(" erhöhen"))return T(s.Substring(0,s.Length-8))+" +";
        if(s.EndsWith(" zurücksetzen"))return T(s.Substring(0,s.Length-" zurücksetzen".Length))+" · "+T("Zurücksetzen");
        if(s.StartsWith("Ziel   "))s=T("Ziel")+s.Substring(4);
        return s.Replace("U/min",Catalog["U/min"][language]);
    }
    void ShowLanguages(){
        selection=language;pickingLanguage=true;Draw();
    }
    void ChooseLanguage(int index){
        if(index>=0){
            if(!offline){
                try{using(var key=Registry.CurrentUser.CreateSubKey(SettingsKey))key.SetValue("Language",Codes[index]);}
                catch{note="Sprache konnte nicht gespeichert werden.";pickingLanguage=false;Draw();return;}
            }
            language=index;note="";
            if(tray!=null){
                tray.ContextMenuStrip.Items[0].Text=T("AllyStudio öffnen");
                tray.ContextMenuStrip.Items[1].Text=T("Beenden");
            }
            if(!offline)ReadSensors();
        }
        pickingLanguage=false;Draw();
        if(navigating)SelectPad(languageButton);
    }
    void LanguageDialog(){
        foreach(UIElement el in root.Children)if(el is Button)((Button)el).IsTabStop=false;
        Box(root,0,0,DesignWidth,DesignHeight,"#B0000000",0);
        Box(root,326,110,548,455,"#202328",24);
        Text(root,"Sprache",355,136,445,26,White,true);
        var close=Key(root,"×",797,127,53,49,delegate{ChooseLanguage(-1);},Tile,26);
        Announce(close,"Zurück");
        for(int i=0;i<Languages.Length;i++){
            int index=i;
            var button=Key(root,(i==language?"✓  ":"")+Languages[i],350+(i%2)*256,199+(i/2)*85,243,69,
                delegate{ChooseLanguage(index);},i==language?Green:Tile,19);
            if(i==selection){
                button.BorderThickness=new Thickness(3);
                button.BorderBrush=B("#ADFF59");
                if(!offline&&IsActive)button.Focus();
            }
        }
    }
    void LanguageKey(int key){
        if(key==A){ChooseLanguage(selection);return;}
        if(key==BBack){ChooseLanguage(-1);return;}
        if(key==PadLeft||key==PadRight)selection^=1;
        else if(key==Up||key==Down)selection=(selection+(key==Up?-2:2)+Languages.Length)%Languages.Length;
        Draw();
    }
}
