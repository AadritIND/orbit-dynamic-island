using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Forms=System.Windows.Forms;

namespace Orbit {
internal partial class Island {
    readonly List<string> shelf=new List<string>();
    string noteText="";
    bool noteLoaded,noteDirty;
    TextBox noteBox;
    TextBlock noteStatus;
    readonly DispatcherTimer saveDelay=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(420) };
    void Copy(string text) {
        if(text.Length==0) {Toast("Nothing to copy yet");return;}
        try { Clipboard.SetText(text);Toast("Copied to clipboard"); }
        catch { Toast("Clipboard busy. Try again."); }
    }
    void FlushNote() {
        saveDelay.Stop();
        if(!noteDirty)return;
        noteDirty=!testing&&!Preferences.Write("note.txt",noteText);
        if(noteStatus!=null)noteStatus.Text=noteDirty?"Save failed":"Saved locally";
        if(noteDirty)Toast("Could not save the note");
    }
    void Notes() {
        if(!noteLoaded) {
            try {
                var path=Preferences.PathFor("note.txt");
                if(!testing && File.Exists(path))noteText=File.ReadAllText(path);
            } catch { Label(body,"Couldn't read your saved note. Reopen Notes to retry.",28,35,15);return; }
            saveDelay.Tick+=(s,e)=>FlushNote();noteLoaded=true;
        }
        Label(body,"Quick note",24,7,21,White,true);
        noteStatus=Label(body,noteDirty?"Unsaved":"Saved locally",139,15,12,Muted);
        Btn(body,"\uE8C8","Copy note",491,4,40,36,()=>Copy(noteText),Card,White,16);
        Btn(body,"\uE7A7","Undo last edit",538,4,40,36,()=>noteBox.Undo(),Card,White,16);
        Box(body,17,49,570,193,Card,12,Line);
        noteBox=Put(body,new TextBox {Width=533,Height=162,Text=noteText,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,AcceptsTab=false,
            Background=Brushes.Transparent,Foreground=B(White),BorderThickness=new Thickness(0),CaretBrush=B(Accent),SelectionBrush=B(Accent),
            FontSize=15,FontFamily=new FontFamily("Segoe UI"),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxLength=64000 },34,64);
        System.Windows.Automation.AutomationProperties.SetName(noteBox,"Quick note");
        var placeholder=Label(body,"Write something to keep here…",37,65,15,Dim);
        placeholder.IsHitTestVisible=false;placeholder.Visibility=noteText==""?Visibility.Visible:Visibility.Hidden;
        noteBox.TextChanged+=(s,e)=>{
            noteDirty=true;noteText=noteBox.Text;noteStatus.Text="Saving…";
            placeholder.Visibility=noteText==""?Visibility.Visible:Visibility.Hidden;
            saveDelay.Stop();saveDelay.Start();
        };
    }
    void AddFiles(IEnumerable<string> paths) {
        foreach(var path in paths) {
            if(string.IsNullOrWhiteSpace(path))continue;
            shelf.RemoveAll(x=>string.Equals(x,path,StringComparison.OrdinalIgnoreCase));
            shelf.Insert(0,path);
        }
        Navigate(2,false);
    }
    void PickFiles() {
        var picker=new Microsoft.Win32.OpenFileDialog { Multiselect=true,Title="Add files to Orbit" };
        dragging=true;
        try { if(picker.ShowDialog(this)==true)AddFiles(picker.FileNames); }
        finally { dragging=false;holdUntil=Now+1300; }
    }
    void Shelf() {
        Label(body,"File shelf",24,7,20,White,true);
        Label(body,shelf.Count+"  ·  Temporary shortcuts",122,15,12,Muted);
        if(shelf.Count>0)Btn(body,"Clear","Remove all shortcuts",404,5,74,34,()=>{shelf.Clear();Navigate(2,false);},Card,White,13,false);
        Btn(body,"+  Add files","Choose files",484,5,95,34,PickFiles,Accent,"#101319",13,false);
        Box(body,17,50,570,192,Card,12,Line);
        if(shelf.Count==0) {
            var icon=Glyph(body,"\uE8B7",0,84,34,Accent);Center(icon,604);
            var prompt=Label(body,"Drop files or folders here",0,133,17,White,true);Center(prompt,604);
            var info=Label(body,"Drag them out to copy. Originals stay where they are.",0,163,13,Muted);Center(info,604);
            return;
        }
        var list=new StackPanel();
        var scroll=Put(body,new ScrollViewer {Width=552,Height=174,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=list},27,59);
        foreach(string path in shelf) {
            var row=new Canvas {Height=56,Background=Brushes.Transparent,Cursor=Cursors.Hand,ToolTip=path};
            list.Children.Add(row);
            Glyph(row,"\uE8A5",10,17,21,Accent);
            var name=Path.GetFileName(path);
            Label(row,name==""?path:name,44,5,14,White,true,335);
            Label(row,path,44,27,12,Muted,false,335);
            Btn(row,"\uE8C8","Copy path",390,9,39,36,()=>Copy(path),"Transparent",Muted);
            Btn(row,"\uE838","Show in Explorer",436,9,39,36,()=>Launch("explorer.exe","/select,\""+path+"\""),"Transparent",Muted);
            Btn(row,"\uE711","Remove from shelf",482,9,39,36,()=>{shelf.Remove(path);Navigate(2,false);},"Transparent",Muted,13);
            Point? start=null;
            row.MouseLeftButtonDown+=(s,e)=>{start=e.GetPosition(row);};
            row.MouseLeftButtonUp+=(s,e)=>start=null;
            row.MouseMove+=(s,e)=>{
                if(e.LeftButton!=MouseButtonState.Pressed || !start.HasValue || (e.GetPosition(row)-start.Value).Length<5)return;
                start=null;dragging=true;
                try { DragDrop.DoDragDrop(row,new DataObject(DataFormats.FileDrop,new[]{path}),DragDropEffects.Copy); }
                catch { Toast("File unavailable"); }
                finally {dragging=false;}
            };
        }
    }
    void SystemPage() {
        Label(body,"System",24,6,20,White,true);
        var uptime=Label(body,"",300,13,12,Muted,true,275);uptime.TextAlignment=TextAlignment.Right;
        Action<double> Meter(int i,string label,string color) {
            double x=18+192*i;
            Box(body,x,46,183,117,Card,12,Line);
            Label(body,label,x+16,59,13,Muted,true);
            var amount=Label(body,"",x+16,79,28,White,true);
            Box(body,x+16,132,150,6,"#30343C",3);
            var bar=Box(body,x+16,132,0,6,color,3);
            return n=>{
                amount.Text=n<0?"N/A":Math.Round(n*100)+"%";
                bar.BeginAnimation(WidthProperty,Motion(Math.Max(0,n)*150,500));
            };
        }
        var cpu=Meter(0,"Processor",Accent);
        var ram=Meter(1,"Memory","#A9A6FF");
        var disk=Meter(2,"System drive","#F6BC83");
        string[] labels={"Task Manager","Calculator","Sound settings","Bluetooth"};
        string[] paths={"taskmgr.exe","calc.exe","ms-settings:sound","ms-settings:bluetooth"};
        for(int i=0;i<labels.Length;i++) {
            int idx=i;
            Btn(body,labels[i],labels[i],18+i*145,186,134,43,()=>Launch(paths[idx]),Line,White,13,false);
        }
        updateBody=()=>{
            var up=TimeSpan.FromMilliseconds(Desktop.GetTickCount64());
            uptime.Text="Uptime   "+up.Days+"d  "+up.Hours+"h  "+up.Minutes+"m";
            cpu(Desktop.Cpu());ram(Desktop.Ram());
            try {
                var drive=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
                disk(1-(double)drive.AvailableFreeSpace/drive.TotalSize);
            } catch {disk(-1);}
        };
    }
    void Settings() {
        Label(body,"Settings",24,6,20,White,true);
        Label(body,"v"+Version,118,8,12,Muted);
        Btn(body,"Check for updates","Check for updates",340,4,128,34,async ()=>{ await CheckForUpdates(true); },Card,White,13,false);
        Btn(body,"Quit Orbit","Quit Orbit",475,4,101,34,Close,Card,"#FFB2B4",13,false);
        Box(body,17,48,278,193,Card,12,Line);
        Box(body,305,48,282,193,Card,12,Line);
        void Switch(string label,int x,int y,bool on,Action<bool> change) {
            Label(body,label,x,y+4,13,White,true);
            var knob=Btn(body,"",label,x+200,y+3,39,22,()=>{
                change(!on);Save();Navigate(5,false);
            },on?Accent:"#454850",White,11,false);
            var dot=Box(body,x+204+(on?17:0),y+7,14,14,on?"#10151B":White,8);
            dot.IsHitTestVisible=false;
        }
        Switch("Hide idle pill",36,54,settings.AutoHide,v=>settings.AutoHide=v);
        Switch("Use full top edge",36,78,settings.WideEdge,v=>settings.WideEdge=v);
        Switch("Hide in fullscreen",36,102,settings.HideInFullscreen,v=>settings.HideInFullscreen=v);
        Switch("Reduce motion",36,126,settings.QuietMotion,v=>settings.QuietMotion=v);
        Switch("24-hour clock",36,150,settings.Clock24,v=>{settings.Clock24=v;MiniUpdate();});
        Label(body,"Open delay",36,178,13,White,true);
        var waits=new[]{100,300,600,1000};
        var captions=new[]{"0.1s","0.3s","0.6s","1.0s"};
        for(int i=0;i<waits.Length;i++) {
            int idx=i;
            bool on=Math.Abs(settings.OpenDelay-waits[i])<40;
            Btn(body,captions[i],"Wait "+captions[i]+" after you hover before Orbit opens",136+i*39,197,36,26,()=>{
                settings.OpenDelay=waits[idx];Save();Navigate(5,false);
            },on?Accent:Line,on?"#101319":White,11,false);
        }
        Label(body,"Accent",323,62,13,Muted,true);
        for(int i=0;i<4;i++) {
            int idx=i;
            var b=Btn(body,settings.Accent==i?"\uE73E":"",new[]{"Solar","Ice","Violet","Lime"}[i],323+i*46,88,33,33,()=>{
                settings.Accent=idx;Save();BuildMini();Navigate(5,false);
            },Colorset[i],"#111517",15);
        }
        Label(body,"Display",323,133,13,Muted,true);
        var screens=Forms.Screen.AllScreens;
        int current=Array.FindIndex(screens,s=>s.DeviceName==monitor.DeviceName);
        Btn(body,"Monitor "+(current+1)+"   ·   "+monitor.Bounds.Width+" × "+monitor.Bounds.Height,"Cycle monitors",322,158,243,34,()=>{
            if(screens.Length<=1) {Toast("Only one display connected");return;}
            settings.Display=screens[(current+1)%screens.Length].DeviceName;
            Save();Position();Navigate(5,false);holdUntil=Now+3000;
        },Line,White,13,false);
        Label(body,registered?"Ctrl + Alt + Space   ·   Toggle Orbit":"Hover at the top to open",324,206,12,Muted);
    }
}
}
