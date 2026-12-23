using System;
using System.Linq;
internal static class X20Model {
    public static readonly string[] Names={"Leise","Leistung","Turbo"};
    public static readonly int[] PowerAC={13,17,35}, PowerDC={13,17,25};
    public static readonly byte[][] Snapshot={
        new byte[]{0,37,40,255,255,255,255,255,1,6,9,9,9,9,9,9},
        new byte[]{0,0,0,0,0,0,0,0,1,7,12,12,12,12,12,12},
        new byte[]{0,50,53,58,255,255,255,255,1,6,9,27,27,27,27,27},
        new byte[]{0,0,0,0,0,0,0,0,1,7,12,18,18,18,18,18},
        new byte[]{0,58,62,66,70,74,255,255,17,27,37,58,66,95,95,95},
        new byte[]{0,0,0,0,0,0,0,0,18,18,18,38,49,77,77,77},
        new byte[]{0,0,0,0,45,51,58,66},new byte[]{0,0,0,0,18,26,38,49}
    };
    public static bool Matches(byte[][] t){
        return t!=null && t.Length==8 && Enumerable.Range(0,8).All(i=>t[i]!=null && t[i].SequenceEqual(Snapshot[i]));
    }
}
