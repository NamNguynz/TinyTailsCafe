namespace TinyTailsCafe.Assets.Scripts.Interfaces
{
    public interface IMovableAgent
    {
        string CurrentAreaId { get; }
        bool IsAvailable { get; }
        double EffectiveSpeed { get; }
    }
}
