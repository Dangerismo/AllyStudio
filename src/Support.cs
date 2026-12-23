// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;

internal sealed partial class Studio4 {
    const string SupportUrl="https://ko-fi.com/dangerismo";
    const string SupportLabel="Auf Ko-fi unterstützen";

    void SupportButton(){
        var btn=Key(root,"☕   "+T(SupportLabel),942,625,230,41,delegate{
            if(offline)return;
            try{Process.Start(new ProcessStartInfo(SupportUrl){UseShellExecute=true});}
            catch{note=SupportUrl;Draw();}
        },"#72D9FF",16,"#10181E");
        Announce(btn,SupportLabel);
        btn.ToolTip=SupportUrl;
    }
}
