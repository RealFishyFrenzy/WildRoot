using System;

// Snapshot-friendly data, with no GameObject or renderer ownership. Save/load is not implemented.
[Serializable]
public sealed class ConstructionRecord
{
    public int x, y;
    public ConstructionLayer layer;
    public ConstructionItem item;
    public bool open, vertical;

    public ConstructionRecord Copy() => new ConstructionRecord
    { x = x, y = y, layer = layer, item = item, open = open, vertical = vertical };
}
