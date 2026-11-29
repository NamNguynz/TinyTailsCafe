using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// R = R_base × M_spec × M_area × M_dec × M_tip (× M_dirty).
    /// Mọi hệ số được đưa vào MultiplierSet có tên; không đọc trực tiếp từ Node.
    /// </summary>
    public sealed class ProfitCalculator
    {
        public MultiplierSet BuildContext(decimal speciesMultiplier, decimal areaMultiplier, decimal decorationMultiplier) => new MultiplierSet()
            .Set(MultiplierKeys.Spec, speciesMultiplier)
            .Set(MultiplierKeys.Area, areaMultiplier)
            .Set(MultiplierKeys.Decoration, decorationMultiplier);

        public decimal Calculate(DishSpec spec, MultiplierSet context) => Money.ToCoins(spec.BaseProfit * context.Product);
    }
}
