using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace MixerCore;

public sealed partial class MixerOptions
{
    public int StyleIndex = 0;
    internal static readonly string[] Styles = { "Ligne", "Velours", "Studio", "Classique" };
    internal static readonly string[] Palettes = { "Glacier", "Sauge", "Iris", "Ambre", "Graphite" };
    static readonly string[][] Colors = {
        new[]{"#171B22","#202630","#93CAFF","#F4F7FC","#566477","#1865A4"},
        new[]{"#131E1D","#1D2B28","#7BDEBE","#EFF8F4","#48645D","#116950"},
        new[]{"#1F1B2B","#2B263C","#C9B2FF","#F6F3FC","#665B7A","#6942AD"},
        new[]{"#211B19","#302722","#FBB987","#FCF6EF","#766255","#9D4610"},
        new[]{"#191A1B","#262729","#E2E4E7","#F5F5F5","#63666A","#41474E"}
    };
    public SolidColorBrush Panel()=>Ink(Colors[Tint][Light?3:0]);
    public SolidColorBrush Card()=>Ink(Light?"#FFFFFF":Colors[Tint][1]);
    public SolidColorBrush Accent()=>Ink(Colors[Tint][2]);
    internal SolidColorBrush Signal()=>Ink(Colors[Tint][Light?5:2]);
    internal SolidColorBrush Edge()=>Ink(Light?"#200F2030":"#20FFFFFF");
    internal SolidColorBrush Rail()=>Ink(Light?"#35162739":"#38E8F0FF");
    internal SolidColorBrush Muted()=>Ink(Light?Colors[Tint][4]:"#9BA4AF");
    internal System.Windows.Thickness Inset=>new(Compact?12:16,0,Compact?12:16,0);
    internal static string Short(string text){
        if(string.IsNullOrEmpty(text))return "Sortie";
        var i=text.IndexOf(" (",StringComparison.Ordinal);
        if(i<=0||!text.EndsWith(")"))return text;
        var prefix=text[..i];
        if(prefix.StartsWith("Voicemeeter",StringComparison.OrdinalIgnoreCase))return prefix;
        if(prefix=="Casque"||prefix=="Haut-parleurs"||prefix=="Microphone")return prefix+" · "+text[(i+2)..^1];
        return prefix;
    }
}

// Both the interactive fader and the style previews use this drawing code.
internal sealed class FaderArt
{
    readonly Brush rail,accent,dim,paper,text,soft;
    readonly Pen focus;
    readonly int style;
    readonly int grip,place;
    readonly double size;
    readonly bool hidden,symbol;
    bool Inline=>place==0 && grip==0 && !hidden;
    bool Raised=>!hidden && (place==2 || place==0&&!Inline);
    // Reserve only the grip width. Raised text slides inward at either end.
    double GripRadius=>grip switch{2=>1,3=>3,4=>8,_=>5};
    double BadgeRadius=>size>12?24:22;
    readonly bool always;
    double Pad=>Inline&&always?BadgeRadius:GripRadius;
    public double Left=>!hidden&&place==1?48:0;
    public double Right=>!hidden&&place==3?48:0;
    public double Start=>Left+Pad;
    public double Travel(double width)=>Math.Max(1,width-Start-Right-Pad);
    public double X(double w,int value)=>Start+Travel(w)*value/100;
    public int Value(double w,double x)=>(int)Math.Round((x-Start)*100/Travel(w));
    public double LabelX(double w,double x)=>hidden?x:place switch{1=>21,2=>w/2,3=>w-21,_=>x};
    public bool Hit(Point p,double w,double x,bool visible)=>
        Math.Abs(p.X-x)<=(Inline&&visible?Pad:8) ||
        (!hidden&&visible&&Math.Abs(p.X-LabelX(w,x))<23&&(!Raised||p.Y<14));
    readonly Typeface type;
    FormattedText label;
    int last=-1;
    double lastDpi;
    public FaderArt(MixerOptions c,int design){
        always=c.Always;style=design; grip=c.Grip;place=c.Placement;hidden=c.NoNumber;symbol=!c.NoSymbol;
        size=c.NumberSize switch{1=>10,2=>13,_=>style==2?12:11.5}; rail=c.Rail();dim=c.Muted(); paper=c.Panel();
        accent=style==3?c.Accent():c.Signal();
        text=style==3&&Inline?MixerOptions.Ink("#111E2C"):c.Text();
        soft=c.Signal().Clone();soft.Opacity=c.Light?.14:.21;soft.Freeze();
        type=new Typeface(style==2?"Consolas":"Segoe UI Semibold");
        focus=new Pen(c.Sub(),1);focus.Freeze();
    }
    public void Draw(DrawingContext dc,double width,double y,double x,int value,bool number,bool muted,bool focused,double dpi,bool hover=false){
        if(width<Math.Max(48,Left+Right+2*Pad+1))return;
        double total=width;
        number&=!hidden;
        var ink=muted?dim:accent;
        double tx=LabelX(width,x),ty=y,origin=Left;
        width-=Left+Right;
        if(Raised){y+=6;ty-=5;}
        double fill=value==0?0:value==100?width:x-origin;
        double h=style switch {1=>10,2=>7,3=>4,_=>2};
        if(style==2){
            int cells=Math.Max(8,(int)(width/6));
            double span=width/cells;
            for(int i=0;i<cells;i++)dc.DrawRectangle((i+.5)*span<=fill?ink:rail,null,new Rect(origin+i*span,y-h/2,span-2,h));
        }else{
            if(value<100)dc.DrawRoundedRectangle(rail,null,new Rect(origin,y-h/2,width,h),h/2,h/2);
            if(value>0)dc.DrawRoundedRectangle(ink,null,new Rect(origin,y-h/2,fill,h),h/2,h/2);
        }
        bool badge=Inline&&number;
        double r=badge?BadgeRadius:GripRadius;
        if(badge)x=tx=Math.Clamp(x,r,total-r);
        double ry=badge?10:grip switch{1=>5,4=>3,_=>Raised?5:7};
        var box=new Rect(x-r,y-ry,r*2,ry*2);
        double corners=!badge?grip==2?0:grip==3?1.5:10:style==2?3:10;
        if(badge&&style!=3){
            dc.DrawRoundedRectangle(paper,null,new Rect(x-r-2,y-ry,r*2+4,ry*2),corners,corners);
            if(style!=0||hover)dc.DrawRoundedRectangle(soft,null,box,corners,corners);
        }
        if(!badge||style==3)dc.DrawRoundedRectangle(ink,null,box,corners,corners);
        if(focused)dc.DrawRoundedRectangle(null,focus,box,corners,corners);
        if(!number)return;
        if(last!=value||lastDpi!=dpi){
            label=new FormattedText(value+(symbol?"%":""),CultureInfo.CurrentCulture,FlowDirection.LeftToRight,type,size,text,dpi);
            last=value;lastDpi=dpi;
        }
        dc.DrawText(label,new Point(Math.Clamp(tx-label.Width/2,0,total-label.Width),ty-label.Height/2-.5));
    }
}

internal sealed class StyleSample : FrameworkElement
{
    readonly FaderArt art;
    readonly bool always;
    public StyleSample(MixerOptions c,int i){
        Height=c.Compact?54:62;art=new(c,i);always=c.Always;
        MouseEnter+=(_,__)=>InvalidateVisual();MouseLeave+=(_,__)=>InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        foreach(int v in new[]{32,78})
            art.Draw(dc,ActualWidth,ActualHeight*(v==32?.25:.75),art.X(ActualWidth,v),v,always||IsMouseOver,false,false,dpi);
    }
}

