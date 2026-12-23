// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using Microsoft.Win32;

internal static class Ally {
    const string Key=@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
    static string Read(string field){return Convert.ToString(Registry.GetValue(Key,field,""))??"";}
    internal static readonly string Firmware=Read("BIOSVersion");
    internal static readonly string Device=ProfileId(Read("SystemProductName"),Read("SystemFamily"));
    internal static readonly bool Handheld=IsAlly(Read("SystemManufacturer"),Read("SystemProductName"),Read("SystemFamily"));

    // Keep notebook controllers out of scope. Neither a model number nor a BIOS
    // version grants access. Actual interfaces must pass their own checks.
    internal static bool IsAlly(string vendor,string product,string family){
        if(!String.Equals(vendor,"ASUS",StringComparison.OrdinalIgnoreCase) &&
           !String.Equals(vendor,"ASUSTeK COMPUTER INC.",StringComparison.OrdinalIgnoreCase))return false;
        string[] words=((product??"")+" "+(family??"")).ToUpperInvariant().Split(' ','_','-','(',')');
        return Array.IndexOf(words,"ALLY")>=0;
    }
    // A profile identifier is only for defaults and separating users' saved files.
    internal static string ProfileId(string product,string family){
        string label=((product??"")+" "+(family??"")).ToUpperInvariant();
        foreach(string word in label.Split(' ','_','-','(',')')){
            if(word.Length<4||word.Length>12||!word.StartsWith("RC",StringComparison.Ordinal))continue;
            bool valid=true;
            foreach(char ch in word)if(!(ch>='A'&&ch<='Z'||ch>='0'&&ch<='9'))valid=false;
            if(valid)return word;
        }
        return "Ally";
    }
    internal static string ProfileName(string id){return (id=="RC74XA"?"X20":id)+"-Kurven.json";}
    internal static bool BaseModel{get{return Device=="RC73YA";}}
    internal static bool Reference{get{return Device=="RC74XA"&&Firmware=="RC74XA.303";}}
    internal static bool XboxX(string device){return device=="RC74XA"||device=="RC73XA";}
    internal static bool SupportsCpu(string code){
        switch((code??"").ToUpperInvariant()){
            case "PHOENIX":case "PHOENIX2":case "STRIXPOINT":case "VANGOGH":case "MERO":return true;
            default:return false;
        }
    }
    internal static int Nominal(string device,int slot){
        if(device=="RC73YA")return new[]{6,15,20}[slot%3];
        return XboxX(device)?new[]{13,17,35,13,17,25}[slot]:new[]{10,15,30,10,15,25}[slot];
    }
    internal static int SustainedMax(string device,int slot){
        if(device=="RC73YA")return 20;
        return slot>=3?25:XboxX(device)?35:30;
    }
    internal static void RequireFamily(){
        if(!Handheld)throw new IOException("An ASUS Ally handheld is required.");
    }
}
