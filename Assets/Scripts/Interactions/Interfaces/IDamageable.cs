using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
/// <summary>
///     Common interface for GameObjects that are damageable.
///     @author Alfredo Luzardo
///     @version 1.0
/// </summary>
public interface IDamageable
{
    void TakeDamageAt(Vector2 point, float damage);
}
}
