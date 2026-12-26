using System;
using MixerCore.UI.ViewModels;
using System.Collections.Generic;

namespace MixerCore.Extensibility
{
    public interface IMixerCoreAddonAppContent
    {
        object GetContentForApp(string deviceId, string appId, Action requestClose);
        IEnumerable<ContextMenuItem> GetContextMenuItemsForApp(string deviceId, string appId);
    }
}
