using System;
using MixerCore.UI.ViewModels;
using System.Collections.Generic;

namespace MixerCore.Extensibility
{
    public interface IMixerCoreAddonDeviceContent
    {
        object GetContentForDevice(string deviceId, Action requestClose);
        IEnumerable<ContextMenuItem> GetContextMenuItemsForDevice(string deviceId);
    }
}
