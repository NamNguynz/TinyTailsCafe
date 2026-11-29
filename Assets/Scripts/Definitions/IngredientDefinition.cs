using Godot;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>
    /// Định danh nguyên liệu, dùng cho cả nguyên liệu gốc lẫn sản phẩm chế biến.
    /// </summary>
    [GlobalClass]
    public partial class IngredientDefinition : Resource
    {
        [Export] 
        public string IngredientId { get; set; } = "";
        [Export] 
        public string DisplayName { get; set; } = "";

        public override string ToString() => string.IsNullOrWhiteSpace(DisplayName) ? IngredientId : DisplayName;
    }
}
