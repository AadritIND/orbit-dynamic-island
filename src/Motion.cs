using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls;

namespace Orbit {
// A single pair stays attached to the left edge through every stage of the morph.
internal sealed class Eyes : FrameworkElement {
    public double GazeX { get; private set; }
    public double GazeY { get; private set; }
    public double Lid { get; private set; }=1;
    public double OtherLid { get; private set; }=1;
    public Brush Glint=Brushes.Orange;
    double stretch=1,speedX,speedY;
    long blinkAt=3200,winkAt=-1000,last;
    readonly Random random=new Random();
    public Eyes() { Width=44;Height=32;Cursor=Cursors.Hand; }
    public void Wink(long now) { winkAt=now;blinkAt=now+3400; }
    public void Follow(double dx,double dy,long now,bool quiet) {
        // Normalize in logical pixels, with a soft centre for small pointer movements.
        double distance=Math.Sqrt(dx*dx+dy*dy);
        double length=Math.Sqrt(48*48+distance*distance);
        double tx=dx/length,ty=dy/length;
        double dt=Math.Max(.004,Math.Min(.04,(now-last)/1000.0));last=now;
        double x=GazeX,y=GazeY;
        void Spring(ref double value,ref double speed,double target) {
            if(quiet) { value=target;speed=0;return; }
            double diff=value-target,k=34,decay=Math.Exp(-k*dt);
            double velocity=speed+k*diff;
            value=target+(diff+velocity*dt)*decay;
            speed=(speed-velocity*k*dt)*decay;
        }
        Spring(ref x,ref speedX,tx); Spring(ref y,ref speedY,ty);
        double tall=quiet?1:1+.12*Math.Exp(-distance/66)+.025*Math.Sin(now*.0024);
        if(now>blinkAt+175)blinkAt=now+random.Next(2300,5800);
        double Blink(long start,double duration) {
            double t=(now-start)/duration;
            return t<0||t>1?1:1-.93*Math.Pow(Math.Sin(Math.PI*t),1.4);
        }
        double lid=quiet?1:Blink(blinkAt,162);
        double right=quiet?1:Math.Min(lid,Blink(winkAt,345));
        if(Math.Abs(x-GazeX)+Math.Abs(y-GazeY)<.002 && Math.Abs(tall-stretch)<.006 &&
            Math.Abs(lid-Lid)+Math.Abs(right-OtherLid)<.002) return;
        GazeX=x;GazeY=y;Lid=lid;OtherLid=right;stretch=tall;
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc) {
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,44,32));
        for(int i=0;i<2;i++) {
            double lid=i==0?Lid:OtherLid;
            var center=new Point(12.6+18.8*i+GazeX*1.3,16+GazeY*.75);
            dc.PushTransform(new ScaleTransform(1+(1-lid)*.11,stretch*lid,center.X,center.Y));
            dc.DrawEllipse(Brushes.White,null,center,8.15,11.6);
            if(lid>.22) {
                var pupil=new Point(center.X+GazeX*3.5,center.Y+GazeY*5.0);
                dc.DrawEllipse(Brushes.Black,null,pupil,4.25,6);
                dc.DrawEllipse(Glint,null,new Point(pupil.X+1.15,pupil.Y-2.4),1.55,1.65);
                dc.DrawEllipse(Brushes.White,null,new Point(pupil.X-1.2,pupil.Y-3.25),.78,.78);
            }
            dc.Pop();
        }
    }
}

// The clock face is drawn in polar coordinates. No bitmaps or animation assets.
internal sealed class Eclipse : FrameworkElement {
    const double tau=Math.PI*2;
    readonly DrawingGroup ticks=new DrawingGroup();
    readonly Pen[] filaments=new Pen[32];
    readonly Pen hair,bright;
    readonly Brush light,core,halo;
    public double Phase,DX,DY,Seconds;
    static Pen Ink(Color color,double opacity,double width) {
        var pen=new Pen(new SolidColorBrush(color){Opacity=opacity},width);
        pen.Freeze();return pen;
    }
    static Point Polar(double a,double r)=>new Point(132+Math.Sin(a)*r,124-Math.Cos(a)*r);
    public Eclipse(Color color) {
        Width=264;Height=248;
        var warm=Color.FromRgb((byte)(color.R*.34+255*.66),(byte)(color.G*.34+245*.66),(byte)(color.B*.34+225*.66));
        light=new SolidColorBrush(color);
        bright=Ink(warm,.98,1.25);hair=Ink(color,.32,.75);
        var outer=new RadialGradientBrush();
        outer.GradientStops.Add(new GradientStop(Colors.Transparent,0));
        outer.GradientStops.Add(new GradientStop(Color.FromArgb(22,color.R,color.G,color.B),.54));
        outer.GradientStops.Add(new GradientStop(Color.FromArgb(83,color.R,color.G,color.B),.72));
        outer.GradientStops.Add(new GradientStop(Color.FromArgb(0,color.R,color.G,color.B),1));
        outer.Freeze();halo=outer;
        core=new RadialGradientBrush(Color.FromRgb(13,13,15),Color.FromRgb(22,21,21));
        for(int i=0;i<filaments.Length;i++) {
            double k=i/31d;
            var gradient=new LinearGradientBrush(new GradientStopCollection{
                new GradientStop(color,0),new GradientStop(warm,.19),new GradientStop(color,.38),
                new GradientStop(Color.FromArgb(55,color.R,color.G,color.B),.58),
                new GradientStop(color,.79),new GradientStop(warm,1)},32);
            gradient.Opacity=.28+.62*Math.Pow(Math.Cos(k*Math.PI),8);
            filaments[i]=new Pen(gradient,i==0||i==31?1.2:.78);filaments[i].Freeze();
        }
        using(var d=ticks.Open()) {
            var dim=Ink(Colors.White,.23,.75);
            var major=Ink(Colors.White,.65,1.2);
            for(int j=0;j<120;j++) {
                double a=j*tau/120;
                d.DrawLine(j%10==0?major:dim,Polar(a,j%10==0?110:114),Polar(a,117));
            }
            for(int j=0;j<60;j++)d.DrawEllipse(j%5==0?light:dim.Brush,null,Polar(j*tau/60,73),.8,.8);
        }
        ticks.Freeze();
    }
    protected override void OnRender(DrawingContext dc) {
        double t=Phase;
        var centre=new Point(132,124);
        dc.DrawEllipse(halo,null,centre,125,125);
        dc.DrawEllipse(core,hair,centre,73,73);
        dc.DrawDrawing(ticks);
        dc.PushTransform(new TranslateTransform(DX*2,DY*2));
        for(int j=0;j<filaments.Length;j++) {
            double f=j/31.0;
            var g=new StreamGeometry();
            using(var p=g.Open()) {
                for(int i=0;i<160;i++) {
                    double a=i*tau/160;
                    double r=82+15*f+5.2*Math.Sin(a*3+t+f*4.5)+
                        3.4*Math.Sin(a*5-t*.73+f*3)+1.75*Math.Cos(a*9+t*.52+f*2);
                    var v=Polar(a,r);
                    if(i==0)p.BeginFigure(v,false,true);else p.LineTo(v,true,true);
                }
            }
            g.Freeze();dc.DrawGeometry(null,filaments[j],g);
        }
        dc.Pop();
        double angle=tau*Seconds/60.0;
        dc.DrawLine(bright,Polar(angle,107),Polar(angle,119));
        dc.DrawEllipse(light,bright,Polar(angle,114),3.0,3.0);
        for(int i=0;i<3;i++) {
            double a=t*(.44+i*.14)+tau*i/3;
            dc.DrawEllipse(light,null,Polar(a,105),1.55,1.55);
        }
    }
}

internal partial class Island {
    readonly Eyes eyes=new Eyes();
    void MoveEyes(double x,double y) {
        if(stage.Visibility!=Visibility.Visible)return;
        eyes.Follow(x-Canvas.GetLeft(eyes)-22,y-Canvas.GetTop(eyes)-16,Now,reduced);
    }
    void SlidePage(int direction) {
        var move=new TranslateTransform(direction*24,0);
        body.RenderTransform=move;
        Animate(move,TranslateTransform.XProperty,0,355,0,true);
        body.BeginAnimation(OpacityProperty,null);body.Opacity=.04;
        body.BeginAnimation(OpacityProperty,Motion(1,205));
    }
    static TextBlock Mono(Canvas c,string s,double x,double y,double size,string color) {
        var text=Label(c,s,x,y,size,color);
        text.FontFamily=new FontFamily("Cascadia Mono, Consolas");return text;
    }
}
}
