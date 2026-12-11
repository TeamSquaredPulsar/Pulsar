using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Pulsar.DataClasses;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Pulsar.Hostile
{
/// <summary>
/// One spot where a wave puts a station: which station prefab, and where.
/// With no Spawn Point, WaveManager places it at a random spot near the
/// player (see Random Station Positions).
/// </summary>
[Serializable]
public class StationSpawn
{
    [Tooltip("A station prefab with a SpaceStation " +
             "(anything that is an IWaveEnemySource).")]
    public GameObject stationPrefab;

    [Tooltip("Optional. Leave empty for a random spot near the player " +
             "(see WaveManager's Random Station Positions)." +
             " Set it to place the station here.")]
    public Transform spawnPoint;
}

/// <summary>
/// One wave: the stations it brings and how long they send enemies
/// (durationSeconds). The wave ends once that time is up, or every one of its
/// stations is destroyed, and every enemy they sent is dead.
/// </summary>
[Serializable]
public class StationWave
{
    public string waveName;

    [Tooltip(
        "Seconds the stations send enemies. After that they stop, and the " +
        "wave ends once every enemy they sent is dead.")]
    [Min(1f)]
    public float durationSeconds = 60f;

    public List<StationSpawn> stations = new();
}

/// <summary>
/// Runs the station waves. Each wave puts its stations in the world, switches
/// them on for durationSeconds (or until every one of them is destroyed),
/// then switches them off and waits until every enemy they sent is dead. After waveDelaySeconds the next wave starts.
/// A station with no Spawn Point appears at a random spot around the player,
/// clear of earlier stations (see Random Station Positions).
/// WaveManager only talks to IWaveEnemySource, so it doesn't depend on the
/// station code.
/// </summary>
public class WaveManager : MonoBehaviour
{
    [SerializeField]
    private int waveDelaySeconds = 30;

    [SerializeField]
    private int startDelaySeconds = 3;

    [SerializeField]
    [ReorderableList]
    private List<StationWave> stationWaves;

    [Tooltip("Test scenes only: start the waves on Play without waiting for " +
             "the game state (the real game starts them when GameScene loads).")]
    [SerializeField]
    private bool startWithoutGameState;

    [Header("Random Station Positions")]
    [Tooltip("A station without a Spawn Point appears at a random angle, at " +
             "least this far from the player.")]
    [Min(0f)]
    [SerializeField]
    private float minSpawnDistance = 75f;

    [Tooltip("...and at most this far from the player.")]
    [Min(0f)]
    [SerializeField]
    private float maxSpawnDistance = 300f;

    [Tooltip(
        "A random spot closer than this to an earlier station (centre to " +
        "centre) is skipped, so stations don't land on each other.")]
    [Min(0f)]
    [SerializeField]
    private float minGapBetweenStations = 50f;

    // How many random spots a station tries before taking the roomiest one.
    private const int k_MaxPlacementTries = 20;

    private int _currentWave;

    /// <summary>
    /// What the waves are doing right now; the HUD radar's readout shows it.
    /// NotStarted: before the first wave. Waiting: the break before the next
    /// wave. Spawning: the wave's stations are sending enemies. Clearing: they've
    /// stopped, and the wave waits for their last enemies to die. AllCleared:
    /// every wave is done.
    /// </summary>
    public enum WavePhase
    {
        NotStarted,
        Waiting,
        Spawning,
        Clearing,
        AllCleared,
    }

    private WavePhase _phase = WavePhase.NotStarted;
    private float _phaseEndsAt;
    private string _currentWaveName;

    private Coroutine _awaitingWave;
    private Coroutine _runningWave;

    // The current wave's stations, while it runs.
    private readonly List<IWaveEnemySource> _activeSources = new();

    private bool _started;

    // Read-only wave info for the HUD (the radar's readout).
    public WavePhase Phase => _phase;

    // 1 for the first wave.
    public int WaveNumber => _currentWave + 1;

    public string CurrentWaveName => _currentWaveName;

    // Seconds until the current phase ends (the next wave, or spawning stopping).
    public int SecondsLeft =>
        Mathf.Max(0, Mathf.CeilToInt(_phaseEndsAt - Time.time));

    // Enemies this wave's stations sent that are still alive.
    public int EnemiesLeft => CountAliveEnemies();

    // Every station placed this run (dormant ones too), so new ones keep their distance.
    private readonly List<Transform> _placedStations = new();

    private void OnEnable()
    {
        StateManager.GameStateChanged += OnGameStateChange;
    }

    private void Start()
    {
        if (startWithoutGameState)
        {
            HandleGameStart();
        }
    }

    private void OnDisable()
    {
        StateManager.GameStateChanged -= OnGameStateChange;
    }

    private void OnGameStateChange(GameState obj)
    {
        switch (obj)
        {
            case GameState.MainMenu:
            case GameState.Loading:
            case GameState.Sandbox:
            case GameState.Tutorial:
            case GameState.Playing:
                HandleGameStart();
                break;
            case GameState.GameOver:
                HandleGameOver();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(obj), obj, null);
        }
    }

    private void HandleGameStart()
    {
        // Several states lead here; only the first one starts the waves.
        if (_started)
        {
            return;
        }

        _started = true;
        LoadNextWave();
    }

    private void HandleGameOver()
    {
        if (_awaitingWave is not null)
        {
            StopCoroutine(_awaitingWave);
        }

        if (_runningWave is not null)
        {
            StopCoroutine(_runningWave);
        }

        foreach (IWaveEnemySource source in _activeSources)
        {
            source.StopSpawning();
        }

        _activeSources.Clear();
        _placedStations.Clear();
        _currentWave = 0;
        _started = false;
        _phase = WavePhase.NotStarted;
    }

    private void HandleWaveComplete()
    {
        _currentWave++;
        LoadNextWave();
    }

    // The one place that checks for the end of the wave list.
    private void LoadNextWave()
    {
        if (_currentWave >= stationWaves.Count)
        {
            //TODO: Victory screen.
            _phase = WavePhase.AllCleared;
            return;
        }


        _awaitingWave = StartCoroutine(StartNextWaveAfterDelay());
    }

    private IEnumerator StartNextWaveAfterDelay()
    {
        _phase = WavePhase.Waiting;
        int currWaveDelay
            = (_currentWave == 0) ? startDelaySeconds : waveDelaySeconds;
        _phaseEndsAt = Time.time + currWaveDelay;
        yield return new WaitForSeconds(currWaveDelay);
        _awaitingWave = null;
        _runningWave = StartCoroutine(RunWave(stationWaves[_currentWave]));
    }

    // Spawn the stations, let them send enemies for the wave's duration,
    // switch them off, then wait until every enemy they sent is dead.
    private IEnumerator RunWave(StationWave wave)
    {
        VerifySources();

        foreach (StationSpawn spawn in wave.stations)
        {
            if (!spawn.stationPrefab)
            {
                Debug.LogWarning(
                    $"Wave {wave.waveName}: a station slot is missing its prefab.");
                continue;
            }

            // A set Spawn Point places it there; an empty one picks a random spot.
            Vector3 position;
            Quaternion rotation;
            if (spawn.spawnPoint)
            {
                position = spawn.spawnPoint.position;
                rotation = spawn.spawnPoint.rotation;
            }
            else
            {
                position = PickRandomStationSpot();
                rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            }

            GameObject station
                = Instantiate(spawn.stationPrefab, position, rotation);
            _placedStations.Add(station.transform);

            if (station.TryGetComponent(out IWaveEnemySource source))
            {
                _activeSources.Add(source);
            }
            else
            {
                Debug.LogWarning(
                    $"{station.name} has no SpaceStation (IWaveEnemySource), so it sends no enemies.");
            }
        }

        foreach (IWaveEnemySource source in _activeSources)
        {
            source.StartSpawning();
        }

        _currentWaveName = wave.waveName;
        _phase = WavePhase.Spawning;
        _phaseEndsAt = Time.time + wave.durationSeconds;

        // Spawning ends when the timer runs out, or early once every station
        // in this wave has been destroyed.
        yield return new WaitUntil(() =>
            Time.time >= _phaseEndsAt || AllSourcesDestroyed());

        foreach (IWaveEnemySource source in _activeSources)
        {
            source.StopSpawning();
        }

        _phase = WavePhase.Clearing;

        yield return new WaitUntil(() =>
        {
            foreach (IWaveEnemySource source in _activeSources)
            {
                if (source.AliveEnemies > 0)
                {
                    return false;
                }
            }

            return true;
        });

        VerifySources();
        _runningWave = null;
        HandleWaveComplete();
    }

    private void VerifySources()
    {
        _activeSources.RemoveAll(source => source.IsDestroyed);
    }

    // A random spot minSpawnDistance to maxSpawnDistance from the player, at
    // least minGapBetweenStations from every earlier station. If every try is
    // too close to one, the roomiest try is used rather than skipping the station.
    private Vector3 PickRandomStationSpot()
    {
        GameObject player = GameObject.FindWithTag("Player");
        Vector2 centre = player
            ? player.transform.position
            : transform.position;

        // Shot-down stations are gone, so their spot is free again.
        _placedStations.RemoveAll(station => !station);

        Vector2 best = centre;
        float bestGap = -1f;
        for (int attempt = 0; attempt < k_MaxPlacementTries; attempt++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = Random.Range(minSpawnDistance,
                Mathf.Max(minSpawnDistance, maxSpawnDistance));
            Vector2 spot = centre +
                           new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                           distance;

            float gap = GapToNearestStation(spot);
            if (gap >= minGapBetweenStations)
            {
                return spot;
            }

            if (gap > bestGap)
            {
                bestGap = gap;
                best = spot;
            }
        }

        return best;
    }

    // Distance from a spot to the nearest station already placed (very large if none).
    private float GapToNearestStation(Vector2 spot)
    {
        float nearest = float.MaxValue;
        foreach (Transform station in _placedStations)
        {
            nearest = Mathf.Min(nearest,
                Vector2.Distance(spot, station.position));
        }

        return nearest;
    }

    private bool AllSourcesDestroyed()
    {
        return _activeSources.Count != 0 &&
               _activeSources.All(source => source.IsDestroyed);
    }

    private int CountAliveEnemies() =>
        _activeSources.Sum(source => source.AliveEnemies);
}
}
