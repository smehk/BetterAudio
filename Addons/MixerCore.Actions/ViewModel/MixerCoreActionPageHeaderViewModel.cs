using MixerCore.UI.ViewModels;
using System.ComponentModel;

namespace MixerCore.Actions.ViewModel
{
    public class MixerCoreActionPageHeaderViewModel : SettingsPageHeaderViewModel
    {
        MixerCoreActionViewModel _parent;

        public ToolbarItemViewModel[] Toolbar => _parent.Toolbar;
        public string DisplayName { get => _parent.DisplayName; set => _parent.DisplayName = value; }
        public bool IsEditClicked { get => _parent.IsEditClicked; set => _parent.IsEditClicked = value; }
        public bool IsWorkSaved => _parent.IsWorkSaved;
        public MixerCoreActionPageHeaderViewModel(MixerCoreActionViewModel parent) : base(parent)
        {
            _parent = parent;
            ((INotifyPropertyChanged)_parent).PropertyChanged += MixerCoreActionPageHeaderViewModel_PropertyChanged;
        }

        private void MixerCoreActionPageHeaderViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            RaisePropertyChanged(e.PropertyName);
        }
    }
}