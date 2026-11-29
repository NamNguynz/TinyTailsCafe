namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    /// <summary>Món đã hoàn thành; đi theo OrderLine và Waiter thay vì một Node riêng.</summary>
    public sealed class DishInstance
    {
        public string Id { get; } = Guid.NewGuid().ToString();
        public DishSpec Spec { get; }
        public DishInstance(DishSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException("spec");
        }
    }
}
