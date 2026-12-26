namespace MixerCore.Extensibility
{
    public enum AddonEventKind
    {
        InitializeAddon,
        AddonsInitialized,
        AppShuttingDown,
    }

    public interface IMixerCoreAddonEvents
    {
        void OnAddonEvent(AddonEventKind evt);
    }
}