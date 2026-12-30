using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Windows.Input;
using Forms=System.Windows.Forms;

namespace Orbit {
internal partial class Island : Window {
    const double W=636,H=386,CX=334,Small=192;
    readonly Preferences settings;
    readonly FocusClock timer;
    readonly Player player=new Player();
    readonly Canvas stage=new Canvas { Width=668,Height=412 };
    readonly RectangleGeometry mask=new RectangleGeometry();
    Canvas panel,mini,header,body,footer;
    Border frame,notice;
    TextBlock message,smallText,smallMark;
    readonly Border[] levels=new Border[7];
    readonly Stopwatch elapsed=Stopwatch.StartNew();
    readonly DispatcherTimer poll=new DispatcherTimer(),second=new DispatcherTimer(),motion=new DispatcherTimer();
    Forms.NotifyIcon tray;
    Forms.Screen monitor;
    IntPtr handle;
    bool expanded,pinned,isFull,blocked,dragging,registered,closing;
    readonly bool testing;
    bool reduced=>settings.QuietMotion || !SystemParameters.ClientAreaAnimation;
    int page;
    long entered,left,holdUntil,lastFull,tipUntil,lastClick;
    double scale=1;
    string network="Network";
    Eclipse dial;
    Action updateBody,updateFooter;
    readonly string[] pages={"Home","Focus","Files","Notes","System","Settings","Calendar","Clipboard","Tasks","Calculator"};
    readonly int[] dockOrder={0,6,8,1,7,2,3,9,4};
    long Now=>elapsed.ElapsedMilliseconds;
    [STAThread] static int Main(string[] args) {
        bool test=args.Contains("--verify");
        using(var instance=new Mutex(true,"Local\\OrbitIsland_13F45"+(test?"_test":""),out var first)) {
            if(!first)return 0;
            try {
                var app=new Application();
                var island=new Island(test);
                return app.Run(island);
            } catch(Exception ex) {
                if(test)File.WriteAllText("verification-error.txt",ex.ToString());
                else MessageBox.Show(ex.Message,"Orbit",MessageBoxButton.OK,MessageBoxImage.Warning);
                return 1;
            }
        }
    }
    public Island(bool test) {
        testing=test;
        settings=testing?new Preferences():Preferences.Load();
        timer=new FocusClock(settings.Minutes);
        if(!testing)LoadTasks();
        Title="Orbit • Dynamic Island";Width=668;Height=412;
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ShowInTaskbar=false;ShowActivated=false;Topmost=true;ResizeMode=ResizeMode.NoResize;
        StyleScrollbars();Content=stage;
        frame=Box(stage,0,8,W,H,"#0B0C10",32,"#424245");
        frame.Background=new LinearGradientBrush(B("#111113").Color,B("#09090A").Color,90);
        panel=Area(stage,16,8,W,H);panel.Clip=mask;
        header=Area(panel,0,0,W,64);
        body=Area(panel,16,62,604,248);
        footer=Area(panel,0,318,W,68);
        notice=Box(panel,148,267,340,42,"#30343D",22,"#46505C");
        message=new TextBlock { FontSize=13,Foreground=B(White),FontWeight=FontWeights.SemiBold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis };
        notice.Child=message;notice.Visibility=Visibility.Collapsed;
        mini=Area(stage,CX-Small/2,8,Small,40);
        Put(stage,eyes,0,0);
        eyes.ToolTip="Click for a wink";
        eyes.MouseLeftButtonDown+=(s,e)=>{ if(!reduced)eyes.Wink(Now);e.Handled=true; };
        BuildMini();
        Navigate(0,false);
        Morph(0);
        SourceInitialized+=(s,e)=>{
            handle=new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).AddHook(Hook);
            if(!testing) registered=Desktop.RegisterHotKey(handle,33,0x4003,0x20);
            Position();
        };
        Loaded+=async (s,e)=>{
            Position();
            if(testing) { await Verify();return; }
            Tray();
            var auto=new DispatcherTimer { Interval=TimeSpan.FromSeconds(8) };
            auto.Tick+=async (a,b)=>{ auto.Stop();await AutoUpdateCheck(); };
            auto.Start();
            Desktop.Cpu();
            poll.Interval=TimeSpan.FromMilliseconds(16);poll.Tick+=(a,b)=>Poll();poll.Start();
            second.Interval=TimeSpan.FromSeconds(1);second.Tick+=async (a,b)=>await Refresh();second.Start();
            motion.Interval=TimeSpan.FromMilliseconds(33);motion.Tick+=(a,b)=>DrawMotion();
            await Refresh();
        };
        Closed+=(s,e)=>{
            closing=true;SetHistory(false);poll.Stop();second.Stop();motion.Stop();saveDelay.Stop();FlushNote();
            if(registered)Desktop.UnregisterHotKey(handle,33);
            if(tray!=null) { tray.Visible=false;tray.ContextMenuStrip.Dispose();tray.Icon.Dispose();tray.Dispose(); }
        };
        PreviewKeyDown+=(s,e)=>{
            if(e.Key==Key.Escape) { ClosePanel();e.Handled=true; }
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key>=Key.D1 && e.Key<=Key.D9) {
                Navigate(dockOrder[e.Key-Key.D1]);e.Handled=true;
            }
        };
        PreviewMouseLeftButtonDown+=(s,e)=>{if(!expanded) {
            if(eyes.IsMouseOver&&!reduced)eyes.Wink(Now);
            OpenPanel();e.Handled=true;
        }};
        MouseRightButtonUp+=(s,e)=>{
            if(e.OriginalSource is System.Windows.Controls.Primitives.TextBoxBase || Keyboard.FocusedElement is TextBox)return;
            if(!expanded)OpenPanel();Navigate(5);
        };
        PreviewMouseWheel+=(s,e)=>{
            if(!expanded || e.GetPosition(panel).Y<58) {
                if(Audio.Update()) Volume(Audio.Level+Math.Sign(e.Delta)*.025);
                e.Handled=true;
            }
        };
        AllowDrop=true;
        DragOver+=(s,e)=>{
            if(!e.Data.GetDataPresent(DataFormats.FileDrop)) { e.Effects=DragDropEffects.None;return; }
            e.Effects=e.AllowedEffects&DragDropEffects.Copy;
            if(!expanded)OpenPanel();
            if(page!=2)Navigate(2);
            holdUntil=Now+600;e.Handled=true;
        };
        Drop+=(s,e)=>{
            if(e.Data.GetData(DataFormats.FileDrop) is string[] files) {
                AddFiles(files);holdUntil=Now+1400;e.Effects=DragDropEffects.Copy;e.Handled=true;
            }
        };
    }
    IntPtr Hook(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled) {
        if(msg==0x031D && watching)QueueClip();
        if(msg==0x0312 && w.ToInt32()==33) {
            if(expanded)ClosePanel();else { OpenPanel(true);Activate(); }
            handled=true;
        }
        if(msg==0x007e || msg==0x02e0)Dispatcher.BeginInvoke(new Action(Position),DispatcherPriority.Background);
        return IntPtr.Zero;
    }
    void Position() {
        monitor=Forms.Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==settings.Display)??Forms.Screen.PrimaryScreen;
        var b=monitor.Bounds;
        var dpi=Desktop.GetDpiForWindow(handle)/96.0;
        scale=Math.Min(dpi,Math.Min(b.Width/668.0,b.Height/412.0));
        stage.RenderTransform=new ScaleTransform(scale/dpi,scale/dpi);
        stage.HorizontalAlignment=HorizontalAlignment.Left;stage.VerticalAlignment=VerticalAlignment.Top;
        Desktop.SetWindowPos(handle,new IntPtr(-1),b.Left+(b.Width-(int)Math.Round(668*scale))/2,b.Top,
            (int)Math.Round(668*scale),(int)Math.Round(412*scale),0x0010);
    }
    void Tray() {
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("Open Orbit"+(registered?"   Ctrl+Alt+Space":""),null,(s,e)=>{OpenPanel(true);Activate();});
        menu.Items.Add("Settings",null,(s,e)=>{OpenPanel(true);Navigate(5);});
        menu.Items.Add("Check for updates…",null,(s,e)=>{OpenPanel(true);Navigate(5);var _=CheckForUpdates(true);});
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit Orbit",null,(s,e)=>Close());
        tray=new Forms.NotifyIcon { Text="Orbit  •  Hover at the top centre",Visible=true,
            Icon=System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath),ContextMenuStrip=menu };
        tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left) { if(expanded) ClosePanel();else OpenPanel(true); }};
    }
    static readonly DependencyProperty OpenAmountProperty=DependencyProperty.Register("OpenAmount",typeof(double),typeof(Island),
        new PropertyMetadata(0d,(d,e)=>((Island)d).Morph((double)e.NewValue)));
    void Morph(double amount) {
        double v=Math.Min(1,Math.Max(0,amount));
        double bounce=Math.Max(0,amount-1);
        double w=Small+(W-Small)*(1-Math.Pow(1-v,1.45))+bounce*88;
        double h=40+(H-40)*v+bounce*101;
        double radius=20+8*v;
        Canvas.SetLeft(eyes,CX-w/2+10+11*v);Canvas.SetTop(eyes,12+11*v);
        frame.Width=w;frame.Height=h;frame.CornerRadius=new CornerRadius(radius);
        Canvas.SetLeft(frame,CX-w/2);
        mask.Rect=new Rect((W-w)/2,0,w,h);mask.RadiusX=mask.RadiusY=radius;
        mini.Opacity=Math.Max(0,1-v*3);
        panel.Opacity=Math.Max(0,(v-.22)/.78);
        panel.IsHitTestVisible=expanded&&v>.85;
        mini.IsHitTestVisible=!expanded;
        if(v==0)panel.Visibility=Visibility.Hidden;else panel.Visibility=Visibility.Visible;
    }
    void OpenPanel(bool pin=false) {
        if(pin) { pinned=true;BuildHeader(); }
        if(expanded)return;
        if(page==7 || page==3)Navigate(0,false);
        expanded=true;blocked=false;left=0;holdUntil=Now+430;
        stage.Visibility=Visibility.Visible;
        Desktop.SetWindowPos(handle,new IntPtr(-1),0,0,0,0,0x0013);
        BeginAnimation(OpenAmountProperty,Motion(1,480,0,true));
        Reveal(header,30,-8);Reveal(body,75,21);Reveal(footer,140,15);
        if(page==0)HomeEntrance();
        updateBody?.Invoke();updateFooter?.Invoke();AnimationState();
    }
    void ClosePanel() {
        if(!expanded)return;
        FlushNote();Keyboard.ClearFocus();
        expanded=false;pinned=false;blocked=true;entered=0;left=0;holdUntil=0;
        notice.Visibility=Visibility.Collapsed;
        BuildHeader();
        BeginAnimation(OpenAmountProperty,Motion(0,255));
        AnimationState();
    }
    void Poll() {
        if(!Desktop.GetCursorPos(out var p))return;
        var b=monitor.Bounds;
        double x=Math.Abs(p.X-b.Left-b.Width/2)/scale, y=(p.Y-b.Top)/scale;
        if(Now-lastFull>=450) {
            lastFull=Now;isFull=settings.HideInFullscreen && Desktop.Fullscreen(handle,b);
        }
        if(!expanded && Now-audioCheck>=350) {
            audioCheck=Now;
            if(Audio.Update())ReadVolume();
        }
        MoveEyes(CX+(p.X-b.Left-b.Width/2)/scale,y);
        Hover(x,y,b.Width/scale);
    }
    void Hover(double x,double y,double screenWidth) {
        if(!expanded) {
            bool hide=(settings.AutoHide&&Now>=hudUntil)||isFull;
            if((double)GetValue(OpenAmountProperty)==0) stage.Visibility=hide?Visibility.Hidden:Visibility.Visible;
            bool over=y>=0 && ((y<=6 && x<=(settings.WideEdge?screenWidth*.5:126)) || (!hide && x<=Small/2+2 && y<=50));
            if(!over) { entered=0;blocked=false; }
            else if(!blocked) {
                if(entered==0)entered=Now;
                if(Now-entered>=(isFull?Math.Max(400,settings.OpenDelay):settings.OpenDelay)) OpenPanel();
            }
        } else {
            if(Now>tipUntil && notice.Visibility==Visibility.Visible)notice.Visibility=Visibility.Collapsed;
            bool down=!testing&&(Desktop.GetAsyncKeyState(1)&0x8000)!=0;
            if(down) lastClick=Now;
            bool inside=(x<=W/2+9 && y>=0 && y<=H+18) || (settings.WideEdge && y>=0 && y<=6);
            if(pinned || dragging || inside || Now<holdUntil || Now-lastClick<100 || (body.IsKeyboardFocusWithin && Keyboard.FocusedElement is TextBox && IsActive))left=0;
            else if(left==0)left=Now;
            else if(Now-left>320)ClosePanel();
        }
    }
    Border volumeMeter,volumeBase;
    TextBlock speaker;
    long audioCheck,hudUntil;
    int lastLevel=-2;
    void ReadVolume() {
        int level=Audio.Muted?-1:(int)Math.Round(Audio.Level*100);
        if(level!=lastLevel && lastLevel!=-2 && !expanded && !isFull) {
            hudUntil=Now+1450;
            volumeMeter.BeginAnimation(WidthProperty,Motion(Math.Max(0,level)*.48,180));
            MiniUpdate();
        }
        lastLevel=level;
    }
    void BuildMini() {
        mini.Children.Clear();
        eyes.Glint=B(Accent);eyes.InvalidateVisual();
        smallText=Label(mini,"",55,9,14,White,true,94);
        Box(mini,54,13,1,14,"#343436",0);
        for(int i=0;i<7;i++)levels[i]=Box(mini,151+i*3.7,16,2.2,8,Accent,2);
        smallMark=Glyph(mini,"\uE916",154,12,16,Accent);
        speaker=Glyph(mini,"\uE767",62,12,16,White);
        volumeBase=Box(mini,86,18,48,4,Line,2);
        volumeMeter=Box(mini,86,18,0,4,Accent,2);
        MiniUpdate();
    }
    string Clock=>DateTime.Now.ToString(settings.Clock24?"HH:mm":"h:mm tt",System.Globalization.CultureInfo.InvariantCulture);
    void MiniUpdate() {
        bool focus=timer.Active,hud=Now<hudUntil,track=!focus&&!hud&&player.Playing;
        var show=hud?Visibility.Visible:Visibility.Hidden;
        volumeBase.Visibility=volumeMeter.Visibility=speaker.Visibility=show;
        speaker.Text=Audio.Muted||Audio.Level==0?"\uE74F":"\uE767";
        string text=hud?(Audio.Muted?"Muted":Math.Round(Audio.Level*100)+"%"):
            focus?(timer.Done?"Finished":timer.Time):track&&!string.IsNullOrWhiteSpace(player.Title)?player.Title:Clock;
        if(text!=smallText.Text) {
            smallText.Text=text;smallText.FontSize=track||hud?12:14;
            Canvas.SetTop(smallText,track||hud?11:10);
            Canvas.SetLeft(smallText,hud?135:57);Center(smallText,hud?52:91);
            if(!focus&&!expanded && IsLoaded)Reveal(smallText,0,4);
        }
        smallMark.Visibility=focus&&!hud?Visibility.Visible:Visibility.Hidden;
        foreach(var line in levels)line.Visibility=focus||hud?Visibility.Hidden:Visibility.Visible;
        DrawMotion();
    }
    void AnimationState() {
        if(!reduced && ((expanded && dial!=null) || (!expanded && !timer.Active && player.Playing && !settings.AutoHide && !isFull)))motion.Start();else motion.Stop();
    }
    void DrawMotion() {
        double t=reduced?0:Now/1000.0;
        if(expanded && dial!=null) { dial.Phase=t*.94;dial.DX=eyes.GazeX;dial.DY=eyes.GazeY;dial.Seconds=DateTime.Now.TimeOfDay.TotalSeconds%60;dial.InvalidateVisual(); }
        if(!expanded)for(int i=0;i<7;i++) {
            double h=player.Playing?4+14*Math.Pow(Math.Sin(t*5+i*2.3),2):new[]{5,10,15,8,13,9,5}[i];
            levels[i].Height=h;Canvas.SetTop(levels[i],20-h/2);
        }
    }
    long netTime=-5000;
    async Task Refresh() {
        if(timer.Tick()) {
            System.Media.SystemSounds.Asterisk.Play();
            string done=timer.Kind+" complete";
            if(expanded)Toast(done);else tray?.ShowBalloonTip(4000,"Orbit",done,Forms.ToolTipIcon.Info);
        }
        MiniUpdate();if(expanded)updateBody?.Invoke();
        if(expanded)updateFooter?.Invoke();
        if(Now-netTime>5000 && expanded) {netTime=Now;network=await Task.Run(Desktop.Network);}
        await player.Refresh();
        if(closing)return;
        MiniUpdate();AnimationState();
        if(expanded&&page==0)updateBody?.Invoke();
    }
    void Toast(string text) {
        tipUntil=Now+2000;message.Text=text;notice.Visibility=Visibility.Visible;Reveal(notice,0,6);
    }
    void Save() { if(!testing&&!settings.Save())Toast("Could not save preferences"); }
    void Launch(string path,string args="") {
        try { Process.Start(new ProcessStartInfo(path,args){UseShellExecute=true});if(!pinned)ClosePanel(); }
        catch { Toast("Windows couldn't open that shortcut"); }
    }
}
}
