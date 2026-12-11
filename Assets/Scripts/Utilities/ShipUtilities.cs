using UnityEngine;

namespace Pulsar.Utilities
{
/// <summary>
/// Provides helpers for converting grid coordinates and calculating tile rotations and world positions.
/// </summary>
public static class ShipUtilities
{
    //? [CB] Are these just casting Vector2 to Vector3?
    public static Vector3 GridToLocal(Vector2 cell) => new(cell.x, cell.y, 0f);
    public static Vector2 LocalToGrid(Vector3 local) => new(local.x, local.y);

    public static Quaternion RotateQuarterOnZAxis(int rotation) =>
        Quaternion.Euler(0f, 0f, 90f * rotation);

    public static Vector3 CellToWorld(this Vector2Int cell, Transform parent) =>
        parent.TransformPoint(ShipUtilities.GridToLocal(cell));
}
}
