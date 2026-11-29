using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>Bảng hệ số ngày theo khoảng, tra trực tiếp — KHÔNG nhân dồn qua các ngày.</summary>
    [GlobalClass]
    public partial class DayMultiplierConfig : Resource
    {
        [Export] 
        public int EarlyEndDay { get; set; } = 10;
        [Export] 
        public double EarlyMultiplier { get; set; } = 1.0;
        [Export] 
        public int MiddleEndDay { get; set; } = 20;
        [Export] 
        public double MiddleMultiplier { get; set; } = 1.1;
        [Export] 
        public int LateEndDay { get; set; } = 25;
        [Export] 
        public double LateMultiplier { get; set; } = 1.3;
        [Export] 
        public int FinalEndDay { get; set; } = 30;
        [Export] public double FinalMultiplier { get; set; } = 1.5;

        public IReadOnlyDictionary<int, decimal> ToDayMultipliers()
        {
            Dictionary<int, decimal> result = new();
            for (int day = 1; day <= FinalEndDay; day++)
            {
                double multiplier = day <= EarlyEndDay ? EarlyMultiplier : day <= MiddleEndDay ? MiddleMultiplier : day <= LateEndDay ? LateMultiplier : FinalMultiplier;
                result[day] = Money.FromConfig(multiplier);
            }

            return result;
        }
    }
}
