using Godot;

namespace TinyTailsCafe.Assets.Scripts.Entities
{
    /// <summary>
    /// Base cho các Node có định danh. ID có thể set lại.
    /// </summary>
    public abstract partial class GameEntity : Node2D
    {
        [Export] 
        public string EntityId { get; set; } = Guid.NewGuid().ToString();

        public override void _Ready()
        {
            base._Ready();
            if (string.IsNullOrWhiteSpace(EntityId))
            {
                EntityId = Guid.NewGuid().ToString();
            }
        }
    }
}
