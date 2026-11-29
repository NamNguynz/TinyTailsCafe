namespace TinyTailsCafe.Assets.Scripts.Domain.Kitchen
{
    /// <summary>
    /// Input là danh sách nguyên liệu (nhiều nguyên liệu, có số lượng) -> hỗ trợ "trứng + bột vào lò cùng lúc".
    /// 1 input -> chính nó, 0s - đại diện cho nguyên liệu không cần nấu.
    /// </summary>
    public sealed record ProcessingSpec(ToolKind Tool, IReadOnlyDictionary<string, int> Inputs, string OutputId, int OutputCount, double DurationSeconds);
}
