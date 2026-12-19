using UnityEngine;

[CreateAssetMenu(fileName = "NewConstructionItem", menuName = "Items/Construction Item")]
public class ConstructionItem : ItemData
{
    [Header("One-cell construction")]
    public ConstructionLayer layer = ConstructionLayer.Structure;
    public GameObject structurePrefab;
    public TerrainType[] allowedTerrain = { TerrainType.Grass, TerrainType.Sand };
    public ConstructionKind kind;
    [Header("Connections: N=1, E=2, S=4, W=8 (16 sprites)")]
    public Sprite[] connectedSprites;
    [Header("Door/gate: horizontal closed/open, vertical closed/open")]
    public Sprite[] doorwaySprites;

    public bool IsDoor => kind == ConstructionKind.WoodenDoor || kind == ConstructionKind.WoodenGate;
    public int ConnectionFamily => kind == ConstructionKind.WoodenWall || kind == ConstructionKind.StoneWall ||
        kind == ConstructionKind.WoodenDoor ? 1 : kind == ConstructionKind.WoodenFence || kind == ConstructionKind.WoodenGate ? 2 : 0;
    public bool SealsRoom => kind == ConstructionKind.WoodenWall || kind == ConstructionKind.StoneWall || kind == ConstructionKind.WoodenDoor;

    public bool AllowsTerrain(TerrainType terrain)
    {
        if (terrain == TerrainType.None || allowedTerrain == null)
            return false;
        foreach (TerrainType allowed in allowedTerrain)
            if (allowed == terrain)
                return true;
        return false;
    }
}
