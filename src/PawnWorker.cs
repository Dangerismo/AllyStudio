using System;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Text;
using System.Linq;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

class PawnWorker {
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GetNamedPipeServerProcessId(SafePipeHandle handle,out uint pid);
 static bool ApprovedEditor(NamedPipeClientStream connection){
  // An elevated token can have Administrators as its default owner.
  // Compare the pipe owner with the actual signed-in user instead.
  var owner=connection.GetAccessControl().GetOwner(typeof(SecurityIdentifier));
  if(!WindowsIdentity.GetCurrent().User.Equals(owner))return false;
  if(!GetNamedPipeServerProcessId(connection.SafePipeHandle,out var pid))return false;
  using var editor=Process.GetProcessById(checked((int)pid));
  if(editor.SessionId!=Process.GetCurrentProcess().SessionId||editor.ProcessName!="AllyStudio")return false;
  using var exe=File.OpenRead(editor.MainModule.FileName);
  return Convert.ToHexString(SHA256.HashData(exe))==File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"UI.sha256"));
 }
 static Bridge io;
 static Assembly components;
 class Bridge {
  object target;
  public Bridge(object t){target=t;}
  object Call(string n,params object[] args){return target.GetType().InvokeMember(n,BindingFlags.Public|BindingFlags.Instance|BindingFlags.InvokeMethod,null,target,args);}
  object Fan(int k){return Enum.ToObject(target.GetType().GetMethod("FanSpeed").GetParameters()[0].ParameterType,k);}
  public bool Initialize(Assembly a){return (bool)Call("Initialize",a);}
  public bool IsConnected(){return (bool)Call("IsConnected");}
  public int GetFanCount(){return (int)Call("GetFanCount");}
  public int GetCPUTemp(){return (int)Call("GetCPUTemp");}
  public int GetFanSpeed(int i){return (int)Call("GetFanSpeed",Fan(i));}
  public void FanControl(bool b){Call("FanControl",b);}
  public void FanSpeed(int i,float v,string s){Call("FanSpeed",Fan(i),v,s);}
 }
 static void Init(){
  Ally.RequireFamily();
  byte[] bin=File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Motor","GHelper.exe"));
  if(Convert.ToHexString(SHA256.HashData(bin))!="A052DEDE96AE0E0BA4664B52F16200B33898B01F38E72F6DF673215059401EB5")throw new Exception("Paket");
  var index=Encoding.ASCII.GetString(bin);
  Assembly a=null;
  foreach(string name in new[]{"System.Management.dll","HidSharpCore.dll","Microsoft.Win32.TaskScheduler.dll","FftSharp.dll","NAudio.Core.dll","NAudio.Wasapi.dll","NvAPIWrapper.dll","WinForms.DataVisualization.Utilities.dll","WinForms.DataVisualization.dll","GHelper.dll"}){
   int i=index.LastIndexOf(name,StringComparison.Ordinal)-26;
   a=System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromStream(new MemoryStream(bin,(int)BitConverter.ToInt64(bin,i),(int)BitConverter.ToInt64(bin,i+8)));
  }
  components=a;
  io=new Bridge(Activator.CreateInstance(a.GetType("GHelper.AsusSAIO")));
  if(!io.Initialize(a)||!io.IsConnected())throw new Exception("PawnIO");
 }
 static void Auto(){io.FanControl(false);}
 static int Main(string[] args){
  try{
   if(args.Length==1 && args[0]=="--check"){
    Init();
    int temp=io.GetCPUTemp();
    if(io.GetFanCount()!=2||temp<1||temp>100)return 6;
    for(int fan=0;fan<2;fan++){int rpm=io.GetFanSpeed(fan);if(rpm<0||rpm>8200)return 7;}
    return 0;
   }
   if(args.Length==1 && args[0]=="--backup"){
    if(Console.ReadLine()!="armed")return 1;
    Console.WriteLine("ready");
    bool fans=false;
    string[] restore=null;
    while(true){
     var next=System.Threading.Tasks.Task.Run(()=>Console.ReadLine());
     if(!next.Wait(5500)||next.Result==null)break;
     if(next.Result=="done")return 0;
     if(next.Result=="fans")fans=true;
     if(next.Result=="auto")fans=false;
     if(next.Result=="clear")restore=null;
     if(next.Result.StartsWith("power "))restore=next.Result.Split(' ');
    }
    Init();
    try{
     if(restore!=null){
      using var recovery=new RyzenDevice(components);
      if(!PowerLease.Restore(recovery,int.Parse(restore[1]),Budget.Parse(restore[2])))return 1;
     }
    }finally{if(fans)Auto();}
    return 0;
   }
   if(args.Length!=1||args[0]!="--scheduled")return 2;
   string channel="AllyStudio."+WindowsIdentity.GetCurrent().User.Value+"."+Process.GetCurrentProcess().SessionId;
   using var pipe=new NamedPipeClientStream(".",channel,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
   pipe.Connect(5000);
   try{if(!ApprovedEditor(pipe))return 3;}catch{return 8;}
   using var reader=new StreamReader(pipe);
   using var writer=new StreamWriter(pipe,new UTF8Encoding(false)){AutoFlush=true};
   try{
    using var gate=new Mutex(false,@"Local\X20Studio.RC74XA.Controller");
    try{if(!gate.WaitOne(0))throw new Exception("Andere Sitzung");}catch(AbandonedMutexException){}
    Init();
    if(io.GetFanCount()!=2)throw new Exception("Lüfteranzahl");
    using var backup=Process.Start(new ProcessStartInfo(Environment.ProcessPath,"\""+Assembly.GetExecutingAssembly().Location+"\" --backup"){RedirectStandardInput=true,RedirectStandardOutput=true,UseShellExecute=false,CreateNoWindow=true});
    backup.StandardInput.WriteLine("armed");
    if(backup.StandardOutput.ReadLine()!="ready")throw new Exception("Wache");
    using var amd=new RyzenDevice(components);
    var power=new PowerLease(amd,s=>backup.StandardInput.WriteLine(s));
    bool manual=false;
    try{
     int last1=-1,last2=-1,miss=0,previousSlot=-1;
     var fan1=new FanFeedback();var fan2=new FanFeedback();
     writer.WriteLine("ready");
     while(true){
      var task=reader.ReadLineAsync();
      if(!task.Wait(3500))throw new TimeoutException("Kein Signal vom Editor.");
      if(task.Result==null||task.Result=="stop")break;
      int[] v=task.Result.Split(' ').Select(int.Parse).ToArray();
      if(v.Length!=15||!Ally.ValidSlot(v[6])||v[7]<0||v[7]>1||v[11]<0)throw new IOException("App und Motor passen nicht zusammen.");
      var watts=new Budget(v[8],v[9],v[10]);
      if(Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-v[5])>3)throw new IOException("Sensordaten zu alt.");
      int t=io.GetCPUTemp();
      // The sensor bridge returns 0 for a transport failure. Re-read only
      // that sentinel before writing. A high reading always stops immediately.
      if(t==0){Thread.Sleep(40);t=io.GetCPUTemp();}
      if(t<1||t>=85||v[2]<1||v[2]>=85)throw new Exception("Temperatursensor prüfen (Controller "+t+" °C, ASUS "+v[2]+" °C).");
      if(v[0]<FanFeedback.Min||v[1]<FanFeedback.Min||v[0]>255||v[1]>255||
         v[12]<2000||v[12]>7600||v[13]<2000||v[13]>7700)throw new Exception("Lüfterziel");
      int x=io.GetFanSpeed(0),y=io.GetFanSpeed(1);
      long stamp=Stopwatch.GetTimestamp();
      if(Math.Min(x,y)<1300||Math.Max(x,y)>8200)throw new Exception("Drehzahl");
      int mismatch=Math.Max(Math.Abs(x-v[3]),Math.Abs(y-v[4]));
      if(!manual&&mismatch>700)throw new Exception("Drehzahl");
      if(mismatch>800){if(++miss>3)throw new Exception("Sensoren");}else miss=0;
      // Armoury Crate can reapply its policy even when both targets are unchanged.
      if(v[7]==0&&manual){
       Auto();manual=false;previousSlot=-1;
       backup.StandardInput.WriteLine("auto");
      }
      if(v[7]==1&&previousSlot!=v[6]){
       backup.StandardInput.WriteLine("fans");
       manual=true;io.FanControl(true);
       fan1.Reset();fan2.Reset();
       previousSlot=v[6];last1=last2=-1;
      }
      backup.StandardInput.WriteLine("live");
      if(manual){
       long now=Environment.TickCount64;
       int d1=fan1.Next(v[0],v[12],x,now),d2=fan2.Next(v[1],v[13],y,now);
       if(d1!=last1)io.FanSpeed(0,FanFeedback.Percent(d1),null);
       if(d2!=last2)io.FanSpeed(1,FanFeedback.Percent(d2),null);
       last1=d1;last2=d2;
      }
      power.Tick(v[6],watts,v[11],Environment.TickCount64);
      if(v[14]==0)continue;
      writer.WriteLine("on "+v[6]+" "+(manual?1:0)+" "+power.Report+" "+v[11]+
          " "+x+" "+y+" "+v[12]+" "+v[13]+" "+stamp);
     }
    }finally{
     try{power.Release();}finally{if(manual)Auto();}
     backup.StandardInput.WriteLine("done");
     backup.WaitForExit(2000);
    }
    writer.WriteLine("auto");
    return 0;
   }catch(Exception e){writer.WriteLine("error "+e.GetBaseException().Message.Replace('\n',' ').Replace('\r',' '));return 1;}
  }catch(Exception e){Console.Error.WriteLine(e.Message);return 2;}
 }
}
