namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    /// <summary>
    /// Nhận nguyên liệu ở trạng thái Ready, và trả về DishSpec để tạo DishInstance.
    /// </summary>
    public sealed class RecipeBook
    {
        private sealed record RecipeEntry(string DishId, IReadOnlyDictionary<string, int> Required, DishSpec Spec);
        private readonly List<RecipeEntry> _recipes = new();
        public int Count => _recipes.Count;

        public void AddOrReplace(string dishId, IEnumerable<KeyValuePair<string, int>> required, DishSpec spec)
        {
            if (string.IsNullOrWhiteSpace(dishId))
            {
                throw new ArgumentException("Dish id is required.", nameof(dishId));
            }

            Dictionary<string, int> normalized = new(StringComparer.Ordinal);       // StringComparer.Ordinal yêu cầu Dictionary so sánh khóa theo bảng mã ASCII (coi hoa - thường khác nhau) -> nhanh hơn
            foreach (KeyValuePair<string, int> pair in required)
            {
                if (pair.Value <= 0)
                {
                    throw new ArgumentException("Ingredient count must be positive.", nameof(required));
                }

                normalized[pair.Key] = normalized.GetValueOrDefault(pair.Key) + pair.Value;
            }

            _recipes.RemoveAll(entry => entry.DishId == dishId);
            _recipes.Add(new RecipeEntry(dishId, normalized, spec));
        }

        public bool TryMatch(IReadOnlyList<IngredientInstance>? ingredients, out string? dishId, out DishSpec? spec, out List<IngredientInstance>? consumed)
        {
            dishId = null;
            spec = null;
            consumed = null;

            if (ingredients is null || ingredients.Count == 0)
            {
                return false;
            }

            List<IngredientInstance> ready = ingredients.Where(item => item.State == IngredientState.Ready).ToList();
            Dictionary<string, int> available = new(StringComparer.Ordinal);
            foreach (IngredientInstance item in ready)
            {
                available[item.DefinitionId] = available.GetValueOrDefault(item.DefinitionId) + 1;
            }

            int availableTotal = available.Values.Sum();
            foreach (RecipeEntry entry in _recipes)
            {
                int requiredTotal = entry.Required.Values.Sum();
                if (requiredTotal != availableTotal)
                {
                    continue;
                }

                bool matches = entry.Required.All(pair => available.GetValueOrDefault(pair.Key) == pair.Value);
                if (!matches)
                {
                    continue;
                }

                dishId = entry.DishId;
                spec = entry.Spec;
                consumed = ready.Take(requiredTotal).ToList();
                return true;
            }

            return false;
        }
    }
}
