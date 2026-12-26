using System.Windows;

namespace MixerCore.UI.ViewModels
{
    public interface IPopupHostViewModel
    {
        void OpenPopup(object vm, FrameworkElement container);
    }
}