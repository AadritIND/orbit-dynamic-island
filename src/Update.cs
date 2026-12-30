using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Orbit {
internal partial class Island {
    internal const string Version="2.2.0";
    const string UpdateRepo="AadritIND/orbit-dynamic-island";
    bool updating;

    static int[] VersionParts(string version) {
        var parts=new System.Collections.Generic.List<int>();
        foreach(var piece in version.Trim().TrimStart('v','V').Split('.')) {
            int n;if(!int.TryParse(piece.Trim(),out n))n=0;
            parts.Add(n);
        }
        return parts.ToArray();
    }
    internal static bool IsNewer(string remote,string local) {
        var a=VersionParts(remote);var b=VersionParts(local);
        for(int i=0;i<Math.Max(a.Length,b.Length);i++) {
            int x=i<a.Length?a[i]:0,y=i<b.Length?b[i]:0;
            if(x!=y)return x>y;
        }
        return false;
    }
    void Notify(string text) {
        if(expanded)Toast(text);
        else if(tray!=null)tray.ShowBalloonTip(4000,"Orbit",text,Forms.ToolTipIcon.Info);
    }
    async Task<string> LatestVersion() {
        try {
            ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
            using(var client=new WebClient { Encoding=System.Text.Encoding.UTF8 }) {
                client.Headers.Add("User-Agent","Orbit-Updater");
                client.Headers.Add("Accept","application/vnd.github+json");
                var json=await client.DownloadStringTaskAsync("https://api.github.com/repos/"+UpdateRepo+"/releases/latest");
                var match=Regex.Match(json,"\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+)*)\"");
                return match.Success?match.Groups[1].Value:null;
            }
        } catch { return null; }
    }
    async Task AutoUpdateCheck() {
        var latest=await LatestVersion();
        if(latest==null || !IsNewer(latest,Version))return;
        if(settings.UpdateNotice==latest)return;
        settings.UpdateNotice=latest;Save();
        Notify("Orbit "+latest+" is available. Open Settings to update.");
    }
    async Task CheckForUpdates(bool manual) {
        if(updating)return;
        updating=true;
        if(manual)Notify("Checking for updates…");
        var latest=await LatestVersion();
        if(latest==null) { updating=false;if(manual)Notify("Can't reach GitHub. Check your connection.");return; }
        if(!IsNewer(latest,Version)) { updating=false;if(manual)Notify("Orbit "+Version+" is the latest version");return; }
        Notify("Downloading Orbit "+latest+"…");
        try {
            string folder=Preferences.PathFor("update");
            if(Directory.Exists(folder))Directory.Delete(folder,true);
            string unpack=Path.Combine(folder,"new");
            Directory.CreateDirectory(unpack);
            string zip=Path.Combine(folder,"orbit.zip");
            using(var client=new WebClient()) {
                client.Headers.Add("User-Agent","Orbit-Updater");
                await client.DownloadFileTaskAsync("https://github.com/"+UpdateRepo+"/releases/download/v"+latest+"/Orbit-v"+latest+"-windows-x64.zip",zip);
            }
            ZipFile.ExtractToDirectory(zip,unpack);
            string fresh=Path.Combine(unpack,"Orbit.exe");
            if(!File.Exists(fresh)) { updating=false;Notify("The update file was not valid");return; }
            ApplyUpdate(fresh,latest);
        } catch {
            updating=false;Notify("Could not download the update. Try again.");
        }
    }
    void ApplyUpdate(string fresh,string version) {
        try {
            string target=Process.GetCurrentProcess().MainModule.FileName;
            int pid=Process.GetCurrentProcess().Id;
            string script=Path.Combine(Path.GetTempPath(),"orbit-update-"+pid+".cmd");
            File.WriteAllText(script,
                "@echo off\r\n"+
                ":wait\r\n"+
                "tasklist /FI \"IMAGENAME eq Orbit.exe\" /FI \"PID eq "+pid+"\" /NH 2>nul | find \""+pid+"\" >nul\r\n"+
                "if not errorlevel 1 (\r\n"+
                "  ping -n 1 -w 350 127.0.0.1 >nul\r\n"+
                "  goto wait\r\n"+
                ")\r\n"+
                "copy /Y \""+fresh+"\" \""+target+"\" >nul 2>&1\r\n"+
                "if errorlevel 1 (start \"\" \""+fresh+"\") else (start \"\" \""+target+"\")\r\n"+
                "del \"%~f0\" >nul 2>&1\r\n");
            Process.Start(new ProcessStartInfo("cmd.exe","/c \"\""+script+"\"\"") { CreateNoWindow=true,UseShellExecute=false });
            Notify("Restarting to install Orbit "+version+"…");
            var wait=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(900) };
            wait.Tick+=(s,e)=>{wait.Stop();Close();};
            wait.Start();
        } catch {
            updating=false;Notify("Could not start the update. Download it from the website.");
        }
    }
}
}
