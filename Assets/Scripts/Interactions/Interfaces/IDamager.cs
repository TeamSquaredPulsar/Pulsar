using UnityEngine;

namespace Pulsar.Interactions.Interfaces
{
public interface IDamager
{
    // ReSharper disable once InconsistentNaming
    // Named this way to enforce its use on MonoBehaviours.
    // This will automatically let us get the GO
    // of the MonoBehaviour its attached to.
    GameObject gameObject { get; }
    void DealDamage(IDamageable damageable);
}
}
