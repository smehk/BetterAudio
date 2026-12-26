using MixerCore.DataModel.Audio;
using System.Collections.Generic;

namespace MixerCore.DataModel.WindowsAudio
{
    public interface IAudioDeviceWindowsAudio : IAudioDevice
    {
        IEnumerable<IAudioDeviceChannel> Channels { get; }
        string EnumeratorName { get; }
        string InterfaceName { get; }
        string DeviceDescription { get; }
        AudioEndpointFormFactor FormFactor { get; }
    }
}
