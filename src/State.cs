using System;
using System.IO;
using System.Xml.Serialization;
using System.Diagnostics;

namespace Orbit {
public class Preferences {
    public int Accent;
    public bool AutoHide,QuietMotion,WideEdge,Clock24;
    public bool HideInFullscreen=true;
    public string Display="";
    public int Minutes=25;
    public int OpenDelay=100;
    public string UpdateNotice="";
    public static readonly string DirectoryName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitIsland");
    public static string PathFor(string name)=>Path.Combine(DirectoryName,name);
    public static Preferences Load() {
        try {
            using(var file=File.OpenRead(PathFor("settings.xml"))) {
                var p=(Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(file);
                p.Accent=Math.Max(0,Math.Min(3,p.Accent));
                p.Minutes=Math.Max(1,Math.Min(120,p.Minutes));
                p.OpenDelay=p.OpenDelay<=0?100:Math.Max(30,Math.Min(2000,p.OpenDelay));
                return p;
            }
        } catch { return new Preferences(); }
    }
    public static bool Write(string name,string value) {
        try {
            Directory.CreateDirectory(DirectoryName);
            var dest=PathFor(name);
            File.WriteAllText(dest+".tmp",value);
            if(File.Exists(dest)) File.Replace(dest+".tmp",dest,null); else File.Move(dest+".tmp",dest);
            return true;
        } catch { return false; }
    }
    public bool Save() {
        using(var writer=new MemoryStream()) {
            new XmlSerializer(typeof(Preferences)).Serialize(writer,this);
            return Write("settings.xml",System.Text.Encoding.UTF8.GetString(writer.ToArray()).TrimStart('\uFEFF'));
        }
    }
}

internal class FocusClock {
    public enum Mode { Focus, Break, Stopwatch }
    public Mode Kind;
    public int Minutes;
    public int Completed;
    readonly Stopwatch watch=new Stopwatch();
    public bool Running=>watch.IsRunning;
    public bool Active=>Running || watch.ElapsedTicks>0;
    public bool Done { get;private set; }
    public double Progress=> Kind==Mode.Stopwatch?(watch.Elapsed.TotalSeconds%60)/60:Math.Min(1,watch.Elapsed.TotalMinutes/Minutes);
    public FocusClock(int minutes) { Minutes=minutes; }
    public void Change(Mode kind,int minutes) { Reset();Kind=kind;Minutes=minutes; }
    public void Toggle() {
        if(Done)Reset();
        if(Running) watch.Stop();else watch.Start();
    }
    public void Reset() { watch.Reset(); Done=false; }
    public bool Tick() {
        if(!Running || Kind==Mode.Stopwatch || Progress<1)return false;
        watch.Stop();Done=true;if(Kind==Mode.Focus)Completed++;return true;
    }
    public string Time {
        get {
            var span=TimeSpan.FromSeconds(Kind==Mode.Stopwatch?Math.Floor(watch.Elapsed.TotalSeconds):Math.Max(0,Math.Ceiling(Minutes*60-watch.Elapsed.TotalSeconds)));
            return span.TotalHours>=1?((int)span.TotalHours)+span.ToString(@"\:mm\:ss"):span.ToString(@"mm\:ss");
        }
    }
}
}
