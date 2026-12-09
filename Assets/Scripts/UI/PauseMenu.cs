using Pulsar.Player;
using Pulsar.Settings.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pulsar.UI
{
/// In-game pause menu.
public class PauseMenu : MonoBehaviour
{
    [SerializeField]
    private InputReader input;

    [SerializeField]
    private GameObject pauseButton;

    [SerializeField]
    private GameObject pausePanel;

    private bool _isPaused;

    private void OnEnable()
    {
        PlayerController.PlayerLossEvent += OnPlayerLoss;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerController.PlayerLossEvent -= OnPlayerLoss;
        SetPaused(false);
    }

    private void Update()
    {
        if (Keyboard.current == null ||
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

    public void OnQuitClicked()
    {
        SetPaused(false);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
    }

    private void SetPaused(bool paused)
    {
        _isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (input)
        {
            input.SetGameplayPaused(paused);
        }

        Refresh();
    }

    private void OnPlayerLoss(PlayerController _)
    {
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        pauseButton.SetActive(!_isPaused);
        pausePanel.SetActive(_isPaused);
    }
}
}
