static partial class Program
{
    static void RunConstructionTests()
    {
        Run("Construction reserves cells once and separates coordinates/layers/worlds", () =>
        {
            var cells = new ConstructionCells();
            Check(cells.TryOccupy(-2, 4, ConstructionLayer.Structure));
            Check(!cells.TryOccupy(-2, 4, ConstructionLayer.Structure));
            Check(cells.IsOccupied(-2, 4, ConstructionLayer.Structure));
            Check(!cells.IsOccupied(4, -2, ConstructionLayer.Structure));
            Check(!cells.IsOccupied(-2, 4, ConstructionLayer.Floor));
            Check(cells.TryOccupy(-2, 4, ConstructionLayer.Roof));
            Check(!new ConstructionCells().IsOccupied(-2, 4, ConstructionLayer.Structure));
            cells.Release(-2, 4, ConstructionLayer.Structure);
            Check(cells.TryOccupy(-2, 4, ConstructionLayer.Structure));
            Check(cells.IsOccupied(-2, 4, ConstructionLayer.Roof));
        });
        Run("Construction terrain permissions reject missing terrain and honor configuration", () =>
        {
            var wall = new ConstructionItem();
            Check(wall.layer == ConstructionLayer.Structure);
            Check(wall.AllowsTerrain(TerrainType.Grass) && wall.AllowsTerrain(TerrainType.Sand));
            Check(!wall.AllowsTerrain(TerrainType.Water) && !wall.AllowsTerrain(TerrainType.None));
            wall.allowedTerrain = new[] { TerrainType.Water, TerrainType.None };
            Check(wall.AllowsTerrain(TerrainType.Water) && !wall.AllowsTerrain(TerrainType.None));
            Check(!wall.AllowsTerrain(TerrainType.Grass));
            wall.allowedTerrain = null;
            Check(!wall.AllowsTerrain(TerrainType.Grass));
        });
        Run("Construction consumes only selected stack and immediately notifies UI", () =>
        {
            var inventory = Inventory(10);
            var wall = new ConstructionItem { maxStack = 2 };
            inventory.AddItem(wall, 4);
            inventory.TryMoveOrSwap(1, 9);
            int changes = 0;
            inventory.Changed += () => changes++;
            Check(inventory.TryConsumeFromSlot(9, wall));
            Check(changes == 1 && inventory.GetSlot(9).quantity == 1 && inventory.GetSlot(0).quantity == 2);
            Check(inventory.TryConsumeFromSlot(9, wall));
            Check(changes == 2 && inventory.GetSlot(9).IsEmpty && inventory.GetQuantity(wall) == 2);
            Check(!inventory.TryConsumeFromSlot(9, wall));
            Check(changes == 2 && inventory.GetQuantity(wall) == 2);
        });
        Run("Stale or invalid construction consumption leaves inventory untouched", () =>
        {
            var inventory = Inventory(2);
            var wall = new ConstructionItem();
            var other = Item();
            inventory.AddItem(wall, 2);
            inventory.AddItem(other);
            int changes = 0;
            inventory.Changed += () => changes++;
            Check(!inventory.TryConsumeFromSlot(-1, wall));
            Check(!inventory.TryConsumeFromSlot(2, wall));
            Check(!inventory.TryConsumeFromSlot(0, null));
            Check(!inventory.TryConsumeFromSlot(0, wall, 0));
            Check(!inventory.TryConsumeFromSlot(0, wall, -1));
            Check(!inventory.TryConsumeFromSlot(0, wall, 3));
            Check(!inventory.TryConsumeFromSlot(1, wall));
            Check(changes == 0 && inventory.GetQuantity(wall) == 2 && inventory.GetQuantity(other) == 1);
        });
        Run("Wooden walls craft through existing hand menu and move to hotbar intact", () =>
        {
            var wood = Item();
            var wall = new ConstructionItem { itemName = "Wooden Wall" };
            var inventory = Inventory(10);
            // Fixture quantities only; production recipe costs remain Inspector-authored.
            var recipe = HandRecipe(wall, 2, Ingredient(wood, 3));
            using var menu = new HandCraftingMenuState(inventory, new[] { recipe });
            menu.Select(recipe);
            Check(!menu.Craft());
            inventory.AddItem(wood, 3);
            Check(menu.Craft() && inventory.GetQuantity(wood) == 0 && inventory.GetQuantity(wall) == 2);
            Check(inventory.TryMoveOrSwap(0, 9));
            Check(inventory.GetSlot(9).item == wall && inventory.GetSlot(9).quantity == 2);
            Check(inventory.TryConsumeFromSlot(9, wall) && inventory.GetQuantity(wall) == 1);
        });
    }
}
