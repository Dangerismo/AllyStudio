// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

internal sealed partial class Studio4 {
    // The G-Helper experimental build is obtained by the end user directly
    // from its author. Do not copy it into the source tree or release ZIP.
    const string OfficialRelease="https://github.com/seerge/g-helper-experimental-release/releases/download/v0.291/GHelper.zip";
    const string ArchiveDigest="95AC62270C04CEB59F58FF2521C917F2946F881601E755FBC4CA8557C9778EF3";
    const string HelperDigest="A052DEDE96AE0E0BA4664B52F16200B33898B01F38E72F6DF673215059401EB5";
    static string Digest(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
    }
    static void UnpackHelper(byte[] bytes,string dest){
        if(Digest(bytes)!=ArchiveDigest)throw new InvalidDataException("GHelper.zip SHA-256");
        string folder=Path.GetDirectoryName(dest);
        Directory.CreateDirectory(folder);
        string tmp=Path.Combine(folder,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
                var entry=zip.GetEntry("GHelper.exe");
                if(entry==null||entry.Length!=6152521)throw new InvalidDataException("GHelper.exe");
                using(var input=entry.Open())
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    input.CopyTo(output);
            }
            if(Aufgaben.Hash(tmp)!=HelperDigest)throw new InvalidDataException("GHelper.exe SHA-256");
            if(File.Exists(dest)){
                if(Aufgaben.Hash(dest)!=HelperDigest)throw new IOException("Please move the existing Motor\\GHelper.exe and retry.");
            }else File.Move(tmp,dest);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static async Task FetchHelper(string dest,CancellationToken cancel){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        using(var http=new HttpClient()){
            http.Timeout=TimeSpan.FromSeconds(60);
            http.MaxResponseContentBufferSize=3*1024*1024;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("AllyStudio/1.0");
            using(var response=await http.GetAsync(OfficialRelease,cancel).ConfigureAwait(false)){
                response.EnsureSuccessStatusCode();
                if(response.RequestMessage.RequestUri.Scheme!="https")throw new IOException("HTTPS required.");
                byte[] bytes=await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                cancel.ThrowIfCancellationRequested();
                UnpackHelper(bytes,dest);
            }
        }
    }
    static void PrepareHelper(){
        var dest=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Motor","GHelper.exe");
        if(File.Exists(dest)&&Aufgaben.Hash(dest)==HelperDigest)return;
        if(MessageBox.Show(T("G-Helper von GitHub laden?")+"\n\n"+OfficialRelease+"\n\n"+T("Lokal geprüft. Keine zweite App startet."),
           "AllyStudio",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)
            throw new IOException(T("Einrichtung abgebrochen."));
        var content=new StackPanel{Margin=new Thickness(22)};
        content.Children.Add(new TextBlock{Text="G-Helper Experimental 0.291   ·   GitHub",FontSize=17,Margin=new Thickness(0,0,0,16)});
        content.Children.Add(new ProgressBar{IsIndeterminate=true,Height=7});
        var dialog=new Window{Title="AllyStudio",Width=405,SizeToContent=SizeToContent.Height,Content=content,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false};
        if(Application.Current!=null&&Application.Current.MainWindow!=null&&Application.Current.MainWindow.IsVisible)
            dialog.Owner=Application.Current.MainWindow;
        Exception failure=null;
        using(var cts=new CancellationTokenSource()){
            bool done=false;
            dialog.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
                if(!done){e.Cancel=true;cts.Cancel();}
            };
            dialog.Loaded+=async delegate{
                try{await FetchHelper(dest,cts.Token);}
                catch(Exception ex){failure=ex;}
                finally{done=true;dialog.Close();}
            };
            dialog.ShowDialog();
        }
        if(failure!=null)throw new IOException(T("Download fehlgeschlagen.")+" "+failure.GetBaseException().Message);
    }
}
