using MixerCore.UI.ViewModels;
using System.Collections.Generic;

namespace MixerCore.Extensibility
{
    public interface IMixerCoreAddonNotificationAreaContextMenu
    {
        IEnumerable<ContextMenuItem> NotificationAreaContextMenuItems { get; }
    }
}