using System.ComponentModel;

namespace MixerCore.DataModel.WindowsAudio
{
    public interface IAudioDeviceChannel : INotifyPropertyChanged
    {
        float Level { get; set; }
    }
}