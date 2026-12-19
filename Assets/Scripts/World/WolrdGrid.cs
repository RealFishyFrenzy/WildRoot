using UnityEngine;

public class WorldGrid : MonoBehaviour
{
    public static WorldGrid Instance { get; private set; }

    [SerializeField] private float cellSize = 1f;

    public float CellSize => cellSize;
    public ConstructionCells ConstructionCells { get; } = new ConstructionCells();
    private readonly System.Collections.Generic.Dictionary<(Vector2Int, ConstructionLayer), PlacedConstruction> construction = new();
    public bool RoofsHidden { get; private set; }
    public void ToggleRoofs() => RoofsHidden = !RoofsHidden;
    public PlacedConstruction GetConstruction(Vector2Int cell, ConstructionLayer layer) =>
        construction.TryGetValue((cell, layer), out var placed) ? placed : null;
    public void RegisterConstruction(Vector2Int cell, ConstructionLayer layer, PlacedConstruction placed) => construction[(cell, layer)] = placed;
    public void UnregisterConstruction(Vector2Int cell, ConstructionLayer layer) => construction.Remove((cell, layer));
    public bool HasRoof(Vector3 position) { var cell = WorldToCell(position); return ConstructionCells.HasRoof(cell.x, cell.y); }
    public bool IsProtected(Vector3 position) { var cell = WorldToCell(position); return ConstructionCells.IsProtected(cell.x, cell.y); }

    private void Awake()
    {
        Instance = this;
    }

    public Vector2Int WorldToCell(Vector3 worldPosition)
    {
        int x = Mathf.FloorToInt(worldPosition.x / cellSize);
        int y = Mathf.FloorToInt(worldPosition.y / cellSize);

        return new Vector2Int(x, y);
    }

    public Vector3 CellToWorldCenter(Vector2Int cell)
    {
        float x = (cell.x * cellSize) + (cellSize / 2f);
        float y = (cell.y * cellSize) + (cellSize / 2f);

        return new Vector3(x, y, 0f);
    }
}
