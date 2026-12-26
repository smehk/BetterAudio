using MixerCore.UI.ViewModels;
using MixerCore.Interop.Helpers;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Linq;
using System.Collections.Specialized;
using System.Collections.Generic;
using Keys=System.Windows.Forms.Keys;

namespace MixerCore;

internal sealed class PreferencesWindow:Window {
    static readonly string[] Titles={"Général","Périphériques","Applications","Apparence","Raccourcis"};
    static readonly string[] Symbols={"\uE713","\uE767","\uE71D","\uE790","\uE765"};
    static readonly string[] Hints={"Démarrage, consommation et sauvegardes","Choisis les sorties et leur ordre de gauche à droite.","Gère tes favoris et les applications masquées par sortie.","Les changements s’appliquent immédiatement au mélangeur.","Personnalise le clavier et la souris."};
    readonly DeviceCollectionViewModel model=((App)Application.Current).CollectionViewModel;
    MixerOptions cfg=>MixerOptions.Current;
    AppSettings settings=>App.Settings;
    int page, demoVolume=62; bool sliders;
    StackPanel content;
    ScrollViewer viewer;
    bool pending;
    readonly ControlTemplate btn=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
            <Border CornerRadius="5" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}">
              <Grid><ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center"/></Grid>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value="0.75"/></Trigger>
              <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.38"/></Trigger>
            </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
    void Caption(){int value=cfg.Light?0:1;var hwnd=new System.Windows.Interop.WindowInteropHelper(this).Handle;if(hwnd!=IntPtr.Zero)DwmSetWindowAttribute(hwnd,20,ref value,4);}
    public PreferencesWindow(){
        SourceInitialized+=(_,__)=>Caption();
        Title="Better Audio  ·  Paramètres";Width=910;Height=650;MinWidth=760;MinHeight=460;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
        model.AllDevices.CollectionChanged+=Reconnected;
        ReleaseUpdates.Changed+=OnUpdate;
        Closed+=(_,__)=>{model.AllDevices.CollectionChanged-=Reconnected;ReleaseUpdates.Changed-=OnUpdate;};
        Draw();
    }
    void OnUpdate(){if(page==0)Redraw();}
    void Reconnected(object s,NotifyCollectionChangedEventArgs e){if(page==1||page==2)Redraw();}
    void Redraw(){
        if(pending)return;pending=true;
        Dispatcher.InvokeAsync(()=>{pending=false;if(!IsVisible)return;double offset=viewer.VerticalOffset;Draw();viewer.ScrollToVerticalOffset(offset);});
    }
    TextBlock Text(string value,double size=14,bool bold=false,bool subtle=false)=>new(){Text=value,FontSize=size,
        TextWrapping=TextWrapping.Wrap,Foreground=subtle?cfg.Sub():cfg.Text(),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center};
    Button Btn(string label,Action fn,bool active=false){
        var b=new Button{Style=null,Template=btn,Content=label,FontSize=13,MinHeight=32,Padding=new Thickness(10,5,10,5),
            FontWeight=active?FontWeights.SemiBold:FontWeights.Normal,Cursor=Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Center,
            Foreground=active?cfg.Signal():cfg.Sub(),Background=active?cfg.Edge():Brushes.Transparent};
        b.Click+=(_,__)=>fn();return b;
    }
    void Draw(){
        Caption();cfg.Sync(model);Background=cfg.Panel();Foreground=cfg.Text();
        var root=new DockPanel();
        var side=new DockPanel{Width=193,Background=cfg.Panel()};
        var brand=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(21,24,10,25)};
        brand.Children.Add(new Image{Source=new BitmapImage(new Uri("pack://application:,,,/Assets/icon.png")),Width=23,Height=23,Margin=new Thickness(0,0,11,0)});
        brand.Children.Add(Text("Better Audio",16,true));DockPanel.SetDock(brand,Dock.Top);side.Children.Add(brand);
        var tabs=new StackPanel{Margin=new Thickness(11,0,11,0)};
        for(int i=0;i<Titles.Length;i++){
            int idx=i;var button=Btn("",()=>{page=idx;Draw();});
            button.Margin=new Thickness(0,2,0,2);button.Height=39;button.HorizontalContentAlignment=HorizontalAlignment.Left;
            button.Background=page==i?cfg.Edge():Brushes.Transparent;
            var items=new StackPanel{Orientation=Orientation.Horizontal};
            var glyph=Text(Symbols[i],16);glyph.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
            glyph.Width=27;glyph.Foreground=page==i&&!cfg.Light?cfg.Accent():cfg.Sub();items.Children.Add(glyph);
            items.Children.Add(Text(Titles[i],13,page==i));button.Content=items;
            System.Windows.Automation.AutomationProperties.SetName(button,Titles[i]);tabs.Children.Add(button);
        }
        side.Children.Add(tabs);DockPanel.SetDock(side,Dock.Left);root.Children.Add(side);root.Children.Add(new Border{Width=1,Background=cfg.Edge()});
        content=new StackPanel{Margin=new Thickness(32,25,32,35),MaxWidth=800};
        viewer=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(viewer);Content=root;
        content.Children.Add(Text(Titles[page],20,true));var hint=Text(Hints[page],13,false,true);
        hint.Margin=new Thickness(0,4,0,3);content.Children.Add(hint);
        switch(page){case 0:General();break;case 1:Devices();break;case 2:Apps();break;case 3:Look();break;case 4:KeysPage();break;}
    }
    void Header(string title){var h=Text(title,13,true);h.Foreground=cfg.Signal();
        var line=new DockPanel{Margin=new Thickness(0,19,0,7)};
        line.Children.Add(h);line.Children.Add(new Border{Height=1,Background=cfg.Edge(),Margin=new Thickness(13,3,0,0)});content.Children.Add(line);}
    void Row(string title,string note,params FrameworkElement[] actions){
        var panel=new DockPanel();
        foreach(var a in Enumerable.Reverse(actions)){
            DockPanel.SetDock(a,Dock.Right);a.Margin=new Thickness(7,0,0,0);a.VerticalAlignment=VerticalAlignment.Center;panel.Children.Add(a);
        }
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        labels.Children.Add(Text(title,13));if(!string.IsNullOrEmpty(note)){var n=Text(note,12,false,true);n.Margin=new Thickness(0,3,0,0);labels.Children.Add(n);}
        panel.Children.Add(labels);
        content.Children.Add(new Border{Child=panel,Padding=new Thickness(0,6,0,6),MinHeight=43});
    }
    Button Toggle(bool value,Action<bool> fn){
        Button b=null;
        void Paint(){
            var grip=new Border{Height=13,Width=13,CornerRadius=new CornerRadius(7),Background=value?cfg.Signal():cfg.Muted(),
                HorizontalAlignment=value?HorizontalAlignment.Right:HorizontalAlignment.Left};
            b.Content=new Grid{Width=33,Children={new Border{Height=3,Background=value?cfg.Signal():cfg.Rail()},grip}};
            b.Background=Brushes.Transparent;
            b.ToolTip=value?"Activé":"Désactivé";
        }
        b=Btn("",()=>{value=!value;fn(value);Paint();});b.MinHeight=0;b.Height=24;b.Padding=new Thickness(4);Paint();return b;
    }
    void Choice(string label,string description,string[] names,int value,Action<int> action){
        var set=new StackPanel{Orientation=Orientation.Horizontal};
        for(int i=0;i<names.Length;i++){int idx=i;var b=Btn(names[i],()=>{action(idx);cfg.Save();Redraw();},value==i);b.Margin=new Thickness(3,0,0,0);set.Children.Add(b);}
        Row(label,description,set);
    }
    void General(){
        Header("Au quotidien");
        Row("Démarrer avec Windows","Disponible dès l’ouverture de session.",Toggle(settings.RunAtStartup,v=>settings.RunAtStartup=v));
        Row("Économie de ressources","Réduit la fréquence des vumètres.",Toggle(settings.EcoMode,v=>settings.EcoMode=v));
        Row("Commandes multimédias","Au survol de l’icône de notification.",Toggle(settings.MediaPopupEnabled,v=>settings.MediaPopupEnabled=v));
        Row("Son de réglage","Retour sonore lors d’un changement de volume.",Toggle(settings.UseVolumeTickSound,v=>settings.UseVolumeTickSound=v));
        Header("Mises à jour  ·  "+App.PackageVersion);
        Row("Mises à jour automatiques","Téléchargement en arrière-plan et installation à la fermeture.",
            Toggle(ReleaseUpdates.Enabled,v=>ReleaseUpdates.Enabled=v));
        Row("GitHub Releases",ReleaseUpdates.Status,
            Btn(ReleaseUpdates.Ready?"Redémarrer":"Vérifier",ReleaseUpdates.Manual,true));
        Header("Configuration");
        Row("Sauvegarde JSON","Colonnes, alias, applications, apparence et raccourcis.",Btn("Importer",()=>{MixerOptions.Backup(false);Redraw();}),Btn("Exporter",()=>MixerOptions.Backup(true),true));
        Row("Réinitialiser la présentation","Rétablit les réglages visuels sans modifier les sorties.",Btn("Réinitialiser",()=>{cfg.Grip=cfg.Placement=cfg.NumberSize=0;cfg.NoNumber=cfg.NoSymbol=false;cfg.Always=cfg.Meters=cfg.Compact=true;cfg.StyleIndex=cfg.Theme=cfg.Tint=0;cfg.Save();Redraw();}));
    }
    void Devices(){
        var live=model.AllDevices.Select(d=>d.Id).ToList();
        Header("Colonnes du mélangeur");
        if(cfg.Selected.Count==0)Row("Sortie Windows par défaut","Choisis une ou plusieurs sorties ci-dessous.");
        foreach(string id in cfg.Selected.ToArray()){
            int index=cfg.Selected.IndexOf(id);var p=cfg.Devices[id];
            void Shift(int delta){cfg.Selected.Remove(id);cfg.Selected.Insert(index+delta,id);cfg.Save();Redraw();}
            var left=Btn("←",()=>Shift(-1));left.IsEnabled=index>0;left.ToolTip="Déplacer à gauche";
            var right=Btn("→",()=>Shift(1));right.IsEnabled=index<cfg.Selected.Count-1;right.ToolTip="Déplacer à droite";
            var alias=new TextBox{Style=null,Text=p.Alias,MaxLength=40,Width=125,Height=31,Padding=new Thickness(6,3,6,3),
                Background=cfg.Panel(),Foreground=cfg.Text(),CaretBrush=cfg.Text(),VerticalContentAlignment=VerticalAlignment.Center,
                BorderBrush=cfg.Sub(),ToolTip="Nom personnalisé · laisser vide pour utiliser le nom Windows"};
            alias.TextChanged+=(_,__)=>{p.Alias=alias.Text;cfg.Save();};
            Row((index+1)+"   "+p.Name.Split(" (")[0],live.Contains(id)?(p.Name.Contains(" (")?p.Name.Substring(p.Name.IndexOf(" (")+2).TrimEnd(')'):"Nom personnalisé à droite"):"Déconnecté · colonne conservée",alias,left,right,Toggle(true,v=>{cfg.Selected.Remove(id);cfg.Save();Redraw();}));
        }
        Header("Autres sorties");
        foreach(var id in live.Except(cfg.Selected))Row(cfg.Devices[id].Name,null,Btn("Ajouter",()=>{cfg.Selected.Add(id);cfg.Save();Redraw();}));
        if(!live.Except(cfg.Selected).Any())Row("Aucune autre sortie disponible","Les nouveaux périphériques apparaîtront ici.");
        if(model.GetTotalHiddenDevicesCount()>0)Row("Périphériques masqués","",Btn("Restaurer",()=>{model.UnhideAllDevices();Redraw();}));
    }
    void Apps(){
        Header("Organisation");
        Row("Favoris inactifs","Afficher les applications épinglées même après leur fermeture.",Toggle(cfg.Ghosts,v=>{cfg.Ghosts=v;cfg.Save();}));
        foreach(var pair in cfg.Devices.OrderBy(x=>cfg.Selected.Contains(x.Key)?cfg.Selected.IndexOf(x.Key):int.MaxValue)){
            var p=pair.Value;var items=model.AllDevices.FirstOrDefault(x=>x.Id==pair.Key)?.Apps.ToArray()??Array.Empty<IAppItemViewModel>();
            var keys=items.Select(MixerOptions.Key).Concat(p.Pins.Keys).Concat(p.Hidden.Keys).Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToList();
            if(keys.Count==0&&p.Order.Count==0)continue;
            Header(p.Label.Split(" (")[0]);
            foreach(string k in keys){
                var name=items.FirstOrDefault(x=>MixerOptions.Key(x)==k)?.DisplayName??p.Pins.GetValueOrDefault(k)??p.Hidden.GetValueOrDefault(k);
                bool pin=p.Pins.ContainsKey(k),hide=p.Hidden.ContainsKey(k);
                Row(name,hide?"Masquée":pin?"Épinglée":null,Btn(pin?"Désépingler":"Épingler",()=>{if(pin)p.Pins.Remove(k);else p.Pins[k]=name;cfg.Save();Redraw();}),
                    Btn(hide?"Restaurer":"Masquer",()=>{if(hide)p.Hidden.Remove(k);else p.Hidden[k]=name;cfg.Save();Redraw();},hide));
            }
            if(p.Order.Count>0)Row("Classement manuel","",Btn("Réinitialiser",()=>{p.Order.Clear();cfg.Save();Redraw();}));
        }
        foreach(var old in settings.GetHiddenApps())
            Row(old.DisplayName??old.ExeName,"Masquée précédemment",Btn("Restaurer",()=>{model.UnhideAppOnDevice(old.DeviceId,old.AppId,old.ExeName);Redraw();}));
    }
    void Gallery(bool styles){
        var names=styles?MixerOptions.Styles:MixerOptions.Palettes;
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=names.Length,Margin=new Thickness(-3,0,-3,3)};
        for(int i=0;i<names.Length;i++){
            int n=i;
            bool selected=(styles?cfg.StyleIndex:cfg.Tint)==i;
            var b=Btn("",()=>{
                if(styles)cfg.StyleIndex=n;else cfg.Tint=n;
                cfg.Save();Redraw();
            });
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            b.Padding=new Thickness(0);b.Background=Brushes.Transparent;
            b.Margin=new Thickness(3,0,3,0);
            System.Windows.Automation.AutomationProperties.SetName(b,names[i]);
            var preview=new StackPanel();
            var title=Text(names[i],13,true);title.HorizontalAlignment=HorizontalAlignment.Center;
            if(selected)title.Foreground=cfg.Signal();
            if(styles){
                preview.Children.Add(new StyleSample(cfg,i));
                title.Margin=new Thickness(0,2,0,2);
                b.ToolTip=new[]{"Une ligne par application et un rail fin.","Des pistes larges et des formes arrondies.","Un rail segmenté et des chiffres à chasse fixe.","La présentation d’origine sur deux lignes."}[i];
            }else{
                var example=new MixerOptions{Tint=i,Theme=cfg.Theme};
                var swatch=new Border{Background=example.Signal(),CornerRadius=new CornerRadius(3),Height=6,Margin=new Thickness(9,3,9,8)};
                preview.Children.Add(swatch);
            }
            preview.Children.Add(title);
            b.Content=new Border{Padding=new Thickness(9,3,9,6),Child=preview,CornerRadius=new CornerRadius(0),
                BorderThickness=new Thickness(0,0,0,2),BorderBrush=selected?cfg.Signal():cfg.Edge(),Background=cfg.Panel()};
            grid.Children.Add(b);
        }
        content.Children.Add(grid);
    }
    void Look(){
        var tabs=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,13,0,sliders?7:0)};
        tabs.Children.Add(Btn("Mélangeur",()=>{sliders=false;Draw();},!sliders));
        tabs.Children.Add(Btn("Curseur et pourcentage",()=>{sliders=true;Draw();},sliders));
        content.Children.Add(tabs);
        if(sliders){
            Gallery(true);
            Row("Volume","Teste le curseur sans modifier le son.",new Level(null,null,demoVolume,v=>demoVolume=v){Width=245});
            
            Choice("Forme","",new[]{"Auto","Cercle","Trait","Barre","Capsule"},cfg.Grip,i=>cfg.Grip=i);
            Header("Pourcentage");
            Choice("Affichage","",new[]{"Toujours","Au réglage","Masqué"},cfg.NoNumber?2:cfg.Always?0:1,i=>{cfg.NoNumber=i==2;cfg.Always=i==0;});
            if(!cfg.NoNumber){
                Choice("Position","",new[]{"Sur la poignée","Gauche","Centre","Droite"},cfg.Placement,i=>cfg.Placement=i);
                Choice("Taille","",new[]{"Standard","Petite","Grande"},cfg.NumberSize,i=>cfg.NumberSize=i);
                Choice("Format","",new[]{"Avec %","Sans %"},cfg.NoSymbol?1:0,i=>cfg.NoSymbol=i==1);
            }
            
            content.Children.Add(Text("Clique sur la poignée pour saisir un volume. Un double-clic le règle à 100 %.",12,false,true));
            return;
        }
        Header("Style du mélangeur");
        Gallery(true);
        Header("Palette");
        Gallery(false);
        Choice("Mode","",new[]{"Windows","Clair","Sombre"},cfg.Theme,i=>cfg.Theme=i);
        Header("Commandes");
        Choice("Densité","",new[]{"Compacte","Confort"},cfg.Compact?0:1,i=>cfg.Compact=i==0);
        Row("Vumètres","Indicateur d’activité sous chaque curseur.",Toggle(cfg.Meters,v=>{cfg.Meters=v;cfg.Save();}));
        Choice("Fréquence des vumètres","Images par seconde hors mode économie.",new[]{"15","30","60"},Array.IndexOf(new[]{15,30,60},settings.PeakMeterFps),i=>{settings.PeakMeterFps=new[]{15,30,60}[i];settings.EcoMode=settings.EcoMode;});
    }
    void KeysPage(){
        Header("Souris");
        Row("Clic droit sur le chevron","Ouvrir le mélangeur depuis les icônes cachées.",Toggle(cfg.Chevron,v=>{cfg.Chevron=v;cfg.Save();}));
        Row("Molette sur l’icône","Contrôle la sortie par défaut.",Toggle(settings.UseScrollWheelInTray,v=>settings.UseScrollWheelInTray=v));
        Choice("Pas de la molette","Ctrl + molette ajuste toujours de 1 %.",new[]{"1 %","2 %","5 %","10 %"},Array.IndexOf(new[]{1,2,5,10},cfg.Step),i=>cfg.Step=new[]{1,2,5,10}[i]);
        Header("Clavier");
        Hot("Ouvrir le mélangeur",settings.FlyoutHotkey,h=>settings.FlyoutHotkey=h);
        Hot("Paramètres",settings.SettingsHotkey,h=>settings.SettingsHotkey=h);
        Hot("Sortie suivante",settings.SwitchDeviceHotkey,h=>settings.SwitchDeviceHotkey=h);
        Hot("Monter le volume",settings.AbsoluteVolumeUpHotkey,h=>settings.AbsoluteVolumeUpHotkey=h);
        Hot("Baisser le volume",settings.AbsoluteVolumeDownHotkey,h=>settings.AbsoluteVolumeDownHotkey=h);
    }
    void Hot(string title,HotkeyData key,Action<HotkeyData> save){
        string name=string.IsNullOrEmpty(key?.ToString())?"Définir":key.ToString();
        bool listening=false;Button b=null;
        b=Btn(name,()=>{listening=true;b.Content="Touches…";b.Focus();});
        b.LostKeyboardFocus+=(_,__)=>{listening=false;b.Content=name;};
        b.PreviewKeyDown+=(_,e)=>{
            if(!listening)return;
            e.Handled=true;var k=e.Key==Key.System?e.SystemKey:e.Key;
            if(k==Key.Escape){Redraw();return;}
            if(k is Key.LeftShift or Key.RightShift or Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)return;
            var m=Keyboard.Modifiers;
            if(m==ModifierKeys.None){b.Content="Ajouter Ctrl ou Alt";return;}
            Keys mods=Keys.None;
            if(m.HasFlag(ModifierKeys.Control))mods|=Keys.Control;
            if(m.HasFlag(ModifierKeys.Alt))mods|=Keys.Alt;
            if(m.HasFlag(ModifierKeys.Shift))mods|=Keys.Shift;
            if(m.HasFlag(ModifierKeys.Windows))mods|=Keys.LWin;
            save(new HotkeyData{Key=(Keys)KeyInterop.VirtualKeyFromKey(k),Modifiers=mods});Redraw();
        };
        Row(title,null,b,Btn("Effacer",()=>{save(new HotkeyData());Redraw();}));
    }
}
