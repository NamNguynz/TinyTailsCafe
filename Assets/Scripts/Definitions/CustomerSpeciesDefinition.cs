using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    [GlobalClass]
    public partial class CustomerSpeciesDefinition : Resource
    {
        [Export] 
        public Species Species { get; set; } = Species.Rabbit;
        [Export] 
        public double BaseAppearanceWeight { get; set; } = 1.0;
        [Export] 
        public double SpeciesMultiplier { get; set; } = 1.0;
        [Export] 
        public int WaitingTimeSeconds { get; set; } = 60;
        [Export] 
        public int AvailableDay { get; set; } = 1;
        [Export] 
        public OrderPattern OrderPattern { get; set; } = OrderPattern.OneRandomFood;

        public SpeciesSpec ToSpec() => new(Species, BaseAppearanceWeight, Money.FromConfig(SpeciesMultiplier), Math.Max(1, WaitingTimeSeconds), Math.Max(1, AvailableDay), OrderPattern);
    }
}
