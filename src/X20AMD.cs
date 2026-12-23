// Read-only compatibility interface supplied by the installed AMD driver.
// Field numbers/units: GPUOpen display-library/include/adl_defines.h.
using System;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading;
internal sealed class X20AMD:IDisposable {
    const string Lib="atiadlxx.dll";
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate IntPtr Alloc(int bytes);
    static readonly Alloc Allocate=Marshal.AllocHGlobal;
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Lib)] static extern int ADL2_Main_Control_Create(Alloc a,int connected,out IntPtr ctx);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Lib)] static extern int ADL2_Main_Control_Destroy(IntPtr c);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Lib)] static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr c,out int count);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Lib)] static extern int ADL2_Adapter_Active_Get(IntPtr c,int adapter,out int active);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Lib)] static extern int ADL2_New_QueryPMLogData_Get(IntPtr c,int adapter,[In,Out]int[] data);
    IntPtr ctx;
    int adapter=-1;
    public int[] Last=new int[513];
    public int Result=-1;
    public void Start() {
        int n;
        if(ADL2_Main_Control_Create(Allocate,1,out ctx)!=0 || ctx==IntPtr.Zero) return;
        if(ADL2_Adapter_NumberOfAdapters_Get(ctx,out n)!=0)return;
        for(int i=0;i<Math.Min(32,n);i++) {
            int active;
            if(ADL2_Adapter_Active_Get(ctx,i,out active)!=0 || active!=1)continue;
            adapter=i; Sample();
            if(Value(23).Length>0)break;
        }
    }
    public void Sample(){
        if(adapter<0)return;
        Array.Clear(Last,0,Last.Length);Last[0]=4*Last.Length;
        Result=ADL2_New_QueryPMLogData_Get(ctx,adapter,Last);
    }
    public string Value(int id){return Result==0 && Last[2*id+1]==1?Last[2*id+2].ToString():"";}
    public void Dispose(){if(ctx!=IntPtr.Zero){ADL2_Main_Control_Destroy(ctx);ctx=IntPtr.Zero;}}
}
