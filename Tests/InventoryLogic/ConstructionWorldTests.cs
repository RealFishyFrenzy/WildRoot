using System;
using UnityEngine;

static partial class Program
{
    static ConstructionItem Piece(ConstructionKind kind, ConstructionLayer layer = ConstructionLayer.Structure) =>
        new ConstructionItem { kind = kind, layer = layer };

    static void Place(ConstructionCells cells, int x, int y, ConstructionItem item)
    {
        Check(cells.TryOccupy(x, y, item.layer));
        Check(cells.Register(x, y, item.layer, item, false));
    }

    static ConstructionCells Room(ConstructionItem door, int offset = 0)
    {
        var cells = new ConstructionCells();
        var wall = Piece(ConstructionKind.WoodenWall);
        for (int x = 0; x <= 4; x++)
            for (int y = 0; y <= 4; y++)
                if (x == 0 || x == 4 || y == 0 || y == 4)
                    Place(cells, x + offset, y, x == 2 && y == 0 ? door : wall);
        return cells;
    }

    static void RunConstructionWorldTests()
    {
        Run("All 16 connection masks update on add/remove and separate compatible families", () =>
        {
            foreach (var kind in new[] { ConstructionKind.WoodenWall, ConstructionKind.StoneWall, ConstructionKind.WoodenFence })
                for (int mask = 0; mask < 16; mask++)
                {
                    var cells = new ConstructionCells(); var item = Piece(kind);
                    Place(cells, 0, 0, item);
                    for (int i = 0; i < 4; i++)
                        if ((mask & (1 << i)) != 0)
                        { var d = ConstructionCells.Directions[i]; Place(cells, d.x, d.y, item); }
                    Check(cells.ConnectionMask(0, 0, item) == mask);
                    for (int i = 0; i < 4; i++)
                    { var d = ConstructionCells.Directions[i]; cells.Release(d.x, d.y, ConstructionLayer.Structure); }
                    Check(cells.ConnectionMask(0, 0, item) == 0);
                }
            var mixed = new ConstructionCells(); var wood = Piece(ConstructionKind.WoodenWall);
            Place(mixed, 0, 0, wood);
            Place(mixed, 0, 1, Piece(ConstructionKind.StoneWall));
            Place(mixed, 1, 0, Piece(ConstructionKind.WoodenDoor));
            Place(mixed, 0, -1, Piece(ConstructionKind.WoodenGate));
            Check(mixed.ConnectionMask(0, 0, wood) == 3);
            Check(mixed.ConnectionMask(0, 0, Piece(ConstructionKind.WoodenFence)) == 0); // horizontal gate has no north/south socket
            mixed.Release(0, -1, ConstructionLayer.Structure);
            mixed.TryOccupy(0, -1, ConstructionLayer.Structure);
            mixed.Register(0, -1, ConstructionLayer.Structure, Piece(ConstructionKind.WoodenGate), true);
            Check(mixed.ConnectionMask(0, 0, Piece(ConstructionKind.WoodenFence)) == 4);
        });
        Run("Floor, structure and roof occupancy coexist and release independently", () =>
        {
            var cells = new ConstructionCells();
            Place(cells, 1, 1, Piece(ConstructionKind.WoodenFloor, ConstructionLayer.Floor));
            Place(cells, 1, 1, Piece(ConstructionKind.WoodenWall));
            Place(cells, 1, 1, Piece(ConstructionKind.WoodenRoof, ConstructionLayer.Roof));
            Check(cells.Snapshot().Length == 3 && cells.HasRoof(1, 1));
            cells.Release(1, 1, ConstructionLayer.Structure);
            Check(cells.IsOccupied(1, 1, ConstructionLayer.Floor) && cells.HasRoof(1, 1));
            cells.Release(1, 1, ConstructionLayer.Roof);
            Check(!cells.HasRoof(1, 1) && cells.Snapshot().Length == 1);
        });
        Run("Closed doors seal rooms; opening, closing and dismantling invalidate coverage", () =>
        {
            var cells = Room(Piece(ConstructionKind.WoodenDoor));
            Check(cells.IsEnclosed(2, 2) && !cells.IsEnclosed(0, 0) && !cells.IsEnclosed(5, 2));
            Place(cells, 2, 2, Piece(ConstructionKind.WoodenRoof, ConstructionLayer.Roof));
            Check(cells.IsProtected(2, 2));
            Check(cells.SetOpen(2, 0, true));
            Check(!cells.IsEnclosed(2, 2) && cells.HasRoof(2, 2) && !cells.IsProtected(2, 2));
            Check(cells.SetOpen(2, 0, false) && cells.IsProtected(2, 2));
            cells.Release(0, 2, ConstructionLayer.Structure);
            Check(!cells.IsEnclosed(2, 2) && !cells.IsProtected(2, 2));
        });
        Run("Fences and gates do not seal rooms; negative and distant rooms remain independent", () =>
        {
            Check(!Room(Piece(ConstructionKind.WoodenGate)).IsEnclosed(2, 2));
            Check(!Room(Piece(ConstructionKind.WoodenFence)).IsEnclosed(2, 2));
            var cells = Room(Piece(ConstructionKind.WoodenDoor), -1000);
            Place(cells, 1000, 1000, Piece(ConstructionKind.StoneWall));
            Check(cells.IsEnclosed(-998, 2));
            Check(!cells.IsEnclosed(999, 999));
            Check(!cells.IsEnclosed(int.MaxValue, int.MinValue));
        });
        Run("Snapshots are detached and record changes notify existing views", () =>
        {
            var cells = new ConstructionCells(); int events = 0; cells.Changed += () => events++;
            var door = Piece(ConstructionKind.WoodenDoor);
            Check(!cells.Register(1, 1, ConstructionLayer.Structure, door, false));
            Place(cells, 1, 1, door);
            Check(events == 1);
            Check(!cells.Register(1, 1, ConstructionLayer.Structure, door, true));
            var snapshot = cells.Snapshot(); snapshot[0].open = true; snapshot[0].x = 200;
            var copy = cells.Get(1, 1, ConstructionLayer.Structure); copy.open = true;
            Check(!cells.Get(1, 1, ConstructionLayer.Structure).open);
            Check(cells.SetOpen(1, 1, true) && events == 2);
            Check(cells.SetOpen(1, 1, true) && events == 2);
            cells.Release(1, 1, ConstructionLayer.Structure);
            Check(events == 3 && cells.Snapshot().Length == 0);
        });
        Run("Each construction layer dismantles once and returns its own original item", () =>
        {
            var grid = new WorldGrid(); var cell = new Vector2Int(0, 0); var inventory = Inventory(3);
            foreach (var layer in new[] { ConstructionLayer.Floor, ConstructionLayer.Structure, ConstructionLayer.Roof })
            {
                var item = new ConstructionItem { layer = layer };
                grid.ConstructionCells.TryOccupy(0, 0, layer);
                var placed = new PlacedConstruction(); placed.Initialize(grid, cell, layer); placed.ConfirmPlacement(item);
                Check(placed.CanDismantle && placed.TryDismantle(inventory, null));
                Check(!placed.TryDismantle(inventory, _ => true));
                Check(inventory.GetQuantity(item) == 1 && !grid.ConstructionCells.IsOccupied(0, 0, layer));
            }
        });
        Run("All eight construction definitions pass through existing hand crafting", () =>
        {
            foreach (ConstructionKind kind in Enum.GetValues(typeof(ConstructionKind)))
            {
                var item = Piece(kind); var woodOrStone = Item(); var inventory = Inventory(2);
                var recipe = HandRecipe(item, 1, Ingredient(woodOrStone, 2));
                using var menu = new HandCraftingMenuState(inventory, new[] { recipe });
                menu.Select(recipe); inventory.AddItem(woodOrStone, 2);
                Check(menu.Craft() && inventory.GetQuantity(item) == 1 && inventory.GetQuantity(woodOrStone) == 0);
            }
        });
    }
}
