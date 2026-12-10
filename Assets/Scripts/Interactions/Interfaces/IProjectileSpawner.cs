using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
public interface IProjectileSpawner
{
    Collider2D Coll2D { get; }
    GameObject ProjectilePrefab { get; }

    Collider2D ParentCollider { get; }

    GameObject SpawnProjectile(Transform spawnPoint);
}
}
