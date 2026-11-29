using Godot;
using TinyTailsCafe.Assets.Scripts.Entities;
using TinyTailsCafe.Assets.Scripts.Interfaces;

namespace TinyTailsCafe.Assets.Scripts.Entities.Characters
{
    /// <summary>
    /// Base cho Customer / Waiter / Stealer. Tốc độ chỉ khai báo một lần ở dạng field.
    /// </summary>
    public abstract partial class CharacterEntity : GameEntity, IMovableAgent
    {
        [Export] 
        private double _baseMovementSpeed = 100.0;
        public string CharacterId => EntityId;
        public string CurrentAreaId { get; set; } = "Kitchen";
        public double BaseMovementSpeed
        {
            get => _baseMovementSpeed;
            set => _baseMovementSpeed = Math.Max(0.0, value);
        }

        /// <summary>Hệ số nâng cấp/SuFUR do GameService gán, không export riêng ở từng lớp con.</summary>
        public double SpeedMultiplier { get; set; } = 1.0;
        public double EffectiveSpeed => Math.Max(0.0, BaseMovementSpeed * SpeedMultiplier);
        public abstract bool IsAvailable { get; }

        public void ApplySpeedMultiplier(double upgradeMultiplier, double eventMultiplier) => SpeedMultiplier = Math.Max(0.0, upgradeMultiplier * eventMultiplier);
    }
}
