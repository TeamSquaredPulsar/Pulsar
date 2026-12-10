using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
public interface IDamageable
{
    void TakeDamageAt(Vector2 point, float damage);
}
}
