using UnityEngine;

// Rendering and physics adapter; construction identity and door state live in the grid records.
public sealed class ConstructionView : MonoBehaviour, IInteractable, IInteractionPrompt
{
    private PlacedConstruction placed;
    private ConstructionCells cells;
    private SpriteRenderer sprite;
    private BoxCollider2D body;
    private readonly System.Collections.Generic.List<Collider2D> obstructionHits = new();
    public bool IsDoor => placed != null && placed.Item != null && placed.Item.IsDoor;
    private ConstructionRecord Record => placed != null && cells != null ? cells.Get(placed.Cell.x, placed.Cell.y, placed.Layer) : null;
    public string InteractionLabel => IsDoor ? (Record?.open == true ? "Close " : "Open ") + placed.Item.itemName : null;

    public void Bind(PlacedConstruction owner)
    {
        if (cells != null) cells.Changed -= Refresh;
        placed = owner;
        cells = owner.Grid.ConstructionCells;
        sprite = GetComponent<SpriteRenderer>();
        body = GetComponent<BoxCollider2D>();
        cells.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        var record = Record;
        if (record == null || sprite == null) return;
        ConstructionItem item = record.item;
        if (item.IsDoor && item.doorwaySprites != null && item.doorwaySprites.Length == 4)
            sprite.sprite = item.doorwaySprites[(record.vertical ? 2 : 0) + (record.open ? 1 : 0)];
        else if (item.connectedSprites != null && item.connectedSprites.Length == 16)
            sprite.sprite = item.connectedSprites[cells.ConnectionMask(record.x, record.y, item)];
        sprite.sortingOrder = record.layer == ConstructionLayer.Floor ? -1 : record.layer == ConstructionLayer.Roof ? 30 : 5;
        if (body != null)
        {
            body.enabled = record.layer == ConstructionLayer.Structure;
            body.isTrigger = record.open;
            if (item.IsDoor)
            {
                body.size = record.vertical ? new Vector2(0.22f, 0.96f) : new Vector2(0.96f, 0.22f);
                body.offset = record.vertical ? Vector2.zero : new Vector2(0f, -0.18f);
            }
            // The open doorway stays queryable for E without blocking movement.
        }
    }

    public void Interact()
    {
        if (!IsDoor || PlayerController.Instance == null || !PlayerController.Instance.ControlsEnabled || Time.timeScale <= 0f) return;
        var record = Record;
        if (record == null) return;
        if (record.open && DoorwayBlocked())
        {
            GameplayNotifications.Show("Doorway is blocked.", "construction-door");
            return;
        }
        cells.SetOpen(record.x, record.y, !record.open);
    }

    private bool DoorwayBlocked()
    {
        return ConstructionObstruction.IsBlocked(body, obstructionHits);
    }

    private void LateUpdate()
    {
        if (placed == null || placed.Grid == null || placed.Layer != ConstructionLayer.Roof || sprite == null) return;
        var player = PlayerController.Instance;
        bool inside = player != null && placed.Grid.HasRoof(player.transform.position);
        sprite.color = new Color(1, 1, 1, placed.Grid.RoofsHidden ? 0f : inside ? 0.15f : 1f);
    }

    private void OnDestroy() { if (cells != null) cells.Changed -= Refresh; }
}
