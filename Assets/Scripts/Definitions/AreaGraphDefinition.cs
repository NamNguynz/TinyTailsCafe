using Godot;
using TinyTailsCafe.Assets.Scripts.Domain.Common;
using TinyTailsCafe.Assets.Scripts.Domain.Session;

namespace TinyTailsCafe.Assets.Scripts.Definitions
{
    /// <summary>
    /// Resource định nghĩa đồ thị khu vực. Tạo 2 instance .tres riêng cho khách và phục vụ,
    /// rồi gán vào GameService. Node/cạnh được suy từ danh sách Connections.
    /// </summary>
    [GlobalClass]
    public partial class AreaGraphDefinition : Resource
    {
        [Export]
        public string GraphName { get; set; } = "";
        [Export]
        public Godot.Collections.Array<AreaConnectionDefinition> Connections { get; set; } = new();

        public PathGraph ToPathGraph()
        {
            var graph = new PathGraph();
            foreach (AreaConnectionDefinition? connection in Connections)
            {
                if (connection is null || string.IsNullOrWhiteSpace(connection.FromAreaId) || string.IsNullOrWhiteSpace(connection.ToAreaId))
                {
                    continue;
                }

                decimal cost = Money.FromConfig(Math.Max(0.0, connection.Cost));
                graph.AddEdge(connection.FromAreaId, connection.ToAreaId, cost);
                if (connection.Bidirectional)
                {
                    graph.AddEdge(connection.ToAreaId, connection.FromAreaId, cost);
                }
            }

            return graph;
        }
    }
}
