using Audune.Utils.Dictionary;
using Pulsar.DataClasses;
using Pulsar.Interfaces;
using Pulsar.Audio;
using Pulsar.Weapons.Strategies;
using UnityEngine;

namespace Pulsar.Player
{
/// <summary>
/// Special Core Tile to allow the player to have a pintle weapon as their core.
/// @author Corey Buchan
/// @version 0.9
/// </summary>
public class PlayerCore : AutoLazerWeapon, IThrustable, IShipCore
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
    public float RotationForce { get; private set; }

    public override void TakeDamage(float damage)
    {
        if (StateManager.CurrentState == GameState.Sandbox)
        {
            damage = Mathf.Min(damage, Mathf.Max(0f, CurrentHp - 1f));
        }

        base.TakeDamage(damage);
    }

    protected override void PlayHealthStateAudio()
    {
        AudioManager.PlayOneShot(FmodEvents.Instance.ShipReduceState,
            transform.position);
    }

    public void ActivateThrust(float amount, in Rigidbody2D targetRb)
    {
        IsThrusting = true;
        //spriteRenderer.color = Color.red;
    }

    public void DeactivateThrust()
    {
        IsThrusting = false;
        // spriteRenderer.color = Color.white;
    }

    public void ActivateRotation(float amount, in Rigidbody2D targetRb)
    {
    }

    public void DeactivateRotation()
    {
    }
}
}
