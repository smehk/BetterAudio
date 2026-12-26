using MixerCore.Actions.DataModel.Serialization;

namespace MixerCore.Actions.DataModel
{
    public interface IPartWithDevice
    {
        Device Device { get; set; }
    }
}
