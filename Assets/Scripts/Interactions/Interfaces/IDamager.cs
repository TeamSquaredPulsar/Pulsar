using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
public interface IDamager
{
    GameObject gameObject { get; }
    void DealDamage(IDamageable damageable);
}
}
