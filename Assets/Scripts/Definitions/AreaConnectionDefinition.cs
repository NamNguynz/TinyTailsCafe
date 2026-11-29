using Godot;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>
    /// Một cạnh trong đồ thị khu vực. Cost là độ dài cung đường (đơn vị quãng đường);
    /// thời gian đi = Cost / EffectiveSpeed.
    /// </summary>
    [GlobalClass]
    public partial class AreaConnectionDefinition : Resource
    {
        [Export]
        public string FromAreaId { get; set; } = "";
        [Export]
        public string ToAreaId { get; set; } = "";
        [Export]
        public double Cost { get; set; } = 1.0;
        [Export]
        public bool Bidirectional { get; set; } = true;
    }
}
