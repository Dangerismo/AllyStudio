// RC74XA.303 • Live profile recognition, entirely read-only.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class X20Live {
    const string Key=@"HKEY_LOCAL_MACHINE\SOFTWARE\ASUS\Armoury Crate Service\ThrottlePlugin\";
    static readonly string[] Names={"Windows","Leise","Leistung","Turbo","Manuell"};
    static readonly string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"ASUS","Armoury Crate Service");
    static int Number(string path,string name) {
        object o=Registry.GetValue(Key+path,name,null); return o is int ? (int)o : -1;
    }
    internal class State {
        public int Mode,Policy,Lock;
        public PowerLineStatus Power;
        public string Name { get { return Mode>=0 && Mode<Names.Length ? Names[Mode] : "Unbekannt"; } }
        public string Source { get { return Power==PowerLineStatus.Online ? "Netz" : Power==PowerLineStatus.Offline ? "Akku" : "Unbekannt"; } }
        public static State Read() {
            return new State {Mode=Number("External","SelectedMode"), Policy=Number("ROG ATKStatus","ThermalPolicyIndex"),
                Lock=Number("External","IsLocked"), Power=SystemInformation.PowerStatus.PowerLineStatus};
        }
        public bool Same(State b) {
            return b!=null && b.Mode==Mode && b.Policy==Policy && b.Power==Power && b.Lock==Lock;
        }
    }

}
