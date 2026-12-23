using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;

internal sealed partial class Studio4 {
    static readonly string[] powerNames={"Dauerleistung","Längerer Boost","Kurze Spitzen"};
    bool holding;
    DispatcherTimer repeat;
    TouchDevice heldTouch;
    void BeginStep(Button b,Action act,TouchDevice touch){
        if(holding||!b.IsEnabled||starting||pickingLanguage)return;
        heldTouch=touch;
        holding=touch==null?root.CaptureMouse():touch.Capture(root);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        var location=LocationId(b);
        act();
        if(!holding)return;
        repeat=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(FirstRepeat)};
        repeat.Tick+=delegate{
            bool pressed=heldTouch!=null?heldTouch.Captured==root:Mouse.LeftButton==MouseButtonState.Pressed&&root.IsMouseCaptured;
            if(!holding||!pressed||!IsActive||!root.Children.OfType<Button>().Any(k=>CanUse(k)&&k.Tag==Repeatable&&LocationId(k)==location)){
                EndHold();return;
            }
            repeat.Interval=TimeSpan.FromMilliseconds(RepeatInterval(watch.ElapsedMilliseconds));act();
        };
        repeat.Start();
    }
    void EndHold(){
        holding=false;
        if(repeat!=null){repeat.Stop();repeat=null;}
        var touch=heldTouch;heldTouch=null;
        if(touch!=null&&touch.Captured==root)touch.Capture(null);
        if(root.IsMouseCaptured)root.ReleaseMouseCapture();
    }
    Button StepButton(Canvas parent,bool plus,double x,double y,double width,double height,string name,Action act){
        var b=Key(parent,plus?"+":"−",x,y,width,height,act,Tile,height>50?27:23);
        b.Tag=Repeatable;
        Announce(b,name);
        b.PreviewTouchDown+=(s,e)=>{e.Handled=true;BeginStep(b,act,e.TouchDevice);};
        b.PreviewMouseLeftButtonDown+=(s,e)=>{e.Handled=true;BeginStep(b,act,null);};
        return b;
    }
    bool EditingPower{get{return activeSlot>=0 && (Slot==activeSlot||Linked&&mode==Ally.ModeOf(activeSlot));}}
    string[] PowerReport{get{return session==null?null:session.PowerAt(activeSlot);}}
    string PowerState{get{var r=PowerReport;return r==null?(session==null?"off":"pending"):r[3];}}
    bool ConfirmsPower(string[] r){
        if(!PowerRequested||r==null||!Ally.ValidSlot(activeSlot))return false;
        if(r[3]=="active")return true;
        return r[3]=="stock" && r[4]!="0/0/0" && r[4]==r[5] && !saved.Modes[activeSlot].ApplyWatts;
    }
    bool PowerConfirmed{get{return ConfirmsPower(PowerReport);}}
    bool PowerFailed{get{return PowerRequested && PowerState!="pending" && !PowerConfirmed;}}
    string OriginalWatts{get{var r=PowerReport;return r==null||r[4]=="0/0/0"?"":r[4];}}
    string ConfirmedWatts{get{var r=PowerReport;return r==null?"":r[5];}}
    decimal? BasePower(int i){
        string original=OriginalWatts;
        if(EditingPower && original!="")return int.Parse(original.Split('/')[i]);
        // Confirmed by the AMD SMU on RC74XA.303. Never substitute AC values on battery.
        if(Slot==0&&(offline||Ally.Reference))return new[]{13,16,20}[i];
        return i==0?(decimal?)NominalWatts:null;
    }
    decimal FloorWatts(int i){
        if(i==0)return 4;
        decimal spl=PowerValue(0).Value;
        return i==1?spl:Math.Max(spl,PowerValue(1)??spl);
    }
    decimal? PowerValue(int i){
        if(item.Watts[i].HasValue)return item.Watts[i];
        decimal? baseline=BasePower(i);
        return baseline.HasValue?(decimal?)Math.Max(baseline.Value,FloorWatts(i)):null;
    }
    void RaiseBoosts(){
        for(int i=1;i<3;i++)
            if(item.Watts[i].HasValue && item.Watts[i]<FloorWatts(i))item.Watts[i]=FloorWatts(i);
    }
    int WattLimit(int i){
        int stock=0;
        if(EditingPower && OriginalWatts!="")int.TryParse(OriginalWatts.Split('/')[i],out stock);
        return Ally.Ceiling(offline?"RC74XA":Ally.Device,Slot,i,stock);
    }
    string LimitMessage(int i){
        string name=T(source==1?"Akku":"Netz")+" · "+T(powerNames[i])+" · ";
        if(item.Watts[i]<(StandardAlly?6:4))return name+(StandardAlly?6:4)+"–"+WattLimit(i)+" W";
        return name+T("maximal")+" "+WattLimit(i)+" W";
    }
    string CheckWatts(){
        for(int i=0;i<3;i++){
            decimal? w=item.Watts[i];
            if(!w.HasValue)continue;
            if(w.Value!=decimal.Truncate(w.Value)||w<(StandardAlly?6:4)||w>WattLimit(i))
                return LimitMessage(i);
            for(int j=0;j<i;j++)if(item.Watts[j]>w)return "Reihenfolge prüfen. SPL ≤ SPPT ≤ FPPT.";
        }
        return "";
    }
    string WattStatus(){
        if(error!="")return error;
        string invalid=CheckWatts();
        if(invalid!="")return invalid;
        if(!EditingPower||!PowerFailed||!item.Watts.SequenceEqual(original.Watts))return "";
        switch(PowerState){
          case "range":
            for(int i=0;i<3;i++)if(PowerValue(i)>WattLimit(i))return LimitMessage(i);
            return T(source==1?"Akku":"Netz")+" · SPL / SPPT / FPPT ≤ "+WattLimit(0)+"/"+WattLimit(1)+"/"+WattLimit(2)+" W";
          case "reject":return "AMD hat die Werte nicht bestätigt. Profil prüfen und erneut einschalten.";
          case "lost":return "Leistungsgrenzen wurden überschrieben. Bitte erneut einschalten.";
          case "unsupported":return "Die ursprünglichen AMD-Grenzen lassen sich nicht sicher wiederherstellen.";
          default:return "AMD-Grenzen nicht verfügbar. PawnIO und Profil prüfen.";
        }
    }
    int LinkIndex{get{return page==2?Ally.SlotOf(mode,1):Ally.SlotOf(data.CurveMode(Slot),0);}}
    bool Linked{get{return data.Linked[LinkIndex];}}
    Button LinkKey(string name,bool on,int x,int width,Action toggle,int y=96){
        var btn=Key(root,"",x,y,width,50,toggle,on?Green:Tile);
        Announce(btn,name);
        var content=new Canvas{Width=width-4,Height=46};
        Text(content,name,11,11,width-63,15,White,true);
        Box(content,width-54,12,39,22,on?"#A4F261":"#626A72",11);
        Box(content,width-(on?36:51),15,16,16,on?"#15491A":White,8);
        btn.Content=content;
        return btn;
    }
    void SyncWatts(){
        if(!Linked)return;
        if(!item.Watts[0].HasValue)item.Watts[0]=BasePower(0);
        data.Modes[Ally.Other(Slot)].Watts=(decimal?[])item.Watts.Clone();
    }
    void Choose(bool curves){
        bool together=curves && data.SharedMode>=0;
        if(curves){
            LinkKey("Alle Modi",together,280,148,delegate{
                if(together)mode=data.SharedMode;
                data.LinkModes(Slot);
                note=together?"Modi getrennt · noch speichern.":T(Ally.ModeNames[mode])+T(" für alle Modi übernommen · noch speichern.");
                Draw();
            });
        }
        Seg(root,Ally.ModeNames,mode,curves?436:280,96,curves?416:572,i=>{mode=i;note="";Draw();},!together);
        LinkKey("Netz & Akku",Linked,860,166,delegate{
            if(curves)data.LinkSources(Slot);
            else{data.Linked[LinkIndex]=!Linked;SyncWatts();}
            note=Linked?T(source==0?"Netz":"Akku")+T(" für beide übernommen · noch speichern."):"Stromquellen getrennt · noch speichern.";
            Draw();
        });
        Seg(root,new[]{"Netz","Akku"},source,1034,96,138,i=>{source=i;note="";Draw();},!Linked);
    }
    void Footer(bool changed,string message,Action reset,string label){
        Key(root,"Zurücksetzen",280,560,166,55,delegate{reset();note="";Draw();},Tile,16);
        string warning=page==2?WattStatus():error;
        string hint=warning!=""?warning:!String.IsNullOrEmpty(note)?note:message;
        if(!Paused&&activeSlot>=0&&!(page==1?EditingActive:EditingPower)&&warning==""){
            Key(root,"Aktives Profil öffnen",555,560,270,55,delegate{SelectActive();Draw();},Tile,16);
        }else Text(root,hint,462,575,470,15,warning!=""?Gold:changed?White:Soft).ToolTip=T(hint);
        padSave=Key(root,label,942,560,230,55,delegate{SavePage();},changed||broken||warning!=""?Tile:Green,17);
        padSave.IsEnabled=!broken && (page!=2||CheckWatts()=="");
    }
    void Step(int i,int delta){
        try{
            decimal v=Math.Max(StandardAlly?6:4,(PowerValue(i)??FloorWatts(i))+delta);
            if(delta>0&&v>WattLimit(i)){note=LimitMessage(i);EndHold();Draw();return;}
            if(PowerValue(i)==v){EndHold();return;}
            if(delta<0){
                for(int lower=i-1;lower>=0;lower--){
                    decimal? old=PowerValue(lower);
                    if(!old.HasValue||old.Value>v)item.Watts[lower]=v;
                }
            }
            item.Watts[i]=v;RaiseBoosts();SyncWatts();note="";Draw();
        }catch(OverflowException){EndHold();}
    }
    void Power(){
        Choose(false);
        Box(root,280,161,892,381,Card);
        string baseline=EditingPower&&OriginalWatts!=""?OriginalWatts:Slot==0&&(offline||Ally.Reference)?"13/16/20":NominalWatts.ToString();
        Text(root,T("ASUS-Profil")+"   ·   "+baseline+" W",305,178,327,18,White,true);
        string max="SPL "+T("maximal")+" "+WattLimit(0)+" W";
        if(EditingPower&&OriginalWatts!="")max="SPL / SPPT / FPPT "+T("maximal")+" "+WattLimit(0)+"/"+WattLimit(1)+"/"+WattLimit(2)+" W";
        Text(root,max+"   ·   "+T("Je Tipp 1 W"),638,180,506,15,Soft,false,TextAlignment.Right);
        string[] labels={"SPL   ·   Dauerhaft beim Spielen","SPPT   ·   Bis zu 2 Minuten","FPPT   ·   Bis zu 10 Sekunden"};
        for(int i=0;i<3;i++){
            int k=i,y=228+87*i;
            Line(root,305,y-13,1146,y-13,Stroke);
            Text(root,powerNames[i],305,y-1,345,20,White,true);
            Text(root,labels[i],305,y+32,385,15,Soft);
            decimal? val=PowerValue(i);
            var minus=StepButton(root,false,765,y,73,59,powerNames[i]+" senken",delegate{Step(k,-1);});
            var field=Text(root,val.HasValue?Watt(val.Value)+" W":"Auto ≥ "+Watt(FloorWatts(i))+" W",844,y+9,218,25,item.Watts[i]!=null||val!=BasePower(i)?Lime:White,true,TextAlignment.Center);
            if(field.Text.Length>10)field.FontSize=16;
            var plus=StepButton(root,true,1070,y,73,59,powerNames[i]+" erhöhen",delegate{Step(k,1);});
            plus.IsEnabled=!val.HasValue||val.Value<WattLimit(i);
            plus.ToolTip=LimitMessage(i);
            minus.IsEnabled=!val.HasValue||val.Value>(StandardAlly?6:4);
            if(item.Watts[i]!=null){
                var undo=Key(root,"Zurück",649,y+3,104,52,delegate{item.Watts[k]=null;RaiseBoosts();SyncWatts();note="";Draw();},Tile,15,Soft);
                Announce(undo,powerNames[i]+" zurücksetzen");
            }
        }
        Text(root,"Auto behält den ASUS-Boost bei und hebt ihn nur an, wenn die vorherige Grenze höher liegt.",305,478,847,15,Soft);
        Text(root,"Für ein gemeinsames Limit alle drei Werte gleich einstellen. Änderungen mit X speichern.",305,503,847,15,Soft);
        bool changed=!item.Watts.SequenceEqual(original.Watts)||Linked!=saved.Linked[LinkIndex];
        Footer(changed,changed?"Änderungen noch nicht gespeichert.":PowerConfirmed&&EditingPower?(PowerState=="stock"?"ASUS-Vorgaben":"Am Gerät bestätigt."):"SPL ≤ SPPT ≤ FPPT",delegate{
            item.Watts=new decimal?[3];
            if(Linked)data.Modes[Ally.Other(Slot)].Watts=new decimal?[3];
        },PowerRequested&&EditingPower?"Speichern & anwenden":"Werte speichern");
    }
    void HandleKey(object sender,KeyEventArgs e){
        if(holding)return;
        if(afterNotice!=null){
            if(e.Key==System.Windows.Input.Key.Tab){if(!e.IsRepeat)NoticeKeyPress(Keyboard.Modifiers==ModifierKeys.Shift?PadLeft:PadRight);}
            else HandlePadKey(e);
            e.Handled=true;return;
        }
        if(pickingLanguage){HandlePadKey(e);e.Handled=true;return;}
        if(HandlePadKey(e)){e.Handled=true;return;}
        if(e.Key==System.Windows.Input.Key.S && Keyboard.Modifiers==ModifierKeys.Control){
            if(SaveAll()){note="Alle Änderungen lokal gespeichert.";Draw();}e.Handled=true;
        }
    }
}
