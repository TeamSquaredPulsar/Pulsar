using System.Collections;
using System.Collections.Generic;
using Pulsar.Hostile;
using Pulsar.Ship;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Pulsar.Stations
{
/// <summary>
/// One script for every station. The station's StationProfile says what's
/// different.
///
/// While WaveManager has it switched on (StartSpawning / StopSpawning), it
/// also sends enemies at the player, topping them up under the profile's
/// MaxPressure: each living enemy counts its PressureScore, and the station
/// only spawns one whose score fits the room left. The list of living enemies
/// is the truth; the current pressure is always added up from it.
///
/// It doesn't follow the game's state: OnEnable gets it ready, and OnDisable
/// (which runs when its scene unloads) clears its enemies. So it works the
/// same in test scenes and in the real game.
/// </summary>
public class SpaceStation : MonoBehaviour, IWaveEnemySource
{
    [SerializeField]
    private StationProfile profile;

    [Tooltip(
        "Enemies spawn this many station radii out from the centre (plus Enemy Spawn Gap).")]
    [SerializeField]
    private float ringScale = 1.8f;

    [Tooltip(
        "Extra distance added past Ring Scale, so enemies don't spawn touching the station.")]
    [Min(0f)]
    [SerializeField]
    private float enemySpawnGap = 3f;

    [Tooltip(
        "Extra empty space needed around a new enemy's spawn spot. A spot " +
        "with any ship, tile or station part inside it is skipped.")]
    [Min(0f)]
    [SerializeField]
    private float spawnClearance = 1f;

    // How many random spots a spawn tries before giving up until the next tick.
    private const int MaxSpawnAttempts = 8;

    // Reused for the "is this spot empty?" check (no allocations per spawn).
    private readonly List<Collider2D> _spotHits = new();

    [Header("Debug (read only)")]
    [SerializeField]
    private int currentPressure;

    // The enemies this station sent that are still alive.
    private readonly List<EnemyController> spawnedEnemies = new();

    private Coroutine _spawnRoutine;

    // The station is a ship: when its core dies it stops sending enemies,
    // but the enemies it already sent keep fighting.
    private ShipManager _ship;
    private bool _destroyed;

    // Shows the station on the HUD radar (big and in its colour while it spawns).
    private RadarBlip _blip;

    // The elite: when it may arrive, and whether it already has this wave.
    private float _eliteArrivesAt;
    private bool _eliteSent;

    public StationProfile Profile => profile;

    // How far the station's furthest tile reaches (measured when it starts defending).
    public float Radius { get; private set; }
    public int CurrentPressure => currentPressure;
    public bool IsSpawning => _spawnRoutine != null;
    public bool IsDestroyed => _destroyed;

    // Enemies this station sent that are still alive (WaveManager waits for 0).
    public int AliveEnemies
    {
        get
        {
            RecalculatePressure();
            return spawnedEnemies.Count;
        }
    }

    private void OnEnable()
    {
        EnemyController.EnemyDefeatedEvent += HandleEnemyDefeated;
        if (TryGetComponent(out _ship))
        {
            _ship.ShipDestroyedEvent += HandleStationDestroyed;
        }

        BeginDefense();
    }

    private void OnDisable()
    {
        EnemyController.EnemyDefeatedEvent -= HandleEnemyDefeated;
        if (_ship)
        {
            _ship.ShipDestroyedEvent -= HandleStationDestroyed;
        }

        // A station that was shot down leaves its enemies fighting. Any other
        // switch-off (the scene unloading, a restart) clears them.
        if (_destroyed)
        {
            StopSpawning();
        }
        else
        {
            ResetStation();
        }
    }

    // The station's core died: no more enemies from it. (ShipManager destroys
    // the station's GameObject right after this.)
    private void HandleStationDestroyed(ShipManager ship)
    {
        _destroyed = true;
        StopSpawning();
    }

    // Starts the station over. Enemies only come once WaveManager calls
    // StartSpawning.
    public void BeginDefense()
    {
        ResetStation();
        if (!profile)
        {
            Debug.LogError(
                $"{name} has no StationProfile, so it can't send enemies.");
            return;
        }

        Radius = CalculateRadius();
        // The station's own station tiles take its colour too.
        StationTintable.TintAll(gameObject, profile.StationColour);

        if (!TryGetComponent(out _blip))
        {
            _blip = gameObject.AddComponent<RadarBlip>();
        }

        _blip.Setup(RadarBlipKind.Station, profile.StationColour);
    }

    // Removes this station's enemies and stops it (OnDisable, and before a restart).
    public void ResetStation()
    {
        StopSpawning();
        foreach (EnemyController enemy in spawnedEnemies)
        {
            if (enemy)
            {
                Destroy(enemy.gameObject);
            }
        }

        spawnedEnemies.Clear();
        currentPressure = 0;
        _eliteSent = false;
    }

    // Starts sending enemies, topping them up under MaxPressure.
    public void StartSpawning()
    {
        if (_spawnRoutine != null || !profile || _destroyed)
        {
            return;
        }

        if (profile.EnemyPrefabs == null || profile.EnemyPrefabs.Length == 0)
        {
            Debug.LogWarning(
                $"{name}'s profile has no Enemy Prefabs, so it sends no enemies.");
            return;
        }

        if (profile.EliteEnemy && !HasElite)
        {
            Debug.LogWarning(
                $"{name}'s Elite Enemy costs more than its Max Pressure, so it never comes.");
        }

        _eliteArrivesAt = Time.time + profile.EliteDelaySeconds;
        _spawnRoutine = StartCoroutine(SpawnLoop());
        if (_blip)
        {
            _blip.SetActive(true);
        }
    }

    // Stops sending new enemies. The ones already out keep fighting.
    public void StopSpawning()
    {
        if (_blip)
        {
            _blip.SetActive(false);
        }

        if (_spawnRoutine == null)
        {
            return;
        }

        StopCoroutine(_spawnRoutine);
        _spawnRoutine = null;
    }

    private IEnumerator SpawnLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(profile.SecondsBetweenSpawns);
        while (true)
        {
            TrySpawnEnemy();
            yield return wait;
        }
    }

    // Spawns one enemy if one fits the room left under MaxPressure.
    private void TrySpawnEnemy()
    {
        RecalculatePressure();

        // The elite comes once, when its delay is up, into the room held back
        // for it. Until it's placed, nothing else spawns (one tick at most,
        // unless its spot is blocked).
        //This can only happen once in a ships life cycle
        if (HasElite && !_eliteSent && Time.time >= _eliteArrivesAt)
        {
            if (SpawnEnemy(profile.EliteEnemy))
            {
                _eliteSent = true;
            }

            return;
        }

        int room = profile.MaxPressure - currentPressure - EliteReserve;

        List<EnemyController> fits = new();
        foreach (EnemyController prefab in profile.EnemyPrefabs)
        {
            if (Fits(prefab, room) && CountAlive(prefab) < profile.MaxSameType)
            {
                fits.Add(prefab);
            }
        }

        // The filler only rounds off the leftover room, when no real enemy fits.
        if (fits.Count == 0 && Fits(profile.FillerEnemy, room) &&
            CountAlive(profile.FillerEnemy) < profile.MaxFillers)
        {
            fits.Add(profile.FillerEnemy);
        }

        if (fits.Count == 0)
        {
            return;
        }

        SpawnEnemy(fits[Random.Range(0, fits.Count)]);
    }

    // An elite that can ever fit under this station's MaxPressure.
    private bool HasElite =>
        profile.EliteEnemy && profile.EliteEnemy.Info &&
        profile.EliteEnemy.Info.PressureScore <= profile.MaxPressure;

    // Points kept free for an elite that hasn't arrived yet this wave.
    private int EliteReserve =>
        HasElite && !_eliteSent ? profile.EliteEnemy.Info.PressureScore : 0;

    // Puts one enemy on the spawn ring at a random angle, nose pointing out.
    // The spot has to be empty (two ships that appear inside each other get
    // stuck); no empty spot = false, try again next tick.
    private bool SpawnEnemy(EnemyController chosen)
    {
        if (!TryFindSpawnSpot(chosen, out Vector2 position, out float angle))
        {
            return false;
        }

        float radians = angle * Mathf.Deg2Rad;
        Vector2 outward = new(Mathf.Cos(radians), Mathf.Sin(radians));

        Quaternion facing = Quaternion.Euler(0f, 0f,
            Mathf.Atan2(outward.y, outward.x) * Mathf.Rad2Deg - 90f);

        EnemyController enemy = Instantiate(chosen, position, facing);
        StationTintable.TintAll(enemy.gameObject, profile.StationColour);
        enemy.gameObject.AddComponent<RadarBlip>().Setup(
            chosen == profile.EliteEnemy ? RadarBlipKind.Elite : RadarBlipKind.Enemy,
            Color.red);

        spawnedEnemies.Add(enemy);
        RecalculatePressure();
        return true;
    }

    private static bool Fits(EnemyController prefab, int room) =>
        prefab && prefab.Info && prefab.Info.PressureScore <= room;

    // How many of this enemy type the station has alive. Types are told apart by
    // their stats file (EnemyInfo), so two prefabs sharing one count as one type.
    private int CountAlive(EnemyController prefab)
    {
        int count = 0;
        foreach (EnemyController enemy in spawnedEnemies)
        {
            if (enemy && enemy.Info == prefab.Info)
            {
                count++;
            }
        }

        return count;
    }

    // A random spot on the spawn ring with nothing solid inside the new
    // enemy's radius (plus spawnClearance). False if every try was blocked.
    private bool TryFindSpawnSpot(EnemyController prefab, out Vector2 position, out float angle)
    {
        float checkRadius = EnemyController.CalculateRadius(prefab.transform) + spawnClearance;
        float spawnRadius = Radius * ringScale + enemySpawnGap;
        ContactFilter2D solidOnly = new() { useTriggers = false };

        for (int attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            angle = Random.Range(0f, 360f);
            float radians = angle * Mathf.Deg2Rad;
            position = (Vector2)transform.position +
                       new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * spawnRadius;

            Physics2D.OverlapCircle(position, checkRadius, solidOnly, _spotHits);
            if (!HitsAShip(_spotHits))
            {
                return true;
            }
        }

        position = default;
        angle = 0f;
        return false;
    }

    // Only ships and loose tiles block a spawn spot (not background hazards
    // or anything else with a big collider).
    private static bool HitsAShip(List<Collider2D> hits)
    {
        foreach (Collider2D hit in hits)
        {
            if (hit.GetComponentInParent<ShipManager>() || hit.GetComponentInParent<Tile>())
            {
                return true;
            }
        }

        return false;
    }

    // EnemyDefeatedEvent fires for every enemy in the game, so only react
    // to the ones this station sent.
    private void HandleEnemyDefeated(EnemyController enemy, int points)
    {
        if (spawnedEnemies.Remove(enemy))
        {
            RecalculatePressure();
        }
    }

    // Adds up the PressureScore of every living enemy this station sent.
    // Also drops any that were destroyed without announcing it.
    private void RecalculatePressure()
    {
        spawnedEnemies.RemoveAll(enemy => !enemy);
        int total = 0;
        foreach (EnemyController enemy in spawnedEnemies)
        {
            if (enemy.Info)
            {
                total += enemy.Info.PressureScore;
            }
        }

        currentPressure = total;
    }

    // How far the station's furthest tile corner reaches from its centre.
    public float CalculateRadius()
    {
        float radius = 0f;
        Vector2 stationCentre
            = new Vector2(transform.position.x, transform.position.y);

        foreach (SpriteRenderer tile in
                 GetComponentsInChildren<SpriteRenderer>())
        {
            Bounds bounds = tile.bounds;
            Vector3 extents = bounds.extents;

            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    Vector2 corner = new Vector2(
                        bounds.center.x + extents.x * x,
                        bounds.center.y + extents.y * y);
                    radius = Mathf.Max(radius,
                        Vector2.Distance(stationCentre, corner));
                }
            }
        }

        return radius;
    }
}
}
