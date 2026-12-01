using UnityEngine;

namespace Pulsar.Hostile.Behaviors
{
/// <summary>
/// Orbit: Move -> InRange check -> Fire -> Reposition -> back to the InRange
/// check (not all the way back to Move like the Fighter). After each shot it
/// slides part of the way around the player at the same distance, so it stays
/// close and keeps circling.
/// </summary>
public class OrbitBehavior : EnemyCombatBehavior
    {
        private enum State
        {
            Move,
            InRange,
            Fire,
            Reposition,
        }

        [Tooltip("How far around the player it slides after each shot, in degrees.")]
        [Range(0f, 180f)]
        [SerializeField]
        private float repositionDegrees = 60f;

        [Tooltip("Counts as repositioned once it's this close to the new spot.")]
        [Min(0.1f)]
        [SerializeField]
        private float arriveDistance = 1.5f;

        [Tooltip("Gives up on reaching the spot after this many seconds.")]
        [Min(0.1f)]
        [SerializeField]
        private float maxRepositionSeconds = 3f;

        [Tooltip("Aborts orbiting and chases if the player exceeds effective range by this factor.")]
        [Min(1f)]
        [SerializeField]
        private float leaveRangeFactor = 1.25f;

        private const float MaxArcStepDegrees = 35f;

        private State _state = State.Move;
        private float _spotAngle;
        private float _spotDistance;
        private float _repositionTimer;
        private float _orbitDirection = 1f;

        public override string CurrentStateName => $"Orbit: {_state}";

        public override void ResetCycle()
        {
            _state = State.Move;
            _orbitDirection = Random.value < 0.5f ? -1f : 1f;
        }

        public override void Tick(EnemyController enemy, Vector2 target, float deltaTime)
        {
            Vector2 toTarget = target - enemy.Position;
            float distance = toTarget.magnitude;
            Vector2 aimDir = distance > 0.001f ? toTarget / distance : enemy.Forward;

            switch (_state)
            {
                case State.Move:
                    enemy.Face(aimDir);
                    enemy.KeepDistance(toTarget, distance);
                    if (enemy.InRange(distance))
                    {
                        _state = State.InRange;
                    }

                    break;

                case State.InRange:
                    enemy.Face(aimDir);
                    enemy.KeepDistance(toTarget, distance);
                    if (enemy.InRange(distance))
                    {
                        _state = State.Fire;
                    }

                    break;

                case State.Fire:
                    enemy.Face(aimDir);
                    enemy.KeepDistance(toTarget, distance);
                    if (!enemy.InRange(distance))
                    {
                        _state = State.InRange;
                        break;
                    }

                    if (enemy.TryFire(toTarget))
                    {
                        StartReposition(enemy, toTarget, distance);
                    }

                    break;

                case State.Reposition:
                    if (distance > enemy.EffectiveShootingRange * leaveRangeFactor)
                    {
                        _state = State.Move;
                        break;
                    }

                    Vector2 fromTarget = enemy.Position - target;
                    float currentAngle = fromTarget.sqrMagnitude > 0.0001f
                        ? Mathf.Atan2(fromTarget.y, fromTarget.x) * Mathf.Rad2Deg
                        : _spotAngle;

                    float deltaAngle = Mathf.DeltaAngle(currentAngle, _spotAngle);
                    float stepAngle = Mathf.Clamp(deltaAngle, -MaxArcStepDegrees, MaxArcStepDegrees);
                    float carrotRad = (currentAngle + stepAngle) * Mathf.Deg2Rad;
                    Vector2 carrotPos = target +
                                        new Vector2(Mathf.Cos(carrotRad), Mathf.Sin(carrotRad)) *
                                        _spotDistance;

                    float spotRad = _spotAngle * Mathf.Deg2Rad;
                    Vector2 finalSpot = target +
                                        new Vector2(Mathf.Cos(spotRad), Mathf.Sin(spotRad)) *
                                        _spotDistance;

                    Vector2 toFinalSpot = finalSpot - enemy.Position;
                    float remainingDist = toFinalSpot.magnitude;

                    _repositionTimer -= deltaTime;
                    if (remainingDist <= arriveDistance || _repositionTimer <= 0f)
                    {
                        enemy.Steer(Vector2.zero, aimDir);
                        _state = State.InRange;
                        break;
                    }

                    float throttle = Mathf.Clamp(remainingDist / (arriveDistance * 1.5f), 0.25f, 1f);
                    Vector2 moveDir = EnemyController.Direction(carrotPos - enemy.Position) * throttle;
                    enemy.Steer(moveDir, aimDir);
                    break;
            }
        }

        private void StartReposition(EnemyController enemy, Vector2 toTarget, float distance)
        {
            Vector2 fromTarget = -toTarget;
            float currentAngle = fromTarget.sqrMagnitude > 0.0001f
                ? Mathf.Atan2(fromTarget.y, fromTarget.x) * Mathf.Rad2Deg
                : Random.Range(0f, 360f);

            _spotAngle = currentAngle + repositionDegrees * _orbitDirection;

            float minOrbitDistance = enemy.EffectiveRetreatDistance;
            float maxOrbitDistance = Mathf.Max(minOrbitDistance, enemy.EffectiveShootingRange * 0.9f);
            _spotDistance = Mathf.Clamp(distance, minOrbitDistance, maxOrbitDistance);

            _repositionTimer = maxRepositionSeconds;
            _state = State.Reposition;
        }
    }
}
