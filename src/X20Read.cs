// RC74XA, Windows .NET Framework 4.x. Queries only. No driver installation.
// Protocol references: seerge/g-helper app/AsusACPI.cs (DeviceGetBuffer),
// Linux drivers/platform/x86/asus-wmi.c (fan_curve_get_factory_default).
using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Web.Script.Serialization;

internal static class X20Read {
    const string root = @"HKEY_LOCAL_MACHINE\SOFTWARE\ASUS\Armoury Crate Service\ThrottlePlugin\";
    const string bios = @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\BIOS";
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
                                           uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint ioctl, byte[] input, uint size,
                                       [Out] byte[] output, uint capacity, out uint count, IntPtr overlapped);
    // Explicit allow-list. The ACPI method is always DSTS, the status query.
    static byte[] Read(SafeFileHandle h, uint id, uint selector) {
        switch(id) {
            case 0x001200f2:
                // RC74XA.303 DSTS, three word pairs. Do not assign units.
                if(selector<1 || selector>3)throw new ArgumentOutOfRangeException("selector");
                break;
            case 0x00110024: case 0x00110025: case 0x00110032:
                if (selector>2) throw new ArgumentOutOfRangeException("selector");
                break;
            case 0x00110013: case 0x00110014: case 0x00110031:
            case 0x00110026: case 0x00110027: case 0x00110033:
            case 0x00120075: case 0x00120094:
            case 0x001200a3: case 0x001200a0: case 0x001200c1:
                if (selector!=0) throw new ArgumentOutOfRangeException("selector");
                break;
            default: throw new ArgumentOutOfRangeException("id");
        }
        byte[] input = { 68, 83, 84, 83, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
        BitConverter.GetBytes(id).CopyTo(input,8);
        BitConverter.GetBytes(selector).CopyTo(input,12);
        // RC74XA BIOS 303 returns ERROR_INSUFFICIENT_BUFFER for 16-byte curve requests.
        bool curve = id==0x00110024 || id==0x00110025 || id==0x00110032;
        byte[] data = new byte[curve ? 256 : 16];
        uint count;
        if (!DeviceIoControl(h,0x0022240c,input,16,data,(uint)data.Length,out count,IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        if (count>data.Length) throw new InvalidOperationException("Ungueltige Antwortlaenge");
        Array.Resize(ref data,(int)count);
        return data;
    }
    // Read templates only. Never send these raw replies back as curves.
    internal static byte[][] Templates() {
        LiveSensors();
        using(var h=CreateFile(@"\\.\ATKACPI",0x80000000,3,IntPtr.Zero,3,128,IntPtr.Zero)){
            if(h.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            var result=new List<byte[]>();
            foreach(uint sel in new uint[]{1,0,2})foreach(uint id in new uint[]{0x00110024,0x00110025})
                result.Add(Read(h,id,sel).Take(16).ToArray());
            foreach(uint id in new uint[]{0x00110026,0x00110027})result.Add(Read(h,id,0).Take(8).ToArray());
            return result.ToArray();
        }
    }
    // Used by X20Live. Query only the three actual sensors, never a set point.
    internal static int[] LiveSensors() {
        Ally.Require();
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
