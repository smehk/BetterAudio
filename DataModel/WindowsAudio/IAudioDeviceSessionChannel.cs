using System.ComponentModel;

namespace MixerCore.DataModel.WindowsAudio
{
    public interface IAudioDeviceSessionChannel : INotifyPropertyChanged
    {
        float Level { get; set; }
    }
}