using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;

namespace TinyTailsCafe.Assets.Scripts.Domain.Characters
{
    /// <summary>
    /// Chọn món theo OrderPattern của loài. 
    /// </summary>
    public static class OrderPatternResolver
    {
        public static IReadOnlyList<DishSpec> Resolve(OrderPattern pattern, IReadOnlyList<DishSpec> menu, IDeterministicRandom random)
        {
            if (menu.Count == 0)
            {
                return Array.Empty<DishSpec>();
            }

            DishSpec[] food = menu.Where(dish => dish.Category == DishCategory.Food).ToArray();
            DishSpec[] drink = menu.Where(dish => dish.Category == DishCategory.Drink).ToArray();

            switch (pattern)
            {
                case OrderPattern.OneRandomFood: return food.Length > 0 ? new[] { food[random.NextInt(0, food.Length)] } : new[] { menu[random.NextInt(0, menu.Count)] };

                case OrderPattern.FoodAndDrink: return BuildFoodAndDrink(food, drink, menu, random);

                case OrderPattern.OneRandomFoodOrFoodAndDrink:
                    if (random.NextDouble() < 0.5)
                    {
                        return BuildFoodAndDrink(food, drink, menu, random);
                    }

                    IReadOnlyList<DishSpec> singlePool = food.Length > 0 ? food : menu;
                    return new[] { singlePool[random.NextInt(0, singlePool.Count)] };

                default: return Array.Empty<DishSpec>();
            }
        }

        private static IReadOnlyList<DishSpec> BuildFoodAndDrink(IReadOnlyList<DishSpec> food, IReadOnlyList<DishSpec> drink, IReadOnlyList<DishSpec> menu, IDeterministicRandom random)
        {
            if (food.Count > 0 && drink.Count > 0)
            {
                return new[]
                {
                    food[random.NextInt(0, food.Count)],
                    drink[random.NextInt(0, drink.Count)]
                };
            }

            // Menu chưa có đủ 2 category thì vẫn trả về một món hợp lệ thay vì order rỗng.
            IReadOnlyList<DishSpec> fallback = food.Count > 0 ? food : menu;
            return new[] { fallback[random.NextInt(0, fallback.Count)] };
        }
    }
}
