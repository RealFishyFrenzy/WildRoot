using System;

// A successful placement owns exactly one recovery, regardless of deferred Destroy
// or reentrant inventory notifications. A failed delivery leaves it available.
public sealed class ConstructionRecovery
{
    public ConstructionItem Item { get; }
    public bool Claimed { get; private set; }

    public ConstructionRecovery(ConstructionItem item) => Item = item;

    public bool TryRecover(PlayerInventory inventory, Func<ConstructionItem, bool> spawnDrop)
    {
        if (Claimed || Item == null || inventory == null)
            return false;

        Claimed = true;
        if (inventory.AddItem(Item, 1) || (spawnDrop != null && spawnDrop(Item)))
            return true;

        Claimed = false;
        return false;
    }
}
