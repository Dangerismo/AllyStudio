using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Win32;

// Wire, UI and logs use SPL / SPPT / FPPT. G-Helper expects fast before slow.
internal readonly record struct Budget(int Spl,int Slow,int Fast) {
 public bool Valid => Spl>=4 && Spl<=35 && Spl<=Slow && Slow<=45 && Slow<=Fast && Fast<=55;
 public override string ToString() => $"{Spl}/{Slow}/{Fast}";
 public static Budget Parse(string value){
  var v=value.Split('/');
  if(v.Length!=3)throw new IOException("Watt-Format");
  return new Budget(int.Parse(v[0]),int.Parse(v[1]),int.Parse(v[2]));
 }
 public Budget Resolve(Budget original){
  int spl=Spl==0?original.Spl:Spl;
  int slow=Slow==0?Math.Max(spl,original.Slow):Slow;
  int fast=Fast==0?Math.Max(slow,original.Fast):Fast;
  return new Budget(spl,slow,fast);
 }
}

internal interface IPowerDevice {
 int Slot();
 Budget Read();
 bool Write(Budget value);
}
internal sealed class RyzenDevice:IPowerDevice, IDisposable {
 readonly Assembly assembly;
 object service;
 public RyzenDevice(Assembly source){assembly=source;}
 object Call(string method,params object[] args) => service.GetType().InvokeMember(method,
   BindingFlags.Public|BindingFlags.Instance|BindingFlags.InvokeMethod,null,service,args);
 void Connect(){
  if(service!=null)return;
  service=Activator.CreateInstance(assembly.GetType("PawnIO.RyzenSmuService",true));
  try{
   if(!(bool)Call("Initialize",assembly) || !(bool)Call("CanSetTDP") ||
      !Ally.SupportsCpu(service.GetType().GetProperty("CpuCodeName").GetValue(service).ToString()))
     throw new IOException("RyzenSMU");
  }catch{Dispose();throw;}
 }
 [StructLayout(LayoutKind.Sequential)]struct SystemPower {public byte Line,Flags,Percent,Saver; public uint Seconds,Full;}
 [DllImport("kernel32.dll")]static extern bool GetSystemPowerStatus(out SystemPower status);
 public int Slot(){
  const string key=@"HKEY_LOCAL_MACHINE\SOFTWARE\ASUS\Armoury Crate Service\ThrottlePlugin\";
  if(!GetSystemPowerStatus(out var s)||s.Line>1)return -1;
  int mode=(int)Registry.GetValue(key+"External","SelectedMode",-1);
  int policy=(int)Registry.GetValue(key+"ROG ATKStatus","ThermalPolicyIndex",-1);
  if(mode<1||mode>3||policy!=(mode==1?2:mode-2)||(int)Registry.GetValue(key+"External","IsLocked",-1)!=0)return -1;
  return mode-1+(s.Line==1?0:3);
 }
 public Budget Read(){
  Connect();
  var obj=Call("GetPowerLimits")??throw new IOException("AMD-Lesefehler");
  int Get(string name){
   float w=(float)obj.GetType().GetProperty(name).GetValue(obj);
   if(!float.IsFinite(w)||w<1||w>150||Math.Abs(w-Math.Round(w))>0.05)throw new IOException("Wattwert nicht eindeutig");
   return (int)Math.Round(w);
  }
  return new Budget(Get("Stapm"),Get("Slow"),Get("Fast"));
 }
 public bool Write(Budget value){
  if(!value.Valid)throw new IOException("Wattbereich");
  Connect();
  return (bool)Call("SetAllLimits",value.Spl,value.Fast,value.Slow);
 }
 public void Dispose(){(service as IDisposable)?.Dispose();service=null;}
}

internal sealed class PowerLease {
 readonly IPowerDevice device;
 readonly Action<string> backup;
 int slot=-1,revision=-1;
 long verifyAt,settleUntil;
 Budget original,current,request;
 bool armed;
 string state="pending";
 readonly string profile;
 public PowerLease(IPowerDevice dev,Action<string> save,string profileId=null){
  device=dev;backup=save;profile=profileId??Ally.Device;
 }
 static bool InRange(Budget value,Budget stock,string id,int source){
  if(!value.Valid)return false;
  if(id=="RC73YA"&&(value.Spl<6||value.Spl>20||value.Slow>Math.Max(20,stock.Slow)||value.Fast>Math.Max(20,stock.Fast)))return false;
  if(!Ally.XboxX(id)&&id!="RC73YA"){
   if(value.Spl>Ally.SustainedMax(id,source)||value.Slow>stock.Slow||value.Fast>stock.Fast)return false;
   if(id!="RC71L"&&id!="RC72LA"&&value.Spl>stock.Spl)return false;
  }
  return source<3||(value.Spl<=Math.Max(25,stock.Spl)&&value.Slow<=stock.Slow&&value.Fast<=stock.Fast);
 }
 public string Report => state+" "+original+" "+current;
 public static bool Restore(IPowerDevice dev,int source,Budget before){
  if(source<0||source>=6||!before.Valid)return false;
  for(int n=0;n<3;n++)try{
   // A new ASUS profile owns its own limits. Never transfer the old profile's limits.
   if(dev.Slot()!=source)return true;
   dev.Write(before);
   System.Threading.Thread.Sleep(120);
   if(dev.Read()==before)return true;
  }catch{System.Threading.Thread.Sleep(120);}
  return false;
 }
 public void Release(){
  if(!armed)return;
  if(!Restore(device,slot,original))throw new IOException("AMD-Rückgabe prüfen. ASUS-Profil neu wählen.");
  armed=false;current=original;
  backup("clear");
 }
 public void Tick(int source,Budget wanted,int seq,long now){
  if(slot!=source){
   bool changing=slot!=-1;
   Release();
   slot=source;revision=-1;request=original=current=default;
   settleUntil=changing?now+2200:now;
   state="pending";
  }
  if(now<settleUntil)return;
  bool changed=seq!=revision||wanted!=request;
  if(!changed && (state!="active"||now<verifyAt))return;
  revision=seq;request=wanted;
  try{
   if(device.Slot()!=slot){state="pending";revision=-1;return;}
   if(wanted==default && armed){Release();state="stock";return;}
   current=device.Read();
   if(device.Slot()!=slot){state="pending";revision=-1;return;}
   if(!armed){
    original=current;
    if(!original.Valid){state="unsupported";return;}
   }
   if(wanted==default){state="stock";return;}
   var value=wanted.Resolve(original);
   if(!InRange(value,original,profile,slot)){
    Release();state="range";return;
   }
   if(!changed && current!=value){
    // A competing controller wins. Do not start a continuous write loop.
    armed=false;backup("clear");state="lost";return;
   }
   if(current!=value){
    if(!armed){backup("power "+slot+" "+original);armed=true;}
    if(device.Slot()!=slot){Release();state="pending";revision=-1;return;}
    bool ok=device.Write(value);
    System.Threading.Thread.Sleep(120);
    current=device.Read();
    if(!ok||current!=value||device.Slot()!=slot){Release();state="reject";return;}
   }
   state="active";verifyAt=now+10000;
  }catch{
   Release();state="unavailable";
  }
 }
}
