using Pulsar.Hostile;
using UnityEngine;
using UnityEngine.Serialization;

namespace Pulsar.Stations
{
/// <summary>
/// Everything that makes one station different from another: its colour, the
/// enemies it sends and how much pressure they may add up to. One asset per
/// station; the SpaceStation script is the same on every station.
/// Every value is read-only from outside (get; private set;) because this one
/// asset is shared: a change made through any reference would change it
/// everywhere, and in the Editor it would stay changed in the asset. FormerlySerializedAs keeps the values saved under the
/// old field names.
/// </summary>
[CreateAssetMenu(fileName = "NewStationProfile",
    menuName = "Pulsar/Station Profile")]
public class StationProfile : ScriptableObject
{
    [field: Header("Order")]
    [field: SerializeField]
    [field: FormerlySerializedAs("stationTier")]
    [field:
        Tooltip("0 for the first station. Higher tiers are later and harder.")]
    [field: Min(0)]
    public int StationTier { get; private set; }

    [field: Header("Look")]
    [field: SerializeField]
    [field: Tooltip(
        "This station's colour. Its enemies' station tiles are " +
        "rebuilt in it (glass, the core gem, embers, guns and thrusters keep " +
        "their own colours). Sprout's art was made for 88, 160, 40.")]
    public Color StationColour { get; private set; } = Color.white;

    [field: Header("Enemies (pressure)")]
    [field: SerializeField]
    [field: Tooltip(
        "The most pressure this station's living enemies can add up to. " +
        "Each enemy counts its EnemyInfo's PressureScore.")]
    [field: Min(1)]
    public int MaxPressure { get; private set; } = 30;

    [field: SerializeField]
    [field: Tooltip(
        "The hand-built enemy prefabs this station can send. It picks one " +
        "at random from those whose PressureScore fits the room left.")]
    public EnemyController[] EnemyPrefabs { get; private set; }

    [field: SerializeField]
    [field: Tooltip(
        "Optional cheap enemy that only fills the pressure left over when " +
        "none of the Enemy Prefabs fit (e.g. BasicEnemy at 1). Don't also " +
        "put it in Enemy Prefabs, or it gets picked like a normal enemy.")]
    public EnemyController FillerEnemy { get; private set; }

    [field: SerializeField]
    [field: Tooltip(
        "Most enemies of one type this station can have alive at once " +
        "(the filler has its own limit below).")]
    [field: Min(1)]
    public int MaxSameType { get; private set; } = 2;

    [field: SerializeField]
    [field: Tooltip(
        "Most fillers this station can have alive at once. When both limits " +
        "are hit, the station stops a few points under Max Pressure.")]
    [field: Min(0)]
    public int MaxFillers { get; private set; } = 2;

    [field: SerializeField]
    [field: Tooltip("Wait between two enemy spawns, in seconds.")]
    [field: Min(0.1f)]
    public float SecondsBetweenSpawns { get; private set; } = 1.5f;

    [field: Header("Elite (arrives late)")]
    [field: SerializeField]
    [field: Tooltip(
        "Optional hardest enemy, sent once per wave after Elite Delay. Its " +
        "PressureScore is held back from the start, so there's always room " +
        "for it. Don't also put it in Enemy Prefabs. Leave empty for no elite.")]
    public EnemyController EliteEnemy { get; private set; }

    [field: SerializeField]
    [field: Tooltip(
        "Seconds after the station starts spawning before the elite arrives. " +
        "Keep it shorter than the wave's duration, or the elite never comes.")]
    [field: Min(0f)]
    public float EliteDelaySeconds { get; private set; } = 15f;
}
}
