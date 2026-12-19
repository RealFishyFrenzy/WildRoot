using System;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TerrainManager : MonoBehaviour
{
    public static TerrainManager Instance { get; private set; }

    [Header("Tilemap")]
    [SerializeField] private Tilemap groundTilemap;

    [Header("Terrain Tiles")]
    [SerializeField] private TileBase grassTile;
    [SerializeField] private TileBase sandTile;
    [SerializeField] private TileBase waterTile;

    private void Awake()
    {
        Instance = this;
    }

    public TerrainType GetTerrainType(Vector3 worldPosition)
    {
        if (groundTilemap == null)
            return TerrainType.None;

        Vector3Int cellPosition =
            groundTilemap.WorldToCell(worldPosition);

        TileBase tile =
            groundTilemap.GetTile(cellPosition);

        // Empty cells must not match an unassigned terrain tile reference.
        if (tile == null)
            return TerrainType.None;

        if (tile == grassTile)
            return TerrainType.Grass;

        if (tile == sandTile)
            return TerrainType.Sand;

        if (tile ==  waterTile)
            return TerrainType.Water;

        return TerrainType.None;
    }
}
