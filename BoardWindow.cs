using MixerCore.UI.Helpers;
using MixerCore.UI.ViewModels;
using MixerCore.UI.Controls;
using MixerCore.Interop.Helpers;
using MixerCore.Interop;
using MixerCore.Extensions;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows.Threading;

namespace MixerCore;

public sealed class BoardWindow : Window {
    readonly FlyoutViewModel vm;
    readonly DeviceCollectionViewModel model=((App)Application.Current).CollectionViewModel;
    readonly List<DeviceViewModel> watched=new();
    readonly Dictionary<string,double> scroll=new();
    MixerOptions opt=>MixerOptions.Current;
    bool queued,dirty=true,menu,dragging;
    ScrollViewer deck;
    record Entry(DeviceViewModel Device,IAppItemViewModel App,string Key);
    public BoardWindow(FlyoutViewModel view){
        vm=view;Title="Better Audio";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;SnapsToDevicePixels=true;
        SourceInitialized+=(_,__)=>{this.ApplyExtendedWindowStyle(User32.WS_EX_TOOLWINDOW);this.EnableRoundedCornersIfApplicable();};
        vm.StateChanged+=(_,__)=>Transition();
        Deactivated+=(_,e)=>{if(!menu&&!dragging)vm.OnDeactivated(this,e);};
        Closing+=(_,e)=>{if(!App.IsShuttingDown){e.Cancel=true;vm.DismissOutside();}};
        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)vm.DismissOutside();};
        model.AllDevices.CollectionChanged+=DeviceList;
        model.DefaultChanged+=(_,__)=>Refresh();
        MixerOptions.Changed+=Refresh;
        UI.Themes.Manager.Current.ThemeChanged+=Refresh;
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=(_,__)=>Dispatcher.BeginInvoke(new Action(Refresh));
        Watch();
    }
    public void Initialize(){
        new WindowInteropHelper(this).EnsureHandle();
        vm.ChangeState(FlyoutViewState.Hidden);
        RenderBoard();
    }
    void Watch(){
        foreach(var d in watched)d.Apps.CollectionChanged-=AppsChanged;
        watched.Clear();
        foreach(var d in model.AllDevices){watched.Add(d);d.Apps.CollectionChanged+=AppsChanged;}
    }
    void DeviceList(object s,NotifyCollectionChangedEventArgs e){Watch();Refresh();}
    void AppsChanged(object s,NotifyCollectionChangedEventArgs e)=>Refresh();
    void Refresh(){
        dirty=true;
        if(queued)return;
        queued=true;
        Dispatcher.InvokeAsync(()=>{queued=false;if(!dragging&&!menu&&dirty)RenderBoard();},DispatcherPriority.Background);
    }
    void Transition(){
        if(vm.State==FlyoutViewState.Opening){
            if(dirty)RenderBoard();
            Place(); Topmost=true; Show(); Activate(); Place();
            Dispatcher.InvokeAsync(()=>{if(vm.State==FlyoutViewState.Opening)vm.ChangeState(FlyoutViewState.Open);});
        }else if(vm.State==FlyoutViewState.Closing_Stage1){
            Hide(); Topmost=false;
            Dispatcher.InvokeAsync(()=>{if(vm.State==FlyoutViewState.Closing_Stage1)vm.ChangeState(FlyoutViewState.Hidden);});
        }
    }
    void Place(){
        var work=SystemParameters.WorkArea;
        Left=work.Right-Width-10;Top=work.Bottom-Height-10;
        var scale=VisualTreeHelper.GetDpi(this);
        vm.UpdateWindowPos(Top*scale.DpiScaleY,Left*scale.DpiScaleX,Height*scale.DpiScaleY,Width*scale.DpiScaleX);
    }
    TextBlock Txt(string t,double size,bool bold=false)=>new(){Text=t,FontSize=size,Foreground=opt.Text(),
        TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center};
    void RenderBoard(){
        dirty=false;opt.Sync(model);
        Background=opt.Panel();
        var ids=opt.Selected.ToList();
        var active=model.AllDevices.ToDictionary(x=>x.Id);
        if(!ids.Any(active.ContainsKey)&&model.Default!=null&&!ids.Contains(model.Default.Id))ids.Add(model.Default.Id);
        if(ids.Count==0&&active.Count>0)ids.Add(active.Keys.First());
        var work=SystemParameters.WorkArea;
        bool inline=opt.StyleIndex==0||opt.StyleIndex==2;
        double unit=inline?(opt.Compact?37:46):(opt.Compact?51:62);
        double header=opt.Compact?60:68;
        double width=Math.Min(inline?(opt.Compact?326:364):(opt.Compact?292:330),Math.Floor((work.Width-24)/Math.Max(1,Math.Min(2,ids.Count))));
        double maxHeight=Math.Max(65,Math.Min(700,work.Height-136));
        var columns=new StackPanel{Orientation=Orientation.Horizontal};
        double tallest=1;
        foreach(string id in ids){
            var p=opt.Devices[id];
            active.TryGetValue(id,out var d);
            var col=new DockPanel{Width=width,LastChildFill=true};
            var head=new Border{Padding=opt.Inset,Height=header,Background=opt.StyleIndex==0?opt.Panel():opt.Card(),BorderBrush=opt.Edge(),BorderThickness=new Thickness(0,0,0,1)};
            head.Child=d!=null?Row(d,null,null):Txt(p.Label+"  ·  Déconnecté",13,true);
            head.ContextMenu=Menu(d,null,null);
            DockPanel.SetDock(head,Dock.Top);col.Children.Add(head);
            var rows=new StackPanel{Margin=new Thickness(opt.Inset.Left,6,opt.Inset.Right,6)};
            if(d!=null){
                var apps=Entries(d);
                foreach(var entry in apps){
                    var view=Row(d,entry.App,entry.Key);view.Height=unit;
                    view.ContextMenu=Menu(d,entry.App,entry.Key);
                    Attach(view,entry);rows.Children.Add(view);
                }
                if(apps.Count==0)rows.Children.Add(Txt("  Aucune application",12));
                tallest=Math.Max(tallest,apps.Count);
                DropTarget(col,new Entry(d,null,null));
            }else rows.Children.Add(Txt("  En attente de reconnexion",12));
            var list=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Background=Brushes.Transparent};
            double restore=scroll.GetValueOrDefault(id);
            list.ScrollChanged+=(_,__)=>scroll[id]=list.VerticalOffset;
            if(restore>0)list.Loaded+=(_,__)=>list.ScrollToVerticalOffset(restore);
            col.Children.Add(list);
            columns.Children.Add(new Border{Child=col,BorderBrush=opt.Edge(),
                BorderThickness=new Thickness(columns.Children.Count==0?0:1,0,0,0)});
        }
        if(ids.Count==0){
            var msg=Txt("   Aucune sortie audio connectée",14);msg.ContextMenu=Menu(null,null,null);columns.Children.Add(msg);
        }
        var x=deck?.HorizontalOffset??0;
        deck=new ScrollViewer{Content=columns,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        Width=Math.Min(work.Width-24,Math.Max(1,ids.Count)*(width+1));
        Height=header+12+Math.Min(maxHeight,tallest*unit)+(ids.Count*(width+1)>Width?20:0);
        Content=deck;if(x>0)deck.ScrollToHorizontalOffset(x);
        if(IsVisible)Place();
    }
    List<Entry> Entries(DeviceViewModel d){
        var p=opt.Devices[d.Id];
        var live=d.Apps.Select(a=>new Entry(d,a,MixerOptions.Key(a))).Where(e=>!string.IsNullOrEmpty(e.Key)).ToList();
        if(opt.Ghosts)foreach(var k in p.Pins.Keys)if(!live.Any(a=>a.Key==k))live.Add(new(d,null,k));
        return live.Where(e=>!p.Hidden.ContainsKey(e.Key)).OrderByDescending(e=>p.Pins.ContainsKey(e.Key))
            .ThenBy(e=>p.Order.IndexOf(e.Key) is int n&&n>=0?n:int.MaxValue).ToList();
    }
    Grid Row(DeviceViewModel d,IAppItemViewModel a,string key){
        var p=opt.Devices[d.Id];bool master=key==null,ghost=!master&&a==null;
        var grid=new Grid{Background=Brushes.Transparent,Margin=new Thickness(2,0,2,0)};
        bool inline=!master&&(opt.StyleIndex==0||opt.StyleIndex==2);
        grid.ColumnDefinitions.Add(new(){Width=new GridLength(32)});
        grid.ColumnDefinitions.Add(inline?new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)}:new ColumnDefinition());
        if(inline)grid.ColumnDefinitions.Add(new(){Width=new GridLength(3,GridUnitType.Star)});
        var name=master?p.Label:ghost?p.Pins[key]:a.DisplayName;
        string full=master?d.DisplayName:name;
        if(master&&string.IsNullOrWhiteSpace(p.Alias))name=MixerOptions.Short(name);
        if(!master&&name!=null&&name.Contains(" ("))name=name.Split(" (")[0];
        var text=Txt(name,master?14:12.5,master);text.ToolTip=full;
        if(!master&&p.Pins.ContainsKey(key)){text.FontWeight=FontWeights.SemiBold;text.ToolTip=name+" · Épinglée";}
        var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(stack,1);
        stack.Children.Add(text);
        if(inline){
            text.Margin=new Thickness(0,0,9,0);
            FrameworkElement control=ghost?Txt("Inactive",11):new Level(d,a);
            Grid.SetColumn(control,2);grid.Children.Add(control);if(ghost)grid.Opacity=.53;
        }else if(ghost){stack.Children.Add(Txt("Inactive",11));grid.Opacity=.53;}
        else stack.Children.Add(new Level(d,a));
        grid.Children.Add(stack);
        var icon=new Grid{Width=28,Height=30,HorizontalAlignment=HorizontalAlignment.Left,Background=Brushes.Transparent};
        if(a!=null){
            var image=new ImageEx{Width=18,Height=18,SourceEx=a};
            if(opt.Light)image.Effect=new System.Windows.Media.Effects.DropShadowEffect{
                BlurRadius=2,ShadowDepth=0,Color=Colors.Black,Opacity=.85
            };
            icon.Children.Add(image);
        }
        else{
            var symbol=Txt(master?"\uE767":"\uE840",master?19:15);
            symbol.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");symbol.HorizontalAlignment=HorizontalAlignment.Center;if(master)symbol.Foreground=opt.Signal();
            icon.Children.Add(symbol);
        }
        if(!ghost){
            var muted=Txt("\uE74F",16,true);muted.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            muted.Background=master&&opt.StyleIndex!=0?opt.Card():opt.Panel();muted.TextAlignment=TextAlignment.Center;
            muted.SetBinding(VisibilityProperty,new Binding("IsMuted"){Source=(object)a??d,Converter=new BooleanToVisibilityConverter()});
            icon.Children.Add(muted);icon.ToolTip="Couper ou rétablir le son";icon.Cursor=Cursors.Hand;
            icon.MouseLeftButtonUp+=(_,e)=>{if(!dragging){if(master)d.IsMuted=!d.IsMuted;else a.IsMuted=!a.IsMuted;}e.Handled=true;};
        }
        grid.Children.Add(icon);return grid;
    }
    ContextMenu Menu(DeviceViewModel d,IAppItemViewModel app,string key){
        var m=new ContextMenu();
        m.Opened+=(_,__)=>menu=true;
        m.Closed+=(_,__)=>{menu=false;if(dirty)Refresh();};
        void Add(string label,Action act){var item=new MenuItem{Header=label};item.Click+=(_,__)=>act();m.Items.Add(item);}
        if(key!=null){
            var p=opt.Devices[d.Id];bool pinned=p.Pins.ContainsKey(key);
            Add(pinned?"Désépingler":"Épingler en haut",()=>{if(pinned)p.Pins.Remove(key);else p.Pins[key]=app.DisplayName;opt.Save();});
            Add("Masquer",()=>{p.Hidden[key]=app?.DisplayName??p.Pins[key];opt.Save();});
            if(app?.IsMovable==true){
                var sub=new MenuItem{Header="Déplacer vers"};
                foreach(var dest in model.AllDevices.Where(x=>x!=d)){
                    var item=new MenuItem{Header=opt.Devices[dest.Id].Label};
                    item.Click+=(_,__)=>Move(new(d,app,key),new(dest,null,null),false);
                    sub.Items.Add(item);
                }
                if(sub.Items.Count>0)m.Items.Add(sub);
            }
            if(app!=null&&!app.IsVolumeLocked)Add("Rétablir à 100 %",()=>app.Volume=100);
            m.Items.Add(new Separator());
        }
        Add("Paramètres",()=>{vm.DismissOutside();((App)Application.Current).ShowPreferences();});
        return m;
    }
    Entry source;
    void Attach(Grid row,Entry entry){
        Point? origin=null;
        row.MouseLeftButtonDown+=(_,e)=>{origin=e.GetPosition(row);Mouse.Capture(row,CaptureMode.SubTree);};
        row.AddHandler(Mouse.MouseUpEvent,new MouseButtonEventHandler((_,e)=>{
            if(e.ChangedButton==MouseButton.Left){origin=null;if(Mouse.Captured==row)Mouse.Capture(null);}
        }),true);
        row.MouseLeave+=(_,__)=>{if(Mouse.LeftButton==MouseButtonState.Released)origin=null;};
        row.MouseMove+=(_,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed){origin=null;return;}
            if(dragging||origin==null||(e.GetPosition(row)-origin.Value).Length<6)return;
            origin=null;if(Mouse.Captured==row)Mouse.Capture(null);dragging=true;source=entry;row.Opacity=.45;
            try{DragDrop.DoDragDrop(row,new DataObject("BetterAudio.Row","move"),DragDropEffects.Move);}
            finally{source=null;dragging=false;row.Opacity=1;Refresh();}
        };
        DropTarget(row,entry);
    }
    void DropTarget(Panel row,Entry target){
        row.AllowDrop=true;
        var normal=row.Background; var highlight=MixerOptions.Ink("#33549AE0");
        row.DragOver+=(_,e)=>{
            if(source==null)return;
            e.Handled=true;
            bool ok=source.Device==target.Device||source.App?.IsMovable==true;
            e.Effects=ok?DragDropEffects.Move:DragDropEffects.None;
            if(ok)row.Background=highlight;
            var pt=e.GetPosition(deck);
            if(pt.X<24)deck.LineLeft();else if(pt.X>deck.ActualWidth-24)deck.LineRight();
            var parent=VisualTreeHelper.GetParent(row);
            while(parent!=null&&parent is not ScrollViewer)parent=VisualTreeHelper.GetParent(parent);
            if(parent is ScrollViewer list&&list!=deck){double y=e.GetPosition(list).Y;if(y<16)list.LineUp();else if(y>list.ActualHeight-16)list.LineDown();}
        };
        row.DragLeave+=(_,__)=>row.Background=normal;
        row.Drop+=(_,e)=>{row.Background=normal;if(source==null)return;e.Handled=true;Move(source,target,e.GetPosition(row).Y>row.ActualHeight/2);};
    }
    void Move(Entry src,Entry to,bool below){
        if(src==to)return;
        var p=opt.Devices[to.Device.Id];
        var order=Entries(to.Device).Select(x=>x.Key).Concat(p.Order).Distinct().Where(x=>x!=src.Key).ToList();
        int n=order.IndexOf(to.Key);order.Insert(n<0?order.Count:n+(below?1:0),src.Key);
        if(src.Device!=to.Device){
            if(src.App?.IsMovable!=true||!src.Device.Apps.Contains(src.App))return;
            try{
                var item=src.App;
                int pid=item.ProcessId;
                var audio=(DataModel.WindowsAudio.IAudioDeviceManagerWindowsAudio)((App)Application.Current).AudioDeviceManager;
                model.MoveAppToDevice(item,to.Device);
                if(pid>0 && !string.Equals(audio.GetDefaultEndPoint(pid),to.Device.Id,StringComparison.OrdinalIgnoreCase)){
                    MessageBox.Show("Windows n’a pas confirmé le changement. Vérifie la sortie dans le mélangeur Windows, puis relance l’application si nécessaire.","Better Audio");
                    return;
                }
            }
            catch(Exception e){MessageBox.Show(e.Message,"Better Audio");return;}
            p.Hidden.Remove(src.Key);
            var old=opt.Devices[src.Device.Id];
            if(old.Pins.Remove(src.Key,out string name))p.Pins[src.Key]=name;
            old.Order.Remove(src.Key);
        }
        p.Order=order;opt.Save();
    }
}


