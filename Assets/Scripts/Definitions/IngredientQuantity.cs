using Godot;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>
    /// Dùng để lưu trữ nguyên liệu và số lượng của nó. Dùng cho cả nguyên liệu gốc lẫn sản phẩm chế biến.
    /// </summary>
    [GlobalClass]
    public partial class IngredientQuantity : Resource
    {
        [Export] 
        public IngredientDefinition? Ingredient { get; set; }
        [Export] 
        public int Count { get; set; } = 1;
    }
}
