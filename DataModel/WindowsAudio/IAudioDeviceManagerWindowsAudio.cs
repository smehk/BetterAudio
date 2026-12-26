using MixerCore.DataModel.Audio;
using MixerCore.Interop.MMDeviceAPI;

namespace MixerCore.DataModel.WindowsAudio
{
    public interface IAudioDeviceManagerWindowsAudio
    {
        bool SetDefaultDevice(IAudioDevice device, ERole role);
        IAudioDevice GetDefaultDevice(ERole role);
        void SetDefaultEndPoint(string id, int pid);
        string GetDefaultEndPoint(int processId);
        void MoveHiddenAppsToDevice(string appId, string deviceId);
        void UnhideSessionsForProcessId(string deviceId, int processId);
    }
}
