using System;
using Pulsar.DataClasses;
using UnityEngine;
using UnityEngine.InputSystem;
using static Controls;

namespace Pulsar.Settings.Input
{
public interface IInputReader
{
    void EnablePlayerActions();
}

[CreateAssetMenu(fileName = "NewInputReader", menuName = "Input/Input Reader")]
public class InputReader : ScriptableObject, IPlayerActions, IInputReader
{
    public event Action<Vector2> MoveEvent;
    public event Action<bool> ShootEvent;
    public event Action<float> RotateEvent;
    public event Action<Vector2> MoveCursorEvent;
    public event Action<bool> SelectTileEvent;
    public event Action<int> RotateSelectedTileEvent;

    public event Action PlaceObjectEvent;
    public event Action CancelPlacementEvent;

    public bool IsPlacementModeActive { get; set; }

    // While paused, presses that act on the world (shoot, select, rotate a
    // tile, place) are ignored. 
    public bool IsGameplayPaused { get; private set; }

    private static int s_pointerOverGameplayUI;
    public static bool IsPointerOverGameplayUI => s_pointerOverGameplayUI > 0;

    private Controls _controls;
    private bool _shootForwarded;

    private void Awake()
    {
        if (_controls is not null)
        {
            return;
        }

        CreateNewControls();
    }

    private void OnEnable()
    {
        if (_controls is null)
        {
            CreateNewControls();
        }

        IsPlacementModeActive = false;
        IsGameplayPaused = false;
        _shootForwarded = false;
        s_pointerOverGameplayUI = 0;
        InputBindingStore.Changed += ReloadBindings;
        ReloadBindings();
        _controls?.Player.Enable();
    }

    private void OnDisable()
    {
        IsPlacementModeActive = false;
        InputBindingStore.Changed -= ReloadBindings;
        _controls?.Player.Disable();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
        _controls = null;
    }

    private void CreateNewControls()
    {
        _controls = new Controls();
        InputBindingStore.Load(_controls.asset);
        _controls.Player.SetCallbacks(this);
    }

    private void ReloadBindings()
    {
        bool enabled = _controls.Player.enabled;
        _controls.Player.Disable();
        InputBindingStore.Load(_controls.asset);
        if (enabled)
        {
            _controls.Player.Enable();
        }
    }

    public void EnablePlayerActions()
    {
        _controls.Player.Enable();
    }

    public void SetGameplayPaused(bool paused)
    {
        IsGameplayPaused = paused;
        if (paused && _shootForwarded)
        {
            // Stop shooting when game paused
            _shootForwarded = false;
            ShootEvent?.Invoke(false);
        }
    }

    public static void PointerEnteredGameplayUI() => s_pointerOverGameplayUI++;

    public static void PointerExitedGameplayUI() =>
        s_pointerOverGameplayUI = Mathf.Max(0, s_pointerOverGameplayUI - 1);

    public void OnMove(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            return;
        }

        MoveEvent?.Invoke(context.ReadValue<Vector2>());
    }

    public void OnShoot(InputAction.CallbackContext context)
    {
        if (IsGameplayPaused)
        {
            return;
        }

        if (IsPlacementModeActive)
        {
            if (context.performed)
            {
                PlaceObjectEvent?.Invoke();
            }

            return;
        }
        if (context.canceled)
        {
            if (_shootForwarded)
            {
                _shootForwarded = false;
                ShootEvent?.Invoke(false);
            }

            return;
        }

        if (IsPointerOverGameplayUI && !_shootForwarded)
        {
            return;
        }

        _shootForwarded = true;
        ShootEvent?.Invoke(true);
    }

    public void OnRotate(InputAction.CallbackContext context)
    {
        RotateEvent?.Invoke(context.ReadValue<float>());
    }

    public void OnSelectTile(InputAction.CallbackContext context)
    {
        if (context.started)
        {
            return;
        }

        if (IsGameplayPaused && !context.canceled)
        {
            return;
        }

        if (IsPlacementModeActive)
        {
            if (context.performed)
            {
                CancelPlacementEvent?.Invoke();
            }

            return;
        }

        SelectTileEvent?.Invoke(!context.canceled);
    }

    public void OnMoveCursorGamepad(InputAction.CallbackContext context)
    {
        Vector2 screenCenter = CameraData.ScreenSize / 2;
        Vector2 input = context.ReadValue<Vector2>();
        //Input ranges from -1 to 1; we want -0.5 to 0.5
        input /= 2;
        //Base distance moved off of screen size
        input *= CameraData.ScreenSize;
        //Add the distance moved from screen center
        Vector2 pos = screenCenter + input;
        MoveCursorEvent?.Invoke(pos);
    }

    public void OnMoveCursorMouse(InputAction.CallbackContext context)
    {
        MoveCursorEvent?.Invoke(context.ReadValue<Vector2>());
    }

    public void OnCWRotateSelectedTile(InputAction.CallbackContext context)
    {
        if (context.performed && !IsGameplayPaused)
        {
            RotateSelectedTileEvent?.Invoke(1);
        }
    }

    public void OnCCWRotateSelectedTile(InputAction.CallbackContext context)
    {
        if (context.performed && !IsGameplayPaused)
        {
            RotateSelectedTileEvent?.Invoke(-1);
        }
    }
}
}
