using System;
using System.Collections.ObjectModel;

namespace MixerCore.UI.ViewModels
{
    public interface IFocusedViewModel
    {
        event Action RequestClose;
        string DisplayName { get; }
        ObservableCollection<ToolbarItemViewModel> Toolbar { get; }
        void Closing();
    }
}