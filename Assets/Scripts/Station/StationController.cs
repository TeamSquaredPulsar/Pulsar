using System.Collections.Generic;
using Pulsar.Player;
using Pulsar.Ship;
using Pulsar.Weapons;
using UnityEngine;

namespace Pulsar.Stations
{
/// <summary>
/// The station is a ship that never moves or turns,
/// so each hull gun covers its own side: a gun fires on its own when the
/// player is within range and inside its line of fire (aimTolerance degrees
/// either side of where the barrel points). Pintle turrets aim and fire by
/// themselves, so they need nothing from here.
/// The gun list is rebuilt whenever the ship's tiles change, so a gun that's
/// shot off stops firing.
/// </summary>
[RequireComponent(typeof(ShipManager))]
public class StationController : MonoBehaviour
{
    [SerializeField]
    private ShipManager ship;

    [Tooltip("How close the player has to be before a hull gun fires.")]
    [Min(0f)]
    [SerializeField]
    private float range = 14f;

    [Tooltip("How far off a gun's barrel line (in degrees, either side) the " +
             "player can be and still get shot at.")]
    [Range(0f, 90f)]
    [SerializeField]
    private float aimTolerance = 20f;

    private readonly List<ManualWeapon> _guns = new();

    private void Awake()
    {
        if (!ship)
        {
            ship = GetComponent<ShipManager>();
        }
    }

    private void FixedUpdate()
    {
        Vector2 player = PlayerController.PlayerPosition;
        float rangeSqr = range * range;

        foreach (ManualWeapon gun in _guns)
        {
            if (!gun || !gun.CanFire)
            {
                continue;
            }

            Vector2 toPlayer = player - (Vector2)gun.transform.position;
            if (toPlayer.sqrMagnitude > rangeSqr ||
                Vector2.Angle(gun.transform.up, toPlayer) > aimTolerance)
            {
                continue;
            }

            gun.Fire();
        }
    }

    private void OnEnable()
    {
        ship.ShipGridUpdate += RefreshGuns;
        RefreshGuns();
    }

    private void OnDisable()
    {
        ship.ShipGridUpdate -= RefreshGuns;
    }

    // Select a station in the Scene view to see each gun's line of fire.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (ManualWeapon gun in GetComponentsInChildren<ManualWeapon>())
        {
            Vector3 origin = gun.transform.position;
            Vector3 up = gun.transform.up;
            Gizmos.DrawLine(origin,
                origin + Quaternion.Euler(0f, 0f, aimTolerance) * up * range);
            Gizmos.DrawLine(origin,
                origin + Quaternion.Euler(0f, 0f, -aimTolerance) * up * range);
        }
    }

    // The hull guns still attached to the station.
    private void RefreshGuns()
    {
        _guns.Clear();
        foreach (Tile tile in ship.Cells.Values)
        {
            if (tile is ManualWeapon gun)
            {
                _guns.Add(gun);
            }
        }
    }
}
}
