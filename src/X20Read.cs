// Windows .NET Framework 4.x. Only read the three ASUS sensors.
// Protocol references: seerge/g-helper app/AsusACPI.cs (DeviceGetBuffer),
// Linux drivers/platform/x86/asus-wmi.c (fan_curve_get_factory_default).
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

internal static class X20Read {
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
                                           uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint ioctl, byte[] input, uint size,
                                       [Out] byte[] output, uint capacity, out uint count, IntPtr overlapped);
    // Explicit allow-list. The ACPI method is always DSTS, the status query.
    static byte[] Read(SafeFileHandle h, uint id, uint selector) {
        if(selector!=0||(id!=0x00120094&&id!=0x00110013&&id!=0x00110014))
            throw new ArgumentOutOfRangeException("id");
        byte[] input = { 68, 83, 84, 83, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        BitConverter.GetBytes(id).CopyTo(input,8);
        BitConverter.GetBytes(selector).CopyTo(input,12);
        byte[] data = new byte[16];
        uint count;
        if (!DeviceIoControl(h,0x0022240c,input,16,data,(uint)data.Length,out count,IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (count>data.Length) throw new InvalidOperationException("Ungueltige Antwortlaenge");
        Array.Resize(ref data,(int)count);
        return data;
    }
    // Used by X20Live. Query only the three actual sensors, never a set point.
    internal static int[] LiveSensors() {
        Ally.RequireFamily();
        using (var h=CreateFile(@"\\.\ATKACPI",0x80000000,3,IntPtr.Zero,3,128,IntPtr.Zero)) {
            if(h.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            var ids=new uint[] {0x00120094,0x00110013,0x00110014};
            int[] values=new int[ids.Length];
            for(int i=0;i<ids.Length;++i) {
                var b=Read(h,ids[i],0);
                if(b.Length<4 || BitConverter.ToUInt16(b,2)!=1) throw new InvalidOperationException("Sensordaten fehlen");
                int raw=BitConverter.ToUInt16(b,0);
                if(raw>120 || (i==0 && raw==0)) throw new InvalidOperationException("Sensordaten unplausibel");
                values[i]=i==0 ? raw : raw*100;
            }
            return values;
        }
    }
}
