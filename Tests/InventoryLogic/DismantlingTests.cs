using System.Reflection;
using UnityEngine;

static partial class Program
{
    static void RunDismantlingTests()
    {
        Run("Hammer appends enum identity and stays unbreakable despite durability settings", () =>
        {
            Check((int)ToolType.None == 0 && (int)ToolType.Axe == 1 && (int)ToolType.Pickaxe == 2 &&
                (int)ToolType.Shovel == 3 && (int)ToolType.Hoe == 4 && (int)ToolType.WateringCan == 5 &&
                (int)ToolType.FishingRod == 6 && (int)ToolType.Net == 7 && (int)ToolType.Hammer == 8);
            var hammer = Tool(false, 1, 1);
            hammer.toolType = ToolType.Hammer;
            var state = new ToolInstance(hammer);
            Check(hammer.Unbreakable && state.CanUse && !state.IsBroken);
            Check(!state.RecordUse(true) && state.CanUse && !state.IsBroken);
        });
        Run("Recovery adds exactly one original item, including reentrant and repeated requests", () =>
        {
            var item = new ConstructionItem();
            var recovery = new ConstructionRecovery(item);
            var inventory = Inventory(1);
            int drops = 0;
            inventory.Changed += () => Check(!recovery.TryRecover(inventory, _ => { drops++; return true; }));
            Check(recovery.TryRecover(inventory, _ => { drops++; return true; }));
            Check(!recovery.TryRecover(inventory, _ => { drops++; return true; }));
            Check(drops == 0 && inventory.GetQuantity(item) == 1 && recovery.Claimed);
        });
        Run("Full inventory recovers once through drop fallback without changing inventory", () =>
        {
            var item = new ConstructionItem();
            var recovery = new ConstructionRecovery(item);
            var inventory = Inventory(1);
            var blocker = Item();
            inventory.AddItem(blocker, 10);
            int drops = 0;
            Check(recovery.TryRecover(inventory, original =>
            {
                Check(original == item);
                Check(!recovery.TryRecover(inventory, _ => true));
                drops++;
                return true;
            }));
            Check(!recovery.TryRecover(inventory, _ => { drops++; return true; }));
            Check(drops == 1 && inventory.GetQuantity(blocker) == 10 && inventory.GetQuantity(item) == 0);
        });
        Run("Only confirmed placement dismantles; failed recovery retains structure and occupancy", () =>
        {
            var grid = new WorldGrid();
            var cell = new Vector2Int(-1, 2);
            var item = new ConstructionItem();
            var wall = new PlacedConstruction();
            var inventory = Inventory(1);
            var blocker = Item();
            inventory.AddItem(blocker, 10);
            Check(!wall.CanDismantle && !wall.TryDismantle(inventory, _ => true));
            grid.ConstructionCells.TryOccupy(cell.x, cell.y, ConstructionLayer.Structure);
            wall.Initialize(grid, cell, ConstructionLayer.Structure);
            Check(!wall.CanDismantle); // merely adding the component cannot grant recovery
            wall.ConfirmPlacement(item);
            Check(wall.CanDismantle);
            Check(!wall.TryDismantle(inventory, null));
            Check(!wall.TryDismantle(inventory, _ => false));
            Check(wall.CanDismantle && wall.gameObject.activeSelf &&
                grid.ConstructionCells.IsOccupied(cell.x, cell.y, ConstructionLayer.Structure));
            inventory.RemoveItem(blocker, 10);
            Check(wall.TryDismantle(inventory, null));
            Check(inventory.GetQuantity(item) == 1 && !wall.CanDismantle && !wall.gameObject.activeSelf);
            Check(!wall.TryDismantle(inventory, _ => true));
            Check(grid.ConstructionCells.TryOccupy(cell.x, cell.y, ConstructionLayer.Structure));
            typeof(PlacedConstruction).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(wall, null);
            Check(grid.ConstructionCells.IsOccupied(cell.x, cell.y, ConstructionLayer.Structure));
        });
        Run("Existing partial stack accepts recovery without needing a free inventory slot", () =>
        {
            var item = new ConstructionItem { maxStack = 5 };
            var inventory = Inventory(1);
            inventory.AddItem(item, 4);
            Check(new ConstructionRecovery(item).TryRecover(inventory, _ => throw new System.Exception("Unexpected drop")));
            Check(inventory.GetQuantity(item) == 5);
            var invalid = new ConstructionRecovery(null);
            Check(!invalid.TryRecover(inventory, _ => true) && !invalid.Claimed);
            var valid = new ConstructionRecovery(item);
            Check(!valid.TryRecover(null, _ => true) && !valid.Claimed);
        });
    }
}
