using MixerCore.Extensions;
using MixerCore.Interop;
using MixerCore.Interop.MMDeviceAPI;
using System;

namespace MixerCore.DataModel.WindowsAudio.Internal
{
    class Helpers
    {
        public static unsafe (float Left, float Right) ReadPeakValues(IAudioMeterInformation meter)
        {
            try
            {
                int count = checked((int)meter.GetMeteringChannelCount());
                if (count == 0) return default;
                // The synchronous COM call needs a buffer for every channel.
                // Keep stack usage bounded even with large virtual audio interfaces.
                Span<float> values = count <= 64 ? stackalloc float[count] : new float[count];
                fixed (float* ptr = values)
                {
                    if (meter.GetChannelsPeakValues((uint)count, (IntPtr)ptr) != HRESULT.S_OK)
                        return default;
                }
                return (values[0], values[count == 1 ? 0 : 1]);
            }
            catch (Exception ex) when (ex.Is(HRESULT.AUDCLNT_E_DEVICE_INVALIDATED))
            {
                return default;
            }
        }
    }
}
