using UnityEngine;

namespace Pulsar.Utilities
{
/// <summary>
/// Helper class for handling Vector2Int and Vector2 functionality that do not
/// exist within Unity
/// </summary>
public static class Vector2Extensions
{
    public static Vector2Int ToVector2Int(this Vector2 vector2) =>
        new(Mathf.RoundToInt(vector2.x), Mathf.RoundToInt(vector2.y));
    public static Vector2Int ToVector2Int(this Vector3 vector3) =>
        new(Mathf.RoundToInt(vector3.x), Mathf.RoundToInt(vector3.y));

    public static Vector2 ToVector2(this Vector2Int vector2) =>
        new (vector2.x, vector2.y);

    /// <summary>
    /// Adds the given value to both x and y of the Vector2
    /// </summary>
    /// <param name="vec"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    public static Vector2 Add(ref this Vector2 vec, float value)
    {
        vec.x += value;
        vec.y += value;
        return vec;
    }
}
}

