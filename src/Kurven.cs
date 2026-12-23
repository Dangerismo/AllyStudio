using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using Point=System.Windows.Point;

internal sealed partial class Studio4 {
    void Curves(){
        bool dirty=!data.SameFanSettings(saved);
        int reference=data.CurveMode(Slot);
        Choose(true);
        var points=Kennfeld.Points(item,reference);
        var preset=StudioProfiles.Default(Ally.SlotOf(reference,0));
        Box(root,280,161,497,382,Card);
        Box(root,791,161,381,382,Card);
        Text(root,"Lüfter 1",304,175,95,16,Lime,true);
        Text(root,"Lüfter 2",404,175,95,16,Sky,true);
        Text(root,"U/min",667,176,85,15,Soft,false,TextAlignment.Right);
        bool showBase=!points[0].SequenceEqual(preset.Rpm);
        if(showBase){
            Line(root,520,187,538,187,Muted,2);
            Text(root,"Vorgabe L1",547,176,112,15,Soft);
        }
        Func<int,double> xx=i=>360+i*62;
        Func<int,double> yy=r=>371-(r-2000)*.025;
        for(int i=2000;i<=8000;i+=2000){
            Line(root,360,yy(i),732,yy(i),Stroke);
            Text(root,Rpm(i),292,yy(i)-11,56,14,Soft,false,TextAlignment.Right);
        }
        for(int i=0;i<Kennfeld.Temps.Length;i++){
            Text(root,Kennfeld.Temps[i]+"°",xx(i)-24,379,48,15,Soft,false,TextAlignment.Center);
            if(i%2==1)Line(root,xx(i),221,xx(i),371,"#2B3036");
        }
        for(int f=showBase?-1:0;f<2;f++){
            string color=f<0?Muted:f==0?Lime:Sky;
            var line=new Polyline{Stroke=B(color),StrokeThickness=f<0?1.8:f==0?3.5:2.5,StrokeLineJoin=PenLineJoin.Round};
            if(f==1)line.StrokeDashArray=new DoubleCollection{4,3};
            var series=f<0?preset.Rpm:points[f];
            for(int i=0;i<series.Length;i++)line.Points.Add(new Point(xx(i),yy(series[i])));
            root.Children.Add(line);
            if(f<0)continue;
            for(int i=0;i<series.Length;i++){
                double r=f==0?4.5:3.5;
                At(root,new Ellipse{Fill=B(color)},xx(i)-r,yy(series[i])-r,r*2,r*2);
            }
        }
        Line(root,303,409,753,409,Stroke);
        Text(root,"ASUS-Verhältnis",304,416,267,16,White,true);
        Text(root,item.Ratio?T("Profil")+"  ·  "+T(Ally.ModeNames[Ally.ReferenceMode(reference)]):"Gleiche Ziele für beide Lüfter",304,438,333,14,Soft);
        var ratio=Key(root,item.Ratio?"Ein":"Aus",650,414,101,44,delegate{item.Ratio=!item.Ratio;CurveChanged();},item.Ratio?Green:Tile,17);
        Announce(ratio,"ASUS-Verhältnis");
        Line(root,303,466,753,466,Stroke);
        ShiftButton(reference,false,302);
        ShiftButton(reference,true,616);
        string offset=(item.Offset==0?"±":item.Offset<0?"−":"+")+Rpm(Math.Abs(item.Offset))+" U/min";
        Text(root,"Gesamtkurve",441,474,174,14,Soft,false,TextAlignment.Center);
        Text(root,offset,441,495,174,18,item.Offset==0?White:Lime,true,TextAlignment.Center);
        Text(root,"Temp.",810,174,67,15,Soft,true);
        Text(root,"Lüfter 1",930,174,80,15,Lime,true,TextAlignment.Center);
        Text(root,"Lüfter 2",1010,174,80,15,Sky,true,TextAlignment.Center);
        for(int i=0;i<Kennfeld.Temps.Length;i++){
            int k=i,y=201+i*47,t=Kennfeld.Temps[i];
            Text(root,t+" °C",810,y+8,67,17,White,true);
            Text(root,Rpm(points[0][i]),930,y+8,80,18,Lime,true,TextAlignment.Center);
            Text(root,Rpm(points[1][i]),1010,y+8,80,18,Sky,true,TextAlignment.Center);
            StepButton(root,false,875,y,54,43,t+" °C senken",delegate{EditPoint(k,-50);}).IsEnabled=points[0][i]>Kennfeld.Minimum;
            StepButton(root,true,1095,y,58,43,t+" °C erhöhen",delegate{EditPoint(k,50);}).IsEnabled=points[0][i]<7600;
        }
        Footer(dirty,dirty?"Noch nicht gespeichert":item.SameFan(preset)?reference==3?"Referenz · Leistung":(offline||Ally.Reference?"Geschätzte Originalkurve":"X20-Referenzkurve"):"Eigene Kurve",delegate{
            item.TakeFan(preset);data.SyncCurve(Slot);
        },"Kurven speichern");
    }
    void ShiftButton(int reference,bool up,int x){
        string name=up?"Kühler":"Leiser";
        int d=up?50:-50;
        var btn=StepButton(root,up,x,478,137,51,name,delegate{
            if(!Kennfeld.CanShift(item,reference,d)){EndHold();return;}
            item.Offset+=d;CurveChanged();
        });
        btn.Content=up?T("Kühler")+"  +":"−  "+T("Leiser");
        btn.FontSize=17;
        btn.ToolTip=T("Gesamtkurve")+"  "+T(up?"+50 U/min":"−50 U/min");
        btn.IsEnabled=Kennfeld.CanShift(item,reference,d);
    }
    void CurveChanged(){data.SyncCurve(Slot);note="";Draw();}
    void EditPoint(int i,int delta){item.Edit(i,delta);CurveChanged();}
}
