using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace MixerCore.Extensibility.Hosting
{
    public class AddonHost
    {
        [ImportMany(typeof(MixerCoreAddon))]
        public List<MixerCoreAddon> Addons { get; set; }

        // Optional cast to any of the below:
        public List<IMixerCoreAddonEvents> Events { get; set; }
        public List<IMixerCoreAddonNotificationAreaContextMenu> TrayContextMenuItems { get; set; }
        public List<IMixerCoreAddonAppContent> AppContentItems { get; set; }
        public List<IMixerCoreAddonDeviceContent> DeviceContentItems { get; set; }
        public List<IMixerCoreAddonSettingsPage> SettingsItems { get; set; }
    }
}
