using System.ComponentModel;

namespace MixerCore
{
    public class BindableBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        private static readonly PropertyChangedEventArgs Peak1 = new("PeakValue1");
        private static readonly PropertyChangedEventArgs Peak2 = new("PeakValue2");
        private static readonly PropertyChangedEventArgs VolumeArgs = new("Volume");
        private static readonly PropertyChangedEventArgs MuteArgs = new("IsMuted");

        protected void RaisePropertyChanged(string name)
        {
            PropertyChanged?.Invoke(this, name switch
            {
                "PeakValue1" => Peak1,
                "PeakValue2" => Peak2,
                "Volume" => VolumeArgs,
                "IsMuted" => MuteArgs,
                _ => new PropertyChangedEventArgs(name)
            });
        }
    }
}
