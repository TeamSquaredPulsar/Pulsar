using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using NaughtyAttributes;
using Pulsar.DataClasses;
using Pulsar.Tiles.Extensions;
using UnityEngine;

namespace Pulsar.Tiles
{
/// <summary>
/// Stores the Rigidbody information of the tile when its created so we can
/// enable/disable or destroy/create the rigidbody as required.
/// </summary>
[Serializable]
public struct TileRbInfo
{
    public float linearDamping;
    public float angularDamping;
    public float mass;
}

/// <summary>
/// Defines shared tile behaviour, including attachment, release,
/// connectivity, highlighting, and damage handling.
/// </summary>
[RequireComponent(typeof(Collider2D),
    typeof(SpriteRenderer),
    typeof(Health)),]
public abstract class Tile : MonoBehaviour
{
    private const int k_FloatingSortingOrder = 10;

    [Header("Basic Info")]
    [SerializeField]
    private string nameOverride;

    [SerializeField]
    private Color baseColor = Color.white;

    [field: SerializeField]
    public bool IsAttached { get; private set; }

    [field: SerializeField]
    public TileInfo TileInfo { get; private set; }

    [SerializeField]
    protected Collider2D tileCollider;

    [SerializeField]
    private Rigidbody2D rigidBody;

    [Header("Health Info")]
    [SerializeField]
    protected Health health;

    [Header("Rendering")]
    [SerializeField]
    private TileSprites spritesOverride;

    [SerializeField]
    protected SpriteRenderer spriteRenderer;

    [SerializeField]
    [ReadOnly]
    private TileRbInfo rbInfo;

    public Vector2Int Cell { get; private set; }

    // 0 1 2 3 = 0 90 180 270 (counterclockwise)
    public TileRotation Rotation { get; private set; }

    public float CurrentHp => health.CurrentHealth;

    private TileSprites Sprites =>
        spritesOverride ? spritesOverride : TileInfo.sprites;

    public Sprite Sprite => spriteRenderer.sprite;
    public int SortingOrder => spriteRenderer.sortingOrder;
    public SpriteRenderer MainRenderer => spriteRenderer;

    public float Mass => rbInfo.mass;

    public Color BaseColor => baseColor;

    public string DisplayName =>
        !string.IsNullOrEmpty(nameOverride)
            ? nameOverride
            : name;

    private float MaxHp => health.MaxHealth;

    protected virtual void Awake()
    {
        //Initializing in awake to stop the chance of it being destroyed before caches
        rbInfo = new TileRbInfo
        {
            angularDamping = rigidBody.angularDamping,
            linearDamping = rigidBody.linearDamping,
            mass = rigidBody.mass,
        };
    }

    protected virtual void Start()
    {
        health.DestroyEvent += OnDead;
        health.HealthStateChanged += OnHealthStateChanged;
        RefreshSprite();
    }

    protected virtual void OnDestroy()
    {
        health.DestroyEvent -= OnDead;
        health.HealthStateChanged -= OnHealthStateChanged;
    }

    public event Action<Tile> DestroyEvent;
    public static event Action<Tile, HealthState> AnyHealthStateChanged;

    private void OnDead(Health _)
    {
        DestroyEvent?.Invoke(this);
        Destroy(gameObject);
    }

    private void OnHealthStateChanged(HealthState state)
    {
        PlayHealthStateAudio();
        RefreshSprite();
        AnyHealthStateChanged?.Invoke(this, state);
    }

    /// <summary>
    ///     Overridable function so different tiles can play different audio when
    ///     their health state changes, if they want.
    /// </summary>
    protected virtual void PlayHealthStateAudio()
    {
        // Default tiles don't play anything
    }

    protected void RefreshSprite()
    {
        Sprite next = GetCurrentSprite(health.CurrentHealthState);
        if (next)
        {
            spriteRenderer.sprite = next;
        }
    }

    [CanBeNull]
    protected virtual Sprite GetCurrentSprite(HealthState state) =>
        Sprites ? Sprites.Get(state) : null;

    public virtual void TakeDamage(float damage)
    {
        health.TakeDamage(damage);
    }

    /// <summary>
    ///     To ask whether the rotated tile can connect from dir
    ///     example: tile is true:0 false:1 false:2 false:3 (allow connections from top only)
    ///     tile.Rotation = 1 -> tile now allows connections from left
    ///     pass EdgeConnectable(3) -> (3+1)%4==0 -> true => can connect
    /// </summary>
    /// <param name="dir"></param>
    /// <returns></returns>
    public bool EdgeConnectable(TileRotation dir)
    {
        TileRotation localDir = dir.Subtract(Rotation);
        return TileInfo.connectableEdges[localDir.ToInt()];
    }

    public void Select(Color highlightColor)
    {
        Highlight(highlightColor);
        rigidBody.SetBuildRb();
        tileCollider.enabled = false;
    }

    public void Deselect()
    {
        Unhighlight();
        spriteRenderer.sortingOrder = k_FloatingSortingOrder;
        rigidBody.SetFloatRb(Vector2.zero, 0f, rbInfo);
        tileCollider.enabled = true;
        transform.SetParent(null, true);
    }

    public virtual void Attach(Vector2Int cell, TileRotation rotation)
    {
        IsAttached = true;

        Cell = cell;
        Rotation = rotation;

        // [CB] Unfortunately we need to destroy the rigidbodies in order for the
        // collider to merge with the parents collider properly.
        if (rigidBody)
        {
            rigidBody.simulated = false;
            Destroy(rigidBody);
            rigidBody = null;
        }
    }

    public virtual void Detatch(
        Vector2? velocity = null,
        float angularVelocity = 0f)
    {
        IsAttached = false;
        transform.SetParent(null);

        Vector2 selectedVel = velocity ?? Vector2.zero;
        if (!rigidBody)
        {
            rigidBody = gameObject.AddComponent<Rigidbody2D>();
        }

        rigidBody.SetFloatRb(selectedVel, angularVelocity, rbInfo);
    }

    public void Highlight(Color tint)
    {
        spriteRenderer.color = tint;
    }

    public void Unhighlight()
    {
        spriteRenderer.color = baseColor;
    }

    public void Rotate(Quaternion rotation)
    {
        transform.rotation = rotation;
        Rotation = transform.localRotation.eulerAngles.z.ToTileRotation();
    }

    public virtual IEnumerable<(string label, string value)> GetStats()
    {
        yield return ("Health", $"{CurrentHp:0} / {MaxHp:0}");
        yield return ("Mass", $"{Mass:0.##}");
    }

    public void CopyRenderStateTo(SpriteRenderer target)
    {
        target.sprite = spriteRenderer.sprite;
        target.sharedMaterial = spriteRenderer.sharedMaterial;
        target.color = spriteRenderer.color;
        target.sortingLayerID = spriteRenderer.sortingLayerID;
    }
}
}
