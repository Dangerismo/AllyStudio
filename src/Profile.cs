using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;

internal sealed class StudioProfiles {
    public sealed class Profile {
        // Anchors before the uniform translation. Never store clipped results here.
        public int[] Rpm;
        public int Offset;
        public bool Ratio=true;
        public decimal?[] Watts=new decimal?[3];
        // Existing files contain drafts. Only an explicit watt apply opts a slot in.
        public bool ApplyWatts;
        public int[] WattCommand(){
            if(!ApplyWatts)return new int[3];
            return Watts.Select(x=>!x.HasValue?0:x<4||x>55||x!=decimal.Truncate(x.Value)?-1:(int)x.Value).ToArray();
        }
        public bool SameFan(Profile other){
            return Ratio==other.Ratio && Offset==other.Offset && Rpm.SequenceEqual(other.Rpm);
        }
        public void TakeFan(Profile other){
            Rpm=(int[])other.Rpm.Clone();Offset=other.Offset;Ratio=other.Ratio;
        }
        public void Edit(int i,int delta){
            int current=Kennfeld.Round50(Kennfeld.Limit(Rpm[i]+Offset,0));
            int target=Kennfeld.Limit(current+delta,0);
            if(current==target)return;
            int raw=target-Offset;
            Rpm[i]=raw;
            for(int j=0;j<i;j++)Rpm[j]=Math.Min(raw,Rpm[j]);
            for(int j=i+1;j<Rpm.Length;j++)Rpm[j]=Math.Max(raw,Rpm[j]);
        }
    }
    public int Version=6;
    public bool[] Linked=new bool[6];
    // -1 preserves the per-mode behaviour of existing version 5 files.
    // A linked group also shares its originating ASUS ratio calibration.
    public int SharedMode=-1;
    public Profile[] Modes;
    public int CurveMode(int slot){return SharedMode<0?slot%3:SharedMode;}
    // Sharing selects one pair of curves without erasing the other two presets.
    public int CurveSlot(int slot){return slot/3*3+CurveMode(slot);}
    public Profile Fan(int slot){return Modes[CurveSlot(slot)];}
    public string Scope(int slot){
        string modes=SharedMode>=0?"alle Modi":X20Model.Names[slot%3];
        return modes+"  ·  "+(Linked[CurveMode(slot)]?"Netz und Akku":slot<3?"Netz":"Akku");
    }
    public bool SameFanSettings(StudioProfiles other){
        return SharedMode==other.SharedMode && Linked.Take(3).SequenceEqual(other.Linked.Take(3))
           && Enumerable.Range(0,6).All(i=>Modes[i].SameFan(other.Modes[i]));
    }
    public bool SameCurve(int slot,int other){
        return other>=0 && other<6 && (SharedMode>=0 || slot%3==other%3)
            && (Linked[CurveMode(slot)] || slot/3==other/3);
    }
    public void SyncCurve(int slot){
        int src=CurveSlot(slot);
        if(Linked[src%3])Modes[(src+3)%6].TakeFan(Modes[src]);
    }
    public void LinkModes(int slot){
        SharedMode=SharedMode>=0?-1:slot%3;
    }
    public void LinkSources(int slot){
        int i=CurveMode(slot);
        Linked[i]=!Linked[i];
        SyncCurve(slot);
    }
    public static string FileName{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Ally.Device.StartsWith("RC73")?Ally.Device+"-Kurven.json":"X20-Kurven.json");}}
    public static Profile Default(int i){
        // 20..80 °C. Smoothed from PawnTest/ASUS-Band.csv. Sparse hot
        // transitions are not treated as steady cooling plateaus.
        return new Profile{Rpm=i%3==0?new[]{2900,2900,3200,3300,3700,4600,6000}:
            i%3==1?new[]{3000,3000,3000,3100,3500,4900,6300}:
            new[]{3500,3500,3600,3600,4000,5100,6800}};
    }
    public static StudioProfiles Fresh(){
        var result=new StudioProfiles{Modes=Enumerable.Range(0,6).Select(Default).ToArray()};
        for(int i=0;i<3;i++)result.LinkSources(i);
        result.LinkModes(0);
        return result;
    }
    static void Check(StudioProfiles v){
        if(v==null||v.Version!=6||v.Modes==null||v.Modes.Length!=6||v.Linked==null||v.Linked.Length!=6)throw new InvalidDataException();
        if(v.SharedMode < -1 || v.SharedMode>2)
            throw new InvalidDataException();
        foreach(var m in v.Modes){
            if(m==null||m.Rpm==null||m.Rpm.Length!=Kennfeld.Temps.Length||m.Watts==null||m.Watts.Length!=3||
              m.Offset < -6000||m.Offset>6000||m.Offset%50!=0||
              m.Watts.Any(x=>x<0)||m.Rpm.Any(x=>x < -4000||x>13600)||!m.Rpm.SequenceEqual(m.Rpm.OrderBy(x=>x)))throw new InvalidDataException();
        }
        for(int i=0;i<3;i++)
            if(v.Linked[i] && !v.Modes[i].SameFan(v.Modes[i+3]))
                throw new InvalidDataException("Gekoppelte Lüfterkurven weichen voneinander ab.");
    }
    static T Decode<T>(string t){return new JavaScriptSerializer().Deserialize<T>(t);}
    public static string Encode(object v){return new JavaScriptSerializer().Serialize(v);}
    public StudioProfiles Copy(){return Decode<StudioProfiles>(Encode(this));}
    public static StudioProfiles Read(string path){
        if(File.Exists(path)){
            var saved=Decode<StudioProfiles>(File.ReadAllText(path));
            if(saved!=null && saved.Version==5 && saved.Modes!=null){
                int[] old={30,45,60,70,80};
                foreach(var m in saved.Modes){
                    if(m==null||m.Rpm==null||m.Rpm.Length!=old.Length||m.Rpm.Any(x=>x<2000||x>7600)
                        ||!m.Rpm.SequenceEqual(m.Rpm.OrderBy(x=>x)))throw new InvalidDataException();
                    m.Rpm=Kennfeld.Temps.Select(t=>Kennfeld.Interpolate(old,m.Rpm,t)).ToArray();
                    m.Offset=0;
                }
                saved.Version=6;
            }
            Check(saved);return saved;
        }
        return Fresh();
    }
    public void Save(string path){
        Check(this);
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(tmp,Encode(this),new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
