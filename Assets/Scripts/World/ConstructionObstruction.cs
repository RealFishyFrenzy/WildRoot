using System.Collections.Generic;
using UnityEngine;

// Use the closed leaf's actual physics shape, not a whole-cell approximation.
// Trigger volumes (pickups, catch sensors and open doors) do not block passage.
public static class ConstructionObstruction
{
    public static bool IsBlocked(Collider2D door, List<Collider2D> results)
    {
        if (door == null || !door.enabled) return true;
        Physics2D.SyncTransforms();
        results.Clear();
        door.Overlap(new ContactFilter2D { useTriggers = false }, results);
        foreach (var other in results)
        {
            if (other == null || other == door || other.isTrigger || !other.enabled ||
                other.transform.IsChildOf(door.transform) || door.transform.IsChildOf(other.transform)) continue;
            var construction = other.GetComponentInParent<PlacedConstruction>();
            if (construction != null && construction.Layer != ConstructionLayer.Structure) continue;
            // Overlap queries may include touching edges. Reject genuine penetration only.
            var separation = door.Distance(other);
            if (separation.isValid && separation.distance < -0.005f) return true;
        }
        return false;
    }
}
