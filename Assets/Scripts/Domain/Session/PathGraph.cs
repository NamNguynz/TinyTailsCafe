using TinyTailsCafe.Assets.Scripts.Domain.Common;

namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// Đồ thị khu vực thuần C#: node là AreaId, cạnh có trọng số Cost.
    /// Dùng Dijkstra có trọng số cho FindPath/Cost/FindRoute.
    /// </summary>
    public sealed class PathGraph
    {
        private const decimal Unreachable = decimal.MaxValue / 4m;
        private readonly Dictionary<string, Dictionary<string, decimal>> _edges = new(StringComparer.Ordinal);

        public IReadOnlyCollection<string> Nodes => _edges.Keys;

        public PathGraph()
        {
        }

        /// <summary>Dựng nhanh đường thẳng Kitchen -&gt; Indoor -&gt; ... khi chưa gán Resource graph.</summary>
        public static PathGraph CreateLinearRoute(IEnumerable<string> areaIds, bool bidirectional = true)
        {
            var graph = new PathGraph();
            string[] nodes = (areaIds ?? Array.Empty<string>()).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToArray();

            for (int i = 1; i < nodes.Length; i++)
            {
                graph.AddEdge(nodes[i - 1], nodes[i], 1m);
                if (bidirectional)
                {
                    graph.AddEdge(nodes[i], nodes[i - 1], 1m);
                }
            }

            return graph;
        }

        public bool Contains(string areaId) => !string.IsNullOrWhiteSpace(areaId) && _edges.ContainsKey(areaId);

        public void AddEdge(string fromAreaId, string toAreaId, decimal cost)
        {
            if (string.IsNullOrWhiteSpace(fromAreaId))
            {
                throw new ArgumentException("From area id is required.", nameof(fromAreaId));
            }

            if (string.IsNullOrWhiteSpace(toAreaId))
            {
                throw new ArgumentException("To area id is required.", nameof(toAreaId));
            }

            if (cost < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(cost), "Edge cost cannot be negative.");
            }

            if (fromAreaId == toAreaId)
            {
                return;
            }

            if (!_edges.TryGetValue(fromAreaId, out Dictionary<string, decimal>? neighbors))
            {
                neighbors = new Dictionary<string, decimal>(StringComparer.Ordinal);
                _edges[fromAreaId] = neighbors;
            }

            if (!_edges.ContainsKey(toAreaId))
            {
                _edges[toAreaId] = new Dictionary<string, decimal>(StringComparer.Ordinal);
            }

            if (!neighbors.TryGetValue(toAreaId, out decimal existing) || cost < existing)
            {
                neighbors[toAreaId] = cost;
            }
        }

        public bool TryGetEdgeCost(string fromAreaId, string toAreaId, out decimal cost)
        {
            cost = 0m;
            return _edges.TryGetValue(fromAreaId, out Dictionary<string, decimal>? neighbors) && neighbors.TryGetValue(toAreaId, out cost);
        }

        /// <summary>Đường ngắn nhất từ from đến to theo Dijkstra.</summary>
        public Result<IReadOnlyList<string>> FindPath(string fromAreaId, string toAreaId)
        {
            if (string.IsNullOrWhiteSpace(fromAreaId) || string.IsNullOrWhiteSpace(toAreaId))
            {
                return Result<IReadOnlyList<string>>.Failure("INVALID_AREA");
            }

            if (fromAreaId == toAreaId)
            {
                return Result<IReadOnlyList<string>>.Success(new[] { fromAreaId });
            }

            if (!_edges.ContainsKey(fromAreaId) || !_edges.ContainsKey(toAreaId))
            {
                return Result<IReadOnlyList<string>>.Failure("AREA_NOT_IN_GRAPH");
            }

            var distances = new Dictionary<string, decimal>(StringComparer.Ordinal);
            var previous = new Dictionary<string, string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (string node in _edges.Keys)
            {
                distances[node] = Unreachable;
            }

            distances[fromAreaId] = 0m;

            while (true)
            {
                string? current = null;
                decimal best = Unreachable;
                foreach (KeyValuePair<string, decimal> pair in distances)
                {
                    if (!visited.Contains(pair.Key) && pair.Value < best)
                    {
                        best = pair.Value;
                        current = pair.Key;
                    }
                }

                if (current is null || current == toAreaId)
                {
                    break;
                }

                visited.Add(current);
                if (!_edges.TryGetValue(current, out Dictionary<string, decimal>? neighbors))
                {
                    continue;
                }

                foreach (KeyValuePair<string, decimal> neighbor in neighbors)
                {
                    if (visited.Contains(neighbor.Key))
                    {
                        continue;
                    }

                    decimal alternative = distances[current] + neighbor.Value;
                    if (alternative < distances[neighbor.Key])
                    {
                        distances[neighbor.Key] = alternative;
                        previous[neighbor.Key] = current;
                    }
                }
            }

            if (distances[toAreaId] >= Unreachable)
            {
                return Result<IReadOnlyList<string>>.Failure("NO_PATH");
            }

            var path = new List<string>();
            string cursor = toAreaId;
            while (true)
            {
                path.Add(cursor);
                if (cursor == fromAreaId)
                {
                    break;
                }

                if (!previous.TryGetValue(cursor, out string? parent))
                {
                    return Result<IReadOnlyList<string>>.Failure("NO_PATH");
                }

                cursor = parent;
            }

            path.Reverse();
            return Result<IReadOnlyList<string>>.Success(path);
        }

        /// <summary>Tổng trọng số của đường ngắn nhất; dùng để chọn waiter gần nhất.</summary>
        public Result<decimal> Cost(string fromAreaId, string toAreaId)
        {
            Result<IReadOnlyList<string>> path = FindPath(fromAreaId, toAreaId);
            if (!path.Ok || path.Value is null)
            {
                return Result<decimal>.Failure(path.Code);
            }

            decimal total = 0m;
            for (int i = 1; i < path.Value.Count; i++)
            {
                if (!TryGetEdgeCost(path.Value[i - 1], path.Value[i], out decimal segment))
                {
                    return Result<decimal>.Failure("NO_PATH");
                }

                total += segment;
            }

            return Result<decimal>.Success(total);
        }

        /// <summary>Nối nhiều đoạnFindPath lại, ví dụ vị trí hiện tại -&gt; Kitchen -&gt; bàn.</summary>
        public Result<IReadOnlyList<string>> FindRoute(IEnumerable<string> waypoints)
        {
            if (waypoints is null)
            {
                return Result<IReadOnlyList<string>>.Failure("NO_WAYPOINTS");
            }

            string[] stops = waypoints.Where(id => !string.IsNullOrWhiteSpace(id)).ToArray();
            if (stops.Length == 0)
            {
                return Result<IReadOnlyList<string>>.Failure("NO_WAYPOINTS");
            }

            var route = new List<string> { stops[0] };
            for (int i = 1; i < stops.Length; i++)
            {
                Result<IReadOnlyList<string>> leg = FindPath(stops[i - 1], stops[i]);
                if (!leg.Ok || leg.Value is null)
                {
                    return Result<IReadOnlyList<string>>.Failure(leg.Code);
                }

                for (int j = 1; j < leg.Value.Count; j++)
                {
                    route.Add(leg.Value[j]);
                }
            }

            return Result<IReadOnlyList<string>>.Success(route);
        }
    }
}
