using System;
using System.IO;
using Microsoft.Win32;

// Shared by the editor, setup and hardware worker.
internal static class Ally {
    const string Key=@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
    internal static readonly string Firmware=Convert.ToString(Registry.GetValue(Key,"BIOSVersion",""));
    internal static readonly string Device=Identify(Convert.ToString(Registry.GetValue(Key,"SystemProductName","")),Firmware);
    internal static string Identify(string product,string bios){
        if(String.IsNullOrEmpty(product)||String.IsNullOrEmpty(bios))return "";
        var words=product.ToUpperInvariant().Split(' ','_','-');
        foreach(string model in new[]{"RC74XA","RC73XA","RC73YA"}){
            if(Array.IndexOf(words,model)<0||bios.Length!=10||!bios.StartsWith(model+".",StringComparison.OrdinalIgnoreCase))continue;
            for(int i=7;i<10;i++)if(bios[i]<'0'||bios[i]>'9')return "";
            if(model=="RC74XA"&&bios!="RC74XA.303")return "";
            return model;
        }
        return "";
    }
    internal static bool BaseModel{get{return Device=="RC73YA";}}
    internal static bool SupportsCpu(string code){
        if(Device=="")return false;
        return BaseModel?String.Equals(code,"Vangogh",StringComparison.OrdinalIgnoreCase)||code=="Mero":code=="StrixPoint";
    }
    internal static int Nominal(string device,int slot){
        if(device=="RC73YA")return new[]{6,15,20}[slot%3];
        return new[]{13,17,35,13,17,25}[slot];
    }
    internal static void Require(){
        if(Device=="")throw new IOException("Unsupported ROG Xbox Ally model or BIOS. "+Firmware);
    }
}
