using UnityEngine;

namespace Pulsar.Hostile.Behaviors
{
/// <summary>
/// Bombard: Move -> in range? -> Fire. No repositioning after firing:
/// it holds its spot and keeps shooting while the player stays in range.
/// </summary>
public class BombardBehavior : EnemyCombatBehavior
{
    private enum State { Move, Fire, }

    [Tooltip(
        "Leaves the Fire state when the player gets this many times the effective shooting range away.")]
    [Min(1f)]
    [SerializeField]
    private float leaveRangeFactor = 1.15f;

    private State _state = State.Move;

    public override string CurrentStateName => $"Bombard: {_state}";

    public override void ResetCycle() => _state = State.Move;

    public override void Tick(
        EnemyController enemy,
        Vector2 target,
        float deltaTime)
    {
        Vector2 toTarget = target - enemy.Position;
        float distance = toTarget.magnitude;
        Vector2 aimDir
            = distance > 0.001f ? toTarget / distance : enemy.Forward;

        switch (_state)
        {
            case State.Move:
                enemy.Steer(aimDir, aimDir);
                if (enemy.InRange(distance))
                {
                    _state = State.Fire;
                }

                break;

            case State.Fire:
                // Hold position or reverse-thrust while keeping weapons aimed at the player.
                if (distance < enemy.EffectiveRetreatDistance)
                {
                    enemy.Steer(-aimDir, aimDir);
                }
                else
                {
                    enemy.Steer(Vector2.zero, aimDir);
                }

                enemy.TryFire(toTarget);
                if (distance > enemy.EffectiveShootingRange * leaveRangeFactor)
                {
                    _state = State.Move;
                }

                break;
        }
    }
}
}
