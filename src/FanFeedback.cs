using System;

// One instance per channel in the worker. Commands use the same byte grid
// that AsusSAIO.FanSpeed maps a percentage onto. The feedback uses raw RPM.
internal sealed class FanFeedback {
    public const int Min=45,Max=255;
    public static float Percent(int pwm){
        if(pwm<Min || pwm>Max)throw new ArgumentOutOfRangeException("pwm");
        // Aim inside the bin, since the bridge truncates (255 * percent / 100).
        return Math.Min(100f,Math.Max(18f,(pwm+0.5f)*100f/255f));
    }

    int duty=-1,previousBase,previousTarget,previousDuty=-1,previousRpm;
    int count,a,b;
    long settle,lastSample;
    static int Clamp(int x){return Math.Max(Min,Math.Min(Max,x));}
    static int Median(int x,int y,int z){return x+y+z-Math.Max(x,Math.Max(y,z))-Math.Min(x,Math.Min(y,z));}
    public void Reset(){duty=-1;previousDuty=-1;count=0;}
    int Set(int value,long now){
        duty=Clamp(value);count=0;settle=now+1600;lastSample=now;
        return duty;
    }
    public int Next(int basis,int target,int measured,long now){
        if(basis<Min||basis>Max||target<2000||target>7700)throw new ArgumentOutOfRangeException();
        if(duty<0 || basis!=previousBase || target!=previousTarget){
            bool jump=duty<0 || Math.Abs(target-previousTarget)>200;
            int trim=jump?0:duty-previousBase;
            if(target>previousTarget)trim=Math.Max(0,trim);
            previousBase=basis;previousTarget=target;previousDuty=-1;
            return Set(basis+trim,now);
        }
        // Ignore the spin-up and avoid treating several UI events as samples.
        if(now<settle||now-lastSample<700)return duty;
        lastSample=now;
        if(count==0){a=measured;count++;return duty;}
        if(count==1){b=measured;count++;return duty;}
        int rpm=Median(a,b,measured);a=b;b=measured;
        int error=target-rpm;
        if(Math.Abs(error)<=25)return duty;
        int candidate=Clamp(duty+Math.Sign(error));
        if(candidate==duty||candidate>basis+8||candidate<basis-6)return duty;
        // Don't bounce between neighbouring speeds. Only reverse when the
        // measured neighbour was clearly closer to the target.
        if(candidate==previousDuty&&Math.Abs(target-previousRpm)+14>=Math.Abs(error))return duty;
        previousDuty=duty;previousRpm=rpm;
        return Set(candidate,now);
    }
}
