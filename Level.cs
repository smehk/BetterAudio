using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using MixerCore.UI.ViewModels;
using System.Windows.Automation;

namespace MixerCore;

internal sealed class Level : Grid {
    readonly IAppItemViewModel app;
    readonly DeviceViewModel device;
    readonly TextBox editor;
    readonly DispatcherTimer linger=new(){ Interval=TimeSpan.FromMilliseconds(1150) };
    readonly Brush peak;
    readonly FaderArt art;
    readonly MixerOptions prefs=MixerOptions.Current;
    bool show,drag;
    double start,offset;
    int pos; long tick,openedAt;
    bool Locked=>app?.IsVolumeLocked==true;
    bool Preview=>device==null;
    int Value=>Preview?pos:app?.Volume??device.Volume;
    double X=>art.X(ActualWidth,pos);
    readonly Action<int> demoChanged;
    public Level(DeviceViewModel d,IAppItemViewModel a,int demo=62,Action<int> onDemo=null){
        device=d;app=a;Height=26;MouseEnter+=(_,__)=>InvalidateVisual();MouseLeave+=(_,__)=>InvalidateVisual();Focusable=true;Cursor=Cursors.Hand;
        AutomationProperties.SetName(this,"Volume "+(a?.DisplayName??d?.DisplayName??"de démonstration"));
        art=new FaderArt(prefs,prefs.StyleIndex);peak=prefs.Signal();
        editor=new TextBox{Width=47,Height=24,MaxLength=3,FontSize=12,FontWeight=FontWeights.SemiBold,
            TextAlignment=TextAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center,
            HorizontalAlignment=HorizontalAlignment.Left,Visibility=Visibility.Collapsed};
        Children.Add(editor);
        editor.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(e.ClickCount==2||Environment.TickCount64-openedAt<System.Windows.Forms.SystemInformation.DoubleClickTime){
                e.Handled=true;Finish(false);Focus();Set(100);
            }
        };
        editor.KeyDown+=(_,e)=>{if(e.Key==Key.Enter||e.Key==Key.Escape){e.Handled=true;Finish(e.Key==Key.Enter);Focus();}};
        editor.LostKeyboardFocus+=(_,__)=>Finish(true);
        linger.Tick+=(_,__)=>{linger.Stop();show=false;InvalidateVisual();};
        if(Preview){demoChanged=onDemo;pos=demo;Unloaded+=(_,__)=>linger.Stop();return;}
        pos=Value;
        var src=(INotifyPropertyChanged)a??device;
        Loaded+=(_,__)=>{pos=Value;src.PropertyChanged+=Change;InvalidateVisual();};
        Unloaded+=(_,__)=>{src.PropertyChanged-=Change;linger.Stop();show=false;};
        IsVisibleChanged+=(_,__)=>{if(!IsVisible){drag=false;show=false;linger.Stop();Finish(false);}else{pos=Value;InvalidateVisual();}};
    }
    void Change(object sender,PropertyChangedEventArgs e){
        if(!IsVisible)return;
        if(e.PropertyName=="Volume"){pos=Value;Reveal();}
        else if(e.PropertyName=="IsMuted"||prefs.Meters&&e.PropertyName?.StartsWith("PeakValue")==true)InvalidateVisual();
    }
    void Reveal(){
        if(!prefs.Always){show=true;linger.Stop();linger.Start();}
        InvalidateVisual();
    }
    void Set(int v){
        if(Locked)return;
        pos=Math.Clamp(v,0,100);
        if(Preview){demoChanged?.Invoke(pos);Reveal();return;}
        if(app!=null)app.Volume=pos;else device.Volume=pos;
        if(App.Settings.UseVolumeTickSound && Environment.TickCount64-tick>80){tick=Environment.TickCount64;UI.Controls.TickSoundPlayer.Play(pos);}
        Reveal();
    }
    void Finish(bool apply){
        if(editor.Visibility!=Visibility.Visible)return;
        editor.Visibility=Visibility.Collapsed;
        if(apply&&int.TryParse(editor.Text,out int n))Set(n);
    }
    void Edit(){
        if(Locked)return;
        editor.Margin=new Thickness(Math.Clamp(art.LabelX(ActualWidth,X)-23,0,Math.Max(0,ActualWidth-47)),0,0,0);editor.Text=pos.ToString();
        openedAt=Environment.TickCount64;editor.Visibility=Visibility.Visible;editor.Focus();editor.SelectAll();
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);
        double y=ActualHeight/2;
        dc.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));
        art.Draw(dc,ActualWidth,y,X,pos,prefs.Always||show||drag,!Preview&&(app?.IsMuted??device.IsMuted),IsKeyboardFocused,VisualTreeHelper.GetDpi(this).PixelsPerDip,IsMouseOver);
        if(!Preview&&prefs.Meters){
            double m=Math.Max(app?.PeakValue1??device.PeakValue1,app?.PeakValue2??device.PeakValue2);
            if(m>0)dc.DrawRoundedRectangle(peak,null,new Rect(art.Left,y+11,Math.Max(0,ActualWidth-art.Left-art.Right)*Math.Min(m,1),1.5),1,1);
        }
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
        if(editor.IsVisible||Locked)return;
        e.Handled=true; Focus();
        if(e.ClickCount==2){Set(100);return;}
        start=e.GetPosition(this).X;offset=start-X;
        drag=!art.Hit(e.GetPosition(this),ActualWidth,X,prefs.Always||show);
        if(drag){offset=0;Set(art.Value(ActualWidth,start));}
        CaptureMouse();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(!IsMouseCaptured)return;
        var x=e.GetPosition(this).X;
        if(Math.Abs(x-start)>3)drag=true;
        if(drag){int n=art.Value(ActualWidth,x-offset);if(n!=pos)Set(n);}
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
        if(!IsMouseCaptured)return;
        ReleaseMouseCapture();e.Handled=true;
        if(!drag)Edit();drag=false;InvalidateVisual();
    }
    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e){
        if(Locked)return;
        Set(pos+Math.Sign(e.Delta)*(Keyboard.Modifiers.HasFlag(ModifierKeys.Control)?1:prefs.Step));e.Handled=true;
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(editor.IsVisible)return;
        if(e.Key==Key.Enter)Edit();
        else if(e.Key==Key.Right||e.Key==Key.Up)Set(pos+1);
        else if(e.Key==Key.Left||e.Key==Key.Down)Set(pos-1);
        else return;
        e.Handled=true;
    }
}


