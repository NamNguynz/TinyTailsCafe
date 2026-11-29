using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;
using TinyTailsCafe.Assets.Scripts.Entities;

namespace TinyTailsCafe.Assets.Scripts.Entities.Dishes
{
    /// <summary>
    /// Đĩa chứa nguyên liệu đã chín. Chỉ thêm nguyên liệu
    /// CHƯA có trên đĩa, còn trạng thái Ready và chưa quá sức chứa.
    /// </summary>
    public partial class PlateEntity : GameEntity
    {
        [Export] 
        private int _maxIngredients = 8;

        private readonly List<IngredientInstance> _ingredients = new();

        [Signal] 
        public delegate void IngredientsChangedEventHandler(int count);
        [Signal] 
        public delegate void DishBuiltEventHandler(string dishId);

        public IReadOnlyList<IngredientInstance> Ingredients => _ingredients;
        public int MaxIngredients => Math.Max(1, _maxIngredients);
        public bool HasDish => _builtDish is not null;
        public DishInstance? BuiltDish => _builtDish;
        private DishInstance? _builtDish;

        public bool CanAddIngredient(IngredientInstance? ingredient) => ingredient is not null && ingredient.State == IngredientState.Ready && !_ingredients.Contains(ingredient) && _ingredients.Count < MaxIngredients;

        public bool TryAddIngredient(IngredientInstance? ingredient)
        {
            if (!CanAddIngredient(ingredient) || ingredient is null)
            {
                return false;
            }

            _ingredients.Add(ingredient);
            EmitSignal(SignalName.IngredientsChanged, _ingredients.Count);
            return true;
        }

        public bool TryRemoveIngredient(IngredientInstance ingredient)
        {
            if (ingredient is null || !_ingredients.Remove(ingredient))
            {
                return false;
            }

            EmitSignal(SignalName.IngredientsChanged, _ingredients.Count);
            return true;
        }

        /// <summary>So khớp đa tập và tạo DishInstance; món trùng công thức sẽ bị tiêu thụ khỏi đĩa.</summary>
        public bool TryBuildDish(RecipeBook recipeBook, out string? dishId, out DishInstance? dish, out IReadOnlyList<IngredientInstance>? consumed)
        {
            dishId = null;
            dish = null;
            consumed = null;

            if (recipeBook is null || HasDish)
            {
                return false;
            }

            if (!recipeBook.TryMatch(_ingredients, out dishId, out DishSpec? spec, out List<IngredientInstance>? matched))
            {
                dishId = null;
                return false;
            }

            if (spec is null || matched is null || dishId is null)
            {
                dishId = null;
                return false;
            }

            foreach (IngredientInstance item in matched)
            {
                _ingredients.Remove(item);
            }

            dish = new DishInstance(spec);
            _builtDish = dish;
            consumed = matched;
            EmitSignal(SignalName.IngredientsChanged, _ingredients.Count);
            EmitSignal(SignalName.DishBuilt, dishId);
            return true;
        }

        public DishInstance? TakeBuiltDish()
        {
            DishInstance? dish = _builtDish;
            _builtDish = null;
            return dish;
        }

        public void Clear()
        {
            if (_ingredients.Count == 0 && _builtDish is null)
            {
                return;
            }

            _ingredients.Clear();
            _builtDish = null;
            EmitSignal(SignalName.IngredientsChanged, 0);
        }
    }
}
