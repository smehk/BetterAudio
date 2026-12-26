using MixerCore.UI.ViewModels;
using MixerCore.DataModel;
using MixerCore.Interop.Helpers;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace MixerCore;

public sealed class ColumnPrefs {
    public string Name="", Alias="";
    public List<string> Order=new();
    public Dictionary<string,string> Pins=new(), Hidden=new();
    [JsonIgnore] public string Label => string.IsNullOrWhiteSpace(Alias)?Name:Alias;
}
public sealed partial class MixerOptions {
    public int Schema=1, Step=2, Theme=0, Tint=0;
    public int Grip, Placement, NumberSize;
    public bool NoNumber, NoSymbol;
    public bool Compact=true, Always=true, Chevron=true, Ghosts=true, Meters=true;
    public List<string> Selected=new();
    public Dictionary<string,ColumnPrefs> Devices=new();
    public static event Action Changed;
    public static event Action<bool> ChevronChanged;
    static string FileName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BetterAudio","layout.json");
    public static MixerOptions Current {get;private set;}=Load();
    static MixerOptions Load(){
        try {if(File.Exists(FileName)) return Parse(File.ReadAllText(FileName));}
        catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
        return new();
    }
    static MixerOptions Parse(string json){
        var x=JsonConvert.DeserializeObject<MixerOptions>(json);
        if(x==null||x.Schema!=1||x.Grip is <0 or >4||x.Placement is <0 or >3||x.NumberSize is <0 or >2||x.Step<1||x.Step>10||x.Tint<0||x.Tint>=Palettes.Length||x.StyleIndex<0||x.StyleIndex>=Styles.Length||x.Theme<0||x.Theme>2||
           x.Selected==null||x.Devices==null||x.Devices.Any(k=>k.Value?.Name==null||k.Value.Order==null||k.Value.Pins==null||k.Value.Hidden==null)||
           x.Devices.Values.Any(c=>c.Order.Contains(null)||c.Pins.Values.Contains(null)||c.Hidden.Values.Contains(null))||x.Selected.Any(id=>id==null||!x.Devices.ContainsKey(id))||x.Selected.Distinct().Count()!=x.Selected.Count)
           throw new InvalidDataException("Configuration incompatible.");
        return x;
    }
    public static string Key(IAppItemViewModel a)=>!string.IsNullOrWhiteSpace(a.AppId)?a.AppId:!string.IsNullOrWhiteSpace(a.ExeName)?a.ExeName:a.DisplayName??a.Id;
    public void Save(bool notify=true){
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            File.WriteAllText(FileName+".tmp",JsonConvert.SerializeObject(this,Formatting.Indented));
            File.Move(FileName+".tmp",FileName,true);
        } catch(Exception e){MessageBox.Show(e.Message,"Better Audio");}
        if(notify){ChevronChanged?.Invoke(Chevron);Changed?.Invoke();}
    }
    public void Sync(DeviceCollectionViewModel model){
        bool dirty=false;
        foreach(var d in model.AllDevices){
            if(!Devices.TryGetValue(d.Id,out var p)){
                var old=Devices.Keys.Where(k=>Devices[k].Name==d.DisplayName&&!model.AllDevices.Any(v=>v.Id==k)).ToList();
                if(old.Count==1 && model.AllDevices.Count(v=>v.DisplayName==d.DisplayName)==1){
                    p=Devices[old[0]]; Devices.Remove(old[0]);
                    int pos=Selected.IndexOf(old[0]); if(pos>=0)Selected[pos]=d.Id;
                }
                Devices[d.Id]=p??new(); dirty=true;
            }
            if(Devices[d.Id].Name!=d.DisplayName){Devices[d.Id].Name=d.DisplayName;dirty=true;}
        }
        if(Selected.Count==0){
            foreach(string name in new[]{"voicemeeter input","voicemeeter aux input"}){
                var d=model.AllDevices.FirstOrDefault(a=>a.DisplayName.Contains(name,StringComparison.OrdinalIgnoreCase));
                if(d!=null){Selected.Add(d.Id);dirty=true;}
            }
        }
        if(dirty)Save(false);
    }
    public bool Light=>Theme==1||(Theme==0&&DataModel.SystemSettings.IsSystemLightTheme);
    public static SolidColorBrush Ink(string hex){var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze();return b;}
    public SolidColorBrush Text()=>Ink(Light?"#18212C":"#F5F6FA");
    public SolidColorBrush Sub()=>Ink(Light?"#546071":"#B1B8C4");
    public static void Backup(bool export){
        try {
            if(export){
                var dlg=new Microsoft.Win32.SaveFileDialog{FileName="Better Audio.json",Filter="JSON|*.json"};
                if(dlg.ShowDialog()!=true)return;
                var data=SettingsExportService.CaptureSettings(App.Settings);
                data["Layout"]=Current; data["SwitchDevice"]=App.Settings.SwitchDeviceHotkey;
                data["HiddenDevicesList"]=App.Settings.GetHiddenDevices();
                data["HiddenSessions"]=App.Settings.GetHiddenApps();
                File.WriteAllText(dlg.FileName,JsonConvert.SerializeObject(data,Formatting.Indented));
            }else{
                var dlg=new Microsoft.Win32.OpenFileDialog{Filter="JSON|*.json"};
                if(dlg.ShowDialog()!=true)return;
                var data=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(dlg.FileName));
                var next=Parse(data["Layout"]?.ToString()??"null");
                bool startup=(bool?)data["RunAtStartup"]??App.Settings.RunAtStartup;
                var startupText=startup==App.Settings.RunAtStartup?"":startup?" Le démarrage Windows sera activé.":" Le démarrage Windows sera désactivé.";
                if(MessageBox.Show("Remplacer les préférences actuelles par cette sauvegarde ?"+startupText,"Better Audio",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
                SettingsExportService.ApplySettings(App.Settings,data.ToObject<Dictionary<string,object>>());
                if(data["SwitchDevice"]!=null)App.Settings.SwitchDeviceHotkey=data["SwitchDevice"].ToObject<HotkeyData>()??new();
                if(data["HiddenSessions"]!=null){
                    var model=((App)Application.Current).CollectionViewModel;
                    model.UnhideAllApps();
                    foreach(var entry in data["HiddenSessions"].ToObject<List<AppSettings.HiddenAppEntry>>())
                        App.Settings.HideAppForDevice(entry.DeviceId,entry.AppId,entry.ExeName,entry.DisplayName);
                }
                if(data["HiddenDevicesList"]!=null){
                    ((App)Application.Current).CollectionViewModel.UnhideAllDevices();
                    foreach(var h in data["HiddenDevicesList"].ToObject<List<AppSettings.HiddenDeviceEntry>>())
                        App.Settings.HideDevice(h.DeviceId,h.DisplayName);
                }
                if(startup!=App.Settings.RunAtStartup)App.Settings.RunAtStartup=startup;
                Current=next; next.Save();
                MessageBox.Show("Préférences restaurées.","Better Audio");
            }
        }catch(Exception ex){MessageBox.Show(ex.Message,"Better Audio");}
    }
}
