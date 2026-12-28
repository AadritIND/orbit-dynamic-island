using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Serialization;

namespace Orbit {
public class Todo {
    public DateTime Day;
    public string Title;
    public bool Done;
}

internal partial class Island {
    DateTime selectedDate=DateTime.Today;
    List<Todo> items=new List<Todo>();
    int taskFilter;
    string draft="";
    bool taskReadFailed;
    void LoadTasks() {
        string path=Preferences.PathFor("tasks.xml");
        if(!File.Exists(path))return;
        try {
            using(var f=File.OpenRead(path))items=(List<Todo>)new XmlSerializer(typeof(List<Todo>)).Deserialize(f);
        } catch { taskReadFailed=true; }
    }
    void SaveTasks() {
        if(testing)return;
        if(!taskReadFailed) {
            try {
                using(var stream=new MemoryStream()) {
                    new XmlSerializer(typeof(List<Todo>)).Serialize(stream,items);
                    if(Preferences.Write("tasks.xml",System.Text.Encoding.UTF8.GetString(stream.ToArray()).TrimStart('\uFEFF')))return;
                }
            }catch { }
        }
        Toast("Couldn't save tasks. Changes are in memory.");
    }
    TextBox Field(Canvas parent,string prompt,double x,double y,double w,double h,string value) {
        var backing=Box(parent,x,y,w,h,Card,10,Line);
        var edit=Put(parent,new TextBox{Text=value,MaxLength=200,FontSize=14,FontFamily=new FontFamily("Segoe UI"),
            VerticalContentAlignment=VerticalAlignment.Center,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            Foreground=B(White),CaretBrush=B(Accent),SelectionBrush=B(Accent),Width=w-20,Height=h},x+10,y);
        AutomationProperties.SetName(edit,prompt);
        var hint=Label(parent,prompt,x+12,y+(h-20)/2,14,Dim,false,w-21);
        hint.IsHitTestVisible=false;
        void Changed()=>hint.Visibility=edit.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        edit.TextChanged+=(s,e)=>Changed();Changed();
        edit.GotKeyboardFocus+=(s,e)=>backing.BorderBrush=B(Accent);
        edit.LostKeyboardFocus+=(s,e)=>backing.BorderBrush=B(Line);
        return edit;
    }
    void Calendar() {
        var first=new DateTime(selectedDate.Year,selectedDate.Month,1);
        var today=DateTime.Today;
        Label(body,first.ToString("MMMM yyyy",CultureInfo.InvariantCulture),10,9,20,White,true,179);
        void Step(int amount) {
            if(first.Year==1&&first.Month==1&&amount<0 || first.Year==9999&&first.Month==12&&amount>0)return;
            var next=first.AddMonths(amount);
            selectedDate=next.AddDays(Math.Min(selectedDate.Day,DateTime.DaysInMonth(next.Year,next.Month))-1);
            Navigate(6);
        }
        Btn(body,"\uE76B","Previous month",186,7,29,31,()=>Step(-1),Card,White,12);
        Btn(body,"Today","Go to today",219,7,55,31,()=>{selectedDate=today;Navigate(6);},Card,White,12,false);
        Btn(body,"\uE76C","Next month",278,7,29,31,()=>Step(1),Card,White,12);
        var labels=new[]{"Mo","Tu","We","Th","Fr","Sa","Su"};
        for(int i=0;i<7;i++)Center(Mono(body,labels[i],11+43*i,51,12,Dim),33);
        for(int day=1;day<=DateTime.DaysInMonth(first.Year,first.Month);day++) {
            int index=((int)first.DayOfWeek+6)%7+day-1;
            int x=11+43*(index%7),y=71+29*(index/7);
            DateTime d=first.AddDays(day-1);
            bool active=d==selectedDate;
            Btn(body,day.ToString(),d.ToLongDateString(),x,y,33,27,()=>{selectedDate=d;Navigate(6,false);},
                active?Accent:"Transparent",active?"#100D0B":d==today?Accent:index%7>=5?Muted:White,13,false);
            if(items.Any(a=>!a.Done && a.Day==d))Box(body,x+15,y+22,3,3,active?"#191919":Accent,2).IsHitTestVisible=false;
        }
        Box(body,320,12,1,227,Line,0);
        Label(body,selectedDate.ToString("ddd, d MMM",CultureInfo.InvariantCulture),339,10,19,White,true);
        Btn(body,"\uE8A7","All tasks",555,8,36,32,()=>{taskFilter=1;Navigate(8);},"Transparent",Muted,15);
        TaskList(338,50,254,139,items.Where(a=>a.Day==selectedDate),"No tasks for this day");
        TaskEntry(338,201,254,selectedDate);
    }
    void AddTask(string value,DateTime day) {
        var title=value.Trim();
        if(title.Length==0) {Toast("Enter a task first");return;}
        items.Insert(0,new Todo {Day=day.Date,Title=title});draft="";
        SaveTasks();
        if(page==8 && taskFilter==2)taskFilter=0;
        Navigate(page,false);
    }
    void TaskEntry(int x,int y,int width,DateTime day) {
        var edit=Field(body,"Add a task",x,y,width-46,38,draft);
        edit.TextChanged+=(s,e)=>draft=edit.Text;
        Btn(body,"\uE710","Add for "+day.ToLongDateString(),x+width-39,y,39,38,()=>AddTask(edit.Text,day),Accent,"#110F0D",15);
        edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){AddTask(edit.Text,day);e.Handled=true;}};
    }
    void TaskList(int x,int y,int width,int height,IEnumerable<Todo> chosen,string empty) {
        if(!chosen.Any()) {
            var label=Label(body,empty,x,y+height/2-10,14,Muted);Center(label,width);return;
        }
        var rows=new StackPanel();
        var scroll=Put(body,new ScrollViewer {Content=rows,Width=width,Height=height,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},x,y);
        foreach(var item in chosen.OrderBy(a=>a.Done).ThenBy(a=>a.Day)) {
            var row=new Canvas {Height=44};
            rows.Children.Add(row);
            Btn(row,item.Done?"\uE73E":"\uECCA",item.Done?"Reopen":"Complete",0,6,30,31,()=>{
                item.Done=!item.Done;SaveTasks();Navigate(page,false);
            },"Transparent",item.Done?Accent:Muted,16);
            var text=Label(row,item.Title,36,11,14,item.Done?Muted:White,false,width-(page==6?92:230));
            text.ToolTip=item.Title;
            if(item.Done)text.TextDecorations=TextDecorations.Strikethrough;
            if(page==8)Btn(row,item.Day.ToString("d MMM yyyy",CultureInfo.InvariantCulture),"View date",width-186,7,112,29,
                ()=>{selectedDate=item.Day;Navigate(6);},"Transparent",item.Day<DateTime.Today&&!item.Done?Accent:Muted,12,false);
            Btn(row,"\uE711","Remove task",width-51,7,30,30,()=>{items.Remove(item);SaveTasks();Navigate(page,false);},"Transparent",Muted,12);
            Box(row,0,43,width-22,1,Line,0);
        }
    }
    void Tasks() {
        Label(body,"Tasks",12,8,21,White,true);
        string[] filters={"Due","All","Done"};
        for(int i=0;i<3;i++) {
            int k=i;
            Btn(body,filters[i],i==0?"Today and overdue":filters[i],386+i*69,7,65,32,
                ()=>{taskFilter=k;Navigate(8,false);},i==taskFilter?Line:"Transparent",i==taskFilter?Accent:Muted,13,false);
        }
        var list=items.Where(a=>taskFilter==0?!a.Done&&a.Day<=DateTime.Today:taskFilter==1||a.Done);
        TaskList(11,48,582,137,list,taskFilter==0?"You're all caught up for today":taskFilter==1?"Add a task below or pick a date in Calendar":"No completed tasks yet");
        TaskEntry(11,201,433,DateTime.Today);
        Btn(body,"Pick a date","Add a task to another day",454,201,136,38,
            ()=>{selectedDate=DateTime.Today;Navigate(6);},Card,White,13,false);
    }
}
}
