using System;
using System.Collections;
using Pulsar.Audio;
using Pulsar.DataClasses;
using Pulsar.Settings.Input;
using Pulsar.Ship;
using Pulsar.Tiles;
using UnityEngine;

namespace Pulsar.Player
{
/// <summary>
/// Class that handles converting player input into actions on the player ship.
/// Allows various UI elements and stateful objects to listen for events
/// and access player ship data without having to access or
/// know about what a "ship" is.
/// </summary>
[RequireComponent(typeof(ShipManager))]
public class PlayerController : MonoBehaviour
{
    public static event Action<PlayerController> PlayerSpawnedEvent;
    public static event Action<PlayerController> PlayerLossEvent;

    public static event Action<Bounds> ShipGridUpdate;

    public static Vector3 PlayerPosition = Vector3.zero;

    [SerializeField]
    private InputReader input;

    [SerializeField]
    private ShipManager ship;

    public Vector2 CorePosition
    {
        get
        {
            Tile core = (Tile)ship.Core;
            return core.transform.position;
        }
    }

    private bool _isShooting;
    private Coroutine _shootingCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        ship.ShipGridUpdate += OnShipGridUpdate;
        ship.ShipDestroyedEvent += OnShipDestroyed;
        RegisterInputCallbacks();
        PlayerSpawnedEvent?.Invoke(this);
    }

    private void OnDestroy()
    {
        ship.ShipGridUpdate -= OnShipGridUpdate;
        ship.ShipDestroyedEvent -= OnShipDestroyed;

        input.MoveEvent -= HandleMove;
        input.RotateEvent -= HandleRotate;
        input.ShootEvent -= HandleShoot;
        StopAllCoroutines();
    }

    private void OnShipGridUpdate()
    {
        ShipGridUpdate?.Invoke(GetShipBounds());
    }

    public bool TryGetTile(Vector2Int index, out Tile tile) =>
        ship.Cells.TryGetValue(index, out tile);

    public Bounds GetShipBounds() => ship.GetLocalBounds();

    public bool OwnsTile(Tile tile) => ship.OwnsTile(tile);

    public bool CanAttach(
        Vector2Int location,
        TileInfo tileInfo,
        TileRotation rotation) => ship.CanAttach(location, tileInfo, rotation);

    public void AttachTile(
        Vector2Int location,
        Tile tile,
        TileRotation rotation)
    {
        ship.AttachTile(location, tile, rotation);
        AudioManager.PlayOneShot(
            FmodEvents.Instance.Attach,
            transform.position);
    }

    public void DetatchTile(Tile tile) {
        ship.DetatchTile(tile);
        AudioManager.PlayOneShot(
            FmodEvents.Instance.Detach,
            transform.position);
    }

    private void OnShipDestroyed(ShipManager obj)
    {
        PlayerLossEvent?.Invoke(this);
        Destroy(obj.gameObject);
    }

    private void RegisterInputCallbacks()
    {
        input.MoveEvent += HandleMove;
        input.RotateEvent += HandleRotate;
        input.ShootEvent += HandleShoot;
        input.EnablePlayerActions();
    }

    private void HandleShoot(bool isShooting)
    {
        _isShooting = isShooting;
        if (_isShooting)
        {
            _shootingCoroutine = StartCoroutine(StartShooting());
        }
        else
        {
            StopCoroutine(_shootingCoroutine);
        }
    }

    private void HandleRotate(float obj)
    {
        ship.Rotate(obj);
    }

    private void HandleMove(Vector2 direction)
    {
        ship.Move(direction);
    }

    private void FixedUpdate()
    {
        PlayerPosition = gameObject.transform.position;
    }

    private IEnumerator StartShooting()
    {
        while (_isShooting)
        {
            ship.Fire();
            yield return null;
        }

        _shootingCoroutine = null;
    }
}
}
