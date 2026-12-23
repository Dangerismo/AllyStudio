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
    // The existing six IDs are shared by saved profiles and the hardware protocol.
    // Append Windows on AC and battery without changing the existing IDs.
    internal static readonly string[] ModeNames={"Leise","Leistung","Turbo","Windows"};
    internal const int ModeCount=4, SlotCount=8;
    internal static bool ValidSlot(int slot){return slot>=0 && slot<SlotCount;}
    internal static int ModeOf(int slot){return slot<6?slot%3:3;}
    internal static int SourceOf(int slot){return slot<6?slot/3:slot-6;}
    internal static int SlotOf(int mode,int source){
        if(mode<0||mode>=ModeCount||source<0||source>1)throw new ArgumentOutOfRangeException();
        return mode<3?mode+source*3:6+source;
    }
    internal static int Other(int slot){return SlotOf(ModeOf(slot),1-SourceOf(slot));}
    internal static int ResolveSlot(int raw,int policy,int locked,int source){
        if(locked!=0||source<0||source>1||raw<0||raw>3)return -1;
        // Windows (0) and Performance (2) share policy 0. Manual (4) belongs to ASUS.
        int expected=raw==1?2:raw==3?1:0;
        if(expected!=policy)return -1;
        return SlotOf(raw==0?3:raw-1,source);
    }
    internal static int ReferenceMode(int mode){return mode==3?1:mode;}
    // Shared by the editor and hardware process. Unknown boost limits
    // are resolved against the original AMD values before a write.
    internal static int Ceiling(string id,int slot,int rail,int stock){
        int max=rail==0?35:rail==1?45:55;
        if(id=="RC73YA")max=rail==0?20:stock>0?Math.Min(max,Math.Max(20,stock)):max;
        if(!XboxX(id)&&id!="RC73YA"){
            if(rail==0)max=SustainedMax(id,slot);
            if(stock>0&&(rail!=0||(id!="RC71L"&&id!="RC72LA")))max=Math.Min(max,stock);
        }
        if(SourceOf(slot)==1){
            // X20 allows testing up to 35/35/35. Preserve higher stock boosts.
            int floor=id=="RC74XA"?35:rail==0?25:0;
            if(stock>0||rail==0)max=Math.Min(max,Math.Max(floor,stock));
        }
        return max;
    }
    internal static int Nominal(string device,int slot){
        if(slot>=6)slot=SlotOf(1,SourceOf(slot)); // Windows uses the Performance reference until AMD reports limits.
        if(device=="RC73YA")return new[]{6,15,20}[slot%3];
        return XboxX(device)?new[]{13,17,35,13,17,25}[slot]:new[]{10,15,30,10,15,25}[slot];
    }
    internal static int SustainedMax(string device,int slot){
        if(device=="RC73YA")return 20;
        return SourceOf(slot)==1?25:XboxX(device)?35:30;
    }
    internal static void RequireFamily(){
        if(!Handheld)throw new IOException("An ASUS Ally handheld is required.");
    }
}
