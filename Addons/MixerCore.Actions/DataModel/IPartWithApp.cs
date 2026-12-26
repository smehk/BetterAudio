using MixerCore.Actions.DataModel.Serialization;

namespace MixerCore.Actions.DataModel
{
    interface IPartWithApp
    {
        AppRef App { get; set; }
    }
}
