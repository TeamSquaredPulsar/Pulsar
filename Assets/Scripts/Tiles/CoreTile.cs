using Audune.Utils.Dictionary;
using Pulsar.DataClasses;
using Pulsar.Interactions.Interfaces;
using UnityEngine;

namespace Pulsar.Tiles
{
/// <summary>
/// Defines the ship core and exposes its directional thrust, rotation, and death explosion configuration.
/// </summary>
public class CoreTile : Tile, IThrustable, IShipCore
{
    [field: SerializeField]
    public GameObject DeathExplosionPrefab { get; private set; }

    [field: SerializeField]
    [field: SerializableDictionaryOptions(keyHeader = "Direction",
        valueHeader = "Force")]
    public SerializableDictionary<TileRotation, float> DirectionalThrust
    {
        get;
        private set;
    }

    public bool IsThrusting { get; private set; }

    [field: SerializeField]
    [Min(0f)]
    public float RotationForce { get; private set; } = 0.1f;

    public void ActivateThrust(float amount, in Rigidbody2D targetRb)
    {
        IsThrusting = true;
        //  spriteRenderer.color = Color.red;
    }

    public void DeactivateThrust()
    {
        IsThrusting = false;
        //  spriteRenderer.color = Color.white;
    }

    public void ActivateRotation(float amount, in Rigidbody2D targetRb)
    {
    }

    public void DeactivateRotation()
    {
    }
}
}
