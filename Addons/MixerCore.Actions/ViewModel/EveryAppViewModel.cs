using MixerCore.UI.ViewModels;
using MixerCore.Actions.DataModel.Serialization;

namespace MixerCore.Actions.ViewModel
{
    class EveryAppViewModel : SettingsAppItemViewModel
    {
        public EveryAppViewModel()
        {
            DisplayName = Properties.Resources.EveryAppText;
            Id = AppRef.EveryAppId;
        }
    }
}
