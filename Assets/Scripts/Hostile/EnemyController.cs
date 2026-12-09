using System;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using Pulsar.Hostile.Behaviors;
using Pulsar.Player;
using Pulsar.Ship;
using Pulsar.Utilities;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

[RequireComponent(typeof(ShipManager))]
public partial class EnemyController : MonoBehaviour
{
    public static event Action<EnemyController, int> EnemyDefeatedEvent;

    public static IReadOnlyCollection<EnemyController> ActiveEnemies =>
        _activeEnemies;

    [SerializeField]
    private EnemyInfo enemyInfo;

    [SerializeField]
    private ShipManager shipManager;

    private const float MinDistance = 0.001f;
    private const float TileHalfDiagonal = 0.7071f;

    private static readonly HashSet<EnemyController> _activeEnemies = new();

    [SerializeField]
    private Rigidbody2D rb;

    [FormerlySerializedAs("_movePID")]
    [Header("PID Tuning")]
    [Tooltip("Movement positioning/breaking strength")]
    [AllowNesting]
    [SerializeField]
    private PIDParams movePID = new(1.0f, 1.2f, 0f);

    [Tooltip("Turning positioning/breaking strength")]
    [AllowNesting]
    [SerializeField]
    private PIDParams turnPID = new(0.08f, 0.04f, .001f);

    // Obstacle avoidance, like a driver: "headlights" sweep ahead along where
    // the ship is moving and it swerves around what's in its lane, and a
    // "personal space" circle pushes it away from anything that gets close
    // from the side. Obstacles are everything solid except this ship, the
    // player's ship and bullets.
    [Header("Obstacle Avoidance")]
    [Tooltip("Seconds ahead the enemy looks along where it's moving. " +
             "Faster = looks further.")]
    [Min(0f)]
    [SerializeField]
    private float lookAheadSeconds = 1f;

    [Tooltip("The shortest look-ahead distance, used when slow or stopped.")]
    [Min(0f)]
    [SerializeField]
    private float minLookAhead = 3f;

    [Tooltip("Anything closer than this to the hull gets pushed away from.")]
    [Min(0.01f)]
    [SerializeField]
    private float personalSpace = 1.5f;

    [Tooltip("How hard it swerves around something in its path.")]
    [Min(0f)]
    [SerializeField]
    private float swerveStrength = 1f;

    [Tooltip("How hard it pushes away from things inside its personal space.")]
    [Min(0f)]
    [SerializeField]
    private float personalSpacePush = 1f;

    [Header("Ship bleed-out")]
    [Tooltip("Amount of blocks a ship has to have remaining (counting core), " +
             "before starting to take tick damage")]
    [Min(1f)]
    [SerializeField]
    private float tileBleedThresh = 1f;

    [Tooltip("Bleed-out damage scalar")]
    [Min(0.01f)]
    [SerializeField]
    private float bleedDmgScalar = 2f;

    [Tooltip("Time in seconds between bleed-out damage ticks")]
    [Min(0.01f)]
    [SerializeField]
    private float bleedTickInterval = 1f;

    [Header("Debug (read only)")]
    [Tooltip("The combat behaviour this enemy kept, and its current state.")]
    [SerializeField]
    private string currentBehavior;

    private Vector3 _trackedAimDir;
    private float _rangeOffset;

    private Transform _playerTransform;
    private Coroutine _bleedOutCoroutine;

    public float PlayerRadius => _playerTransform
        ? CalculateRadius(_playerTransform)
        : 2f;

    // The one Fighter/Bombard/Orbit this enemy kept, or null to fight the
    // old way (chase to stopping distance and hold).
    private EnemyCombatBehavior _behavior;

    private EnemyMovement _movement;

    private int _lastChildCount = -1;

    public float HullClearance => Radius + PlayerRadius;

    public float EffectiveRetreatDistance =>
        enemyInfo.retreatDistance + HullClearance;

    public float EffectiveStoppingDistance =>
        Mathf.Max(EffectiveRetreatDistance,
            enemyInfo.stoppingDistance + _rangeOffset + HullClearance);

    public float EffectiveShootingRange =>
        Mathf.Max(EffectiveRetreatDistance + 0.5f,
            enemyInfo.shootingRange + _rangeOffset + HullClearance);

    public float Radius { get; private set; }

    // Read-only, so a station can check a prefab's PressureScore before spawning it.
    public EnemyInfo Info => enemyInfo;

    public Vector2 Position => rb.position;
    public Vector2 Forward => transform.up;
    public Vector2 Velocity => rb.linearVelocity;
    public float RangeOffset => _rangeOffset;

    private void Awake()
    {
        _warpProperties = new MaterialPropertyBlock();
        if (warpInEnabled)
        {
            HideWarpThrusters();
        }

        if (!rb)
        {
            Debug.LogError(
                $"Rigidbody of {gameObject.name} should have been auto-attached!");
            rb = GetComponent<Rigidbody2D>();
        }

        if (!shipManager)
        {
            shipManager = GetComponent<ShipManager>();
        }

        if (transform.childCount != _lastChildCount)
        {
            RefreshRadius();
        }

        _movement = new EnemyMovement(this);

        // Smooth the ship and its tiles between physics steps so they
        // don't stutter on frames where physics doesn't run.
        foreach (Rigidbody2D body in GetComponentsInChildren<Rigidbody2D>())
        {
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        shipManager.ShipDestroyedEvent += HandleShipDestroyed;
        PickRandomBehavior();
    }

    // If this prefab carries combat behaviours, keeps one at random and
    // removes the rest, so the same prefab can be a Fighter one game and an
    // Orbit the next. With none, the enemy keeps its old chase-and-hold.
    private void PickRandomBehavior()
    {
        EnemyCombatBehavior[] options
            = GetComponents<EnemyCombatBehavior>();
        if (options.Length == 0)
        {
            currentBehavior = "None (chase and hold)";
            return;
        }

        _behavior = options[Random.Range(0, options.Length)];
        foreach (EnemyCombatBehavior option in options)
        {
            if (option != _behavior)
            {
                Destroy(option);
            }
        }

        _behavior.ResetCycle();
        currentBehavior = _behavior.CurrentStateName;
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null)
        {
            throw new InvalidOperationException("Player not found");
        }

        _playerTransform = playerObj.transform;
        Vector2 arrivalDirection = _playerTransform.position - transform.position;
        if (arrivalDirection.sqrMagnitude > MinDistance * MinDistance)
        {
            float arrivalAngle = Mathf.Atan2(arrivalDirection.y,
                arrivalDirection.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, arrivalAngle);
            rb.rotation = arrivalAngle;
        }

        _movement.InitWeaveOffset();
        _rangeOffset = Random.Range(-enemyInfo.rangeVariance,
            enemyInfo.rangeVariance);
        _trackedAimDir = transform.up;
        _warpPending = warpInEnabled;
    }

    public void RefreshRadius()
    {
        Radius = CalculateRadius(transform);
        _lastChildCount = transform.childCount;
    }

    // Movement runs on the physics clock so the tiles, which are joined
    // to the ship by physics, move in step with it instead of lagging behind.
    private void FixedUpdate()
    {
        CheckBleedOut();

        if (_movement.TickLaunch())
        {
            return;
        }

        if (_behavior)
        {
            _behavior.Tick(this, PlayerController.PlayerPosition,
                Time.fixedDeltaTime);
            currentBehavior = _behavior.CurrentStateName;
            return;
        }

        GetPlayerDirection(out Vector3 dirToPlayer, out float distance);

        //Separate enemy targeting from exact player position to make the enemy less snappy

        float maxTargetingSpeed = enemyInfo.maxAimTrackSpeed * Mathf.Deg2Rad
            * Time.fixedDeltaTime;
        _trackedAimDir = Vector3.RotateTowards(_trackedAimDir,
            dirToPlayer, maxTargetingSpeed, 0f);

        _movement.HandleMovement(dirToPlayer, distance);
        _movement.HandleRotation(_trackedAimDir);
        HandleShooting(dirToPlayer, distance);
    }

    private void OnEnable()
    {
        _activeEnemies.Add(this);
        CheckBleedOut();
    }

    private void OnDisable()
    {
        EndWarpIn();
        _activeEnemies.Remove(this);
        StopBleedOut();
    }

    private void OnDestroy()
    {
        shipManager.ShipDestroyedEvent -= HandleShipDestroyed;
    }

    private bool ShouldBleedOut() =>
        shipManager &&
        shipManager.Cells != null &&
        shipManager.Cells.Count > 0 &&
        shipManager.Cells.Count <= tileBleedThresh;

    public void CheckBleedOut()
    {
        if (_bleedOutCoroutine == null && isActiveAndEnabled && ShouldBleedOut())
        {
            _bleedOutCoroutine = StartCoroutine(BleedOutRoutine());
        }
    }

    private void StopBleedOut()
    {
        if (_bleedOutCoroutine != null)
        {
            StopCoroutine(_bleedOutCoroutine);
            _bleedOutCoroutine = null;
        }
    }

    // Runs only while the ship is at or below the tile threshold, exiting
    // automatically once destroyed or repaired.
    private IEnumerator BleedOutRoutine()
    {
        WaitForSeconds wait = new(bleedTickInterval);

        while (ShouldBleedOut())
        {
            shipManager.TakeDamageAt(transform.position, bleedDmgScalar);
            yield return wait;
        }

        _bleedOutCoroutine = null;
    }

    // Flies straight along direction for the given seconds (out of a station
    // bay) before the normal AI takes over. No shooting while launching.
    public void Launch(Vector2 direction, float seconds)
    {
        _movement.Launch(direction, seconds);
    }

    // Puts a stray enemy back near the fight, stopped, as if it just spawned.
    public void Recall(Vector3 position)
    {
        _movement.Recall(position);
    }

    private void HandleShipDestroyed(ShipManager obj)
    {
        StopBleedOut();

        //Game manager will use this for score
        EnemyDefeatedEvent?.Invoke(this, enemyInfo.PressureScore);
    }

    private void GetPlayerDirection(out Vector3 dirToPlayer, out float distance)
    {
        Vector3 toPlayer = PlayerController.PlayerPosition - transform.position;
        /*
         * It resets Z axis differences between player and enemy to zero
         * to keep movement and aiming on the XY plane and horizontal.
         * To ensure their height difference stays zero because
         * direction to player is recalculated every frame.
         */
        toPlayer.z = 0;
        distance = toPlayer.magnitude;
        dirToPlayer = distance > MinDistance
            ? toPlayer / distance
            : transform.up;
    }

    // How far the ship's furthest tile corner reaches from the ship's center.
    public static float CalculateRadius(Transform ship)
    {
        float radius = 0f;
        foreach (Tile tile in ship.GetComponentsInChildren<Tile>())
        {
            Vector3 offset
                = ship.InverseTransformPoint(tile.transform.position);
            offset.z = 0;
            radius = Mathf.Max(radius, offset.magnitude + TileHalfDiagonal);
        }

        return radius;
    }

    private void HandleShooting(Vector3 dirToPlayer, float distance)
    {
        if (!InRange(distance) || !shipManager.CanFireAnyWeapon())
        {
            return;
        }

        if (Vector3.Angle(transform.up, dirToPlayer) > enemyInfo.aimTolerance)
        {
            return;
        }

        shipManager.Fire();
    }

    public bool InRange(float distance) =>
        distance <= EffectiveShootingRange;

    // Fires every gun if a gun is ready
    public bool TryFire(Vector2 toTarget)
    {
        if (!InRange(toTarget.magnitude) || !shipManager.CanFireAnyWeapon() ||
            !IsAimedAt(toTarget))
        {
            return false;
        }

        shipManager.Fire();
        return true;
    }

    // Tools for the combat behaviours (Fighter, Bombard, Orbit).

    public static Vector2 Direction(Vector2 v) =>
        v.sqrMagnitude > MinDistance * MinDistance
            ? v.normalized
            : Vector2.zero;

    public bool IsAimedAt(Vector2 direction) =>
        Vector2.Angle(Forward, direction) <= enemyInfo.aimTolerance;

    // Thrust toward a world direction (length 0..1 = throttle), plus the
    // push away from nearby enemies so they don't stack on top of each other.
    public void Steer(Vector2 worldDirection, Vector2 aimDirection) =>
        _movement.Steer(worldDirection, aimDirection);

    public void Steer(Vector2 worldDirection) =>
        _movement.Steer(worldDirection, worldDirection);

    // Approach to stopping distance, back off if too close, otherwise hold.
    public void KeepDistance(Vector2 toTarget, float distance) =>
        _movement.KeepDistance(toTarget, distance, EffectiveStoppingDistance);

    // Turns the nose toward a direction with the same PID turning as the
    // old chase (HandleRotation).
    public void Face(Vector2 direction)
    {
        _movement.Face(direction);
    }

    // Select an enemy in the Scene view to see its look-ahead.
    private void OnDrawGizmosSelected()
    {
        _movement?.OnDrawGizmosSelected();
    }
}
