// Author: Tuan
// Summary: Stores shared tile configuration, including its name, health, connectable edges, and health sprites.

using UnityEngine;

namespace Pulsar.DataClasses
{
/// <summary>
/// Scriptable object to hold data about individual tiles. Lets us reuse common
/// tile datasets and sprites.
/// </summary>
[CreateAssetMenu(fileName = "NewTileInfo", menuName = "Pulsar/Tile Info")]
public class TileInfo : ScriptableObject
{
    [Header("Common Info")]
    public string tileName;

    public float hp = 10f;

    public bool[] connectableEdges = { true, true, true, true, };

    [Header("Health Sprites (default)")]
    public TileSprites sprites;
}
}
