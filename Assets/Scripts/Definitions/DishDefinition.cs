using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>Dữ liệu tĩnh của món. Không còn là Node2D, không còn [Export] vô nghĩa.</summary>
    [GlobalClass]
    public partial class DishDefinition : Resource
    {
        [Export] 
        public string DishId { get; set; } = "";
        [Export] 
        public string DishName { get; set; } = "";
        [Export] 
        public DishCategory Category { get; set; } = DishCategory.Food;
        [Export] 
        public double BaseProfit { get; set; } = 10.0;
        [Export] 
        public double EatingTime { get; set; } = 5.0;
        [Export] 
        public Godot.Collections.Array<IngredientQuantity> RequiredIngredients { get; set; } = new();

        public DishSpec ToSpec() => new(DishId, Money.FromConfig(BaseProfit), EatingTime, Category);

        public IEnumerable<KeyValuePair<string, int>> RequiredPairs()
        {
            foreach (IngredientQuantity quantity in RequiredIngredients)
            {
                if (quantity?.Ingredient is not null && quantity.Count > 0)
                {
                    yield return new KeyValuePair<string, int>(quantity.Ingredient.IngredientId, quantity.Count);
                }
            }
        }
    }
}
