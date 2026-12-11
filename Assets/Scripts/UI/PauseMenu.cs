using Pulsar.Player;
using Pulsar.Settings.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pulsar.UI
{
/// <summary>
/// The in-game pause menu.
/// </summary>
[DefaultExecutionOrder(-1)]
public class PauseMenu : MonoBehaviour
{
    [SerializeField]
    private InputReader input;

    [SerializeField]
    private GameObject pausePanel;

    private bool IsPaused => input.IsGameplayPaused;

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
        if (!IsPaused && input && input.IsPlacementModeActive)
        {
            return;
        }

        SetPaused(!IsPaused);
    }

    // Button hooks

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
        Time.timeScale = paused ? 0f : 1f;

        input.SetGameplayPaused(paused);

        Refresh();
    }

    private void OnPlayerLoss(PlayerController _)
    {
        gameObject.SetActive(false);
    }

    private void Refresh()
    {
        pausePanel.SetActive(IsPaused);
    }
}
}
