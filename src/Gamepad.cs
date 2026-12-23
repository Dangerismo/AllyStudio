using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

internal sealed partial class Studio4 {
    // XInput buttons and the corresponding desktop keyboard controls share
    // one handler. No global input hooks or emulated Windows keystrokes.
    const int Up=1,Down=2,PadLeft=4,PadRight=8,LB=256,RB=512,A=4096,BBack=8192,XSave=16384;
    const int PadMask=Up|Down|PadLeft|PadRight|LB|RB|A|BBack|XSave;
    static readonly object Repeatable=new object();
    [StructLayout(LayoutKind.Sequential)]
    struct PadState {
        public uint packet;
        public ushort buttons;
        public byte lt,rt;
        public short lx,ly,rx,ry;
    }
    [DllImport("xinput1_4.dll",ExactSpelling=true)]
    static extern uint XInputGetState(uint index,out PadState state);
    [DllImport("user32.dll")]
    static extern IntPtr GetForegroundWindow();
    readonly DispatcherTimer padTimer=new DispatcherTimer(DispatcherPriority.Background);
    readonly Stopwatch padClock=Stopwatch.StartNew();
    IntPtr appHandle;
    int padIndex=-1,padPage=-1,previousKeys=-1,repeatKey;
    long nextRepeat,pressStarted;
    const int FirstRepeat=500;
    static int RepeatInterval(long elapsed){return elapsed<1800?200:150;}
    bool navigating,dispatching;
    Button padFocus,padSave;
    Border outline;
    Canvas padHelp;
    string repeatLocation;
    static int ConnectedPad(){
        PadState s;
        try{for(uint i=0;i<4;i++)if(XInputGetState(i,out s)==0)return (int)i;}
        catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        return -1;
    }
    void InitPad(){
        padTimer.Tick+=delegate{PollPad();};
        SourceInitialized+=delegate{appHandle=new WindowInteropHelper(this).Handle;};
        Activated+=delegate{
            appHandle=new WindowInteropHelper(this).Handle;
            previousKeys=-1;padTimer.Interval=TimeSpan.FromMilliseconds(30);padTimer.Start();
        };
    }
    void SuspendPad(){
        padTimer.Stop();previousKeys=-1;repeatKey=0;repeatLocation=null;
    }
    void PollPad(){
        if(dispatching)return;
        if(!IsActive||WindowState==WindowState.Minimized||appHandle==IntPtr.Zero||
           GetForegroundWindow()!=appHandle||holding){
            previousKeys=-1;repeatKey=0;return;
        }
        bool first=padIndex<0;
        if(first)padIndex=ConnectedPad();
        PadState s;
        if(padIndex<0||XInputGetState((uint)padIndex,out s)!=0){
            if(padIndex>=0)UsePointer();
            padIndex=-1;previousKeys=-1;repeatKey=0;
            padTimer.Interval=TimeSpan.FromMilliseconds(900);
            if(padHelp!=null)padHelp.Visibility=Visibility.Hidden;
            return;
        }
        if(first){
            padTimer.Interval=TimeSpan.FromMilliseconds(30);
            if(!pickingLanguage)SelectPad(Entry());
        }
        PadInput(s.buttons,padClock.ElapsedMilliseconds);
    }
    void PadInput(int buttons,long now){
        int keys=buttons&PadMask;
        // A button already down at activation, reconnect or UAC return must
        // first be released before any new action is accepted.
        if(previousKeys<0){if(keys==0)previousKeys=0;return;}
        int edges=keys&~previousKeys;
        previousKeys=keys;
        if(repeatKey!=0 && keys!=repeatKey)repeatKey=0;
        if(edges!=0){
            int action=0;
            foreach(int k in new[]{BBack,LB,RB,Up,Down,PadLeft,PadRight,XSave,A})
                if((edges&k)!=0){action=k;break;}
            repeatKey=0;
            bool step=!pickingLanguage && action==A && navigating && CanUse(padFocus) && padFocus.Tag==Repeatable;
            string start=step?LocationId(padFocus):null;
            DoPad(action);
            if(previousKeys>=0 && keys==action && (action<=PadRight || (step&&start==LocationId(padFocus)))){
                repeatKey=action;repeatLocation=start;pressStarted=now;nextRepeat=now+(step?FirstRepeat:430);
            }
        }else if(repeatKey!=0 && now>=nextRepeat){
            if(repeatKey==A && (!CanUse(padFocus)||padFocus.Tag!=Repeatable||repeatLocation!=LocationId(padFocus))){
                repeatKey=0;return;
            }
            nextRepeat=now+(repeatKey==A?RepeatInterval(now-pressStarted):135);DoPad(repeatKey);
        }
    }
    static bool CanUse(Button b){return b!=null && b.IsEnabled && b.IsTabStop && b.Visibility==Visibility.Visible;}
    static double CX(Button b){return Canvas.GetLeft(b)+b.Width/2;}
    static double CY(Button b){return Canvas.GetTop(b)+b.Height/2;}
    static bool Side(Button b){return CX(b)<250;}
    static string LocationId(Button b){return b==null?"":Canvas.GetLeft(b)+"/"+Canvas.GetTop(b);}
    Button[] PadButtons(){return root.Children.OfType<Button>().Where(CanUse).ToArray();}
    Button Sidebar(){return PadButtons().Where(Side).OrderBy(CY).ElementAt(page-1);}
    Button Entry(){
        var choices=PadButtons().Where(b=>b.Tag==Repeatable);
        return (page==1?choices.OrderBy(CX).FirstOrDefault():choices.FirstOrDefault())??Sidebar();
    }
    Button NextPad(Button current,int key){
        var all=PadButtons();
        bool horizontal=key==PadLeft||key==PadRight;
        int sign=key==PadLeft||key==Up?-1:1;
        if(Side(current)){
            if(horizontal)return key==PadRight?all.Where(b=>!Side(b)&&CY(b)>80)
                .OrderBy(b=>Math.Abs(CY(b)-CY(current))*3+CX(b)).FirstOrDefault()??current:current;
            return all.Where(b=>Side(b)&&sign*(CY(b)-CY(current))>0)
                .OrderBy(b=>Math.Abs(CY(b)-CY(current))).FirstOrDefault()??current;
        }
        // Keep +/- pairs in a row and favour the same column for vertical moves.
        var choices=all.Where(b=>!Side(b)&&b!=current).Select(b=>new{
            button=b,
            forward=sign*(horizontal?CX(b)-CX(current):CY(b)-CY(current)),
            cross=Math.Abs(horizontal?CY(b)-CY(current):CX(b)-CX(current))
        }).Where(x=>x.forward>18 && (horizontal?x.cross<=Math.Max(25,x.forward*0.60):x.cross<Math.Max(240,x.forward*2.2)));
        var next=choices.OrderBy(x=>x.cross<18?0:1).ThenBy(x=>x.forward+2.5*x.cross).FirstOrDefault();
        if(next!=null)return next.button;
        return key==PadLeft?Sidebar():current;
    }
    void SelectPad(Button button){
        if(!CanUse(button))return;
        navigating=true;padFocus=button;padPage=page;
        if(padHelp!=null)padHelp.Visibility=Visibility.Visible;
        if(outline==null){
            outline=new Border{IsHitTestVisible=false,BorderBrush=B("#ADFF59"),BorderThickness=new Thickness(3),
                CornerRadius=new CornerRadius(14)};
            Panel.SetZIndex(outline,20);root.Children.Add(outline);
        }
        outline.Visibility=Visibility.Visible;
        outline.Width=button.Width+6;outline.Height=button.Height+6;
        Canvas.SetLeft(outline,Canvas.GetLeft(button)-3);Canvas.SetTop(outline,Canvas.GetTop(button)-3);
        if(!offline && IsActive && !button.IsKeyboardFocused)button.Focus();
    }
    void UsePointer(){
        repeatKey=0;navigating=false;padFocus=null;
        if(outline!=null)outline.Visibility=Visibility.Hidden;
    }
    void DoPad(int key){
        if(dispatching||holding||starting)return;
        dispatching=true;
        try{
            if(afterNotice!=null){NoticeKeyPress(key);return;}
            if(pickingLanguage){LanguageKey(key);return;}
            if(key==LB||key==RB){
                navigating=true;Go(3-page);return;
            }
            if(key==BBack){
                navigating=true;
                if(page!=1)Go(1);
                SelectPad(Sidebar());return;
            }
            if(key==XSave){
                if(CanUse(padSave)){SelectPad(padSave);InvokePad(padSave);}
                return;
            }
            if(!navigating||!CanUse(padFocus)){
                SelectPad(Entry());
                if(key==A)return;
            }
            if(key==A){
                bool menu=Side(padFocus)&&CY(padFocus)<225;
                InvokePad(padFocus);
                if(menu)SelectPad(Entry());
            }else SelectPad(NextPad(padFocus,key));
        }finally{dispatching=false;}
    }
    static void InvokePad(Button b){
        if(CanUse(b))b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
    }
    long keyStart,keyRepeat;
    string keyboardStep;
    bool HandlePadKey(KeyEventArgs e){
        if(Keyboard.Modifiers!=ModifierKeys.None)return false;
        int k;
        switch(e.Key){
            case System.Windows.Input.Key.Up:k=Up;break;
            case System.Windows.Input.Key.Down:k=Down;break;
            case System.Windows.Input.Key.Left:k=PadLeft;break;
            case System.Windows.Input.Key.Right:k=PadRight;break;
            case System.Windows.Input.Key.Enter:case System.Windows.Input.Key.Space:k=A;break;
            case System.Windows.Input.Key.Back:case System.Windows.Input.Key.Escape:k=BBack;break;
            case System.Windows.Input.Key.PageDown:k=RB;break;
            case System.Windows.Input.Key.PageUp:k=LB;break;
            case System.Windows.Input.Key.Tab:UsePointer();return false;
            default:return false;
        }
        if(afterNotice==null && !pickingLanguage && !navigating && CanUse(Keyboard.FocusedElement as Button))SelectPad((Button)Keyboard.FocusedElement);
        long now=padClock.ElapsedMilliseconds;
        if(!e.IsRepeat){
            keyboardStep=k==A&&!pickingLanguage&&navigating&&CanUse(padFocus)&&padFocus.Tag==Repeatable?LocationId(padFocus):null;
            keyStart=now;keyRepeat=now+FirstRepeat;
        }
        if(!e.IsRepeat||k<=PadRight)DoPad(k);
        else if(k==A&&keyboardStep!=null&&now>=keyRepeat&&CanUse(padFocus)&&padFocus.Tag==Repeatable&&keyboardStep==LocationId(padFocus)){
            keyRepeat=now+RepeatInterval(now-keyStart);DoPad(A);
        }
        return true;
    }
    void DrawPad(){
        outline=null;
        // Dedicated footer below all touch targets, including their focus rings.
        padHelp=At(root,new Canvas{IsHitTestVisible=false},519,629,414,32);
        Box(padHelp,0,3,56,25,"#333941",7);
        Text(padHelp,"LB RB",0,5,56,14,White,true,TextAlignment.Center);
        Text(padHelp,"Seiten",62,5,55,14,Soft);
        Badge(119,"A","Wählen",Lime);
        Badge(213,"B","Zurück","#FF988A");
        Badge(304,"X","Speichern",Sky);
        if(!navigating && padIndex<0)padHelp.Visibility=Visibility.Hidden;
        if(!navigating)return;
        var before=padFocus;
        if(before==null||padPage!=page){SelectPad(Entry());return;}
        var match=PadButtons().FirstOrDefault(b=>LocationId(b)==LocationId(before));
        if(match==null)match=PadButtons().Where(b=>Math.Abs(CY(b)-CY(before))<15)
            .OrderBy(b=>Math.Abs(CX(b)-CX(before))).FirstOrDefault();
        SelectPad(match??Entry());
    }
    void Badge(int x,string key,string text,string color){
        Box(padHelp,x,3,25,25,color,13);
        Text(padHelp,key,x,4,25,15,Base,true,TextAlignment.Center);
        Text(padHelp,text,x+31,5,79,14,Soft);
    }
}
