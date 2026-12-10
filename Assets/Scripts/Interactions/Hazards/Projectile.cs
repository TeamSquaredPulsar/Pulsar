using System.Collections.Generic;
using Pulsar.Audio;
using UnityEngine;

namespace Pulsar.Interactions.Hazards
{
/// <summary>
///     Represents a Projectile
///     Reference: https://www.youtube.com/watch?v=2mThTAhD16M
///     @author Alfredo Luzardo
///     @version 1.1
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    [field: SerializeField]
    public float Damage { get; protected set; } = 10f;

    [SerializeField]
    protected float damageRadius = 1f;

    [SerializeField]
    protected float speed = 10f;

    [SerializeField]
    [Range(0.1f, 10f)]
    private float lifeTime = 4;

    [SerializeField]
    private GameObject hitEffectPrefab;

    [SerializeField]
    private Collider2D coll2D;

    [SerializeField]
    protected Rigidbody2D rb;

    /// <summary>
    ///     Start method.
    /// </summary>
    protected virtual void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    /// <summary>
    ///     When it collides, activate the hit effect, damage to the other,
    ///     and destroy itself
    /// </summary>
    /// <param name="collision"></param>
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // Bullets cant collide
        if (collision.gameObject.GetComponent<Projectile>())
        {
            return;
        }

        if (hitEffectPrefab != null)
        {
            ContactPoint2D contact = collision.GetContact(0);
            Instantiate(hitEffectPrefab, contact.point,
                GetHitEffectRotation(contact));
        }

        PlayAudioEffect();

        Destroy(gameObject);
    }

    // Created this so that I could change the rotation of hit effects in children
    // since it was hardcoded before and messed with the rotation of different effects
    protected virtual Quaternion GetHitEffectRotation(ContactPoint2D contact) =>
        Quaternion.LookRotation(contact.normal, Vector3.forward);

    protected virtual void PlayAudioEffect()
    {
        AudioManager.PlayOneShot(
            FmodEvents.Instance.ShipHit,
            transform.position);
    }

    private void Initialize(Collider2D parentCollider)
    {
        Physics2D.IgnoreCollision(coll2D, parentCollider);
        Rigidbody2D firingBody = parentCollider != null
            ? parentCollider.attachedRigidbody
            : null;
        Vector2 inheritedVelocity = firingBody != null
            ? firingBody.linearVelocity
            : Vector2.zero;
        rb.linearVelocity
            = inheritedVelocity + (Vector2)rb.transform.up * speed;
    }

    /// <summary>
    ///     Spawns the projectile
    /// </summary>
    /// <param name="spawnTransform"></param>
    /// <param name="parentCollider"></param>
    /// <returns></returns>
    public GameObject SpawnProjectile(
        Transform spawnTransform,
        Collider2D parentCollider)
    {
        GameObject projectile = Instantiate(gameObject,
            spawnTransform.position, Quaternion.identity);
        projectile.transform.up = spawnTransform.up;

        projectile.GetComponent<Projectile>().Initialize(parentCollider);

        Physics2D.IgnoreCollision(projectile.GetComponent<Collider2D>(),
            parentCollider);

        return projectile;
    }

    public virtual IEnumerable<(string label, string value)> GetStats()
    {
        yield return ("Damage", $"{Damage:0.#}");
    }
}
}
