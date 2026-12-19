using UnityEngine;

// Added by placement; releases the reservation on scene unload or external removal.
public sealed class PlacedConstruction : MonoBehaviour
{
    private WorldGrid grid;
    private Vector2Int cell;
    private ConstructionLayer layer;
    private ConstructionRecovery recovery;
    public ConstructionItem Item => recovery?.Item;
    public WorldGrid Grid => grid;
    public Vector2Int Cell => cell;
    public ConstructionLayer Layer => layer;

    public bool CanDismantle => grid != null &&
        recovery != null && recovery.Item != null && !recovery.Claimed &&
        grid.ConstructionCells.IsOccupied(cell.x, cell.y, layer);
    public Vector3 CellCenter => grid != null ? grid.CellToWorldCenter(cell) : transform.position;
    public float CellSize => grid != null ? grid.CellSize : 0f;

    // Only called after the selected inventory item has actually been consumed.
    public void ConfirmPlacement(ConstructionItem item, bool vertical = false)
    {
        if (recovery == null && grid != null)
        {
            recovery = new ConstructionRecovery(item);
            grid.RegisterConstruction(cell, layer, this);
            grid.ConstructionCells.Register(cell.x, cell.y, layer, item, vertical);
            var view = GetComponent<ConstructionView>();
            if (view == null) view = gameObject.AddComponent<ConstructionView>();
            view.Bind(this);
        }
    }

    public bool TryDismantle(PlayerInventory inventory, System.Func<ConstructionItem, bool> spawnDrop)
    {
        if (!CanDismantle || !recovery.TryRecover(inventory, spawnDrop))
            return false;

        Release();
        // Disable colliders immediately; Destroy is deferred until the end of the frame.
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    public void Initialize(WorldGrid owner, Vector2Int position, ConstructionLayer identity)
    {
        grid = owner;
        cell = position;
        layer = identity;
    }

    public void Release()
    {
        if (grid != null)
        {
            grid.UnregisterConstruction(cell, layer);
            grid.ConstructionCells.Release(cell.x, cell.y, layer);
        }
        grid = null;
    }

    private void OnDestroy() => Release();
}
