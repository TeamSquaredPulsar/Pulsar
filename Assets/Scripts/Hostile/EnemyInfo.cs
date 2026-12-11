using UnityEngine;

namespace Pulsar.Hostile
{
/// <summary>
/// One enemy type's stats, shared by every ship of that type: how close it
/// gets and when it backs off, how it drifts, its shooting range and aim, how
/// much space it keeps from other ships, and its PressureScore (the points for
/// killing it, and how much of its station's MaxPressure it takes up).
/// SpaceStation counts two prefabs that share one EnemyInfo as the same type.
/// </summary>
[CreateAssetMenu(fileName = "NewEnemyInfo", menuName = "Pulsar/Enemy Info")]
public class EnemyInfo : ScriptableObject
{
    public float stoppingDistance = 6f; // Stop approaching once this close
    public float retreatDistance = 3f; // Back away if closer than this

    public float
        driftAmount
            = 3f; // How strongly the ship wanders off its straight path (0 = never)

    public float
        weaveFrequency = 1.5f; // How quickly the wander changes direction

    [Range(0f, 1f)]
    public float
        holdDrift
            = 0.5f; // Share of the drift kept while holding position (0 = sits still)

    [Range(0f, 1f)]
    public float turnEfficiency = .50f;

    [Header("Combat")]
    public float shootingRange = 8f;

    public float rangeVariance = 3f;
    public float aimTolerance = 15f;
    public float maxAimTrackSpeed = 110f;

    [Header("Separation")]
    [Tooltip("Extra gap kept between the edges of two ships")]
    public float separationPadding = 1f;

    public float separationStrength = 6f;

    [Header("Scoring & Pressure")]
    [Tooltip(
        "Points for killing this enemy, and how much pressure it puts on its station's maxPressure.")]
    [Min(1)]
    public int pressureScore = 10;
}
}
