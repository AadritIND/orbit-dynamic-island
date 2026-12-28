using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Orbit {
internal partial class Island {
    [DllImport("user32")] static extern bool AddClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32")] static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
    [DllImport("user32")] static extern uint GetClipboardSequenceNumber();
    readonly List<string> clips=new List<string>();
    bool watching;
    readonly DispatcherTimer clipDelay=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(100)};
    uint clipNumber;
    int attempts;
    void SetHistory(bool enable) {
        if(enable==watching)return;
        clipDelay.Stop();clipDelay.Tick-=CaptureChange;
        if(enable) {
            if(!AddClipboardFormatListener(handle)) {Toast("Windows couldn't start clipboard history");return;}
            clipDelay.Tick+=CaptureChange;
        } else RemoveClipboardFormatListener(handle);
        watching=enable;
    }
    void QueueClip() {
        clipDelay.Stop();clipNumber=GetClipboardSequenceNumber();attempts=0;clipDelay.Start();
    }
    void CaptureChange(object sender,EventArgs e) {
        clipDelay.Stop();
        if(!watching || closing || clipNumber!=GetClipboardSequenceNumber())return;
        if(!CaptureText(false) && ++attempts<3)clipDelay.Start();
    }
    bool CaptureText(bool manual) {
        try {
            var data=Clipboard.GetDataObject();
            if(data==null||!data.GetDataPresent(DataFormats.UnicodeText)) {
                if(manual)Toast("Copy some text first");return true;
            }
            // Treat any explicit history preference conservatively. Never persist clips.
            if(data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing",false) ||
                data.GetDataPresent("CanIncludeInClipboardHistory",false) ||
                data.GetDataPresent("Clipboard Viewer Ignore",false)) {
                if(manual)Toast("This app has marked its clipboard data private");
                return true;
            }
            var value=data.GetData(DataFormats.UnicodeText) as string;
            if(!StoreClip(value)) {if(manual)Toast("Use text between 1 and 16,000 characters");return true;}
            if(page==7)Navigate(7,false);
            if(manual)Toast("Saved for this session");
            return true;
        } catch { if(manual)Toast("Clipboard busy. Try again.");return false; }
    }
    bool StoreClip(string value) {
        if(string.IsNullOrWhiteSpace(value)||value.Length>16000)return false;
        clips.Remove(value);clips.Insert(0,value);
        if(clips.Count>20)clips.RemoveAt(20);
        return true;
    }
    void Clips() {
        Label(body,"Clipboard",12,8,21,White,true);
        Btn(body,watching?"History on":"History off","Toggle automatic text capture until exit",232,7,111,34,
            ()=>{SetHistory(!watching);Navigate(7,false);},Card,watching?Accent:Muted,13,false);
        Btn(body,"Clear","Forget all saved clips",351,7,82,34,()=>{clipDelay.Stop();clips.Clear();Navigate(7,false);},Card,White,13,false);
        Btn(body,"+  Save current","Save clipboard text",441,7,150,34,()=>CaptureText(true),Accent,"#141312",13,false);
        Label(body,watching?"Saving the last 20 text copies until you quit. Pause before copying sensitive text.":
            "History is off. Save individual text clips here until you quit.",13,53,13,Muted);
        if(clips.Count==0) {
            var icon=Glyph(body,"\uE77F",0,113,32,Accent);Center(icon,604);
            var text=Label(body,"No saved clips",0,160,16,White,true);Center(text,604);
            var hint=Label(body,"Copy text, then choose Save current.",0,187,13,Muted);Center(hint,604);
            return;
        }
        var list=new StackPanel();
        Put(body,new ScrollViewer {Width=588,Height=155,Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},10,85);
        foreach(string item in clips) {
            var row=new Canvas {Height=49};list.Children.Add(row);
            Box(row,0,0,563,45,Card,10);
            var text=Label(row,item.Replace("\r"," ").Replace("\n"," ").Replace("\t"," "),14,11,14,White,false,440);
            Btn(row,"\uE8C8","Copy to Windows clipboard",475,5,36,35,()=>Copy(item),"Transparent",Accent,16);
            Btn(row,"\uE711","Forget clip",519,5,36,35,()=>{clips.Remove(item);Navigate(7,false);},"Transparent",Muted,12);
        }
    }
}
}
