$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$cs=Get-Content -LiteralPath (Join-Path $root 'src\Ryzen.cs') -Raw
$cs+=((Get-Content -LiteralPath (Join-Path $root 'src\Ally.cs') -Raw) -replace '(?m)^using .*?;\r?$','')
Add-Type -TypeDefinition ($cs + @'

public static class TestPower {
 sealed class Fake:IPowerDevice{
  public int slot,writes;
  public Budget current=new Budget(13,16,20);
  public bool reject,drop,missing;
  public Budget Read(){if(missing)throw new IOException();return current;}
  public bool Write(Budget v){
   writes++;
   if(!drop)current=v;
   if(reject){reject=false;return false;}
   return true;
  }
  public int Slot(){return slot;}
 }
 public static void Run(){
  int n=0;
  void Check(bool yes){if(!yes)throw new Exception("Test "+(n+1));n++;}
  Budget stock=new(13,16,20),desired=new(4,4,4);
  var dev=new Fake();
  string pending=null;
  var power=new PowerLease(dev,s=>pending=s,"RC74XA");
  power.Tick(0,default,0,0);
  Check(dev.writes==0 && power.Report.StartsWith("stock"));
  power.Tick(0,desired,1,1);
  Check(dev.writes==1&&dev.current==desired&&pending=="power 0 13/16/20");
  Check(power.Report=="active 13/16/20 4/4/4");
  power.Tick(0,desired,1,11000);
  Check(dev.writes==1);
  power.Tick(0,new Budget(7,10,14),2,12000);
  Check(dev.current==new Budget(7,10,14));
  power.Tick(0,default,3,12100);
  Check(dev.current==stock && pending=="clear");
  dev.drop=true;power.Tick(0,desired,4,13000);
  Check(dev.current==stock&&power.Report.StartsWith("reject"));
  dev.drop=false;dev.reject=true;power.Tick(0,desired,5,14000);
  Check(dev.current==stock&&power.Report.StartsWith("reject"));
  int count=dev.writes;
  power.Tick(0,new Budget(8,4,5),6,15000);
  Check(dev.writes==count&&power.Report.StartsWith("range"));
  power.Tick(0,new Budget(-1,4,4),7,16000);
  Check(dev.writes==count);
  power.Tick(0,desired,8,17000);
  dev.slot=1;dev.current=new Budget(17,19,25);
  power.Tick(1,new Budget(20,0,0),9,18000);
  Check(dev.current.Spl==17&&power.Report.StartsWith("pending"));
  power.Tick(1,new Budget(20,0,0),9,22000);
  Check(dev.current==new Budget(20,20,25));
  power.Release();
  Check(dev.current==new Budget(17,19,25));
  dev.missing=true;power.Tick(1,desired,10,23000);
  Check(power.Report.StartsWith("unavailable"));
  dev.missing=false;power.Tick(1,desired,11,24000);
  dev.current=new Budget(12,14,16);power.Tick(1,desired,11,35000);
  Check(power.Report.StartsWith("lost")&&dev.current==new Budget(12,14,16));
  Check(!PowerLease.Restore(dev,1,new Budget(120,120,120)));
  Check(PowerLease.Restore(dev,1,stock)&&dev.current==stock);
  dev.slot=3;power.Tick(3,new Budget(35,45,55),12,36000);
  power.Tick(3,new Budget(35,45,55),12,40000);
  Check(dev.current==stock&&power.Report.StartsWith("range"));
  var x20=new Fake{slot=5,current=new Budget(25,30,36)};
  var turbo=new PowerLease(x20,s=>pending=s,"RC74XA");
  Budget maxBattery=new(35,35,35);
  turbo.Tick(5,maxBattery,1,0);
  Check(x20.current==maxBattery&&turbo.Report=="active 25/30/36 35/35/35");
  turbo.Tick(5,maxBattery,1,11000);
  Check(x20.writes==1);
  turbo.Tick(5,new Budget(35,36,36),2,12000);
  Check(x20.current==new Budget(25,30,36)&&turbo.Report.StartsWith("range"));
  turbo.Tick(5,maxBattery,3,13000);
  Check(x20.current==maxBattery);
  x20.slot=-1;
  int beforeManual=x20.writes;
  turbo.Release();
  Check(x20.writes==beforeManual&&pending=="clear");
  foreach(int slot in new[]{6,7}){
   x20.slot=slot;x20.current=new Budget(17,19,25);
   turbo.Tick(slot,desired,4,15000L*slot);
   Check(x20.writes==beforeManual&&turbo.Report.StartsWith("pending"));
   turbo.Tick(slot,desired,4,15000L*slot+3000);
   Check(x20.current==desired);
   turbo.Release();
   Check(x20.current==new Budget(17,19,25));beforeManual=x20.writes;
  }
  Check(!PowerLease.Restore(x20,8,stock));
  Check(Ally.ResolveSlot(4,0,0,1)==-1 && Ally.ResolveSlot(4,1,0,0)==-1);
  Check(Ally.Ceiling("RC73XA",5,0,25)==25 && Ally.Ceiling("RC74XA",5,0,25)==35);
  for(int i=4;i<=35;i++){
   var mapped=new Budget(i,0,0).Resolve(stock);
   Check(mapped.Valid&&mapped.Slow==Math.Max(i,16)&&mapped.Fast==Math.Max(i,20));
  }
  foreach(var id in new[]{"RC71L","RC72LA","RC99TEST","RC73XA","RC73YA"}){
   var mock=new Fake();
   var controller=new PowerLease(mock,s=>{},id);
   controller.Tick(0,new Budget(9,12,16),1,0);
   Check(mock.current==new Budget(9,12,16));
   controller.Release();
   Check(mock.current==stock);
   mock.current=new Budget(30,40,50);
   int before=mock.writes;
   controller.Tick(0,new Budget(31,40,50),2,200);
   Check((mock.writes>before)==(id=="RC73XA"));
   controller.Release();
   if(id=="RC71L"||id=="RC72LA"||id=="RC99TEST"){
    before=mock.writes;
    controller.Tick(0,new Budget(30,41,50),3,400);
    Check(mock.writes==before);
    mock.slot=3;mock.current=new Budget(25,30,35);
    controller.Tick(3,new Budget(26,30,35),4,500);
    controller.Tick(3,new Budget(26,30,35),4,3500);
    Check(mock.writes==before);
   }
  }
  Console.WriteLine(n+" tests passed, simulated AMD device");
 }
}
'@)
[TestPower]::Run()
