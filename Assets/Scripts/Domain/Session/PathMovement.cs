namespace TinyTailsCafe.Assets.Scripts.Domain.Session
{
    /// <summary>
    /// Tiến triển của một agent đi dọc PathGraph. Cost của cạnh là quãng đường;
    /// quãng đường đi được trong tick = delta * speed. Không chứa Godot type.
    /// </summary>
    public sealed class PathMovement
    {
        private IReadOnlyList<string> _path = Array.Empty<string>();
        private int _segmentIndex;
        private double _segmentProgress;

        public IReadOnlyList<string> Path => _path;
        public string? CurrentAreaId => _path.Count == 0 ? null : _path[_segmentIndex];
        public string? DestinationAreaId => _path.Count == 0 ? null : _path[_path.Count - 1];
        public bool HasRoute => _path.Count > 0;
        public bool HasArrived => HasRoute && _segmentIndex >= _path.Count - 1;
        public double SegmentProgress => _segmentProgress;

        public void SetPath(IReadOnlyList<string> path)
        {
            _path = path is null ? Array.Empty<string>() : path.ToArray();
            _segmentIndex = 0;
            _segmentProgress = 0.0;
        }

        public void Clear()
        {
            _path = Array.Empty<string>();
            _segmentIndex = 0;
            _segmentProgress = 0.0;
        }

        /// <summary>Trả về true nếu vừa tới đích trong tick này.</summary>
        public bool Tick(double deltaSeconds, double speed, PathGraph graph)
        {
            if (!HasRoute || HasArrived || graph is null)
            {
                return false;
            }

            double travel = Math.Max(0.0, deltaSeconds) * Math.Max(0.0, speed);
            bool arrivedNow = false;

            while (travel > 0.0 && !HasArrived)
            {
                string from = _path[_segmentIndex];
                string to = _path[_segmentIndex + 1];
                if (!graph.TryGetEdgeCost(from, to, out decimal cost))
                {
                    Clear();
                    return false;
                }

                double needed = Math.Max(0.0, (double)cost - _segmentProgress);
                if (travel < needed)
                {
                    _segmentProgress += travel;
                    travel = 0.0;
                    continue;
                }

                travel -= needed;
                _segmentIndex++;
                _segmentProgress = 0.0;
                if (HasArrived)
                {
                    arrivedNow = true;
                }
            }

            return arrivedNow;
        }
    }
}
