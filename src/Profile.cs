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
    public int Version=7;
    // Link flags use the AC slot for curves and the battery slot for watts.
    public bool[] Linked=new bool[Ally.SlotCount];
    // -1 preserves the per-mode behaviour of existing version 5 files.
    // A linked group also shares its originating ASUS ratio calibration.
    public int SharedMode=-1;
    public Profile[] Modes;
    public int CurveMode(int slot){return SharedMode<0?Ally.ModeOf(slot):SharedMode;}
    // Sharing selects one pair of curves without erasing the other presets.
    public int CurveSlot(int slot){return Ally.SlotOf(CurveMode(slot),Ally.SourceOf(slot));}
    public Profile Fan(int slot){return Modes[CurveSlot(slot)];}
    public string Scope(int slot){
        string modes=SharedMode>=0?"alle Modi":Ally.ModeNames[Ally.ModeOf(slot)];
        return modes+"  ·  "+(Linked[Ally.SlotOf(CurveMode(slot),0)]?"Netz und Akku":Ally.SourceOf(slot)==0?"Netz":"Akku");
    }
    public bool SameFanSettings(StudioProfiles other){
        return SharedMode==other.SharedMode && Enumerable.Range(0,Ally.ModeCount).All(m=>Linked[Ally.SlotOf(m,0)]==other.Linked[Ally.SlotOf(m,0)])
           && Enumerable.Range(0,Ally.SlotCount).All(i=>Modes[i].SameFan(other.Modes[i]));
    }
    public bool SameCurve(int slot,int other){
        return Ally.ValidSlot(other) && CurveMode(slot)==CurveMode(other)
            && (Linked[Ally.SlotOf(CurveMode(slot),0)] || Ally.SourceOf(slot)==Ally.SourceOf(other));
    }
    public void SyncCurve(int slot){
        int src=CurveSlot(slot);
        if(Linked[Ally.SlotOf(CurveMode(slot),0)])Modes[Ally.Other(src)].TakeFan(Modes[src]);
    }
    public void LinkModes(int slot){
        SharedMode=SharedMode>=0?-1:Ally.ModeOf(slot);
    }
    public void LinkSources(int slot){
        int i=Ally.SlotOf(CurveMode(slot),0);
        Linked[i]=!Linked[i];
        SyncCurve(slot);
    }
    public static string FileName{get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Ally.ProfileName(Ally.Device));}}
    public static Profile Default(int i){
        // 20..80 °C. Smoothed from PawnTest/ASUS-Band.csv. Sparse hot
        // transitions are not treated as steady cooling plateaus.
        int reference=Ally.ReferenceMode(Ally.ModeOf(i));
        return new Profile{Rpm=reference==0?new[]{2900,2900,3200,3300,3700,4600,6000}:
            reference==1?new[]{3000,3000,3000,3100,3500,4900,6300}:
            new[]{3500,3500,3600,3600,4000,5100,6800}};
    }
    public static StudioProfiles Fresh(){
        var result=new StudioProfiles{Modes=Enumerable.Range(0,Ally.SlotCount).Select(Default).ToArray()};
        for(int i=0;i<Ally.ModeCount;i++)result.LinkSources(Ally.SlotOf(i,0));
        result.LinkModes(0);
        return result;
    }
    static void Check(StudioProfiles v){
        if(v==null||v.Version!=7||v.Modes==null||v.Modes.Length!=Ally.SlotCount||v.Linked==null||v.Linked.Length!=Ally.SlotCount)throw new InvalidDataException();
        if(v.SharedMode < -1 || v.SharedMode>=Ally.ModeCount)
            throw new InvalidDataException();
        foreach(var m in v.Modes){
            if(m==null||m.Rpm==null||m.Rpm.Length!=Kennfeld.Temps.Length||m.Watts==null||m.Watts.Length!=3||
              m.Offset < -6000||m.Offset>6000||m.Offset%50!=0||
              m.Watts.Any(x=>x<0)||m.Rpm.Any(x=>x < -4000||x>13600)||!m.Rpm.SequenceEqual(m.Rpm.OrderBy(x=>x)))throw new InvalidDataException();
        }
        for(int i=0;i<Ally.ModeCount;i++)
            if(v.Linked[Ally.SlotOf(i,0)] && !v.Modes[Ally.SlotOf(i,0)].SameFan(v.Modes[Ally.SlotOf(i,1)]))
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
            if(saved!=null && saved.Version==6){
                if(saved.Modes==null||saved.Modes.Length!=6||saved.Linked==null||saved.Linked.Length!=6||
                   saved.SharedMode>2)throw new InvalidDataException();
                var upgraded=Fresh();
                Array.Copy(saved.Modes,upgraded.Modes,6);
                Array.Copy(saved.Linked,upgraded.Linked,6);
                upgraded.SharedMode=saved.SharedMode;
                saved=upgraded;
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
