using MixerCore.UI.ViewModels;
using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace MixerCore;

internal static class TrayDesign
{
    static readonly ResourceDictionary Templates=new(){Source=new Uri("pack://application:,,,/TrayDesign.xaml")};
    public static ContextMenu Create(IEnumerable entries){
        var c=MixerOptions.Current;
        var menu=new ContextMenu{
            Style=null,Template=(ControlTemplate)Templates["TrayFrame"],HasDropShadow=false,StaysOpen=true,
            Background=c.Panel(),BorderBrush=c.Edge(),UseLayoutRounding=true
        };
        var colors=menu.Resources;
        colors["Paper"]=c.Panel();colors["Line"]=c.Edge();colors["Signal"]=c.Signal();
        colors["Quiet"]=c.Sub();colors["Hover"]=c.Light?MixerOptions.Ink("#10000000"):MixerOptions.Ink("#16FFFFFF");
        colors["Limit"]=Math.Max(130,SystemParameters.WorkArea.Height-100);
        void Fill(ItemsControl host,IEnumerable rows){
            foreach(ContextMenuItem row in rows){
                if(row is ContextMenuSeparator){
                    host.Items.Add(new Separator{Style=null,Height=1,Margin=new Thickness(9,5,9,5),Background=c.Edge(),BorderThickness=new Thickness(0)});
                    continue;
                }
                var item=new MenuItem{Style=null,Template=(ControlTemplate)Templates["TrayRow"],
                    Header=row.DisplayName,Command=row.Command,IsChecked=row.IsChecked,IsEnabled=row.IsEnabled,
                    Foreground=c.Text(),Tag=row.Glyph=="\uE0E7"?"":row.Glyph};
                if(row.DisplayName?.Length>34)item.ToolTip=row.DisplayName;
                if(row.Children!=null)Fill(item,row.Children);
                host.Items.Add(item);
            }
        }
        Fill(menu,entries);
        return menu;
    }
}
