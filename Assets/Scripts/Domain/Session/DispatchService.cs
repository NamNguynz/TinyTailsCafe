using TinyTailsCafe.Assets.Scripts.Domain.Characters;
using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// Chọn nhân viên rảnh có Cost nhỏ nhất trên PathGraph phục vụ.
    /// Khi chưa inject graph, dùng fallback Kitchen -&gt; Indoor -&gt; Outdoor -&gt; Garden.
    /// </summary>
    public sealed class DispatchService
    {
        private PathGraph _graph;

        public DispatchService(PathGraph? graph = null, IEnumerable<string>? route = null)
        {
            _graph = graph ?? PathGraph.CreateLinearRoute(route ?? new[] { "Kitchen", "Indoor", "Outdoor", "Garden" });
        }

        public void UseGraph(PathGraph graph)
        {
            _graph = graph ?? throw new ArgumentNullException(nameof(graph));
        }

        public WaiterProfile? SelectBest(IEnumerable<WaiterProfile> waiters, string targetAreaId) =>
            waiters.Where(waiter => waiter.IsAvailable).OrderBy(waiter => TravelCost(waiter.CurrentAreaId, targetAreaId)).ThenBy(waiter => waiter.Id, StringComparer.Ordinal).FirstOrDefault();

        public Result<decimal> Cost(string fromAreaId, string toAreaId) => _graph.Cost(fromAreaId, toAreaId);

        public Result<IReadOnlyList<string>> FindPath(string fromAreaId, string toAreaId) => _graph.FindPath(fromAreaId, toAreaId);

        public Result<IReadOnlyList<string>> FindRoute(IEnumerable<string> waypoints) => _graph.FindRoute(waypoints);

        private decimal TravelCost(string fromAreaId, string targetAreaId)
        {
            Result<decimal> cost = _graph.Cost(fromAreaId, targetAreaId);
            return cost.Ok ? cost.Value : decimal.MaxValue / 4m;
        }
    }
}
