using UnityEngine;

namespace Pulsar.Hostile.Behaviors
{
/// <summary>
/// Fighter (Connor's design): strafing runs in a figure 8 centred on the player.
/// AttackRun -> Pass -> Loop -> AttackRun.
/// AttackRun: full speed at the player, firing whenever it's lined up and in range.
/// Pass: flies straight on past the player without turning back (leaves combat).
/// Loop: swings around to face the player again. Each loop turns the opposite way
/// to the last one (left, then right), which is what draws the 8 instead of a circle.
/// </summary>
public class FighterBehavior : EnemyCombatBehavior
{
    [Tooltip(
        "Starts the pass (flies on through) once it's this close to the player.")]
    [Min(0f)]
    [SerializeField]
    private float passDistance = 2.5f;

    [Tooltip(
        "Breaks off the pass and starts looping back at this many times the shooting range.")]
    [Min(1f)]
    [SerializeField]
    private float breakAwayFactor = 1.25f;

    [Tooltip(
        "How fast the loop turns its flight path, in degrees per second. Higher = tighter loop.")]
    [Min(1f)]
    [SerializeField]
    private float loopDegreesPerSecond = 90f;

    [Tooltip(
        "The loop ends once its flight path points within this many degrees of the player.")]
    [Range(1f, 90f)]
    [SerializeField]
    private float lineUpDegrees = 15f;

    [Tooltip("Safety net: a loop never lasts longer than this, in seconds.")]
    [Min(0.5f)]
    [SerializeField]
    private float maxLoopSeconds = 6f;

    [Tooltip(
        "Throttle used while looping (0..1). Lower = tighter figure-8 turn radius.")]
    [Range(0.2f, 1f)]
    [SerializeField]
    private float loopThrottle = 0.65f;

    private Vector2 _heading;
    private float _minDistanceThisRun = float.MaxValue;
    private float _prevSignedRemaining;

    // +1 turns left, -1 turns right. Flips at the start of every loop.
    private float _loopSide = 1f;
    private float _loopTimer;

    private State _state = State.AttackRun;

    public override string CurrentStateName => $"Fighter: {_state}";

    public override void ResetCycle()
    {
        _state = State.AttackRun;
        _minDistanceThisRun = float.MaxValue;
    }

    public override void Tick(
        EnemyController enemy,
        Vector2 target,
        float deltaTime)
    {
        Vector2 toTarget = target - enemy.Position;
        float distance = toTarget.magnitude;
        Vector2 direction = EnemyController.Direction(toTarget);
        float maxRange = enemy.Info.shootingRange + enemy.RangeOffset;
        float clearanceRadius = passDistance + enemy.Radius +
                                enemy.PlayerRadius + enemy.Info.shootingRange;

        switch (_state)
        {
            case State.AttackRun:
                enemy.Steer(direction, direction);

                if (enemy.InRange(distance))
                {
                    enemy.TryFire(toTarget);
                    _minDistanceThisRun
                        = Mathf.Min(_minDistanceThisRun, distance);
                }

                bool passedClosestPoint =
                    _minDistanceThisRun <= maxRange &&
                    distance > _minDistanceThisRun + 0.5f;

                float closingSpeed = Mathf.Max(0f,
                    Vector2.Dot(enemy.Velocity, direction));
                float breakOffDistance = Mathf.Min(
                    clearanceRadius + closingSpeed * 0.35f,
                    maxRange * 0.85f);

                if (distance <= breakOffDistance || passedClosestPoint)
                {
                    float bankSide = -_loopSide;
                    Vector2 sidePerp = new Vector2(-direction.y, direction.x) *
                                       bankSide;

                    float sinAngle = Mathf.Clamp(
                        clearanceRadius / Mathf.Max(distance, 0.1f), 0.76f,
                        0.98f);
                    float cosAngle = Mathf.Sqrt(1f - sinAngle * sinAngle);
                    _heading = (direction * cosAngle + sidePerp * sinAngle)
                        .normalized;

                    _state = State.Pass;
                }

                break;

            case State.Pass:
                Vector2 passDir = _heading;
                if (distance < clearanceRadius * 1.15f
                    && Vector2.Dot(enemy.Velocity, direction) > 0f)
                {
                    float bankSide = -_loopSide;
                    Vector2 sidePerp = new Vector2(-direction.y, direction.x) *
                                       bankSide;
                    passDir = (sidePerp * 0.9f + direction * 0.2f).normalized;
                    _heading = passDir;
                }

                enemy.Steer(passDir, passDir);

                if (distance >= maxRange * breakAwayFactor)
                {
                    _loopSide = -_loopSide;
                    _loopTimer = maxLoopSeconds;
                    _state = State.Loop;
                }

                break;

            case State.Loop:
                if (direction.sqrMagnitude > 0f)
                {
                    float maxStep = loopDegreesPerSecond * deltaTime;
                    float signedRemaining
                        = Vector2.SignedAngle(_heading, direction);

                    bool withinStep = Mathf.Abs(signedRemaining) <= maxStep;
                    bool crossedTarget =
                        (_loopSide > 0f && _prevSignedRemaining > 0f &&
                         signedRemaining <= 0f && signedRemaining > -90f) ||
                        (_loopSide < 0f && _prevSignedRemaining < 0f &&
                         signedRemaining >= 0f && signedRemaining < 90f);

                    _heading = (withinStep || crossedTarget)
                        ? direction
                        : Rotate(_heading,
                            loopDegreesPerSecond * _loopSide * deltaTime);

                    _prevSignedRemaining
                        = Vector2.SignedAngle(_heading, direction);
                }

                enemy.Steer(_heading * loopThrottle, _heading);
                _loopTimer -= deltaTime;

                bool headingAligned
                    = Vector2.Angle(_heading, toTarget) <= lineUpDegrees;
                bool shipAligned = Vector2.Angle(enemy.Forward, toTarget) <=
                                   lineUpDegrees;

                if ((headingAligned && shipAligned) || _loopTimer <= 0f)
                {
                    _state = State.AttackRun;
                    _minDistanceThisRun = float.MaxValue;
                }

                break;
        }
    }

    private static Vector2 Rotate(Vector2 v, float degrees) =>
        Quaternion.Euler(0f, 0f, degrees) * v;

    private enum State
    {
        AttackRun, Pass, Loop,
    }
}
}
