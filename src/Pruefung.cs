using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Collections.Generic;

internal sealed partial class Studio4 {
    static int checks;
    static void Expect(bool ok,string context){
        if(!ok)throw new InvalidOperationException(context);
        checks++;
    }
    static IEnumerable<Button> Buttons(Canvas c){
        foreach(UIElement el in c.Children){
            if(el is Button)yield return (Button)el;
            if(el is Canvas)foreach(var b in Buttons((Canvas)el))yield return b;
        }
    }
    void Press(string caption){
        if(!offline)throw new InvalidOperationException();
        var btn=Buttons(root).FirstOrDefault(b=>b.Visibility==Visibility.Visible &&
            (AutomationProperties.GetName(b)==caption || (b.Content as string)==caption));
        Expect(btn!=null && btn.IsEnabled,"Schaltfläche "+caption);
        btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    void CheckSelectors(bool modes,bool power){
        foreach(string caption in X20Model.Names.Concat(new[]{"Netz","Akku"})){
            var btn=Buttons(root).Single(b=>(b.Content as string)==caption);
            Expect(btn.IsEnabled==(X20Model.Names.Contains(caption)?modes:power),"Auswahl "+caption);
            if(!btn.IsEnabled){
                int before=Slot;
                btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Expect(Slot==before,"Gesperrt "+caption);
            }
        }
    }
    static bool IsSupportButton(Button b){
        var row=b.Content as StackPanel;
        return PadName(b)=="buy me a coffee" && (b.ToolTip as string)==SupportUrl &&
            row!=null && row.Children.OfType<TextBlock>().Single().Text=="buy me a coffee" &&
            b.Width==230 && b.Height==41 && b.Background.ToString()==B(Card).ToString() &&
            row.Children.OfType<System.Windows.Shapes.Path>().Single().Stroke.ToString()==b.Foreground.ToString();
    }
    static string PadName(Button b){
        var id=AutomationProperties.GetName(b);
        return id==""?b.Content as string:id;
    }
    void CheckRoutes(string name){
        var all=PadButtons();
        var map=all.ToDictionary(b=>b,b=>new[]{Up,Down,PadLeft,PadRight}.Select(k=>NextPad(b,k)).ToArray());
        foreach(var start in all){
            var seen=new HashSet<Button>{start};
            var todo=new Queue<Button>();todo.Enqueue(start);
            while(todo.Count>0)foreach(var next in map[todo.Dequeue()])if(seen.Add(next))todo.Enqueue(next);
            var missing=all.Except(seen).Select(PadName);
            Expect(seen.Count==all.Length,name+" ab "+PadName(start)+" unerreichbar: "+String.Join(", ",missing));
        }
    }
    static void CheckPad(string path,bool render){
        var w=new Studio4(true,path);
        long time=1;
        Action<int> tap=k=>{w.PadInput(k,time++);w.PadInput(0,time++);};
        w.CheckRoutes("Start");
        w.SelectPad(w.Sidebar());
        w.PadInput(A,0);w.PadInput(A,1000);
        Expect(Side(w.padFocus)&&!w.Dirty,"A beim Start ignorieren");
        w.PadInput(0,1001);time=1002;
        tap(Down);tap(Down);Expect(PadName(w.padFocus)=="Mit Windows starten","Windows-Start");
        tap(A);Expect(w.autoStart,"Startschalter");tap(A);tap(Up);tap(Up);
        Expect(PadName(w.padFocus)=="Kurveneditor","Menü");
        tap(A);Expect(w.page==1&&PadName(w.padFocus)=="Leiser","Kurven öffnen");
        w.CheckRoutes("Alle gekoppelt");
        w.PadInput(A,time);w.PadInput(A,time+420);
        Expect(w.item.Offset==-50,"Wiederholungsverzögerung");
        w.PadInput(A,time+510);w.PadInput(A,time+720);w.PadInput(0,time+730);time+=740;
        Expect(w.item.Offset==-150&&PadName(w.padFocus)=="Leiser","Gehaltene Taste");
        tap(PadRight);Expect(PadName(w.padFocus)=="Kühler","Leiser nach Kühler");
        tap(A);Expect(w.item.Offset==-100,"Kühler");
        tap(PadRight);Expect(PadName(w.padFocus)=="80 °C senken","Zur Punktliste");
        for(int i=0;i<6;i++)tap(Up);
        Expect(PadName(w.padFocus)=="20 °C senken","Alle Zeilen");
        tap(PadRight);tap(A);w.Draw();
        Expect(PadName(w.padFocus)=="20 °C erhöhen"&&w.item.Rpm[0]==2950,"Fokus nach Änderung");
        w.Screen("Gamepad",render);
        tap(XSave);Expect(!w.Dirty&&StudioProfiles.Read(path).Fan(0).Offset==-100,"X speichert");
        tap(RB);Expect(w.page==2,"Rechte Schultertaste");w.CheckRoutes("Watt");
        tap(PadRight);tap(A);w.CheckRoutes("Watt mit Zurücksetzen");
        tap(LB);Expect(w.page==1,"Linke Schultertaste");
        tap(Up);Expect(PadName(w.padFocus)=="Alle Modi","Modusschalter");
        w.PadInput(A,time);w.PadInput(A,time+900);w.PadInput(0,time+901);time+=910;
        Expect(w.data.SharedMode<0,"Schalter nur einmal betätigen");
        w.CheckRoutes("Modi getrennt");
        w.Press("Netz & Akku");w.CheckRoutes("Alle getrennt");
        w.Press("Alle Modi");w.CheckRoutes("Netz getrennt");
        w.item.Offset=-1050;w.Draw();
        w.SelectPad(w.PadButtons().Single(b=>PadName(b)=="40 °C senken"));
        w.PadInput(A,time);w.PadInput(A,time+450);w.PadInput(A,time+600);w.PadInput(A,time+790);
        w.PadInput(A,time+950);w.PadInput(0,time+951);time+=960;
        Expect(Kennfeld.Points(w.item,0)[0][2]==2000&&CanUse(w.padFocus),"Halten endet an der Grenze");
        w.CheckRoutes("Mehrere Punkte am Minimum");
        w.item.Offset=-6000;w.Draw();w.CheckRoutes("Untergrenze");
        w.item.Offset=6000;w.Draw();w.CheckRoutes("Obergrenze");
        tap(BBack);Expect(w.page==1&&Side(w.padFocus),"B zurück");
        w.SuspendPad();w.PadInput(Down,time);Expect(PadName(w.padFocus)=="Kurveneditor","Kein Durchreichen nach Fokuswechsel");
    }
    static void ValidateLayout(Canvas c,string id){
        foreach(FrameworkElement el in c.Children){
            if(el is Canvas)ValidateLayout((Canvas)el,id);
            if(el is Button && ((Button)el).Content is Canvas)ValidateLayout((Canvas)((Button)el).Content,id);
            if(el is TextBlock){
                var tx=(TextBlock)el;
                var ft=new FormattedText(tx.Text,De,FlowDirection.LeftToRight,
                    new Typeface(tx.FontFamily,tx.FontStyle,tx.FontWeight,tx.FontStretch),tx.FontSize,tx.Foreground,1.0);
                if(tx.TextWrapping==TextWrapping.Wrap){
                    ft.MaxTextWidth=tx.Width;
                    Expect(ft.Height<=tx.Height+2,"Warntext "+id+" · "+tx.Text+" "+ft.Height+" / "+tx.Height);
                }else if(ft.Width>tx.Width+2)throw new InvalidOperationException("Text zu breit in "+id+" · "+tx.Text+" "+ft.Width+" / "+tx.Width);
            }
        }
    }
    // Render the actual editors with an offline example. Never read or set device values.
    void GuideScreens(int lang,bool render){
        if(!offline)throw new InvalidOperationException();
        language=lang;
        data=StudioProfiles.Fresh();
        data.LinkModes(0);
        mode=source=activeSlot=0;
        var profile=data.Modes[0];
        profile.Offset=-700;
        data.SyncCurve(0);
        profile.Watts=new decimal?[]{9,12,16};
        profile.ApplyWatts=true;
        saved=data.Copy();
        int t=46;
        var target=Kennfeld.Targets(profile,0,t);
        var report=("on 0 1 active 13/16/20 9/12/16 0 "+(target[0]+12)+" "+(target[1]-17)+" "+
            target[0]+" "+target[1]+" "+System.Diagnostics.Stopwatch.GetTimestamp()).Split(' ');
        session=new FanSession{Fans=true,Watts=true,State="on",Latest=new FanSession.Sample(report),Report=report};
        sensors=new[]{t,target[0],target[1]};chip="9 W";currentName=T("Leise")+"  ·  "+T("Netz");
        Go(1);
        SelectPad(PadButtons().Single(b=>PadName(b)==T("Leiser")));
        Screen("Guide-Fans-"+Codes[lang],render,2);
        Go(2);
        SelectPad(padSave);
        Screen("Guide-Power-"+Codes[lang],render,2);
        session=null;
    }
    void Screen(string id,bool write,int scale=1){
        root.Measure(new Size(DesignWidth,DesignHeight));root.Arrange(new Rect(0,0,DesignWidth,DesignHeight));root.UpdateLayout();
        var legend=new Rect(Canvas.GetLeft(padHelp),Canvas.GetTop(padHelp),padHelp.Width,padHelp.Height);
        Expect(legend.Bottom<=DesignHeight&&legend.Right<=DesignWidth,"Controller-Hilfe im Bild");
        foreach(var b in root.Children.OfType<Button>()){
            var area=new Rect(Canvas.GetLeft(b),Canvas.GetTop(b),b.Width,b.Height);
            area.Inflate(4,4);
            Expect(!area.IntersectsWith(legend),"Controller-Hilfe über "+PadName(b));
        }
        ValidateLayout(root,id);
        if(!write)return;
        var img=new RenderTargetBitmap(DesignWidth*scale,DesignHeight*scale,96*scale,96*scale,PixelFormats.Pbgra32);
        img.Render(root);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
        using(var f=File.Create("Studio-"+id+".png"))enc.Save(f);
    }
    static int CheckProgram(string op){
        if(op=="--einrichten"){
            bool migrate=LegacyLogin();
            EnsureHardware(false);
            if(migrate)SetLogin(true);
            Console.WriteLine("Hardware "+Aufgaben.Installed()+"  Login "+ReadLogin());
            return 0;
        }
        if(op=="--entfernen"){
            System.Threading.EventWaitHandle running;
            if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\AllyStudio.Open",out running)){
                running.Dispose();throw new IOException("Please close AllyStudio first.");
            }
            RunInstaller(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"AllyStudio.Setup.exe"),true);
            if(LegacyLogin())SetLogin(false);
            WriteMask(0);
            return 0;
        }
        if(op=="--anmeldung-pruefen"){
            Console.WriteLine("Aufgabe "+ReadLogin()+"  Hardware "+Aufgaben.Installed()+"  Schalter "+ReadMask());
            return 0;
        }
        if(op=="--pruefen"){
            Console.WriteLine("Device "+Ally.Device+" BIOS "+Ally.Firmware);
            var live=new Studio4(false);live.timer.Stop();
            try{
                Console.WriteLine(live.currentName+"  "+live.temp.Text+"  "+live.chip+"  "+live.fan1.Text+" / "+live.fan2.Text);
                Console.WriteLine("Firmware "+live.verified+"  Steuerung "+live.Status);
                Console.WriteLine("XInput "+ConnectedPad());
                return live.verified && live.sensors!=null && live.chip!="—"?0:1;
            }finally{live.EndAMD();}
        }
        bool render=op=="--render";
        if(!render && op!="--test")return 2;
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"X20Studio-"+Guid.NewGuid().ToString("N")));
        var path=Path.Combine(dir.FullName,"Pruefung.json");
        try {
            var example=StudioProfiles.Default(0);
            foreach(int expected in new[]{3300,3350,3400,3450,3500}){
                Expect(Kennfeld.Points(example,0)[1][1]==expected,"50 RPM Lüfter 2");
                example.Edit(1,50);
            }
            foreach(string model in new[]{"RC74XA","RC73XA","RC73YA","RC71L","RC72LA","RC99TEST"}){
                string name="ROG Ally "+model+"_"+model;
                Expect(Ally.IsAlly("ASUSTeK COMPUTER INC.",name,"")&&Ally.ProfileId(name,"")==model,"Erkennung "+model);
                Expect(Ally.ProfileName(model)==(model=="RC74XA"?"X20":model)+"-Kurven.json","Profiltrennung "+model);
                int turbo=model=="RC73YA"?20:Ally.XboxX(model)?35:30;
                Expect(Ally.Nominal(model,2)==turbo,"Turbo Netz");
                Expect(Ally.Nominal(model,5)==(model=="RC73YA"?20:25),"Turbo Akku");
            }
            Expect(Ally.IsAlly("ASUS","ROG XBOX Ally X RC74XA RC74XA",""),"X20 Familie");
            Expect(Ally.IsAlly("ASUS","Unknown","ROG Ally"),"Unbekannte Kennung");
            Expect(!Ally.IsAlly("ASUS","ROG Notebook","")&&!Ally.IsAlly("Unknown","ROG Ally",""),"Fremdgerät");
            Expect(Ally.SupportsCpu("Phoenix")&&Ally.SupportsCpu("Phoenix2")&&!Ally.SupportsCpu("Unknown"),"SMU");
            CheckPad(path,render);
            File.Delete(path);
            var w=new Studio4(true,path);
            w.Screen("Start",render);
            w.Press("Kurveneditor");
            w.Screen("Kurven",render);
            w.CheckSelectors(false,false);
            Expect(Kennfeld.Temps.SequenceEqual(new[]{20,30,40,50,60,70,80}),"Raster");
            w.Press("20 °C erhöhen");Expect(w.item.Rpm[1]==2950,"Flache Kurve");w.Press("Zurücksetzen");
            w.Press("50 °C erhöhen");
            var custom=Kennfeld.Points(w.item,0);
            for(int i=0;i<32;i++)w.Press("Leiser");
            var shifted=Kennfeld.Points(w.item,0);
            for(int f=0;f<2;f++)for(int j=0;j<7;j++)
                Expect(shifted[f][j]==Math.Max(2000,custom[f][j]-1600),"Einheitliche Absenkung");
            w.Screen("Leiser",render);
            w.Press("Kurven speichern");
            w.data=StudioProfiles.Read(path);w.Draw();
            Expect(w.data.Modes[3].Offset==-1600,"Offset gespeichert");
            for(int i=0;i<32;i++)w.Press("Kühler");
            for(int f=0;f<2;f++)Expect(Kennfeld.Points(w.item,0)[f].SequenceEqual(custom[f]),"Form erhalten");
            w.Press("Zurücksetzen");
            Expect(w.item.SameFan(StudioProfiles.Default(0)),"Vorgabe");
            w.Press("ASUS-Verhältnis");w.Press("Kühler");w.Press("Kurven speichern");
            Expect(!w.Dirty&&Enumerable.Range(0,6).All(i=>!w.saved.Fan(i).Ratio&&w.saved.Fan(i).Offset==50),"Alle sechs synchron");
            w.Press("Netz & Akku");w.CheckSelectors(false,true);
            w.Press("Akku");w.Press("20 °C erhöhen");w.Press("Kurven speichern");
            Expect(w.saved.Fan(0).Rpm[0]==2900&&w.saved.Fan(5).Rpm[0]==2950,"Modi je Stromquelle");
            w.Press("Alle Modi");w.CheckSelectors(true,true);
            w.Press("Leistung");Expect(w.item.SameFan(StudioProfiles.Default(1)),"Leistung");
            w.Press("Turbo");Expect(w.item.SameFan(StudioProfiles.Default(2)),"Turbo");
            w.CheckSelectors(true,false);w.Press("20 °C erhöhen");w.Press("Kurven speichern");
            var pairSave=StudioProfiles.Read(path);
            Expect(pairSave.Linked[2]&&pairSave.Modes[2].Rpm[0]==3550&&pairSave.Modes[5].Rpm[0]==3550,"Akku auf Netz");
            w.Press("Alle Modi");w.CheckSelectors(false,false);w.Press("Kurven speichern");
            var joined=StudioProfiles.Read(path);
            Expect(joined.SharedMode==2,"Wechsel der Referenz");
            for(int i=0;i<6;i++)for(int t=15;t<=85;t++){
                var target=Kennfeld.Targets(joined.Fan(i),joined.CurveMode(i),t);
                Expect(target.SequenceEqual(Kennfeld.Targets(joined.Modes[5],2,t)),"Zielwerte unabhängig vom Slot");
            }
            w.Screen("Synchron",render);
            w.Press("Alle Modi");w.Press("Netz & Akku");w.Press("20 °C senken");w.Press("Kurven speichern");
            Expect(!w.saved.Linked[2]&&w.saved.Modes[2].Rpm[0]==3550&&w.saved.Modes[5].Rpm[0]==3500,"Entkoppelt");
            w.Screen("Getrennt",render);
            for(int m=0;m<3;m++){
                var test=StudioProfiles.Default(m);
                for(int d=-6000;d<=6000;d+=50){
                    test.Offset=d;
                    var pts=Kennfeld.Points(test,m);
                    foreach(var line in pts)Expect(line.Min()>=2000&&line.Max()<=7700&&line.SequenceEqual(line.OrderBy(x=>x)),"Grenzen");
                    for(int i=0;i<7;i++)Expect(Kennfeld.Targets(test,m,Kennfeld.Temps[i])[0]==pts[0][i],"Grafik und Regler");
                }
            }
            var legacy=StudioProfiles.Fresh();legacy.Version=5;
            foreach(var p in legacy.Modes)p.Rpm=new[]{2000,2300,3500,4100,6000};
            File.WriteAllText(path,StudioProfiles.Encode(legacy));
            Expect(StudioProfiles.Read(path).Fan(0).Rpm.SequenceEqual(new[]{2000,2000,2200,2700,3500,4100,6000}),"Migration");
            for(int i=0;i<6;i++){
                w.mode=i%3;w.source=i/3;w.activeSlot=i;w.Draw();w.Screen("Profil"+i,false);
                foreach(int t in Enumerable.Range(20,66)){
                    var pair=Kennfeld.Targets(w.item,w.mode,t);
                    Expect(pair.All(x=>x%10==0),"Ziele auf Zehner");
                    for(int f=0;f<2;f++){
                       int v=Kennfeld.Pwm(f,pair[f]);
                       Expect(v>=FanFeedback.Min&&v<=FanFeedback.Max,"Ansteuerung");
                    }
                    if(!w.item.Ratio)Expect(pair[0]==pair[1],"Synchron");
                }
            }
            w.Press("Watt-Editor");w.Screen("Watt",render);
            Expect(w.padSave.Background.ToString()==B(Green).ToString(),"Gespeichert ist grün");
            w.Step(0,-1);
            Expect(w.padSave.Background.ToString()==B(Tile).ToString()&&w.padSave.IsEnabled,"Geändert ist grau und bedienbar");
            w.Press("Zurücksetzen");
            for(int flags=0;flags<=3;flags++){
                Expect(ConfirmedFlags((flags&1)!=0,(flags&2)!=0)==flags,"Schalter merken");
                Expect(LoginFlags(flags,true)==flags&&LoginFlags(flags,false)==(flags&1),"Nur freigegebene Wattprofile wiederherstellen");
            }
            w.Press("Netz & Akku");w.CheckSelectors(true,false);w.Step(0,-1);w.Press("Werte speichern");
            Expect(w.saved.Linked[5]&&!w.saved.Linked[2]&&w.saved.Modes[2].Watts.SequenceEqual(w.saved.Modes[5].Watts),"Watt separat");
            w.Press("Leise");w.Press("Netz");w.activeSlot=0;w.Draw();
            Expect(w.PowerValue(0)==13&&w.PowerValue(1)==16&&w.PowerValue(2)==20,"AMD Leise am Netz");
            for(int i=0;i<3;i++){
                w.Step(i,-50);
                Expect(w.PowerValue(i)==4,"4 W verknüpft");
            }
            w.Screen("Watt4",render);
            w.CheckRoutes("Watt an Untergrenze");
            foreach(var key in powerNames){
                var minus=Buttons(w.root).Single(b=>PadName(b)==key+" senken");
                Expect(!minus.IsEnabled,"Untergrenze "+key);
            }
            w.Step(0,8);Expect(w.item.Watts.SequenceEqual(new decimal?[]{12,12,12}),"Boost folgt SPL");
            w.Step(1,3);Expect(w.item.Watts.SequenceEqual(new decimal?[]{12,15,15}),"FPPT folgt SPPT");
            w.Step(2,-1);Expect(w.item.Watts.SequenceEqual(new decimal?[]{12,14,14}),"SPPT folgt FPPT");
            w.Step(0,-2);Expect(w.item.Watts.SequenceEqual(new decimal?[]{10,14,14}),"Boost bleibt erhalten");
            w.Press("Werte speichern");
            Expect(w.saved.Modes[0].WattCommand().SequenceEqual(new[]{10,14,14}),"Reihenfolge der Wattwerte");
            w.item.Watts=new decimal?[]{35,45,50};w.Draw();
            for(int j=49;j>=5;j--){
                w.Press("Kurze Spitzen senken");
                Expect(w.item.Watts.SequenceEqual(new decimal?[]{Math.Min(35,j),Math.Min(45,j),j}),"FPPT senkt alle");
            }
            w.Step(1,-1);Expect(w.item.Watts.SequenceEqual(new decimal?[]{4,4,5}),"SPPT senkt SPL");
            w.SelectPad(w.PadButtons().Single(b=>PadName(b)=="Kurze Spitzen erhöhen"));
            w.PadInput(0,2000);w.PadInput(A,2100);w.PadInput(A,2599);
            Expect(w.item.Watts[2]==6,"Wattwert einmal vor Verzögerung");
            w.PadInput(A,2600);w.PadInput(A,2799);w.PadInput(A,2800);w.PadInput(0,2810);w.PadInput(0,3200);
            Expect(w.item.Watts[2]==8,"Wattwert wiederholen und anhalten");
            w.Press("Zurücksetzen");w.Press("Werte speichern");
            Expect(!w.saved.Modes[0].ApplyWatts,"Originalwerte");
            w.Step(0,10);
            Expect(w.PowerValue(1)==23&&w.PowerValue(2)==23,"Original-Boost folgt SPL");
            w.Press("Zurücksetzen");
            w.Press("Leistung");w.Step(0,3);
            Expect(w.PowerValue(0)==20&&w.item.Watts[1]==null&&w.item.Watts[2]==null,"Automatischer Boost");
            w.Screen("AutoBoost",render);w.Press("Zurücksetzen");w.Press("Leise");
            var report=("on 0 1 active 13/16/20 4/4/4 0 2917 2933 2930 2930 "+System.Diagnostics.Stopwatch.GetTimestamp()).Split(' ');
            w.session=new FanSession{Fans=true,Watts=true,State="on",Latest=new FanSession.Sample(report),Report=report};
            w.sensors=new[]{31,2900,2900};w.chip="4 W";w.UpdateReadings();
            Expect(w.fan1.Text==Rpm(2920)&&w.fan2.Text==Rpm(2930)&&w.requested.Text.Contains(Rpm(2930)),"Zehnerschritte und Ziele");
            Expect(!w.session.Latest.Fresh(3,System.Diagnostics.Stopwatch.GetTimestamp()),"Keine fremden Drehzahlen");
            Expect(!w.session.Latest.Fresh(0,System.Diagnostics.Stopwatch.GetTimestamp()+5*System.Diagnostics.Stopwatch.Frequency),"Keine alten Drehzahlen");
            w.hiddenTray=true;w.sensors[1]=2700;w.UpdateReadings();w.Draw();
            Expect(w.fan1.Text==Rpm(2920),"Im Tray keine Aktualisierung");
            w.hiddenTray=false;w.sensors[1]=2900;
            w.item.Watts=new decimal?[]{4,4,4};w.currentName="Leise  ·  Netz";w.Draw();
            w.SelectPad(w.PadButtons().Single(b=>PadName(b)=="Studio-Steuerung aktiv"));
            w.Screen("WattAktiv",render);w.CheckRoutes("Watt aktiv");
            Expect(w.FansActive&&w.PowerState=="active","Bestätigung");
            w.session.Revision++;
            Expect(w.PowerState=="pending","Keine alte Bestätigung übernehmen");
            w.session=null;
            w.UpdateReadings();
            Expect(w.fan1.Text==Rpm(2900)&&w.fan2.Text==Rpm(2900),"Rückfall auf ASUS");
            w.hiddenTray=true;w.timer.Start();w.Tick();
            Expect(!w.timer.IsEnabled,"Kein Sensor-Timer im Tray ohne Regelung");w.hiddenTray=false;
            for(int i=FanFeedback.Min;i<=255;i++)
                Expect((byte)(255f*FanFeedback.Percent(i)/100f)==i,"Feiner PWM-Schritt "+i);
            for(int f=0;f<2;f++){
              Expect(Kennfeld.Pwm(f,2000)==45&&Kennfeld.Pwm(f,2500)==56,"Messpunkte");
              for(int i=2001;i<=7700;i++)Expect(Kennfeld.Pwm(f,i)>=Kennfeld.Pwm(f,i-1),"Monotonie");
            }
            for(int drift=-125;drift<=125;drift+=5){
                var test=new FanFeedback();int pwm=66,changes=0;
                for(int second=0;second<70;second++){
                    int rpm=2930+drift+40*(pwm-66)+(second%3-1)*4;
                    int next=test.Next(66,2930,rpm,second*1000);
                    if(next!=pwm)changes++;
                    if(second<4)Expect(next==66,"Einschwingen");
                    if(second>=30)Expect(next==pwm&&Math.Abs(rpm-2930)<=30,"Stabile Regelung");
                    pwm=next;
                }
                Expect(changes<=4,"Kein Pendeln");
                Expect(test.Next(180,6100,2921,71000)==180,"Lastanstieg");
                test.Reset();Expect(test.Next(66,2930,6100,72000)==66,"Profilwechsel");
            }
            var edge=new FanFeedback();int last=65,switches=0;
            for(int i=0;i<80;i++){
                int next=edge.Next(65,2930,last==65?2890:2965,1000L*i);
                if(next!=last)switches++;
                last=next;
            }
            Expect(switches<3,"Kein Pendeln zwischen zwei Nachbarwerten");
            w.session=null;w.data=w.saved.Copy();w.mode=0;w.source=0;w.activeSlot=0;
            w.note=w.error="";w.currentName="";w.Go(1);
            w.SelectPad(w.languageButton);w.DoPad(A);Expect(w.pickingLanguage,"Sprachmenü");
            w.DoPad(PadRight);w.DoPad(A);Expect(language==1&&!w.pickingLanguage,"English");
            for(int i=0;i<Codes.Length;i++){
                language=i;w.Go(1);w.Screen("Fans-"+Codes[i],render&&i==1);
                Expect(w.PadButtons().Count(IsSupportButton)==1,"Ko-fi fan editor");
                w.Go(2);w.Screen("Power-"+Codes[i],render&&i==1);
                Expect(w.PadButtons().Count(IsSupportButton)==1,"Ko-fi power editor");
            }
            language=1;
            w.Go(1);
            var support=w.PadButtons().Single(b=>PadName(b)=="buy me a coffee");
            Expect((string)support.ToolTip=="https://ko-fi.com/dangerismo","Ko-fi URL");
            w.Press("buy me a coffee");
            w.CheckRoutes("Ko-fi");
            w.GuideScreens(1,render);
            w.GuideScreens(0,render);
            int confirmed=0;
            for(int i=0;i<Codes.Length;i++){
                language=i;
                w.ShowNotice(FanFlag,delegate{confirmed++;});
                w.Screen("Safety-"+Codes[i],render&&i<2);
                Expect(w.afterNotice!=null&&w.noticeIndex==0&&!w.padSave.IsEnabled,"Abbrechen vorausgewählt");
                w.DoPad(A);
                Expect(confirmed==0&&w.afterNotice==null,"Keine Freigabe mit A");
                w.ShowNotice(FanFlag,delegate{confirmed++;});
                w.DoPad(PadRight);w.DoPad(A);
                w.Draw();
                Expect(w.termsView!=null&&confirmed==0,"Lizenz lesen");
                w.DoPad(BBack);w.DoPad(PadRight);w.DoPad(PadRight);w.DoPad(BBack);
                Expect(w.afterNotice==null&&confirmed==0,"Abbruch über B");
                w.ShowNotice(WattFlag,delegate{confirmed++;});
                w.Screen("PowerSafety-"+Codes[i],render&&i<2);
                w.DoPad(BBack);
            }
            w.ShowNotice(FanFlag,delegate{confirmed++;});
            w.DoPad(PadRight);w.DoPad(PadRight);w.DoPad(A);
            Expect(confirmed==1&&w.afterNotice==null,"Bestätigung per Steuerkreuz");
            Expect(!w.ShowNotice(FanFlag,delegate{})&&w.testAcknowledged==FanFlag,"Lüfter nur einmal");
            Expect(w.ShowNotice(WattFlag,delegate{confirmed++;}),"Watt separat");
            w.Press(T(RiskCancel));Expect(confirmed==1&&w.testAcknowledged==FanFlag,"Abbruch per Touch");
            w.ShowNotice(WattFlag,delegate{confirmed++;});
            w.Press(T(RiskContinue));Expect(confirmed==2&&w.testAcknowledged==3,"Freigabe per Touch");
            Expect(!w.ShowNotice(WattFlag,delegate{})&&!w.ShowNotice(FanFlag,delegate{}),"Beide dauerhaft");
            for(int flags=0;flags<=3;flags++)for(int ack=0;ack<=3;ack++)
                Expect(AllowedAtLogin(flags,ack)==(flags&ack),"Autostart nur mit Freigabe");
            w.testAcknowledged=0;
            w.ShowNotice(WattFlag,delegate{confirmed++;});w.Press(T(RiskContinue));
            Expect(!w.ShowNotice(WattFlag,delegate{})&&w.ShowNotice(FanFlag,delegate{}),"Watt zuerst");
            w.DoPad(BBack);
            language=0;
            language=0;
            Console.WriteLine(checks+" Prüfungen bestanden, keine Hardwarebefehle.");
        }finally{
            if(File.Exists(path))File.Delete(path);
            if(File.Exists(path+".bak"))File.Delete(path+".bak");
            dir.Delete(false);
        }
        return 0;
    }
}
