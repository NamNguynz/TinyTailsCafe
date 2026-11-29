using Godot;
using TinyTailsCafe.Assets.Scripts.Definitions;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Kitchen;
using TinyTailsCafe.Assets.Scripts.Entities;

namespace TinyTailsCafe.Assets.Scripts.Entities.Dishes
{
    /// <summary>
    /// Máy chế biến. Rule multi-input (trứng + bột, thịt, đậu nành, pass-through)
    /// nằm ở Definitions/ProcessingRule; Entity chỉ chạy timer và phát signal.
    /// </summary>
    public partial class CookingToolEntity : GameEntity
    {
        [Export] 
        private ToolKind _tool = ToolKind.Pan;
        [Export] 
        private double _processSpeed = 1.0;

        private readonly List<ProcessingSpec> _specs = new();
        private IngredientInstance? _activeOutput;
        private IReadOnlyList<IngredientInstance> _activeConsumed = Array.Empty<IngredientInstance>();

        [Signal] 
        public delegate void ProcessingStartedEventHandler(string outputId, double durationSeconds);
        [Signal] 
        public delegate void ProcessingCompletedEventHandler(string outputId);

        public ToolKind Tool => _tool;
        public bool IsBusy => _activeOutput?.State == IngredientState.Processing;
        public bool HasOutput => _activeOutput?.State == IngredientState.Ready;
        public double RemainingSeconds => _activeOutput?.RemainingSeconds ?? 0.0;
        public IReadOnlyList<ProcessingSpec> Specs => _specs;

        public void Configure(IEnumerable<ProcessingRule> rules)
        {
            _specs.Clear();
            foreach (ProcessingRule rule in rules)
            {
                ProcessingSpec? spec = rule.ToSpec();
                if (spec is not null && spec.Tool == _tool)
                {
                    _specs.Add(spec);
                }
            }
        }

        public bool TryProcess(IReadOnlyList<IngredientInstance> inputs, out ProcessingResult result)
        {
            result = ProcessingResult.Failure("TOOL_BUSY");
            if (inputs is null || inputs.Count == 0 || IsBusy || HasOutput)
            {
                if (inputs is null || inputs.Count == 0)
                {
                    result = ProcessingResult.Failure("NO_INPUT");
                }

                return false;
            }

            Dictionary<string, List<IngredientInstance>> buckets = new(StringComparer.Ordinal);
            foreach (IngredientInstance item in inputs)
            {
                if (item is null || item.State == IngredientState.Processing)
                {
                    continue;
                }

                if (!buckets.TryGetValue(item.DefinitionId, out List<IngredientInstance>? bucket))
                {
                    bucket = new List<IngredientInstance>();
                    buckets[item.DefinitionId] = bucket;
                }

                bucket.Add(item);
            }

            foreach (ProcessingSpec spec in _specs)
            {
                if (!spec.Inputs.All(pair => buckets.TryGetValue(pair.Key, out List<IngredientInstance>? bucket) && bucket.Count >= pair.Value))
                {
                    continue;
                }

                List<IngredientInstance> consumed = spec.Inputs
                    .SelectMany(pair => buckets[pair.Key].Take(pair.Value))
                    .ToList();

                double duration = Math.Max(0.0, spec.DurationSeconds / Math.Max(0.1, _processSpeed));
                IngredientState outputState = duration <= 0.0 ? IngredientState.Ready : IngredientState.Processing;
                _activeOutput = new IngredientInstance(spec.OutputId, outputState, duration);
                _activeConsumed = consumed;
                result = ProcessingResult.Success(_activeOutput, consumed, duration);
                EmitSignal(SignalName.ProcessingStarted, spec.OutputId, duration);

                if (outputState == IngredientState.Ready)
                {
                    EmitSignal(SignalName.ProcessingCompleted, spec.OutputId);
                }

                return true;
            }

            result = ProcessingResult.Failure("NO_MATCHING_RULE");
            return false;
        }

        /// <summary>Trả về true nếu output vừa chín trong tick này.</summary>
        public bool TickProcess(double deltaSeconds)
        {
            if (_activeOutput is null || _activeOutput.State != IngredientState.Processing)
            {
                return false;
            }

            if (!_activeOutput.Tick(Math.Max(0.0, deltaSeconds) * Math.Max(0.1, _processSpeed)))
            {
                return false;
            }

            EmitSignal(SignalName.ProcessingCompleted, _activeOutput.DefinitionId);
            return true;
        }

        /// <summary>Lấy sản phẩm đã chín ra khỏi máy; caller sẽ đưa lên đĩa.</summary>
        public bool TryTakeOutput(out IngredientInstance? output)
        {
            output = HasOutput ? _activeOutput : null;
            if (output is null)
            {
                return false;
            }

            _activeOutput = null;
            _activeConsumed = Array.Empty<IngredientInstance>();
            return true;
        }

        public IReadOnlyList<IngredientInstance> ConsumedInputs => _activeConsumed;
    }
}
