using MixerCore.DataModel.Audio;

namespace MixerCore.DataModel.WindowsAudio.Internal
{
    interface IAudioDeviceInternal
    {
        void UpdatePeakValue();
        void MoveHiddenAppsToDevice(string appId, string id);
        void UnhideSessionsForProcessId(int processId);
        void HideSessionsForDefaultMove(IAudioDeviceSession targetSession);
    }
}
