using EFT.Vehicle;
using UnityEngine;

namespace BtrDriver;

/// <summary>Looks for the map around the BTR, leaving out the BTR itself.</summary>
internal static class Ground
{
    private const float LookAbove = 2.2f;
    private const float LookBelow = 6;

    private static readonly int Mask = LayerMask.GetMask("Terrain", "LowPolyCollider", "DoorLowPolyCollider");
    private static readonly int MaskWithPeople = Mask | LayerMask.GetMask("HitCollider");

    public static bool Height(Vector3 position, BtrController btr, out float height)
    {
        var found = Cast(position + Vector3.up * LookAbove, Vector3.down, LookAbove + LookBelow, btr, out var hit);
        height = found ? hit.point.y : 0;
        return found;
    }

    public static bool Cast(Vector3 start, Vector3 direction, float distance, BtrController btr, out RaycastHit nearest)
    {
        return Cast(start, direction, distance, Mask, btr, out nearest);
    }

    public static bool CastAtAnyone(Vector3 start, Vector3 direction, float distance, BtrController btr, out RaycastHit nearest)
    {
        return Cast(start, direction, distance, MaskWithPeople, btr, out nearest);
    }

    private static bool Cast(Vector3 start, Vector3 direction, float distance, int mask, BtrController btr, out RaycastHit nearest)
    {
        nearest = default;
        var found = false;
        foreach (var hit in Physics.RaycastAll(start, direction, distance, mask, QueryTriggerInteraction.Ignore))
        {
            if ((!found || hit.distance < nearest.distance) && !IsOwn(hit.collider.transform, btr))
            {
                nearest = hit;
                found = true;
            }
        }

        return found;
    }

    private static bool IsOwn(Transform part, BtrController btr)
    {
        return part.IsChildOf(btr.BtrVehicle.transform)
            || part.IsChildOf(btr.BtrView.transform)
            || (btr.BtrView.PhysicsRoot != null && part.IsChildOf(btr.BtrView.PhysicsRoot));
    }
}
