using System.Collections.Generic;
using System;

// Runtime occupancy belongs to the world grid, not to the equipped item or player.
public sealed class ConstructionCells
{
    private readonly HashSet<(int x, int y, ConstructionLayer layer)> occupied = new();
    private readonly Dictionary<(int x, int y, ConstructionLayer layer), ConstructionRecord> records = new();
    private readonly Dictionary<(int x, int y), bool> roomCache = new();
    public event Action Changed;
    public static readonly (int x, int y)[] Directions = { (0, 1), (1, 0), (0, -1), (-1, 0) };

    public bool IsOccupied(int x, int y, ConstructionLayer layer) => occupied.Contains((x, y, layer));
    public bool TryOccupy(int x, int y, ConstructionLayer layer) => occupied.Add((x, y, layer));
    public void Release(int x, int y, ConstructionLayer layer)
    {
        if (!occupied.Remove((x, y, layer))) return;
        records.Remove((x, y, layer));
        Notify();
    }

    public bool Register(int x, int y, ConstructionLayer layer, ConstructionItem item, bool vertical)
    {
        if (item == null || item.layer != layer || !IsOccupied(x, y, layer) || records.ContainsKey((x, y, layer))) return false;
        records.Add((x, y, layer), new ConstructionRecord { x = x, y = y, layer = layer, item = item, vertical = vertical });
        Notify();
        return true;
    }

    public ConstructionRecord Get(int x, int y, ConstructionLayer layer) =>
        records.TryGetValue((x, y, layer), out var record) ? record.Copy() : null;

    public ConstructionRecord[] Snapshot()
    {
        var snapshot = new List<ConstructionRecord>();
        foreach (var record in records.Values) snapshot.Add(record.Copy());
        snapshot.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y != b.y ? a.y.CompareTo(b.y) : a.layer.CompareTo(b.layer));
        return snapshot.ToArray();
    }

    public bool SetOpen(int x, int y, bool open)
    {
        if (!records.TryGetValue((x, y, ConstructionLayer.Structure), out var record) || !record.item.IsDoor) return false;
        if (record.open == open) return true;
        record.open = open;
        Notify();
        return true;
    }

    public int ConnectionMask(int x, int y, ConstructionItem item)
    {
        if (item == null || item.ConnectionFamily == 0) return 0;
        int mask = 0;
        for (int i = 0; i < Directions.Length; i++)
            if (records.TryGetValue((x + Directions[i].x, y + Directions[i].y, ConstructionLayer.Structure), out var other) &&
                other.item != null && other.item.ConnectionFamily == item.ConnectionFamily &&
                (!other.item.IsDoor || (other.vertical ? i % 2 == 0 : i % 2 == 1)))
                mask |= 1 << i;
        return mask;
    }

    private void Notify() { roomCache.Clear(); Changed?.Invoke(); }

    public bool HasRoof(int x, int y) => records.ContainsKey((x, y, ConstructionLayer.Roof));
    public bool IsProtected(int x, int y) => HasRoof(x, y) && IsEnclosed(x, y);
    public bool IsEnclosed(int x, int y)
    {
        if (roomCache.TryGetValue((x, y), out bool cached)) return cached;
        return FindRoom(x, y);
    }

    private bool FindRoom(int startX, int startY)
    {
        var seals = new HashSet<(int x, int y)>();
        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (var record in records.Values)
        {
            if (record.layer != ConstructionLayer.Structure || record.item == null || !record.item.SealsRoom || record.open) continue;
            seals.Add((record.x, record.y));
            minX = Math.Min(minX, record.x); maxX = Math.Max(maxX, record.x);
            minY = Math.Min(minY, record.y); maxY = Math.Max(maxY, record.y);
        }
        if (seals.Contains((startX, startY)) || seals.Count == 0) return false;
        var visited = new HashSet<(int x, int y)>();
        var queue = new Queue<(int x, int y)>();
        visited.Add((startX, startY)); queue.Enqueue((startX, startY));
        bool enclosed = true;
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue();
            // Escaping the seal bounds proves outdoors. The work limit also rejects
            // enormous rooms safely, without making distant buildings invalidate one another.
            if (cell.x <= minX || cell.x >= maxX || cell.y <= minY || cell.y >= maxY || visited.Count > 4096)
            { enclosed = false; break; }
            foreach (var direction in Directions)
            {
                var next = (x: cell.x + direction.x, y: cell.y + direction.y);
                if (seals.Contains(next) || !visited.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        foreach (var cell in visited) roomCache[cell] = enclosed;
        return enclosed;
    }
}
