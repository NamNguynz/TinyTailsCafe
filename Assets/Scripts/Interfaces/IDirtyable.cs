namespace TinyTailsCafe.Assets.Scripts.Interfaces
{
    public interface IDirtyable
    {
        bool IsDirty { get; }
        void MakeDirty();
        void Clean();
    }
}
