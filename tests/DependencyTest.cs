// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Reflection;

internal sealed partial class Studio4 {
    internal static void TestDependency(string path){
        if(!Directory.Exists(path))throw new IOException("Extract the package first.");
        var file=Path.Combine(path,"Motor","GHelper.exe");
        if(File.Exists(file))throw new IOException("Test requires a fresh directory.");
        bool refused=false;
        try{UnpackHelper(new byte[]{1,2,3},file);}catch(InvalidDataException){refused=true;}
        if(!refused||File.Exists(file))throw new Exception("Invalid archive accepted");
        FetchHelper(file,CancellationToken.None).GetAwaiter().GetResult();
        if(Aufgaben.Hash(file)!=HelperDigest)throw new IOException("Dependency");
        Console.WriteLine("Official download verified. Invalid input rejected.");
    }
}
internal class DependencyTest {
    [STAThread] public static int Main(string[] args){
        try{
            if(args.Length!=1)return 2;
            Studio4.TestDependency(Path.GetFullPath(args[0]));
            return 0;
        }catch(Exception e){Console.WriteLine(e.GetBaseException().Message);return 1;}
    }
}
