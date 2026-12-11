using System.Collections.Generic;
using Pulsar.Player;
using Pulsar.Ship;
using Pulsar.Utilities;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Pulsar.Hostile
{
public partial class EnemyController
{
    private class EnemyMovement
    {
        private const float k_MaxWeaveOffset = 10f;

        // Two far-apart rows of the noise, so sideways and in-out drift
        // don't move in lockstep.
        private const float k_SidewaysNoiseRow = 0f;

        private const float k_InOutNoiseRow = 57.3f;

        // Deadzone so rear-thruster ships don't spin 180° over tiny position errors.
        private const float k_ArrivalPositionDeadzone = 0.35f;
        private const float k_ArrivalSpeedDeadzone = 0.35f;

        private readonly EnemyController _controller;

        private readonly PIDController _xMovePID = new();
        private readonly PIDController _yMovePID = new();
        private readonly PIDController _turnPID = new();

        private float _weaveOffset;

        private readonly ContactFilter2D _obstacleFilter;
        private readonly List<RaycastHit2D> _aheadHits = new();
        private readonly List<Collider2D> _nearbyHits = new();

        // Last look-ahead, for the Scene view gizmo.
        private Vector2 _lastHeading;
        private float _lastLookDistance;

        // "Turning the wheel": while something is close, the nose turns toward
        // the swerve direction instead of the player, so the rear thrusters push
        // the ship around the obstacle. Weight 0 = aim at the player, 1 = fully
        // along the swerve.
        private Vector2 _avoidHeading;
        private float _avoidWeight;

        // Launch out of a station bay: for a short time the enemy flies straight
        // out (still avoiding things) and doesn't fight, then its AI takes over.
        private Vector2 _launchDirection;
        private float _launchTimeLeft;

        public EnemyMovement(EnemyController controller)
        {
            _controller = controller;

            // Solid colliders only, and never bullets.
            _obstacleFilter = new ContactFilter2D { useTriggers = false, };
            _obstacleFilter.SetLayerMask(~LayerMask.GetMask("Projectile"));
        }

        public void InitWeaveOffset()
        {
            _weaveOffset = Random.value * k_MaxWeaveOffset;
        }

        public bool TickLaunch()
        {
            if (_launchTimeLeft > 0f)
            {
                _launchTimeLeft -= Time.fixedDeltaTime;
                Steer(_launchDirection, _launchDirection);
                return true;
            }

            return false;
        }

        // Flies straight along direction for the given seconds (out of a station
        // bay) before the normal AI takes over. No shooting while launching.
        public void Launch(Vector2 direction, float seconds)
        {
            _launchDirection = Direction(direction);
            _launchTimeLeft = _launchDirection == Vector2.zero ? 0f : seconds;
        }

        // Puts a stray enemy back near the fight, stopped, as if it just spawned.
        public void Recall(Vector3 position)
        {
            _controller.rb.position = position;
            _controller.rb.linearVelocity = Vector2.zero;
            _controller.rb.angularVelocity = 0f;
            _controller.transform.position = position;
            _xMovePID.Reset();
            _yMovePID.Reset();
            _turnPID.Reset();
        }

        public void HandleMovement(Vector3 dirToPlayer, float distance)
        {
            Vector3 targetOffset = Vector3.zero;
            float desiredStop = _controller.enemyInfo.stoppingDistance +
                                _controller._rangeOffset;
            float desiredRetreat = _controller.enemyInfo.retreatDistance +
                                   _controller._rangeOffset;

            if (distance > desiredStop)
            {
                targetOffset = dirToPlayer * (distance - desiredStop);
            }
            else if (distance < desiredRetreat)
            {
                targetOffset = -dirToPlayer * (desiredRetreat - distance);
            }

            if (_controller.enemyInfo.driftAmount > 0f)
            {
                bool holdingPosition = targetOffset == Vector3.zero;
                targetOffset += CalculateDrift(dirToPlayer, holdingPosition);
            }

            targetOffset += CalculateSeparation() *
                            _controller.enemyInfo.separationStrength;

            // Swerve around obstacles. Avoidance works on a direction, so the
            // offset's length is put back after (at least 1, so the push away
            // still counts while holding position).
            float offsetLength = targetOffset.magnitude;
            targetOffset = AvoidObstacles(Direction(targetOffset))
                           * Mathf.Max(offsetLength, 1f);

            //Finds the position error in local space
            Vector2 localPosErr
                = _controller.transform.InverseTransformDirection(targetOffset);
            Vector2 localVel
                = _controller.transform.InverseTransformDirection(_controller.rb
                    .linearVelocity);

            //How effective the brakes are based on the current speed
            Vector2 curBrakeStrength = new(-Mathf.Sign(localVel.x),
                -Mathf.Sign(localVel.y));
            //Get the brake strength by taking max accel in the opposite dir
            Vector2 maxBrake
                = _controller.shipManager.GetMaxLocalAccel(curBrakeStrength);

            float brakeScaleX = maxBrake.x > k_MinDistance
                ? 1f / Mathf.Sqrt(maxBrake.x)
                : 1f;
            float brakeScaleY = maxBrake.y > k_MinDistance
                ? 1f / Mathf.Sqrt(maxBrake.y)
                : 1f;

            float dt = Time.fixedDeltaTime;
            float inputX = _xMovePID.CalculateVelocity(
                _controller.movePID, dt, localPosErr.x,
                localVel.x * brakeScaleX);
            float inputY = _yMovePID.CalculateVelocity(
                _controller.movePID, dt, localPosErr.y,
                localVel.y * brakeScaleY);

            _controller.shipManager.Move(new Vector2(inputX, inputY));
        }

        private void MoveTo(Vector2 worldPos, Vector2 aimDirection)
        {
            Vector2 toPos = worldPos - _controller.Position;
            Vector2 separation = CalculateSeparation() *
                                 _controller.enemyInfo.separationStrength;

            if (toPos.magnitude <= k_ArrivalPositionDeadzone &&
                _controller.rb.linearVelocity.magnitude <=
                k_ArrivalSpeedDeadzone &&
                separation.sqrMagnitude < k_MinDistance * k_MinDistance)
            {
                Vector2 avoid = AvoidObstacles(Vector2.zero);
                if (avoid.sqrMagnitude < k_MinDistance * k_MinDistance)
                {
                    _controller.shipManager.Move(Vector2.zero);
                    Face(aimDirection);
                    return;
                }
            }

            Vector2 targetOffset = toPos + separation;
            float offsetLength = targetOffset.magnitude;
            Vector2 avoidedDir = AvoidObstacles(Direction(targetOffset));
            targetOffset = avoidedDir * Mathf.Max(offsetLength, 1f);

            Vector2 localThrust = ComputePIDThrust(targetOffset);
            ApplyThrustAndRotation(localThrust, aimDirection);
        }

        // Smooth, rhythm-free wandering so enemies feel piloted, not on rails.
        // Perlin noise drifts up and down without repeating a fixed pattern, and
        // each enemy reads its own stretch of it (_weaveOffset), so no two move
        // alike. While holding position the ship also bobs closer and farther;
        // if it drifts out of its band, the chase or back-off pulls it back in.
        private Vector3 CalculateDrift(
            Vector3 dirToPlayer,
            bool holdingPosition)
        {
            float t = Time.time * _controller.enemyInfo.weaveFrequency +
                      _weaveOffset;
            Vector3 sideways = Vector3.Cross(Vector3.forward, dirToPlayer);
            Vector3 drift = sideways * SignedNoise(t, k_SidewaysNoiseRow);

            if (holdingPosition)
            {
                drift += dirToPlayer * SignedNoise(t, k_InOutNoiseRow);
                drift *= _controller.enemyInfo.holdDrift;
            }

            return drift * _controller.enemyInfo.driftAmount;
        }

        // Perlin noise remapped from about 0..1 to -1..1.
        private static float SignedNoise(float x, float row) =>
            Mathf.Clamp(Mathf.PerlinNoise(x, row) * 2f - 1f, -1f, 1f);

        private Vector3 CalculateSeparation()
        {
            Vector3 push = Vector3.zero;

            foreach (EnemyController other in ActiveEnemies)
            {
                if (other == _controller)
                {
                    continue;
                }


                Vector3 offset = _controller.transform.position -
                                 other.transform.position;
                float range = _controller.Radius + other.Radius +
                              _controller.enemyInfo.separationPadding;
                float sqrDistance = offset.sqrMagnitude;

                if (sqrDistance < k_MinDistance * k_MinDistance ||
                    sqrDistance >= range * range)
                {
                    continue;
                }

                float distance = Mathf.Sqrt(sqrDistance);
                push += offset * ((1f - distance / range) / distance);
            }

            return push;
        }

        public void HandleRotation(Vector3 dirToPlayer)
        {
            float targetAngle = Mathf.Atan2(dirToPlayer.y, dirToPlayer.x)
                * Mathf.Rad2Deg - 90f;

            // Turn the wheel: the closer an obstacle, the more the nose turns
            // toward the swerve direction instead of the player.
            if (_avoidWeight > 0f)
            {
                float swerveAngle
                    = Mathf.Atan2(_avoidHeading.y, _avoidHeading.x)
                    * Mathf.Rad2Deg - 90f;
                targetAngle
                    = Mathf.LerpAngle(targetAngle, swerveAngle, _avoidWeight);
            }

            float angleErr
                = Mathf.DeltaAngle(_controller.rb.rotation, targetAngle);

            float maxAngleAccel = _controller.shipManager.GetMaxAngleAccelDeg();
            float maxAngAccel = maxAngleAccel *
                                _controller.enemyInfo.turnEfficiency;
            float angBrakeScale = maxAngAccel > 0.1f
                ? 10f / Mathf.Sqrt(maxAngAccel)
                : 1f;

            float rotInput = Mathf.Clamp(
                _turnPID.CalculateVelocity(_controller.turnPID,
                    Time.fixedDeltaTime,
                    angleErr, _controller.rb.angularVelocity * angBrakeScale),
                -1f, 1f);

            _controller.shipManager.Rotate(rotInput *
                                           _controller.enemyInfo
                                               .turnEfficiency);
        }

        // Thrust toward a world direction (length 0..1 = throttle), plus the
        // push away from nearby enemies so they don't stack on top of each other.
        public void Steer(Vector2 worldDirection, Vector2 aimDirection)
        {
            Vector2 separation = CalculateSeparation() *
                                 _controller.enemyInfo.separationStrength;
            Vector2 desired
                = Vector2.ClampMagnitude(worldDirection + separation, 1f);
            desired = AvoidObstacles(desired);

            Vector2 localThrust
                = _controller.transform.InverseTransformDirection(desired);
            ApplyThrustAndRotation(localThrust, aimDirection);
        }

        // Approach to stopping distance, back off if too close, otherwise hold.
        public void KeepDistance(
            Vector2 toTarget,
            float distance,
            float desiredRange)
        {
            Vector2 dir = Direction(toTarget);
            if (dir == Vector2.zero)
            {
                Steer(Vector2.zero, _controller.Forward);
                return;
            }

            float retreat = _controller.enemyInfo.retreatDistance;
            float targetDist = Mathf.Max(desiredRange, retreat + 0.5f);

            if (distance > targetDist)
            {
                Vector2 holdPoint = _controller.Position +
                                    dir * (distance - targetDist);
                MoveTo(holdPoint, dir);
            }
            else if (distance < retreat)
            {
                Vector2 retreatPoint = _controller.Position -
                                       dir * (retreat + 1f - distance);
                MoveTo(retreatPoint, dir);
            }
            else
            {
                MoveTo(_controller.Position, dir);
            }
        }

        private void ApplyThrustAndRotation(
            Vector2 localThrust,
            Vector2 aimDirection)
        {
            Vector2 clampedLocal = Vector2.ClampMagnitude(localThrust, 1f);
            float thrustMag = clampedLocal.magnitude;

            Vector2 faceDir
                = aimDirection.sqrMagnitude > k_MinDistance * k_MinDistance
                    ? aimDirection.normalized
                    : aimDirection;

            if (thrustMag > 0.05f)
            {
                Vector2 localDir = clampedLocal / thrustMag;
                Vector2 availAccel
                    = _controller.shipManager.GetMaxLocalAccel(localDir);
                float forwardAccel = _controller.shipManager
                    .GetMaxLocalAccel(Vector2.up).y;

                float directionAccel = Mathf.Abs(localDir.x) * availAccel.x +
                                       Mathf.Abs(localDir.y) * availAccel.y;

                //if it's faster to rotate or not
                if (forwardAccel > k_MinDistance &&
                    directionAccel < forwardAccel * .45f)
                {
                    Vector2 worldThrustDir =
                        ((Vector2)_controller.transform
                            .TransformDirection(localDir)).normalized;

                    //Blend to the thrust direction
                    float turnBlend
                        = Mathf.Clamp01((thrustMag - 0.05f) / 0.35f);
                    faceDir = Vector2.Lerp(faceDir, worldThrustDir, turnBlend)
                        .normalized;

                    //Throttle back while rotating to prevent unintentional thrust
                    float align = Mathf.Clamp01(Vector2.Dot(_controller.Forward,
                        worldThrustDir));
                    clampedLocal *= align;
                }
            }

            _controller.shipManager.Move(clampedLocal);
            Face(faceDir);
        }

        //So all functions that try to move actually pass in PID parameters
        private Vector2 ComputePIDThrust(Vector3 targetOffsetWorld)
        {
            Vector2 localPosErr =
                _controller.transform.InverseTransformDirection(
                    targetOffsetWorld);
            Vector2 localVel =
                _controller.transform.InverseTransformDirection(_controller.rb
                    .linearVelocity);

            Vector2 curBrakeDir = new(-Mathf.Sign(localVel.x),
                -Mathf.Sign(localVel.y));
            Vector2 maxBrake
                = _controller.shipManager.GetMaxLocalAccel(curBrakeDir);
            float forwardAccel
                = _controller.shipManager.GetMaxLocalAccel(Vector2.up).y;

            float effectiveBrakeX
                = maxBrake.x > k_MinDistance ? maxBrake.x : forwardAccel;
            float effectiveBrakeY
                = maxBrake.y > k_MinDistance ? maxBrake.y : forwardAccel;

            float brakeScaleX = effectiveBrakeX > k_MinDistance
                ? 1f / Mathf.Sqrt(effectiveBrakeX)
                : 1f;
            float brakeScaleY = effectiveBrakeY > k_MinDistance
                ? 1f / Mathf.Sqrt(effectiveBrakeY)
                : 1f;

            float dt = Time.fixedDeltaTime;
            float inputX = _xMovePID.CalculateVelocity(
                _controller.movePID, dt, localPosErr.x,
                localVel.x * brakeScaleX);
            float inputY = _yMovePID.CalculateVelocity(
                _controller.movePID, dt, localPosErr.y,
                localVel.y * brakeScaleY);

            return new Vector2(inputX, inputY);
        }

        // Turns the nose toward a direction with the same PID turning as the
        // old chase (HandleRotation).
        public void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < k_MinDistance * k_MinDistance)
            {
                return;
            }

            HandleRotation(direction);
        }

        // Takes the way the enemy wants to go (length 0..1) and bends it so it
        // doesn't crash, like a driver:
        // 1. Headlights: sweep a circle the ship's size ahead along where it's
        //    moving. If something is in the lane, the part of the move that points
        //    into it turns sideways (it slides around), harder the closer it is.
        // 2. Personal space: anything already close gets the same slide plus a
        //    push away, so things touching it or coming in from the side are
        //    handled too.
        // It also sets the "wheel" (_avoidHeading/_avoidWeight) that
        // HandleRotation uses, because most enemies only have rear thrusters and
        // can't move sideways without turning their nose first.
        private Vector2 AvoidObstacles(Vector2 desired)
        {
            float closestThreat = 0f;

            Vector2 velocity = _controller.rb.linearVelocity;
            float speed = velocity.magnitude;
            Vector2 heading = speed > 0.5f
                ? velocity / speed
                : desired.sqrMagnitude > k_MinDistance * k_MinDistance
                    ? desired.normalized
                    : _controller.Forward;
            float lookDistance = Mathf.Max(_controller.minLookAhead,
                speed * _controller.lookAheadSeconds);
            _lastHeading = heading;
            _lastLookDistance = lookDistance;

            // 1. Headlights.
            if (TryFindObstacleAhead(heading, lookDistance,
                    out RaycastHit2D hit))
            {
                // 0=far, 1=touching
                float closeness = 1f - hit.distance / lookDistance;
                // points out of the obstacle, toward us
                Vector2 away = hit.normal;
                Vector2 tangent = new(-away.y, away.x);

                if (desired.sqrMagnitude < k_MinDistance * k_MinDistance)
                {
                    // Coasting into it with no move of its own: steer to the side.
                    float side = Vector2.Dot(heading, tangent) >= 0f ? 1f : -1f;
                    desired += tangent *
                               (side * closeness * _controller.swerveStrength);
                }
                else
                {
                    desired = SlideAround(desired, away,
                        closeness * _controller.swerveStrength);
                }

                closestThreat = closeness;
            }

            // 2. Personal space.
            desired = ApplyPersonalSpace(desired, ref closestThreat);
            desired = Vector2.ClampMagnitude(desired, 1f);

            // Set the wheel for HandleRotation.
            _avoidWeight = Mathf.Clamp01(closestThreat);
            if (desired.sqrMagnitude > k_MinDistance * k_MinDistance)
            {
                _avoidHeading = desired.normalized;
            }
            else
            {
                _avoidWeight = 0f;
            }

            return desired;
        }

        // Swaps the part of a move that points into an obstacle (whose surface
        // faces "away") for the same amount of sideways, on whichever side the
        // move was already leaning, scaled by strength (0..1+). Head-on picks a
        // side, so it slides off instead of stalling.
        private static Vector2 SlideAround(
            Vector2 desired,
            Vector2 away,
            float strength)
        {
            float into = -Vector2.Dot(desired, away);
            if (into <= 0f)
            {
                return desired;
            }

            Vector2 tangent = new(-away.y, away.x);
            float side = Vector2.Dot(desired, tangent) >= 0f ? 1f : -1f;
            return desired + (away * into + tangent * (into * side)) * strength;
        }

        // The nearest obstacle in the lane ahead (things already touching the
        // ship are left to personal space).
        private bool TryFindObstacleAhead(
            Vector2 heading,
            float lookDistance,
            out RaycastHit2D closest)
        {
            closest = default(RaycastHit2D);
            bool found = false;
            Physics2D.CircleCast(_controller.Position, _controller.Radius,
                heading, _obstacleFilter,
                _aheadHits, lookDistance);

            foreach (RaycastHit2D hit in _aheadHits)
            {
                if (hit.distance <= 0f || !IsObstacle(hit.collider))
                {
                    continue;
                }

                if (!found || hit.distance < closest.distance)
                {
                    closest = hit;
                    found = true;
                }
            }

            return found;
        }

        // For everything inside personal space: slide around it and get pushed
        // away, both stronger the closer it is. Raises closestThreat (0..1) to
        // the strongest one found.
        private Vector2 ApplyPersonalSpace(
            Vector2 desired,
            ref float closestThreat)
        {
            Vector2 push = Vector2.zero;
            Physics2D.OverlapCircle(_controller.Position,
                _controller.Radius + _controller.personalSpace,
                _obstacleFilter, _nearbyHits);

            foreach (Collider2D other in _nearbyHits)
            {
                if (!IsObstacle(other))
                {
                    continue;
                }

                Vector2 offset = _controller.Position -
                                 other.ClosestPoint(_controller.Position);
                float distance = offset.magnitude;
                if (distance < k_MinDistance)
                {
                    // Our centre is inside it: push away from its middle.
                    offset = _controller.Position -
                             (Vector2)other.bounds.center;
                    distance = offset.magnitude;
                    if (distance < k_MinDistance)
                    {
                        continue;
                    }
                }

                float gap = Mathf.Max(0f, distance - _controller.Radius);
                float strength
                    = 1f - Mathf.Clamp01(gap / _controller.personalSpace);
                Vector2 away = offset / distance;

                desired = SlideAround(desired, away, strength);
                push += away * strength;
                closestThreat = Mathf.Max(closestThreat, strength);
            }

            return desired + Vector2.ClampMagnitude(push, 1f) *
                _controller.personalSpacePush;
        }

        // Everything solid counts, except this ship's own tiles and the player's
        // ship (bullets are already left out by the filter).
        private bool IsObstacle(Collider2D other)
        {
            if (!other)
            {
                return false;
            }

            if (other.GetComponentInParent<ShipManager>() ==
                _controller.shipManager)
            {
                return false;
            }

            if (other.GetComponentInParent<PlayerController>())
            {
                return false;
            }

            return !other.GetComponentInParent<EnemyController>();
        }

        // Select an enemy in the Scene view to see its look-ahead.
        public void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !_controller.rb)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Vector3 start = _controller.rb.position;
            Vector3 end = start + (Vector3)(_lastHeading * _lastLookDistance);
            Gizmos.DrawLine(start, end);
            Gizmos.DrawWireSphere(end, _controller.Radius);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(start,
                _controller.Radius + _controller.personalSpace);

            // The "wheel": where the nose is being turned, longer = turned harder.
            if (_avoidWeight > 0f)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(start,
                    start + (Vector3)(_avoidHeading *
                                      (_controller.Radius +
                                       3f * _avoidWeight)));
            }
        }
    }
}
}
