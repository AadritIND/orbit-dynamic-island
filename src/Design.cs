using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Controls.Primitives;

namespace Orbit {
internal partial class Island : Window {
    void StyleScrollbars() {
        var style=(Style)System.Windows.Markup.XamlReader.Parse(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
  <Setter Property='Width' Value='9'/>
  <Setter Property='Template'>
    <Setter.Value>
      <ControlTemplate TargetType='ScrollBar'>
        <Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
          <Track.Thumb>
            <Thumb Cursor='Hand' MinHeight='18'>
              <Thumb.Template>
                <ControlTemplate TargetType='Thumb'>
                  <Border Background='#626266' CornerRadius='3' Margin='2,0'/>
                </ControlTemplate>
              </Thumb.Template>
            </Thumb>
          </Track.Thumb>
        </Track>
      </ControlTemplate>
    </Setter.Value>
  </Setter>
</Style>");
        Resources.Add(typeof(ScrollBar),style);
    }
    const string White="#F9F8F4", Muted="#A8A8AD", Dim="#909095", Card="#18181B", Line="#2B2B2E";
    static readonly string[] Colorset={"#FF814C","#76E9DE","#B2A2FF","#E5F276"};
    string Accent => Colorset[settings.Accent];
    static readonly Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
    static SolidColorBrush B(string s) {
        if(!brushes.TryGetValue(s,out var brush)) {
            brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
            brush.Freeze(); brushes[s]=brush;
        }
        return brush;
    }
    static T Put<T>(Canvas c,T el,double x,double y) where T:UIElement {
        c.Children.Add(el); Canvas.SetLeft(el,x); Canvas.SetTop(el,y); return el;
    }
    static Canvas Area(Canvas parent,double x,double y,double w,double h) =>
        Put(parent,new Canvas { Width=w,Height=h },x,y);
    static Border Box(Canvas c,double x,double y,double w,double h,string fill,double r=16,string border=null) =>
        Put(c,new Border { Width=w,Height=h,Background=B(fill),CornerRadius=new CornerRadius(r),
            BorderThickness=new Thickness(border==null?0:1),BorderBrush=border==null?null:B(border) },x,y);
    static TextBlock Label(Canvas c,string value,double x,double y,double size,string color=White,bool bold=false,double width=0) {
        var t=new TextBlock { Text=value, FontSize=size, Foreground=B(color),FontFamily=new FontFamily("Segoe UI"),
            FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal, TextTrimming=TextTrimming.CharacterEllipsis };
        if(width>0)t.Width=width;
        return Put(c,t,x,y);
    }
    static TextBlock Glyph(Canvas c,string glyph,double x,double y,double size,string color=White) {
        var t=Label(c,glyph,x,y,size,color);
        t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
        return t;
    }
    static void Center(TextBlock t,double width) { t.Width=width;t.TextAlignment=TextAlignment.Center; }
    void Animate(Animatable obj,DependencyProperty p,double to,double ms,double delay=0,bool spring=false) {
        var a=Motion(to,ms,delay,spring); obj.BeginAnimation(p,a);
    }
    DoubleAnimation Motion(double to,double ms,double delay=0,bool spring=false) {
        return new DoubleAnimation(to,TimeSpan.FromMilliseconds(reduced?0:ms)) {
            BeginTime=TimeSpan.FromMilliseconds(reduced?0:delay),
            EasingFunction=spring?(IEasingFunction)new BackEase {Amplitude=.61,EasingMode=EasingMode.EaseOut}:
                new CubicEase { EasingMode=EasingMode.EaseOut }
        };
    }
    void Reveal(UIElement el,double delay=0,double offset=13) {
        var move=new TranslateTransform(0,offset);
        el.RenderTransform=move;
        Animate(move,TranslateTransform.YProperty,0,420,delay,true);
        el.BeginAnimation(OpacityProperty,null);
        el.Opacity=0;
        el.BeginAnimation(OpacityProperty,Motion(1,260,delay));
    }
    static readonly Dictionary<double,ControlTemplate> looks=new Dictionary<double,ControlTemplate>();
    static ControlTemplate ButtonLook(double h) {
        if(looks.TryGetValue(h,out var existing))return existing;
        var b=new FrameworkElementFactory(typeof(Border));
        b.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        b.SetValue(Border.CornerRadiusProperty,new CornerRadius(Math.Min(12,h/2)));
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        b.AppendChild(presenter);
        return looks[h]=new ControlTemplate(typeof(Button)) { VisualTree=b };
    }
    Button Btn(Canvas parent,string value,string tip,double x,double y,double w,double h,Action run,
        string fill="Transparent",string color=White,double font=16,bool icon=true) {
        var scale=new ScaleTransform();
        var t=new TextBlock { Text=value,FontSize=font,Foreground=B(color),
            FontFamily=new FontFamily(icon?"Segoe Fluent Icons, Segoe MDL2 Assets":"Segoe UI"),
            FontWeight=icon?FontWeights.Normal:FontWeights.SemiBold };
        var button=Put(parent,new Button { Template=ButtonLook(h),Width=w,Height=h,Content=t,Background=B(fill),
            ToolTip=tip,Cursor=Cursors.Hand,RenderTransform=scale,RenderTransformOrigin=new Point(.5,.5) },x,y);
        AutomationProperties.SetName(button,tip);
        ToolTipService.SetInitialShowDelay(button,380);
        void Zoom(double v,int ms) {
            Animate(scale,ScaleTransform.ScaleXProperty,v,ms,0,v>1);
            Animate(scale,ScaleTransform.ScaleYProperty,v,ms,0,v>1);
        }
        button.MouseEnter+=(s,e)=>{button.Background=B(fill=="Transparent"?"#252529":fill==Accent?"#FFFFFF":fill==White?"#D8E1E8":"#38383C");Zoom(1.055,190);};
        button.MouseLeave+=(s,e)=>{button.Background=B(fill);Zoom(1,160);};
        button.PreviewMouseLeftButtonDown+=(s,e)=>Zoom(.89,80);
        button.PreviewMouseLeftButtonUp+=(s,e)=>Zoom(button.IsMouseOver?1.055:1,210);
        button.Click+=(s,e)=>run();
        return button;
    }
    static void Caption(Button button,string value,string tip=null) {
        ((TextBlock)button.Content).Text=value;
        if(tip!=null) { button.ToolTip=tip;AutomationProperties.SetName(button,tip); }
    }
    Action<double> Bar(Canvas c,double x,double y,double w,string name,Action<double> click,string color) {
        var host=Area(c,x,y,w,22);host.Background=Brushes.Transparent;host.Cursor=Cursors.Hand;
        Box(host,0,9,w,4,"#373A43",2);
        var fill=Box(host,0,9,0,4,color,2);
        var dot=Box(host,0,6,10,10,White,6);dot.Opacity=0;
        host.MouseEnter+=(s,e)=>dot.BeginAnimation(OpacityProperty,Motion(1,120));
        host.MouseLeave+=(s,e)=>dot.BeginAnimation(OpacityProperty,Motion(0,120));
        void Apply(MouseEventArgs e) => click(Math.Max(0,Math.Min(1,e.GetPosition(host).X/w)));
        host.MouseLeftButtonDown+=(s,e)=>{host.CaptureMouse();Apply(e);e.Handled=true;};
        host.MouseMove+=(s,e)=>{if(host.IsMouseCaptured && e.LeftButton==MouseButtonState.Pressed && name=="Volume") Apply(e);};
        host.MouseLeftButtonUp+=(s,e)=>host.ReleaseMouseCapture();
        return v=>{ v=Math.Max(0,Math.Min(1,v)); fill.Width=v*w; Canvas.SetLeft(dot,v*w-5); host.ToolTip=name+"  "+Math.Round(v*100)+"%"; };
    }
}

}
