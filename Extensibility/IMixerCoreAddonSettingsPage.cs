using MixerCore.UI.ViewModels;

namespace MixerCore.Extensibility
{
    public interface IMixerCoreAddonSettingsPage
    {
        SettingsCategoryViewModel GetSettingsCategory();
    }
}
