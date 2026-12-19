using UnityEngine;
using UnityEngine.EventSystems;

// PlayerActions owns clicks and priority. This component only previews and places.
[DisallowMultipleComponent]
public sealed class ConstructionPlacement : MonoBehaviour
{
    [SerializeField, Min(0)] private float placementDistance = 3f;
    [SerializeField] private LayerMask obstacleLayers;
    [SerializeField] private int previewSortingOrder = 100;
    [SerializeField] private WorldItemDrop recoveredItemDropPrefab;

    private Hotbar hotbar;
    private SpriteRenderer preview;
    private Sprite previewSprite;
    private Texture2D previewTexture;
    private PlayerInteraction interaction;
    private ConstructionLayer dismantleLayer = ConstructionLayer.Structure;
    private bool vertical;
    private ItemData lastHintItem;

    // Called only by PlayerActions after its menu/input gate.
    public bool HandleConstructionInput()
    {
        if (!CanUseInput) return false;
        if (Input.GetKeyDown(KeyCode.H) && WorldGrid.Instance != null)
        {
            WorldGrid.Instance.ToggleRoofs();
            GameplayNotifications.Show(WorldGrid.Instance.RoofsHidden ? "Roofs hidden (H to show)." : "Roofs automatic (H to hide).");
            return true;
        }
        if (IsHammerSelected && Input.GetKeyDown(KeyCode.G))
        {
            dismantleLayer = (ConstructionLayer)(((int)dismantleLayer + 1) % 3);
            GameplayNotifications.Show($"Hammer layer: {dismantleLayer} (G to cycle).");
            return true;
        }
        if (hotbar != null && hotbar.SelectedItem is ConstructionItem item && item.IsDoor && Input.GetKeyDown(KeyCode.R))
        {
            vertical = !vertical;
            GameplayNotifications.Show(vertical ? "Doorway: north–south." : "Doorway: east–west.");
            return true;
        }
        return false;
    }

    public void Bind(Hotbar selectedHotbar)
    {
        hotbar = selectedHotbar;
        interaction = GetComponent<PlayerInteraction>();
    }

    private bool CanUseInput => isActiveAndEnabled &&
        PlayerController.Instance != null && PlayerController.Instance.ControlsEnabled &&
        Time.timeScale > 0f &&
        !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

    private void LateUpdate()
    {
        if (CanUseInput && hotbar != null && hotbar.SelectedItem != lastHintItem)
        {
            lastHintItem = hotbar.SelectedItem;
            if (IsHammerSelected)
                GameplayNotifications.Show($"Hammer: {dismantleLayer}. G changes layer; click dismantles.");
            else if (lastHintItem is ConstructionItem selected)
                GameplayNotifications.Show(selected.IsDoor ? "Click to build. R rotates; E opens/closes." :
                    selected.layer == ConstructionLayer.Roof ? "Build roofs inside enclosed rooms. H toggles visibility." : "Click to build. Hammer recovers placed pieces.");
        }
        if (CanUseInput && IsHammerSelected && Camera.main != null)
        {
            PlacedConstruction target = FindConstruction(Camera.main.ScreenToWorldPoint(Input.mousePosition));
            if (target != null && WithinInteractionDistance(target))
            {
                EnsurePreview();
                preview.gameObject.SetActive(true);
                preview.transform.position = target.CellCenter;
                preview.transform.localScale = new Vector3(target.CellSize, target.CellSize, 1f);
                preview.color = new Color(1f, 0f, 0f, 0.6f);
            }
            else
                HidePreview();
            return;
        }

        ConstructionItem item = hotbar != null ? hotbar.SelectedItem as ConstructionItem : null;
        WorldGrid grid = WorldGrid.Instance;
        if (!CanUseInput || item == null || Camera.main == null || !HasValidGrid(grid))
        {
            HidePreview();
            return;
        }

        Vector2Int cell = grid.WorldToCell(Camera.main.ScreenToWorldPoint(Input.mousePosition));
        Vector3 center = grid.CellToWorldCenter(cell);
        bool valid = Validate(item, grid, cell, center) == null;
        EnsurePreview();
        preview.gameObject.SetActive(true);
        preview.transform.position = center;
        preview.transform.localScale = new Vector3(grid.CellSize, grid.CellSize, 1f);
        preview.color = valid ? new Color(0f, 1f, 0f, 0.45f) : new Color(1f, 0f, 0f, 0.45f);
    }

    public bool TryPlace(PlayerInventory inventory, Hotbar selectedHotbar, Vector3 mousePosition)
    {
        if (!CanUseInput)
            return false;
        ConstructionItem item = selectedHotbar != null ? selectedHotbar.SelectedItem as ConstructionItem : null;
        int slotIndex = selectedHotbar != null ? selectedHotbar.SelectedSlot : -1;
        if (item == null || inventory == null ||
            inventory.GetSlot(slotIndex) != selectedHotbar.SelectedInventorySlot)
            return Fail("Construction inventory is not configured.");

        WorldGrid grid = WorldGrid.Instance;
        if (!HasValidGrid(grid))
            return Fail("Construction grid is not configured.");
        Vector2Int cell = grid.WorldToCell(mousePosition);
        Vector3 center = grid.CellToWorldCenter(cell);
        string failure = Validate(item, grid, cell, center);
        if (failure != null)
            return Fail(failure);

        // Reserve before instantiation: prefab lifecycle callbacks cannot reuse this cell.
        if (!grid.ConstructionCells.TryOccupy(cell.x, cell.y, item.layer))
            return Fail("A structure already occupies this cell.");

        GameObject placed = null;
        PlacedConstruction reservation = null;
        bool committed = false;
        try
        {
            placed = Instantiate(item.structurePrefab, center, Quaternion.identity);
            reservation = placed.GetComponent<PlacedConstruction>();
            if (reservation == null)
                reservation = placed.AddComponent<PlacedConstruction>();
            reservation.Initialize(grid, cell, item.layer);
            // Recheck after prefab Awake/OnEnable; never consume a replacement stack.
            if (selectedHotbar.SelectedSlot != slotIndex ||
                !inventory.TryConsumeFromSlot(slotIndex, item))
                return Fail("The selected construction item changed.");
            committed = true;
            reservation.ConfirmPlacement(item, vertical);
            return true;
        }
        finally
        {
            if (!committed)
            {
                if (reservation != null)
                    reservation.Release();
                else
                    grid.ConstructionCells.Release(cell.x, cell.y, item.layer);
                if (placed != null)
                {
                    placed.SetActive(false);
                    Destroy(placed);
                }
            }
        }
    }

    private bool IsHammerSelected => hotbar != null &&
        hotbar.SelectedItem is ToolItem tool && tool.toolType == ToolType.Hammer;

    private bool WithinInteractionDistance(PlacedConstruction target)
    {
        if (interaction == null || !interaction.isActiveAndEnabled)
            return false;
        float distance = interaction.InteractionDistance;
        return distance >= 0f && !float.IsNaN(distance) && !float.IsInfinity(distance) &&
            Vector2.Distance(transform.position, target.CellCenter) <= distance;
    }

    private PlacedConstruction FindConstruction(Vector3 position)
    {
        var grid = WorldGrid.Instance;
        if (!HasValidGrid(grid)) return null;
        var candidate = grid.GetConstruction(grid.WorldToCell(position), dismantleLayer);
        return candidate != null && candidate.CanDismantle ? candidate : null;
    }

    public bool TryDismantle(PlayerInventory inventory, Vector3 mousePosition)
    {
        if (!CanUseInput || !IsHammerSelected)
            return false;
        PlacedConstruction target = FindConstruction(mousePosition);
        if (target == null)
            return Fail($"No placed {dismantleLayer} here. G cycles hammer layers.");
        if (!WithinInteractionDistance(target))
            return Fail("Structure is outside interaction distance.");

        Vector3 position = target.CellCenter;
        bool dropped = false;
        bool recovered = target.TryDismantle(inventory, item =>
        {
            dropped = TrySpawnRecovery(item, position);
            return dropped;
        });
        if (!recovered)
            return Fail("Cannot recover this structure. Check inventory and recovery drop setup.");

        HidePreview();
        GameplayNotifications.Show(dropped ? "Structure dismantled — recovered item dropped." :
            "Structure dismantled — item recovered.");
        return true;
    }

    private bool TrySpawnRecovery(ConstructionItem item, Vector3 position)
    {
        if (recoveredItemDropPrefab == null || !recoveredItemDropPrefab.enabled ||
            !recoveredItemDropPrefab.gameObject.activeSelf)
            return false;
        WorldItemDrop drop = null;
        try
        {
            drop = Instantiate(recoveredItemDropPrefab, position, Quaternion.identity);
            drop.Setup(item, 1);
            return true;
        }
        catch (System.Exception exception)
        {
            // A failed fallback must not leave both a partial drop and a recoverable wall.
            if (drop != null)
            {
                drop.gameObject.SetActive(false);
                Destroy(drop.gameObject);
            }
            Debug.LogException(exception, this);
            return false;
        }
    }

    private string Validate(ConstructionItem item, WorldGrid grid, Vector2Int cell, Vector3 center)
    {
        if (item.layer < ConstructionLayer.Floor || item.layer > ConstructionLayer.Roof)
            return "Invalid construction layer.";
        if (item.structurePrefab == null || !item.structurePrefab.activeSelf)
            return "Construction prefab is not configured.";
        if (float.IsNaN(placementDistance) || float.IsInfinity(placementDistance) || placementDistance < 0f)
            return "Construction distance is not configured.";
        if (Vector2.Distance(transform.position, center) > placementDistance)
            return "Too far away to build.";
        if (TerrainManager.Instance == null || !item.AllowsTerrain(TerrainManager.Instance.GetTerrainType(center)))
            return "Cannot build on this terrain.";
        if (grid.ConstructionCells.IsOccupied(cell.x, cell.y, item.layer))
            return "This construction layer is occupied.";
        // Roofs occupy overhead space, so objects/player below them are compatible.
        // Existing roofs remain recoverable if a room is subsequently opened.
        if (item.layer == ConstructionLayer.Roof)
            return grid.ConstructionCells.IsEnclosed(cell.x, cell.y) ? null : "Roofs require an enclosed room with closed doors.";

        // Slight inset avoids rejecting adjacent grid cells because their edges touch.
        Vector2 size = Vector2.one * (grid.CellSize * 0.98f);
        Bounds footprint = new Bounds(center, new Vector3(size.x, size.y, 100f));
        Collider2D[] playerColliders = GetComponentsInChildren<Collider2D>();
        bool hasPlayerBody = false;
        foreach (Collider2D collider in playerColliders)
        {
            if (!collider.enabled || collider.isTrigger)
                continue;
            hasPlayerBody = true;
            if (item.layer == ConstructionLayer.Structure && footprint.Intersects(collider.bounds))
                return "Cannot build on the player.";
        }
        if (!hasPlayerBody)
            return "Construction requires a player collider.";
        if (obstacleLayers.value == 0)
            return "Construction obstacle layers are not configured.";
        // Include triggers on explicitly selected obstacle layers, regardless of global query settings.
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(obstacleLayers);
        var obstacles = new System.Collections.Generic.List<Collider2D>();
        Physics2D.OverlapBox(center, size, 0f, filter, obstacles);
        foreach (var obstacle in obstacles)
        {
            var construction = obstacle.GetComponentInParent<PlacedConstruction>();
            if (construction != null) continue; // same-layer overlap was checked against authoritative occupancy
            if (item.layer == ConstructionLayer.Floor && obstacle.GetComponentInParent<PlayerController>() != null) continue;
            return "Something is blocking construction.";
        }
        return null;
    }

    private static bool HasValidGrid(WorldGrid grid) => grid != null &&
        grid.CellSize > 0f && !float.IsInfinity(grid.CellSize) && !float.IsNaN(grid.CellSize);

    private static bool Fail(string message)
    {
        GameplayNotifications.Show(message, "construction-placement");
        return false;
    }

    private void EnsurePreview()
    {
        if (preview != null)
            return;
        // A plain cell overlay needs no artwork, prefab scripts, colliders, or gameplay state.
        previewTexture = new Texture2D(1, 1);
        previewTexture.SetPixel(0, 0, Color.white);
        previewTexture.Apply();
        previewSprite = Sprite.Create(previewTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        preview = new GameObject("Construction Preview").AddComponent<SpriteRenderer>();
        preview.sprite = previewSprite;
        preview.sortingOrder = previewSortingOrder;
    }

    private void HidePreview()
    {
        if (preview != null)
            preview.gameObject.SetActive(false);
    }

    private void OnDisable() => HidePreview();

    private void OnDestroy()
    {
        if (preview != null) Destroy(preview.gameObject);
        if (previewSprite != null) Destroy(previewSprite);
        if (previewTexture != null) Destroy(previewTexture);
    }
}
