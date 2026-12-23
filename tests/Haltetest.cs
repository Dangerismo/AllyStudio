using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

internal sealed partial class Studio4 {
    [STAThread] public static int TestMain(){
        int tested=0;
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
        try{
            for(int p=1;p<=2;p++){
                var baseline=new Studio4(true,path);
                baseline.Go(p);
                foreach(var name in baseline.PadButtons().Where(x=>x.Tag==Repeatable).Select(PadName)){
                    var w=new Studio4(true,path);
                    w.Go(p);
                    w.SelectPad(w.PadButtons().Single(x=>x.Tag==Repeatable&&PadName(x)==name));
                    w.PadInput(0,0);
                    var init=StudioProfiles.Encode(w.data);
                    w.PadInput(A,20);
                    var first=StudioProfiles.Encode(w.data);
                    Expect(first!=init,"first step "+name);
                    w.PadInput(A,519);
                    Expect(StudioProfiles.Encode(w.data)==first,"start delay "+name);
                    w.PadInput(A,520);
                    var second=StudioProfiles.Encode(w.data);
                    Expect(second!=first,"held "+name);
                    w.PadInput(A,719);
                    Expect(StudioProfiles.Encode(w.data)==second,"pace "+name);
                    w.PadInput(A,720);w.PadInput(0,730);
                    var last=StudioProfiles.Encode(w.data);
                    Expect(last!=second,"repeat "+name);
                    w.PadInput(0,2500);
                    Expect(StudioProfiles.Encode(w.data)==last,"release "+name);
                    Expect(w.padSave.Background.ToString()==B(Tile).ToString(),"grey "+name);
                    tested++;
                }
            }
            Console.WriteLine(tested+" controls passed. "+checks+" checks.");
            return 0;
        }catch(Exception e){Console.WriteLine(e.Message);return 1;}
    }
}
internal class HoldRunner {
    [STAThread] public static int Main(){return Studio4.TestMain();}
}
