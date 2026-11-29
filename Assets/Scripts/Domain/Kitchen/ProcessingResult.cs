namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    public readonly record struct ProcessingResult
    {
        public bool Ok { get; }
        public string Code { get; }
        public IngredientInstance? Output { get; }
        public IReadOnlyList<IngredientInstance>? Consumed { get; }
        public double DurationSeconds { get; }

        private ProcessingResult(bool ok, string code, IngredientInstance? output, IReadOnlyList<IngredientInstance>? consumed, double durationSeconds)
        {
            Ok = ok;
            Code = code;
            Output = output;
            Consumed = consumed;
            DurationSeconds = durationSeconds;
        }

        public static ProcessingResult Success(IngredientInstance output, IReadOnlyList<IngredientInstance> consumed, double durationSeconds) => new(true, string.Empty, output, consumed, durationSeconds);

        public static ProcessingResult Failure(string code) => new(false, code, null, null, 0.0);
    }
}
