using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Globalization;
using System.Text;
using System.Threading;
using Path=System.IO.Path;
using DrawPath=System.Windows.Shapes.Path;
using Border=System.Windows.Controls.Border;
using Point=System.Windows.Point;
using W=System.Windows;
using F=System.Windows.Forms;

internal sealed partial class Studio4:Window {
    const string Green="#107C10", Lime="#A4F261", Soft="#AAB4BC", White="#F5F7F9", Sky="#66D9F0", Base="#101215", Card="#1B1E22", Tile="#292D32";
    static SolidColorBrush B(string v){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(v);b.Freeze();return b;}
    static readonly CultureInfo De=CultureInfo.GetCultureInfo("de-DE");
    static readonly ControlTemplate Btn=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>
      <Border Name='Cap' Background='{TemplateBinding Background}' CornerRadius='12' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1'>
       <ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/>
      </Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Cap' Property='BorderBrush' Value='#99FFFFFF'/></Trigger>
        <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Cap' Property='BorderBrush' Value='#9BF00B'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='Cap' Property='Opacity' Value='0.62'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Cap' Property='Opacity' Value='.35'/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate>");
    const int DesignWidth=1200,DesignHeight=675;
    Canvas root=new Canvas {Width=DesignWidth,Height=DesignHeight,Background=B(Base)};
    static T At<T>(Canvas c,T el,double x,double y,double w,double h) where T:FrameworkElement {
        el.Width=w;el.Height=h;Canvas.SetLeft(el,x);Canvas.SetTop(el,y);c.Children.Add(el);return el;
    }
    static Border Box(Canvas c,double x,double y,double w,double h,string color=Card,double rad=20) {
        return At(c,new Border {Background=B(color),CornerRadius=new CornerRadius(rad)},x,y,w,h);
    }
    static TextBlock Text(Canvas c,string value,double x,double y,double w,double size=16,string color=White,bool bold=false,TextAlignment align=TextAlignment.Left){
        return At(c,new TextBlock {Text=T(value),FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextAlignment=align,TextTrimming=TextTrimming.CharacterEllipsis},x,y,w,size*1.52);
    }
    static void Line(Canvas c,double x,double y,double xx,double yy,string color,double width=1) {
        c.Children.Add(new Line{X1=x,Y1=y,X2=xx,Y2=yy,Stroke=B(color),StrokeThickness=width,IsHitTestVisible=false});
    }
    static Button Key(Canvas c,string label,double x,double y,double w,double h,Action click,string color=Tile,double font=17,string fg=White){
        var b=At(c,new Button{Content=T(label),Background=B(color),Template=Btn,BorderBrush=Brushes.Transparent,FontSize=font,
            FontWeight=FontWeights.SemiBold,Foreground=B(fg),Cursor=Cursors.Hand},x,y,w,h);
        b.Click+=delegate {click();};return b;
    }

    const string Muted="#86929D",Stroke="#353A41",Gold="#F8C276",Lilac="#C3A6FF";
    readonly bool offline;
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
    readonly string profilePath;
    StudioProfiles data,saved;
    bool broken,verified,external,ready;
    int page=1,mode,source,activeSlot=-1,hot;
    bool starting,exiting;
    string note="",error="",seenStatus="";
    int Slot{get{return source*3+(page==1?data.CurveMode(mode):mode);}}
    StudioProfiles.Profile item{get{return data.Modes[Slot];}}
    StudioProfiles.Profile original{get{return saved.Modes[Slot];}}
    FanSession session;
    X20AMD amd;
    int[] sensors;
    string chip="—",currentName="Offline";
    TextBlock current,temp,watts,fan1,fan2,clock,requested;

    bool Dirty{get{return StudioProfiles.Encode(data)!=StudioProfiles.Encode(saved);}}
    static string Rpm(int x){return x.ToString("N0",CultureInfo.GetCultureInfo(Codes[language]));}
    static string MeasuredRpm(int rpm){return Rpm(Kennfeld.Round10(rpm));}
    static string Watt(decimal x){return x.ToString("0.############################",De);}
    static void Announce(FrameworkElement el,string v){System.Windows.Automation.AutomationProperties.SetName(el,T(v));}
    static void Glyph(Canvas c,string glyph,double x,double y,double size,string color){
        var t=Text(c,glyph,x,y,size+12,size,color,false,TextAlignment.Center);t.FontFamily=new FontFamily("Segoe MDL2 Assets");
    }
    static void Seg(Canvas c,string[] names,int index,int x,int y,int w,Action<int> change,bool enabled=true,int h=50){
        Box(c,x,y,w,h,"#212429",15);double width=(w-8.0)/names.Length;
        for(int i=0;i<names.Length;i++){
            int k=i;
            bool selected=enabled && k==index;
            var button=Key(c,names[i],x+4+i*width,y+4,width-1,h-8,delegate{if(enabled)change(k);},
                selected?"#40474F":"#212429",16,selected||!enabled?White:Soft);
            button.IsEnabled=enabled;
            if(!enabled)button.Cursor=Cursors.Arrow;
        }
    }
    static System.Windows.Media.Imaging.BitmapFrame Logo(){
        using(var s=typeof(Studio4).Assembly.GetManifestResourceStream("Studio.ico")){
            var src=new System.Windows.Media.Imaging.IconBitmapDecoder(s,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            return src.Frames.OrderByDescending(f=>f.PixelWidth).First();
        }
    }
    static readonly System.Windows.Media.Imaging.BitmapFrame logo=Logo();
    static bool VerifyDevice(){
        // A read-only probe must return the ASUS temperature and both fan sensors.
        return X20Read.LiveSensors().Length==3;
    }
    int NominalWatts{get{return Ally.Nominal(offline?"RC74XA":Ally.Device,Slot);}}
    bool StandardAlly{get{return !offline&&Ally.BaseModel;}}
    int MaxSpl{get{return offline||Ally.XboxX(Ally.Device)?35:Ally.SustainedMax(Ally.Device,Slot);}}
    Studio4(bool test,string file=null){
        offline=test;profilePath=file??StudioProfiles.FileName;
        Title="AllyStudio";Width=1200;Height=690;MinWidth=860;MinHeight=508;
        FontFamily=new FontFamily("Segoe UI");Background=B(Base);
        WindowStartupLocation=WindowStartupLocation.CenterScreen;Icon=logo;
        if(!offline){LoadLanguage();InitWindow();}
        Content=new Viewbox{Child=root,Stretch=Stretch.Uniform};
        root.PreviewTouchUp+=(s,e)=>{if(heldTouch==e.TouchDevice){e.Handled=true;EndHold();}};
        root.LostTouchCapture+=(s,e)=>{if(heldTouch==e.TouchDevice)EndHold();};
        root.PreviewMouseLeftButtonUp+=delegate{if(holding&&heldTouch==null)EndHold();};
        root.LostMouseCapture+=delegate{if(holding && heldTouch==null && !root.IsMouseCaptured)EndHold();};
        Deactivated+=delegate{EndHold();SuspendPad();};
        root.PreviewMouseDown+=delegate{UsePointer();};
        root.PreviewTouchDown+=delegate{UsePointer();};
        try{saved=test && file==null?StudioProfiles.Fresh():StudioProfiles.Read(profilePath);}
        catch{broken=true;saved=StudioProfiles.Fresh();error="Profildatei unlesbar. Speichern gesperrt, um deine Werte zu schützen.";}
        data=saved.Copy();
        if(!offline){
            try{verified=VerifyDevice();}catch{}
            try{amd=new X20AMD();amd.Start();}catch{EndAMD();}
            ReadSensors();
            try{
                var active=X20Live.State.Read();
                source=active.Power==F.PowerLineStatus.Offline?1:0;
                if(active.Mode>=1 && active.Mode<=3)mode=active.Mode-1;
            }catch{}
        }
        Draw();
        timer.Tick+=delegate{Tick();};
        if(!offline){timer.Start();InitPad();}
        Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
            if(starting){e.Cancel=true;return;}
            if(!offline && Dirty){
                if(!IsVisible)RestoreWindow();
                var reply=MessageBox.Show(this,T("Änderungen speichern? Beim Schließen endet die Regelung für Lüfter und Watt."),"AllyStudio",MessageBoxButton.YesNoCancel);
                if(reply==MessageBoxResult.Cancel || (reply==MessageBoxResult.Yes && !SaveAll()))e.Cancel=true;
            }
        };
        Closed+=delegate{exiting=true;loginTimer.Stop();padTimer.Stop();timer.Stop();try{Stop();}finally{DisposeTray();EndAMD();}};
        PreviewKeyDown+=HandleKey;
    }
    void EndAMD(){try{if(amd!=null)amd.Dispose();}catch{}amd=null;}
    void ReadSensors(){
        chip="—";ready=false;hot=-1;activeSlot=-1;
        try{
            if(amd!=null){amd.Sample();var temps=new[]{32,28,29}.Select(i=>int.Parse(amd.Value(i))).ToArray();if(temps.Min()>0 || (!Ally.Reference && temps[0]>0))hot=temps.Max();int w;if(int.TryParse(amd.Value(23),out w)&&w>=0&&w<=150)chip=w+" W";}
        }catch{EndAMD();}
        try{
            var b=X20Live.State.Read();
            sensors=X20Read.LiveSensors();
            if(!b.Same(X20Live.State.Read()))throw new IOException();
            if(!hiddenTray)currentName=T(b.Name)+"  ·  "+T(b.Source);
            if(b.Mode>=1 && b.Mode<=3 && b.Policy==(b.Mode==1?2:b.Mode-2) && b.Lock==0 && b.Power!=F.PowerLineStatus.Unknown)activeSlot=b.Mode-1+(b.Power==F.PowerLineStatus.Online?0:3);
            ready=!broken && verified && chip!="—" && hot>0 && hot<85 && sensors[0]<83 && activeSlot>=0;
        }catch{currentName="Sensoren offline";sensors=null;}
        external=false;
        if(session==null)try{
            using(var m=Mutex.OpenExisting(@"Local\X20Studio.RC74XA.Controller")){
                bool acquired=false;
                try{try{acquired=m.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}external=!acquired;}
                finally{if(acquired)m.ReleaseMutex();}
            }
        }catch(WaitHandleCannotBeOpenedException){}catch{external=true;}
        if(external)ready=false;
    }
    string Status{
        get{
            if(session==null)return external?"other":"off";
            return session.State;
        }
    }
    string ControlText{
        get{
            if(starting||Status=="start")return "Verbindung läuft …";
            if(Status=="on"){
                if(PowerState=="active")return FansActive?"Kurve + Watt aktiv":"Wattlimit aktiv";
                if(PowerFailed)return FansActive?"Kurve · Watt prüfen":"Wattlimit prüfen";
                if(FansActive)return "Kurve aktiv";
                return PowerState=="pending"?"AMD wird geprüft …":"ASUS-Automatik";
            }
            if(Status=="other")return "Andere Sitzung";
            if(Status=="error")return "Verbindung prüfen";
            return "ASUS-Automatik";
        }
    }
    void Tick(){
        if(starting||exiting)return;
        if(hiddenTray&&session==null){PauseIdle();return;}
        ReadSensors();
        if(session!=null){
            if(!ready||!session.Running||session.State=="error"||session.State=="auto"){
                bool lost=!ready;
                Stop();
                if(lost)error="Profil, Temperatur oder Sensor geändert. ASUS angefordert.";
                else if(error=="")error="Verbindung zum Motor beendet. Erneut anwenden.";
            }else{
                ConfirmControls();
                session.Pulse(data,saved,activeSlot,sensors,hot,!hiddenTray);
            }
        }
        if(hiddenTray){PauseIdle();return;}
        if(seenStatus!=Signature() && !holding)Draw();else UpdateReadings();
    }
    string Signature(){return Status+"/"+ready+"/"+error+"/"+activeSlot+"/"+starting+"/"+FansActive+"/"+PowerState+"/"+OriginalWatts+"/"+ConfirmedWatts;}
    void Stop(){
        if(session==null)return;
        var old=session;session=null;
        old.Dispose();
        error=old.Error;
        note="ASUS-Automatik angefordert.";
    }
    bool EditingActive{get{return data.SameCurve(Slot,activeSlot);}}
    bool FansRequested{get{return session!=null && session.Fans;}}
    bool FansActive{get{var r=session==null?null:session.Report;return Status=="on" && r!=null && r[2]=="1";}}
    bool PowerRequested{get{return session!=null && session.Watts;}}
    void ToggleControl(){
        if(offline||starting||exiting)return;
        loginTimer.Stop();
        bool fans=page==1;
        bool off=fans?FansRequested:PowerRequested && PowerState=="active";
        EndHold();error=note="";
        if(off){
            if(fans)session.Fans=false;
            else{session.Watts=false;session.Revision++;}
            Remember(ConfirmedFlags(session.Fans,session.Watts));
            if(!session.Watts&&!session.Fans){Stop();ReadSensors();}
            else Tick();
            Draw();return;
        }
        if(!(fans?EditingActive:EditingPower)){
            note="Bitte zuerst das laufende Profil auswählen.";Draw();return;
        }
        if(!verified)try{verified=VerifyDevice();}catch{}
        if(!verified){error=T("Gerät oder BIOS nicht unterstützt.");Draw();return;}
        if(ShowNotice(fans?FanFlag:WattFlag,ToggleControl))return;
        if(!fans){
            if(!item.Watts.Any(x=>x.HasValue)){item.Watts[0]=NominalWatts;SyncWatts();}
            if(!SavePage(true))return;
        }
        if(session==null)StartControl(fans);
        else{
            if(fans)session.Fans=true;
            else{session.Watts=true;session.Revision++;}
            Tick();Draw();
        }
    }
    void ControlToggle(){
        bool fans=page==1;
        bool on=fans?FansActive:PowerState=="active";
        bool wait=starting || (fans?on!=FansRequested:PowerRequested && PowerState=="pending");
        string title=wait?"Wird geprüft …":on?"Studio-Steuerung aktiv":"Originalsteuerung aktiv";
        var btn=LinkKey(title,on&&!wait,607,300,ToggleControl,14);
        btn.IsEnabled=!wait&&!external;
        btn.ToolTip=T(fans?"Nur die Lüftersteuerung umschalten":"Nur die Wattsteuerung umschalten");
    }
    void StartControl(bool fans,int atLogin=0){
        if(offline||starting||exiting||session!=null)return;
        int requestedFlags=atLogin!=0?atLogin:(fans?FanFlag:WattFlag);
        try{if(AllowedAtLogin(requestedFlags,ReadNoticeMask())!=requestedFlags)return;}
        catch{error=T(RiskRequired);Draw();return;}
        ReadSensors();
        if(!verified)try{verified=VerifyDevice();}catch{}
        if(!verified){error=T("Gerät oder BIOS nicht unterstützt.")+" "+Ally.Firmware;PauseIdle();Draw();return;}
        if(!ready||(atLogin!=0?activeSlot!=stableSlot:!(fans?EditingActive:EditingPower))){
            error=external?"Andere Sitzung aktiv.":"ASUS-Profil, Temperatur und Sensoren prüfen.";
            PauseIdle();Draw();return;
        }
        EndHold();repeatKey=0;previousKeys=-1;
        starting=true;note="";error="";Draw();
        // ShellExecute can pump dispatcher messages while UAC is open.
        // Do not publish a half-started session to Tick or the gamepad handler.
        var next=new FanSession{Fans=fans,Watts=atLogin!=0?(atLogin&WattFlag)!=0:!fans};
        next.Received=delegate{
            if(hiddenTray)return;
            Dispatcher.BeginInvoke(new Action(delegate{
                if(exiting||hiddenTray||session!=next)return;
                ConfirmControls();
                if(!holding&&seenStatus!=Signature())Draw();else UpdateReadings();
            }));
        };
        try{
            EnsureHardware(atLogin!=0);
            next.Start();
            session=next;
        }catch(Exception e){
            next.Dispose();
            var win=e as System.ComponentModel.Win32Exception;
            error=win!=null&&win.NativeErrorCode==1223?"Windows-Abfrage abgebrochen. Erneut anwenden.":e.GetBaseException().Message;
        }finally{starting=false;}
        Tick();Draw();
    }
    bool SaveAll(){
        try{
            if(broken)throw new IOException("Die Profildatei ist nicht lesbar.");
            for(int i=0;i<6;i++)if(!data.Modes[i].Watts.SequenceEqual(saved.Modes[i].Watts))
                data.Modes[i].ApplyWatts=false;
            data.Save(profilePath);saved=data.Copy();return true;
        }catch(Exception ex){if(!offline)MessageBox.Show(this,T(ex.Message),T("Speichern fehlgeschlagen"));return false;}
    }
    bool SavePage(bool toggle=false){
        if(broken){note="Profildatei prüfen. Speichern ist gesperrt.";Draw();return false;}
        var copy=saved.Copy();
        if(page==1){
            // Mode linking can change both power sources at once. Commit all
            // fan edits together, without committing pending watt edits.
            copy.SharedMode=data.SharedMode;
            Array.Copy(data.Linked,copy.Linked,3);
            for(int i=0;i<6;i++){
                copy.Modes[i].TakeFan(data.Modes[i]);
            }
        }else if(page==2){
            string problem=CheckWatts();
            if(problem!=""){note=problem;Draw();return false;}
            copy.Linked[LinkIndex]=Linked;
            foreach(int slot in Linked?new[]{mode,mode+3}:new[]{Slot}){
                copy.Modes[slot].Watts=(decimal?[])data.Modes[slot].Watts.Clone();
                copy.Modes[slot].ApplyWatts=copy.Modes[slot].Watts.Any(x=>x.HasValue);
            }
        }
        try{
            copy.Save(profilePath);saved=copy;
            note=page==1?"Lüfterkurven gespeichert.":
                Linked?"Für Netz und Akku gespeichert.":"Profil gespeichert.";
            if(page==2){
                for(int i=0;i<6;i++)data.Modes[i].ApplyWatts=saved.Modes[i].ApplyWatts;
                note=EditingPower?(PowerRequested||toggle?"":"Gespeichert · zum Aktivieren oben einschalten."):"Für dieses Profil gespeichert.";
                if(EditingPower && !offline && PowerRequested && !toggle){
                    session.Revision++;
                    if(!saved.Modes[activeSlot].ApplyWatts){
                        session.Watts=false;
                        Remember(ConfirmedFlags(session.Fans,false));
                        if(!session.Fans)Stop();
                    }
                    Tick();
                }
            }
            Draw();return true;
        }catch(Exception e){note=T("Speichern fehlgeschlagen")+" · "+e.Message;Draw();return false;}
    }
    void UpdateReadings(){
        if(hiddenTray)return;
        current.Text=currentName;temp.Text=sensors==null?"—":sensors[0]+" °C";watts.Text=chip;
        var sample=Status=="on"?session.Latest:null;
        if(sample!=null&&!sample.Fresh(activeSlot,System.Diagnostics.Stopwatch.GetTimestamp()))sample=null;
        fan1.Text=sample!=null?MeasuredRpm(sample.First):sensors==null?"—":Rpm(sensors[1]);
        fan2.Text=sample!=null?MeasuredRpm(sample.Second):sensors==null?"—":Rpm(sensors[2]);
        fan1.ToolTip=fan2.ToolTip=T(sample!=null?"Drehzahl vom Lüftersensor in U/min":"ASUS-Messwert in Schritten von 100 U/min");
        clock.Text=sensors==null?T("Sensoren offline"):"Live    •    "+DateTime.Now.ToString("HH:mm:ss");
        if(requested!=null)requested.Text=T(FansActive && sample!=null && sample.Manual?
            "Ziel   "+Rpm(sample.Goal1)+" / "+Rpm(sample.Goal2)+" U/min":
            FansActive && session.Targets!=null?"Ziel   "+Rpm(session.Targets[0])+" / "+Rpm(session.Targets[1])+" U/min":
            Status=="on"?"Lüfter von ASUS gesteuert":starting||session!=null?"Warte auf Bestätigung …":external?"Belegt":"Lüfter von ASUS gesteuert");
    }
    void Go(int p){
        if(p!=page && activeSlot>=0){mode=activeSlot%3;source=activeSlot/3;}
        page=p;note="";Draw();
    }
    void Draw(){
        if(hiddenTray)return;
        root.Children.Clear();requested=null;
        seenStatus=Signature();
        Box(root,0,0,250,DesignHeight,"#16181C",0);
        At(root,new Image{Source=logo},22,21,49,49);
        Text(root,"AllyStudio",82,26,166,26,White,true);
        string[] titles={"","Kurveneditor","Watt-Editor"};
        string[] icons={"","\uE9D2","\uE945"};
        for(int i=1;i<3;i++){
            int k=i;
            var b=Key(root,"",15,98+62*(k-1),220,55,delegate{Go(k);},k==page?Green:"#16181C");Announce(b,titles[i]);
            var c=new Canvas{Width=215,Height=46};
            Glyph(c,icons[i],10,10,20,k==page?White:Soft);
            Text(c,titles[i],54,10,159,18,White,true);
            b.Content=c;
        }
        Line(root,24,226,225,226,Stroke);
        Box(root,26,243,10,10,PowerFailed?Gold:Status=="on"?Lime:starting||session!=null?Gold:Muted,5);
        Text(root,ControlText,47,234,193,17,White,true);
        requested=Text(root,"",25,259,219,15,Soft);
        string p=PowerState=="active"?"AMD   "+ConfirmedWatts+" W":PowerFailed?"Watt-Editor prüfen":
            PowerRequested && PowerState=="pending"?"AMD wird geprüft …":"Watt   ·   ASUS";
        Text(root,p,25,291,211,16,PowerFailed?Gold:PowerState=="active"?Lime:Soft,true);
        Line(root,24,333,225,333,Stroke);
        Text(root,"DEIN ALLY    ·    LIVE",25,344,194,13,Soft,true);
        current=Text(root,"",25,364,216,19,White,true);
        string[] labels={"Temperatur","Chip","Lüfter 1","Lüfter 2"};
        var items=new TextBlock[4];
        for(int i=0;i<4;i++){
            int y=401+i*33;
            Text(root,labels[i],25,y,110,16,i==2?Lime:i==3?Sky:Soft);
            items[i]=Text(root,"",128,y-4,96,20,White,true,TextAlignment.Right);
        }
        temp=items[0];watts=items[1];fan1=items[2];fan2=items[3];
        clock=Text(root,"",25,533,211,14,Soft);
        Text(root,titles[page],281,17,315,32,White,true);
        ControlToggle();
        WindowButtons();
        if(page==1)Curves();else Power();
        UpdateReadings();
        SupportButton();
        DrawPad();
        if(pickingLanguage)LanguageDialog();
        if(afterNotice!=null)NoticeDialog();
    }
    [STAThread] public static int Main(string[] args){
        bool trayStart=args.Length==1 && args[0]=="--tray";
        bool editor=args.Length==1 && args[0]=="--kurveneditor";
        if(args.Length!=0 && !editor && !trayStart){
            if(args[0]=="--einrichten")LoadLanguage();
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
            try{return CheckProgram(args[0]);}catch(Exception e){Console.WriteLine(e.ToString());return 1;}
        }
        var app=new Application();
        try{
            bool first;
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AllyStudio.Open",out first)){
                if(!first){if(!trayStart)wake.Set();return 0;}
                var window=new Studio4(false);
                if(trayStart){window.ShowActivated=false;window.ShowInTaskbar=false;}
                app.MainWindow=window;
                var listen=ThreadPool.RegisterWaitForSingleObject(wake,delegate{
                    window.Dispatcher.BeginInvoke(new Action(window.RestoreWindow));
                },null,Timeout.Infinite,false);
                try{
                    if(trayStart){window.ToTray();window.BeginLogin();return app.Run();}
                    return app.Run(window);
                }finally{listen.Unregister(null);}
            }
        }catch(Exception e){MessageBox.Show(e.Message,"AllyStudio");return 1;}
    }
}
