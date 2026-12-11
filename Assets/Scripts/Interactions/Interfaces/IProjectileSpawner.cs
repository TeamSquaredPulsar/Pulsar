using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
/// <summary>
/// Interface for anything that can spawn a projectile
/// </summary>
public interface IProjectileSpawner
{
    Collider2D Coll2D { get; }
    GameObject ProjectilePrefab { get; }

    Collider2D ParentCollider { get; }

    GameObject SpawnProjectile(Transform spawnPoint);
}
}
