namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    /// <summary>
    /// 1 đối tượng nguyên liệu khi game chạy. DefinitionId trỏ tới IngredientDefinition.
    /// </summary>
    public sealed class IngredientInstance
    {
        public string InstanceId { get; } = Guid.NewGuid().ToString();
        public string DefinitionId { get; }
        public IngredientState State { get; private set; }
        public double RemainingSeconds { get; private set; }

        public IngredientInstance(string definitionId, IngredientState state = IngredientState.Raw, double durationSeconds = 0.0)
        {
            if (string.IsNullOrWhiteSpace(definitionId))
            {
                throw new ArgumentException("Ingredient definition id is required.", "definitionId");
            }

            DefinitionId = definitionId;
            State = state;
            RemainingSeconds = state == IngredientState.Ready ? 0.0 : Math.Max(0.0, durationSeconds);
        }

        public void BeginProcessing(double durationSeconds)
        {
            if (durationSeconds <= 0.0)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            }

            State = IngredientState.Processing;
            RemainingSeconds = durationSeconds;
        }

        /// <summary>Trả về true nếu vừa chuyển sang Ready trong tick này.</summary>
        public bool Tick(double deltaSeconds)
        {
            if (State != IngredientState.Processing)
            {
                return false;
            }

            RemainingSeconds = Math.Max(0.0, RemainingSeconds - Math.Max(0.0, deltaSeconds));
            if (RemainingSeconds > 0.0)
            {
                return false;
            }

            State = IngredientState.Ready;
            return true;
        }
    }
}
