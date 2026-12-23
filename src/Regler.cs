using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Diagnostics;
using System.Text;
using System.Threading;

internal static class Kennfeld {
 public static readonly int[] Temps={20,30,40,50,60,70,80};
 public const int Minimum=2000;
 public static int Limit(int rpm,int fan){return Math.Max(Minimum,Math.Min(fan==0?7600:7700,rpm));}
 static readonly int[][] Map={
 new int[]{18,19,20,21,22,23,24,25,26,27,28,29,30,31,35,40,45,50,55,60,65,70,75,80,85,90,95,96,97,98,99,100},
 new int[]{2055,2202,2348,2420,2510,2639,2729,2844,2937,3049,3147,3232,3332,3343,3685,4114,4445,4823,5133,5514,5765,6056,6341,6655,6823,7069,7284,7384,7409,7461,7513,7619},
 new int[]{2061,2193,2343,2417,2504,2632,2736,2844,2933,3045,3152,3242,3358,3363,3698,4146,4501,4867,5183,5557,5843,6143,6436,6717,6955,7187,7409,7461,7513,7565,7619,7728}
 };
 public static int Pwm(int fan,int rpm){
  var y=Map[fan+1];var x=Map[0];
  for(int i=1;i<y.Length;i++)if(rpm<=y[i]){
   int low=x[i-1]*255/100,high=x[i]*255/100;
   return Math.Max(FanFeedback.Min,(int)Math.Round(low+(rpm-y[i-1])*(high-low)/(double)(y[i]-y[i-1])));
  }
  return FanFeedback.Max;
 }
 public static int Interpolate(int[] x,int[] y,int t){
  if(t<=x[0])return y[0];
  for(int i=1;i<x.Length;i++)if(t<=x[i])return y[i-1]+(y[i]-y[i-1])*(t-x[i-1])/(x[i]-x[i-1]);
  return y.Last();
 }
 // Ratio of simultaneous readings. Keep last representative value outside measured bands.
 public static int Ratio(int m,int t){
  m=Ally.ReferenceMode(m);
  if(m==0)return Interpolate(new[]{32,37,42,47},new[]{1138,1138,1152,1129},t);
  if(m==1)return Interpolate(new[]{32,37,42,47,52,57,62},new[]{1133,1138,1138,1133,1143,1152,1133},t);
  return Interpolate(new[]{52,57,62,67,72},new[]{1111,1026,1000,1026,1083},t);
 }
 public static int Round10(int rpm){return (rpm+5)/10*10;}
 public static int Round50(int rpm){return (rpm+25)/50*50;}
 public static int[][] Points(StudioProfiles.Profile p,int m){
  // Estimate the original spread first, then move both lines by the same
  // number of rpm. Saturation only affects the displayed and commanded points.
  var reference=StudioProfiles.Default(Ally.SlotOf(m,0)).Rpm;
  int[] a=new int[Temps.Length],b=new int[Temps.Length];
  for(int i=0;i<Temps.Length;i++){
   int anchor=p.Rpm[i];
   int spread=p.Ratio?Round50(reference[i]*(Ratio(m,Temps[i])-1000)/1000):0;
   a[i]=Round50(Limit(anchor+p.Offset,0));
   b[i]=p.Ratio?Round50(Limit(anchor+spread+p.Offset,1)):a[i];
   if(i>0)b[i]=Math.Max(b[i-1],b[i]);
  }
  return new[]{a,b};
 }
 public static bool CanShift(StudioProfiles.Profile p,int mode,int delta){
  if(Math.Abs(p.Offset+delta)>6000)return false;
  if(delta<0 && p.Offset>0 || delta>0 && p.Offset<0)return true;
  var a=Points(p,mode);
  return delta<0 ? a[0].Last()>Minimum || a[1].Last()>Minimum :
                   a[0][0]<7600 || p.Ratio && a[1][0]<7700;
 }
 public static int[] Targets(StudioProfiles.Profile p,int m,int t){
  var points=Points(p,m);
  return new[]{Round10(Interpolate(Temps,points[0],t)),Round10(Interpolate(Temps,points[1],t))};
 }
}
internal sealed class FanSession:IDisposable {
 NamedPipeServerStream pipe;
 readonly ManualResetEventSlim disconnected=new ManualResetEventSlim(false);
 bool requested;
 StreamWriter writer;
 volatile bool linked,stopping;
 readonly Stopwatch startup=new Stopwatch();
 public Action Received;
 public int[] Targets;
 public sealed class Sample {
  public readonly int Slot,First,Second,Goal1,Goal2;
  public readonly bool Manual;
  public readonly long Ticks;
  public Sample(string[] r){
   if(r.Length!=12)throw new IOException("Motor-Version");
   Slot=int.Parse(r[1]);Manual=r[2]=="1";First=int.Parse(r[7]);Second=int.Parse(r[8]);
   Goal1=int.Parse(r[9]);Goal2=int.Parse(r[10]);Ticks=long.Parse(r[11]);
   if(First<1300||Second<1300||First>8200||Second>8200)throw new IOException("Drehzahl");
  }
  public bool Fresh(int slot,long now){return slot==Slot&&now>=Ticks&&now-Ticks<=Stopwatch.Frequency*3;}
 }
 public volatile Sample Latest;
 public bool Fans,Watts;
 public volatile string[] Report;
 public int Revision;
 public string[] PowerAt(int slot){
  var r=Report;
  return r!=null && r[1]==slot.ToString() && r[6]==Revision.ToString()?r:null;
 }
 public volatile string State="start",Error="";
 public bool Running{get{return requested&&!disconnected.IsSet;}}
 public void Start(){
  var acl=new System.IO.Pipes.PipeSecurity();
  var user=System.Security.Principal.WindowsIdentity.GetCurrent().User;
  acl.SetOwner(user);
  acl.AddAccessRule(new PipeAccessRule(user,PipeAccessRights.FullControl,System.Security.AccessControl.AccessControlType.Allow));
  string channel="AllyStudio."+user.Value+"."+Process.GetCurrentProcess().SessionId;
  pipe=new NamedPipeServerStream(channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl);
  new Thread(Receive){IsBackground=true}.Start();
  Aufgaben.Demand();
  requested=true;
  startup.Start();
 }
 void Receive(){
  try{
   pipe.WaitForConnection();
   writer=new StreamWriter(pipe,new UTF8Encoding(false)){AutoFlush=true};
   var reader=new StreamReader(pipe);
   string line;
   while((line=reader.ReadLine())!=null){
    if(line=="ready"){linked=true;continue;}
    if(line.StartsWith("on ")){
     var report=line.Split(' ');
     Latest=new Sample(report);Report=report;State="on";
     var notify=Received;if(notify!=null && !stopping)notify();
     continue;
    }
    if(line.StartsWith("error ")){Error=line.Substring(6);State="error";}
    else State=line;
   }
  }catch(Exception){if(!stopping){Error="Verbindung zum Motor fehlgeschlagen.";State="error";}}
  finally{
   linked=false;
   if(!stopping&&Error==""&&State!="auto"){Error="Motor hat die Verbindung beendet.";State="error";}
   disconnected.Set();
  }
 }
 int down,last=-1,previousMode=-1;
 public void Pulse(StudioProfiles profiles,StudioProfiles confirmed,int slot,int[] sensors,int hot,bool visible){
  if(State=="start" && startup.ElapsedMilliseconds>15000){Error="Motor antwortet nicht.";State="error";return;}
  if(!linked)return;
  var p=profiles.Fan(slot);
  int mode=profiles.CurveMode(slot);
  int t=Math.Max(sensors[0],hot-5);
  if(previousMode!=mode||last<0||t>=last){last=t;down=0;}
  else if(++down>=5){last=Math.Max(t,last-2);down=0;}
  previousMode=mode;
  var v=Targets=Kennfeld.Targets(p,mode,last);
  var pwr=Watts?confirmed.Modes[slot].WattCommand():new int[3];
  try{writer.WriteLine(string.Join(" ",new[]{Kennfeld.Pwm(0,v[0]),Kennfeld.Pwm(1,v[1]),sensors[0],sensors[1],sensors[2],(int)DateTimeOffset.UtcNow.ToUnixTimeSeconds(),slot,Fans?1:0,pwr[0],pwr[1],pwr[2],Revision,v[0],v[1],visible||State=="start"||PowerAt(slot)==null||Report[3]=="pending"||Fans!=(Report[2]=="1")?1:0}));}
  catch(IOException){Error="Verbindung zum Motor unterbrochen.";State="error";}
 }
 public void Dispose(){
  stopping=true;
  try{
   if(linked)try{writer.WriteLine("stop");}catch(IOException){}
   if(requested&&linked&&!disconnected.Wait(6500))Error="Rückgabe an ASUS prüfen.";
   if(requested&&State!="auto"&&Error=="")Error="Hardwareprozess ohne Bestätigung beendet.";
  }finally{if(pipe!=null)pipe.Dispose();}
 }
}
