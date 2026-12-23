// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal sealed partial class Studio4 {
    const string SupportUrl="https://ko-fi.com/dangerismo";
    const string SupportLabel="buy me a coffee";

    void SupportButton(){
        var btn=Key(root,"",942,625,230,41,delegate{
            if(offline)return;
            try{Process.Start(new ProcessStartInfo(SupportUrl){UseShellExecute=true});}
            catch{note=SupportUrl;Draw();}
        },Card,15,Soft);
        var row=new StackPanel{Orientation=Orientation.Horizontal,IsHitTestVisible=false};
        row.Children.Add(new System.Windows.Shapes.Path{
            Width=19,Height=19,VerticalAlignment=VerticalAlignment.Center,
            Data=Geometry.Parse("M2,7 H14 V10 C14,14 12,15 8,15 C4,15 2,14 2,10 Z M14,8 H15.5 C19,8 19,12 15,12 H14 M1,17 H15 M6,4 C7,3 5,2 6,1 M10,4 C11,3 9,2 10,1"),
            Stroke=B(Soft),StrokeThickness=1.35,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round
        });
        row.Children.Add(new TextBlock{Text=SupportLabel,FontWeight=FontWeights.Normal,
            Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center});
        btn.Content=row;
        Announce(btn,SupportLabel);
        btn.ToolTip=SupportUrl;
    }
}
