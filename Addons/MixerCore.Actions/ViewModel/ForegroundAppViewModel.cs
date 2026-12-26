using MixerCore.UI.ViewModels;
using MixerCore.Actions.DataModel.Serialization;

namespace MixerCore.Actions.ViewModel
{
    class ForegroundAppViewModel : SettingsAppItemViewModel
    {
        public ForegroundAppViewModel()
        {
            Id = AppRef.ForegroundAppId;
            DisplayName = Properties.Resources.ForegroundAppText;
        }
    }
}
