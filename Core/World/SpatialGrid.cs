using System.Numerics;

namespace Montgisard;

public class SpatialGrid
{
    private readonly float _cellSize;
    private readonly Dictionary<(int, int), List<Agent>> _cells = new();

    public SpatialGrid(float cellSize = 35f)
    {
        _cellSize = cellSize;
    }

    public void Clear()
    {
        foreach (var list in _cells.Values)
            list.Clear();
    }

    public void Insert(Agent agent)
    {
        var key = GetCellKey(agent.Position);
        if (!_cells.TryGetValue(key, out var list))
        {
            list = new List<Agent>(16);
            _cells[key] = list;
        }
        list.Add(agent);
    }

    public void QueryRadius(Vector2 center, float radius, List<Agent> buffer)
    {
        buffer.Clear();
        int minX = (int)MathF.Floor((center.X - radius) / _cellSize);
        int maxX = (int)MathF.Floor((center.X + radius) / _cellSize);
        int minY = (int)MathF.Floor((center.Y - radius) / _cellSize);
        int maxY = (int)MathF.Floor((center.Y + radius) / _cellSize);
        float radiusSq = radius * radius;

        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                if (_cells.TryGetValue((x, y), out var list))
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        var candidate = list[i];
                        if (candidate.IsAlive && Vector2.DistanceSquared(center, candidate.Position) <= radiusSq)
                            buffer.Add(candidate);
                    }
                }
            }
        }
    }

    private (int, int) GetCellKey(Vector2 pos) =>
        ((int)MathF.Floor(pos.X / _cellSize), (int)MathF.Floor(pos.Y / _cellSize));
}
