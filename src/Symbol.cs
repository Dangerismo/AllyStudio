using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Build the native multi-resolution Windows icon using the same rotor at every size.
class StudioSymbol {
    static byte[] Frame(int n){
        using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb))
        using(var g=Graphics.FromImage(b)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(n/256f,n/256f);
            using(var bg=new GraphicsPath()){
                for(int i=0;i<4;i++)bg.AddArc(i==0||i==3?4:140,i<2?4:140,112,112,180+90*i,90);
                bg.CloseFigure();
                using(var brush=new LinearGradientBrush(new Rectangle(0,0,256,256),Color.FromArgb(51,195,77),Color.FromArgb(6,104,27),65))g.FillPath(brush,bg);
            }
            g.TranslateTransform(128,128);
            using(var p=new GraphicsPath()){
                p.AddBezier(3,-27,22,-32,23,-81,-4,-93);
                p.AddBezier(-4,-93,-36,-97,-70,-69,-74,-53);
                p.AddBezier(-74,-53,-76,-43,-34,-54,-18,-21);
                p.AddBezier(-18,-21,-9,-26,-5,-26,3,-27);
                for(int i=0;i<5;i++){g.FillPath(Brushes.White,p);g.RotateTransform(72);}
            }
            g.FillEllipse(Brushes.White,-17,-17,34,34);
            using(var s=new MemoryStream()){b.Save(s,ImageFormat.Png);return s.ToArray();}
        }
    }
    static void Main(){
        int[] sizes={16,20,24,32,40,48,64,96,128,256};
        using(var w=new BinaryWriter(File.Create("AllyStudio.ico"))){
            w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
            var frames=new List<byte[]>();int offset=6+sizes.Length*16;
            foreach(int n in sizes){
                byte[] f=Frame(n);frames.Add(f);
                w.Write((byte)n);w.Write((byte)n);w.Write((short)0);w.Write((short)1);w.Write((short)32);
                w.Write(f.Length);w.Write(offset);offset+=f.Length;
            }
            foreach(byte[] f in frames)w.Write(f);
        }
    }
}
