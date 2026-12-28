using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Orbit {
internal sealed class Arithmetic {
    readonly string input;
    int cursor;
    Arithmetic(string text) { input=text.Replace('\u00D7','*').Replace('\u00F7','/').Replace('\u2212','-'); }
    void Spaces() {while(cursor<input.Length && char.IsWhiteSpace(input[cursor]))cursor++;}
    bool Take(char c) {
        Spaces();
        if(cursor>=input.Length||input[cursor]!=c)return false;
        cursor++;return true;
    }
    decimal Sum() {
        decimal value=Product();
        while(true) {
            if(Take('+'))value+=Product();
            else if(Take('-'))value-=Product();
            else return value;
        }
    }
    decimal Product() {
        decimal value=Number();
        while(true) {
            if(Take('*'))value*=Number();
            else if(Take('/'))value/=Number();
            else return value;
        }
    }
    decimal Number() {
        bool minus=false;
        while(Take('+')||Take('-'))if(input[cursor-1]=='-')minus=!minus;
        decimal value;
        if(Take('(')) {
            value=Sum();if(!Take(')'))throw new FormatException();
        } else {
            Spaces();int start=cursor;
            while(cursor<input.Length&&(char.IsDigit(input[cursor])||input[cursor]=='.'))cursor++;
            if(start==cursor)throw new FormatException();
            value=decimal.Parse(input.Substring(start,cursor-start),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture);
        }
        if(Take('%'))value/=100;
        return minus?-value:value;
    }
    public static string Compute(string input) {
        if(string.IsNullOrWhiteSpace(input)||input.Length>120)throw new FormatException();
        var p=new Arithmetic(input);
        var result=p.Sum();p.Spaces();
        if(p.cursor!=input.Length)throw new FormatException();
        return result.ToString("0.############################",CultureInfo.InvariantCulture);
    }
}

internal partial class Island {
    string expression="",lastExpression="";
    void Calculator() {
        Label(body,"Calculator",12,9,21,White,true);
        var edit=Field(body,"Type an expression",12,54,265,42,expression);
        edit.MaxLength=120;edit.CaretIndex=expression.Length;
        var answer=Label(body,"",13,105,29,Accent,true,269);
        var history=Mono(body,lastExpression,14,154,12,Muted);history.Width=264;
        Btn(body,"Copy result","Copy answer",12,196,123,38,()=>{
            try {Copy(Arithmetic.Compute(expression));}catch {Toast("Finish the expression first");}
        },Card,White,13,false);
        Btn(body,"Clear","Clear expression",143,196,92,38,()=>edit.Clear(),Card,Muted,13,false);
        Box(body,293,12,1,223,Line,0);
        void Evaluate(bool enter) {
            expression=edit.Text;
            try {
                string value=Arithmetic.Compute(expression);
                answer.Text=value;answer.ToolTip=value;
                answer.FontSize=value.Length>19?14:value.Length>13?19:29;
                if(enter) {
                    lastExpression=history.Text=expression+" = "+value;
                    edit.Text=value;edit.CaretIndex=value.Length;Reveal(answer,0,5);
                }
            } catch(Exception ex) when(ex is FormatException||ex is DivideByZeroException||ex is OverflowException) {
                answer.ToolTip=null;answer.FontSize=17;
                answer.Text=ex is DivideByZeroException?"Can't divide by zero":ex is OverflowException?"Number too large":enter?"Check the expression":"";
            }
        }
        edit.TextChanged+=(s,e)=>Evaluate(false);
        edit.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Evaluate(true);e.Handled=true;}};
        Evaluate(false);
        string[] keys={"(",")","%","\u232B","7","8","9","\u00F7","4","5","6","\u00D7","1","2","3","\u2212","0",".","=","+"};
        for(int i=0;i<keys.Length;i++) {
            string key=keys[i];
            Btn(body,key,key=="\u232B"?"Backspace":key,313+(i%4)*71,10+i/4*46,64,40,()=>{
                if(key=="=")Evaluate(true);
                else if(key=="\u232B") {
                    if(edit.SelectionLength>0)edit.SelectedText="";
                    else if(edit.CaretIndex>0) {int p=edit.CaretIndex-1;edit.Text=edit.Text.Remove(p,1);edit.CaretIndex=p;}
                } else if(edit.Text.Length-edit.SelectionLength<120) {
                    int pos=edit.SelectionStart;edit.SelectedText=key;edit.CaretIndex=pos+1;
                }
                edit.Focus();
            },key=="="?Accent:i%4==3?Line:Card,key=="="?"#0F0F11":i%4==3||i<4?Accent:White,17,false);
        }
    }
}
}
