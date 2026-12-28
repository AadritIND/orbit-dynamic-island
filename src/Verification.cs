using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Linq;

namespace Orbit {
internal partial class Island {
    // Exercise the actual window without saving preferences or modifying the user's audio.
    async Task Verify() {
        try {
            Directory.CreateDirectory("checks");
            void Check(bool condition,string issue) { if(!condition)throw new Exception(issue); }
            void Click(string title) {
                var button=body.Children.OfType<Button>().Single(b=>(string)b.ToolTip==title);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            void Snapshot(string name) {
                stage.UpdateLayout();
                var bmp=new RenderTargetBitmap(1336,824,192,192,PixelFormats.Pbgra32);
                bmp.Render(stage);
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
                using(var output=File.Create("checks/"+name+".png"))encoder.Save(output);
            }
            var log="Display "+monitor.Bounds+"  Scale "+scale+Environment.NewLine;
            log+="Audio available: "+Audio.Update()+Environment.NewLine;
            network=await Task.Run(Desktop.Network);
            await player.Refresh();
            log+="Media session present: "+player.Available+Environment.NewLine;
            if(player.LastFailure!=null) log+="Using media keys: "+player.LastFailure.GetType().Name+Environment.NewLine;
            await Task.Delay(350);
            for(int i=0;i<14;i++) {MoveEyes(50,320);await Task.Delay(16);}
            Check(eyes.GazeX<-.3&&eyes.GazeY>.3,"Left tracking failed");
            Snapshot("idle");
            for(int i=0;i<15;i++) {MoveEyes(620,110);await Task.Delay(16);}
            Check(eyes.GazeX>.6,"Right tracking failed");
            eyes.Wink(Now);await Task.Delay(172);MoveEyes(620,110);
            Check(eyes.OtherLid<.4 && eyes.Lid>.9,"Wink failed");
            await Task.Delay(210);MoveEyes(620,110);
            lastLevel=-3;ReadVolume();await Task.Delay(300);
            Check(hudUntil>Now,"Volume update didn't trigger feedback");
            hudUntil=0;MiniUpdate();
            Hover(270,1,1920);
            Check(!expanded,"Unexpected edge activation");
            Hover(0,1,1920);
            Check(!expanded,"Hover delay missing");
            await Task.Delay(150);
            Hover(0,1,1920);
            await Task.Delay(650);
            Check(expanded && Math.Abs(frame.Width-W)<1,"Panel did not expand");
            MoveEyes(365,180);DrawMotion();Snapshot("home");
            for(int i=1;i<=9;i++) {
                Navigate(i);
                await Task.Delay(520);
                Snapshot("page"+i);
                if(i==1) {
                    ToggleTimer();Check(timer.Running,"Cannot start timer");
                    ToggleTimer();Check(!timer.Running&&timer.Active,"Cannot pause timer");
                    timer.Reset();Check(!timer.Active&&timer.Time=="25:00","Cannot reset timer");
                    timer.Change(FocusClock.Mode.Stopwatch,5);timer.Toggle();await Task.Delay(1040);
                    Check(timer.Time!="00:00","Stopwatch not counting");
                    timer.Change(FocusClock.Mode.Focus,25);
                }
                if(i==6) {
                    selectedDate=new DateTime(2028,2,29);AddTask("Test leap day",selectedDate);
                    Check(items.Count==1&&items[0].Day==selectedDate,"Date binding failed");Snapshot("agenda");
                    var serializer=new System.Xml.Serialization.XmlSerializer(items.GetType());
                    using(var stream=new MemoryStream()) {
                        serializer.Serialize(stream,items);stream.Position=0;
                        var reloaded=(System.Collections.Generic.List<Todo>)serializer.Deserialize(stream);
                        Check(reloaded.Single().Day==selectedDate && reloaded[0].Title=="Test leap day","Task round trip");
                    }
                    Click("Next month");Check(selectedDate.Month==3,"Month change failed");
                    Click("Go to today");Check(selectedDate==DateTime.Today,"Return to today failed");
                }
                if(i==7) {
                    Check(!watching,"Capture enabled on launch");
                    for(int j=0;j<23;j++)StoreClip("Sample "+j);
                    StoreClip("Sample 7");
                    Check(clips.Count==20&&clips[0]=="Sample 7"&&!StoreClip(" "),"Clip history");
                    Navigate(7,false);Snapshot("clips");
                }
                if(i==9) {
                    Click("7");Click("\u00D7");Click("6");Click("=");
                    Check(expression=="42","Calculator keypad");
                    Click("Clear expression");Check(expression=="","Clear result");
                    Check(Arithmetic.Compute("-(2 + 3)*4 / 2")=="-10" && Arithmetic.Compute("20% * 500")=="100","Math evaluation");
                    Check(Arithmetic.Compute("0.1+0.2")=="0.3","Decimal arithmetic");
                    try {Arithmetic.Compute("1/0");throw new Exception("Divide by zero accepted");}catch(DivideByZeroException){}
                    try {Arithmetic.Compute("10!");throw new Exception("Unsupported input");}catch(FormatException){}
                }
                if(i==2) {
                    AddFiles(new[]{"example.txt","sample.pdf","EXAMPLE.txt"});
                    Check(shelf.Count==2,"File deduplication");Snapshot("files");
                }
                if(i==3) {noteBox.Text="Test note";FlushNote();Check(!noteDirty && noteText=="Test note","Note update");}
            }
            Navigate(0,false);
            Hover(480,520,1920);await Task.Delay(360);Hover(480,520,1920);
            await Task.Delay(380);
            Check(!expanded && Math.Abs(frame.Width-Small)<1,"Panel did not collapse. Open="+expanded+", width="+frame.Width+", away="+left);
            Hover(480,520,1920);settings.AutoHide=true;settings.WideEdge=true;
            Hover(620,0,1920);await Task.Delay(150);Hover(620,0,1920);
            Check(expanded,"Hidden full edge failed");
            ClosePanel();await Task.Delay(350);
            settings.QuietMotion=true;OpenPanel(true);
            await Task.Delay(80);
            Check(pinned && Math.Abs(frame.Width-W)<1,"Reduced motion or pin failed");
            ClosePanel();
            File.WriteAllText("checks/report.txt",log+"PASS");
            Application.Current.Shutdown(0);
        } catch(Exception ex) {
            File.WriteAllText("verification-error.txt",ex.ToString());
            Application.Current.Shutdown(1);
        }
    }
}
}
