using MixerCore.Actions;
using MixerCore.Extensibility;

namespace MixerCore.Extensions
{
    public static class MixerCoreAddonExtensions
    {
        public static bool IsInternal(this MixerCoreAddon addon)
        {
            return addon is MixerCoreActionsAddon;
        }
    }
}
