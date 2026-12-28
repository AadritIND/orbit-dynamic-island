using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Globalization;

namespace Orbit {
internal partial class Island {

    int previousPage=-1;
    void BuildHeader() {
        header.Children.Clear();
        var brand=Mono(header,"ORBIT",74,22,15,White);
        brand.FontWeight=FontWeights.Bold;
        Box(header,143,20,1,20,Line,0);
        var sound=Btn(header,"\uE767","Mute or unmute",155,12,34,36,()=>{
            if(!Audio.Update(null,true))Toast("No audio output");
            updateFooter();
        },"Transparent",White,16);
        var volume=Bar(header,194,19,88,"Volume",Volume,Accent);
        var amount=Mono(header,"",294,22,13,Muted);
        var net=Btn(header,"\uE701","Network settings",347,12,34,36,()=>Launch("ms-settings:network-status"),"Transparent",Muted,15);
        var bat=Btn(header,"\uE945","Power settings",380,12,30,36,()=>Launch("ms-settings:powersleep"),"Transparent",Muted,16);
        var power=Label(header,"",411,21,12,Muted,true,80);
        Box(header,495,20,1,20,Line,0);
        Btn(header,pinned?"\uE77A":"\uE718",pinned?"Unpin":"Keep open",506,12,34,36,()=>{
            pinned=!pinned;BuildHeader();Toast(pinned?"Pinned above other windows":"Auto-collapse enabled");
        },"Transparent",pinned?Accent:Muted,15);
        Btn(header,"\uE713","Settings",541,12,34,36,()=>Navigate(page==5?0:5),"Transparent",page==5?Accent:Muted,16);
        Btn(header,"\uE70E","Collapse   Esc",577,12,38,36,ClosePanel,"Transparent",White,15);
        Box(header,23,58,590,1,Line,0);
        updateFooter=()=>{
            bool ok=Audio.Update();
            Caption(sound,!ok||Audio.Muted||Audio.Level==0?"\uE74F":Audio.Level<.34?"\uE993":Audio.Level<.67?"\uE994":"\uE995");
            volume(!ok||Audio.Muted?0:Audio.Level);
            amount.Text=ok?(Audio.Muted?"Mute":Math.Round(Audio.Level*100)+"%"):"N/A";
            Caption(net,network=="Wi-Fi"?"\uE701":network=="Offline"?"\uE774":"\uE839",network+" / Network settings");
            var status=Desktop.Power();
            power.Text=status.Replace("Charging  ","");
            Caption(bat,status=="AC power"||status.StartsWith("Charging")?"\uE945":"\uE83F",status+" / Power settings");
        };
        updateFooter();
    }
    void BuildFooter() {
        footer.Children.Clear();
        Box(footer,23,0,590,1,Line,0);
        int current=Array.IndexOf(dockOrder,page);
        int old=Array.IndexOf(dockOrder,previousPage);
        if(current>=0) {
            var dash=Box(footer,47+65*current,-1,22,3,Accent,2);
            if(old>=0&&old!=current) {
                var slide=new TranslateTransform((old-current)*65,0);
                dash.RenderTransform=slide;
                Animate(slide,TranslateTransform.XProperty,0,385,0,true);
            }
        }
        string[] icons={"\uE80F","\uE916","\uE8B7","\uE70F","\uE9D9","\uE713","\uE787","\uE77F","\uE9D5","\uE8EF"};
        for(int i=0;i<dockOrder.Length;i++) {
            int k=dockOrder[i];
            string color=k==page?Accent:"#ABABB0";
            var target=Btn(footer,"",pages[k]+"   Ctrl+"+(i+1),26+65*i,7,64,50,()=>Navigate(k),"Transparent",color);
            var inner=new Canvas {Width=64,Height=50,IsHitTestVisible=false};
            target.Content=inner;
            var icon=Glyph(inner,icons[k],0,5,18,color);Center(icon,64);
            var word=Label(inner,pages[k],0,28,11,color,true);Center(word,64);
            var lift=new TranslateTransform();icon.RenderTransform=lift;
            target.MouseEnter+=(s,e)=>{Animate(lift,TranslateTransform.YProperty,-2,230,0,true);icon.Foreground=B(Accent);};
            target.MouseLeave+=(s,e)=>{Animate(lift,TranslateTransform.YProperty,0,205);icon.Foreground=B(color);};
        }
        previousPage=page;
    }
    void Navigate(int next,bool animate=true) {
        int old=page;
        if(body.IsKeyboardFocusWithin)Keyboard.ClearFocus();
        FlushNote();noteBox=null;noteStatus=null;
        page=next;updateBody=null;dial=null;
        body.Children.Clear();
        if(old==5||page==5||header.Children.Count==0)BuildHeader();
        BuildFooter();
        switch(next) {
            case 0:Home();break;
            case 1:FocusPage();break;
            case 2:Shelf();break;
            case 3:Notes();break;
            case 4:SystemPage();break;
            case 5:Settings();break;
            case 6:Calendar();break;
            case 7:Clips();break;
            case 8:Tasks();break;
            case 9:Calculator();break;
        }
        updateBody?.Invoke();
        if(animate)SlidePage(Array.IndexOf(dockOrder,next)>=Array.IndexOf(dockOrder,old)?1:-1);
        if(next==0&&expanded&&animate)HomeEntrance();
        AnimationState();
    }
    void Volume(double value) {
        if(!Audio.Update(value)) { Toast("No audio device found");return; }
        ReadVolume();
        if(expanded)updateFooter();
    }

    Canvas music,focus,agenda;
    void HomeEntrance() {
        Reveal(music,95,14);Reveal(focus,145,18);Reveal(agenda,190,19);
        var zoom=new ScaleTransform(.78,.78);
        dial.RenderTransformOrigin=new Point(.5,.5);dial.RenderTransform=zoom;
        Animate(zoom,ScaleTransform.ScaleXProperty,1,610,65,true);
        Animate(zoom,ScaleTransform.ScaleYProperty,1,610,65,true);
    }
    void Home() {
        var clock=Area(body,0,1,264,248);
        clock.Background=Brushes.Transparent;clock.ToolTip="Open calendar";clock.Cursor=Cursors.Hand;
        clock.MouseLeftButtonUp+=(s,e)=>{selectedDate=DateTime.Today;Navigate(6);};
        dial=Put(clock,new Eclipse(B(Accent).Color),0,0);
        var digits=Label(clock,"",42,90,43,White);
        digits.FontFamily=new FontFamily("Segoe UI Variable Display, Segoe UI");
        digits.FontWeight=FontWeights.Medium;Center(digits,180);
        var suffix=Mono(clock,"",42,79,12,Accent);Center(suffix,180);
        var date=Mono(clock,"",42,152,12,Muted);Center(date,180);
        Box(body,274,17,1,215,Line,0);
        music=Area(body,294,11,314,104);
        var art=Box(music,0,6,44,44,"#242326",11);
        var note=Glyph(music,"\uE8D6",12,18,20,Accent);
        var title=Label(music,"",55,5,16,White,true,241);
        var artist=Label(music,"",55,28,12,Muted,false,235);
        var seek=Bar(music,0,49,297,"Seek",f=>{if(player.Duration>0)Media(0,f);},Accent);
        var before=Mono(music,"",1,80,12,Muted);
        var after=Mono(music,"",234,80,12,Muted);after.Width=62;after.TextAlignment=TextAlignment.Right;
        Btn(music,"\uE892","Previous track",77,69,38,34,()=>Media(-1),"Transparent",White,16);
        var play=Btn(music,"\uE768","Play",125,68,44,35,()=>Media(0),White,"#141416",15);
        Btn(music,"\uE893","Next track",179,69,38,34,()=>Media(1),"Transparent",White,16);
        Box(body,294,125,297,1,Line,0);
        focus=Area(body,294,131,300,60);
        var run=Btn(focus,"\uE768","Start timer",255,11,42,38,ToggleTimer,Accent,"#151515",16);
        var kind=Label(focus,"",4,5,14,White,true);
        var time=Mono(focus,"",4,25,23,White);
        var hint=Label(focus,"",123,19,12,Muted,true,127);
        var progress=Box(focus,2,54,0,2,Accent,1);
        var shortcut=Area(focus,0,0,249,57);shortcut.Background=Brushes.Transparent;
        shortcut.ToolTip="Timer options";shortcut.Cursor=Cursors.Hand;
        shortcut.MouseLeftButtonUp+=(s,e)=>Navigate(1);
        Box(body,294,193,297,1,Line,0);
        agenda=Area(body,294,199,300,50);
        agenda.Cursor=Cursors.Hand;agenda.Background=Brushes.Transparent;
        Glyph(agenda,"\uE9D5",4,15,17,Accent);
        var task=Label(agenda,"",33,12,14,White,true,222);
        Glyph(agenda,"\uE76C",273,16,13,Muted);
        agenda.MouseLeftButtonUp+=(s,e)=>{taskFilter=0;Navigate(8);};
        object lastArt=null;
        updateBody=()=>{
            var now=DateTime.Now;
            digits.Text=now.ToString(settings.Clock24?"HH:mm":"h:mm",CultureInfo.InvariantCulture);
            suffix.Text=now.ToString(settings.Clock24?"ss":"tt",CultureInfo.InvariantCulture);
            date.Text=now.ToString("ddd  dd MMM",CultureInfo.InvariantCulture).ToUpperInvariant();
            bool active=player.Available;
            title.Text=active?(string.IsNullOrWhiteSpace(player.Title)?"Windows media":player.Title):"Media controls";
            artist.Text=active?(string.IsNullOrWhiteSpace(player.Artist)?"Media session":player.Artist):player.LastFailure!=null?"Using Windows media keys":"Play audio in a browser or player";
            if(lastArt!=player.Art) {
                lastArt=player.Art;
                art.Background=player.Art==null?(Brush)B("#242326"):new ImageBrush(player.Art){Stretch=Stretch.UniformToFill};
                note.Visibility=player.Art==null?Visibility.Visible:Visibility.Hidden;
                Reveal(art,0,4);
            }
            Caption(play,player.Playing?"\uE769":"\uE768",active?(player.Playing?"Pause":"Play"):"Play / pause with media keys");
            seek(player.Duration>0?player.Position/player.Duration:0);
            before.Text=player.Duration>0?Stamp(player.Position):"";
            after.Text=player.Duration>0?Stamp(player.Duration):"";
            kind.Text=timer.Kind.ToString();
            time.Text=timer.Time;time.FontSize=timer.Time.Length>5?20:23;
            hint.Text=TimerStatus(); progress.Width=timer.Progress*241;
            Caption(run,timer.Running?"\uE769":"\uE768",timer.Running?"Pause timer":"Start timer");
            var pending=items.Where(t=>!t.Done&&t.Day<=DateTime.Today).OrderBy(t=>t.Day).FirstOrDefault();
            task.Text=pending==null?"Add a task":pending.Title;
            task.ToolTip=pending==null?"Tasks":pending.Title;
            dial.Seconds=now.TimeOfDay.TotalSeconds%60;
            if(reduced)dial.InvalidateVisual();
        };
    }
    string TimerStatus()=>timer.Done?"Session complete":timer.Running?"In progress":timer.Active?"Paused":"Ready to start";
    void ToggleTimer() {timer.Toggle();MiniUpdate();updateBody?.Invoke();AnimationState();}
    static string Stamp(double seconds) {
        var t=TimeSpan.FromSeconds(seconds);
        return t.TotalHours>=1?t.ToString(@"h\:mm\:ss"):t.ToString(@"m\:ss");
    }
    async void Media(int direction,double? f=null) {
        if(!player.Available && !f.HasValue) {
            Desktop.MediaKey(direction);
            Toast(direction==0?"Play / pause key sent":direction>0?"Next track key sent":"Previous track key sent");
            return;
        }
        if(!await player.Command(direction,f))Toast("That player doesn't support this control");
        await player.Refresh();if(page==0)updateBody?.Invoke();
    }
    void FocusPage() {
        Box(body,245,24,1,203,Line,0);
        Put(body,new Ellipse { Width=188,Height=188,Stroke=B("#343438"),StrokeThickness=4 },46,30);
        var ring=Put(body,new Path {Stroke=B(Accent),StrokeThickness=4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round},0,0);
        var time=Label(body,"",48,87,35,White,true);Center(time,184);
        var state=Label(body,"",48,138,12,Muted,true);Center(state,184);
        var names=new[]{"Focus","Break","Stopwatch"};
        for(int i=0;i<3;i++) {
            int idx=i;bool on=(int)timer.Kind==i;
            Btn(body,names[i],names[i]+" mode",261+i*96,25,94,33,()=>{
                if(on)return;
                if(timer.Active&&!timer.Done) {Toast("Reset the timer to change modes");return;}
                timer.Change((FocusClock.Mode)idx,idx==0?settings.Minutes:5);Navigate(1,false);
            },on?Accent:"Transparent",on?"#101319":Muted,13,false);
        }
        if(timer.Kind==FocusClock.Mode.Stopwatch) {
            Label(body,"Stopwatch",267,79,18,White,true);Label(body,"Counts up until you pause",267,107,13,Muted);
        } else {
            void Adjust(int amount) {
                if(timer.Active&&!timer.Done){Toast("Reset the timer to change its length");return;}
                timer.Change(timer.Kind,Math.Max(1,Math.Min(120,timer.Minutes+amount)));
                if(timer.Kind==FocusClock.Mode.Focus) {settings.Minutes=timer.Minutes;Save();}
                Navigate(1,false);
            }
            Btn(body,"−5","Subtract 5 minutes",264,82,42,36,()=>Adjust(-5),Line,White,13,false);
            Btn(body,"−","Subtract 1 minute",310,82,32,36,()=>Adjust(-1),Line,White,15,false);
            var minutes=Label(body,timer.Minutes+" min",343,88,15,White,true);Center(minutes,88);
            Btn(body,"+","Add 1 minute",432,82,32,36,()=>Adjust(1),Line,White,15,false);
            Btn(body,"+5","Add 5 minutes",468,82,42,36,()=>Adjust(5),Line,White,13,false);
        }
        var start=Btn(body,"Start","Start",264,143,186,45,ToggleTimer,Accent,"#101319",15,false);
        Btn(body,"\uE72C","Reset timer",461,143,49,45,()=>{timer.Reset();updateBody();MiniUpdate();},Line,White,17);
        var count=Label(body,"",267,202,12,Muted);
        updateBody=()=>{
            time.Text=timer.Time;time.FontSize=timer.Time.Length>5?28:35;
            state.Text=TimerStatus();
            string label=timer.Running?"Pause":timer.Done?"Restart":timer.Active?"Resume":"Start";
            Caption(start,label,label);
            count.Text="Focus sessions this run  ·  "+timer.Completed;
            double f=timer.Kind==FocusClock.Mode.Stopwatch?timer.Progress:1-timer.Progress;
            double a=Math.Min(.99999,f)*Math.PI*2;
            ring.Data=new PathGeometry(new[]{new PathFigure(new Point(140,32),new PathSegment[]{
                new ArcSegment(new Point(140+92*Math.Sin(a),124-92*Math.Cos(a)),new Size(92,92),0,f>.5,SweepDirection.Clockwise,true)},false)});
        };
    }
}
}
