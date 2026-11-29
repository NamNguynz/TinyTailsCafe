using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>
    /// Quy tắc chế biến
    /// </summary>
    [GlobalClass]
    public partial class ProcessingRule : Resource
    {
        [Export] 
        public ToolKind Tool { get; set; } = ToolKind.Pan;
        [Export] 
        public Godot.Collections.Array<IngredientQuantity> Inputs { get; set; } = new();
        [Export] 
        public IngredientDefinition? Output { get; set; }
        [Export] 
        public int OutputCount { get; set; } = 1;
        [Export] 
        public double DurationSeconds { get; set; }

        public ProcessingSpec? ToSpec()
        {
            if (Output is null)
            {
                return null;
            }

            Dictionary<string, int> inputs = new(StringComparer.Ordinal);
            foreach (IngredientQuantity quantity in Inputs)
            {
                if (quantity?.Ingredient is null || quantity.Count <= 0)
                {
                    continue;
                }

                inputs[quantity.Ingredient.IngredientId] = inputs.GetValueOrDefault(quantity.Ingredient.IngredientId) + quantity.Count;
            }

            return inputs.Count == 0 ? null : new ProcessingSpec(Tool, inputs, Output.IngredientId, Math.Max(1, OutputCount), DurationSeconds);
        }
    }
}
