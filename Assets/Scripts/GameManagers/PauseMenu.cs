using Pulsar.DataClasses;
using Pulsar.Player;
using Pulsar.Settings.Input;
using Pulsar.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pulsar
{
/// In-game pause menu. 
public class PauseMenu : MonoBehaviour
{
    private const string k_PrefabName = "PauseMenu";

    [SerializeField]
    private InputReader input;

    [SerializeField]
    private Canvas canvas;

    [SerializeField]
    private GameObject pauseButton;

    [SerializeField]
    private GameObject pausePanel;

    public static PauseMenu Instance { get; private set; }

    public static bool IsPaused => Instance && Instance._isPaused;

    private bool _isPaused;
    private bool _runActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (Instance)
        {
            return;
        }

        GameObject prefab = Resources.Load<GameObject>(k_PrefabName);
        if (!prefab)
        {
            Debug.LogWarning("PauseMenu prefab could not be loaded.");
            return;
        }

        Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        StateManager.GameStateChanged += OnGameStateChanged;
        CameraData.MainCameraChanged += OnMainCameraChanged;
        PlayerController.PlayerLossEvent += OnPlayerLoss;

        OnMainCameraChanged(CameraData.MainCamera);
        OnGameStateChanged(StateManager.CurrentState);
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        StateManager.GameStateChanged -= OnGameStateChanged;
        CameraData.MainCameraChanged -= OnMainCameraChanged;
        PlayerController.PlayerLossEvent -= OnPlayerLoss;
        SetPaused(false);
        Instance = null;
    }

    private void Update()
    {
        if (!_runActive || Keyboard.current == null ||
            !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        // If an object is being placed, Esc cancels that first.
        if (!_isPaused && input && input.IsPlacementModeActive)
        {
            return;
        }

        SetPaused(!_isPaused);
    }

    // Button hooks 

    public void OnPauseClicked() => SetPaused(true);

    public void OnResumeClicked() => SetPaused(false);

    public async void OnRestartClicked()
    {
        GameState run = StateManager.CurrentState;
        EndRun();
        await GameManager.Instance.LoadLevel(run);
    }

    public async void OnMainMenuClicked()
    {
        EndRun();
        await GameManager.Instance.LoadLevel(GameState.MainMenu);
    }

    public void OnQuitClicked()
    {
        EndRun();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void EndRun()
    {
        SetPaused(false);
        _runActive = false;
        Refresh();
    }

    private void SetPaused(bool paused)
    {
        if (paused && !_runActive)
        {
            return;
        }

        _isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (input)
        {
            input.SetGameplayPaused(paused);
        }

        Refresh();
    }

    private void OnGameStateChanged(GameState state)
    {
        // Sandbox has its own Main Menu button, so no pause menu there.
        _runActive = state is GameState.Playing
            or GameState.Tutorial;
        if (!_runActive && _isPaused)
        {
            SetPaused(false);
        }

        Refresh();
    }

    private void OnPlayerLoss(PlayerController _)
    {
        EndRun();
    }

    private void OnMainCameraChanged(Camera cam)
    {
        if (canvas && cam)
        {
            canvas.worldCamera = cam;
        }
    }

    private void Refresh()
    {
        if (canvas && !canvas.worldCamera && CameraData.MainCamera)
        {
            canvas.worldCamera = CameraData.MainCamera;
        }

        pauseButton.SetActive(_runActive && !_isPaused);
        pausePanel.SetActive(_runActive && _isPaused);
    }
}
}
