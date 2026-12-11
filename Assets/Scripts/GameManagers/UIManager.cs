using System.Collections.Generic;
using Audune.Utils.Dictionary;
using Pulsar.DataClasses;
using UnityEngine;

// ReSharper disable AsyncVoidMethod

namespace Pulsar
{
/// <summary>
/// Core manager for the UI Handles establishing which of the child UI elements
/// to show based on the current game state when woken up, as well as requesting
/// scene changes from the GameManger.
/// </summary>
public class UIManager : MonoBehaviour
{
    [SerializeField]
    [field:
        SerializableDictionaryOptions(keyHeader = "State", valueHeader = "UI")]
    private SerializableDictionary<GameState, List<GameObject>>
        uiStates = new();

    [SerializeField]
    private Canvas uiCanvas;

    protected void Awake()
    {
        CameraData.MainCameraChanged += OnMainCameraChanged;
        StateManager.GameStateChanged += SetUIMode;
        SetUIMode();
    }

    private void OnDestroy()
    {
        CameraData.MainCameraChanged -= OnMainCameraChanged;
        StateManager.GameStateChanged -= SetUIMode;
    }

    private void OnMainCameraChanged(Camera cam)
    {
        uiCanvas.worldCamera = cam;
    }

    private void SetUIMode()
    {
        SetUIMode(StateManager.CurrentState);
    }

    private void SetUIMode(GameState state)
    {
        uiStates.TryGetValue(state, out List<GameObject> activeElements);
        HashSet<GameObject> updatedElements = new HashSet<GameObject>();

        foreach (List<GameObject> elements in uiStates.Values)
        {
            foreach (GameObject element in elements)
            {
                if (element && updatedElements.Add(element))
                {
                    element.SetActive(activeElements?.Contains(element) ==
                                      true);
                }
            }
        }
    }

    public async void OnStartGameClicked()
    {
        await GameManager.Instance.LoadLevel(GameState.Playing);
    }

    public async void OnToMainMenuClicked()
    {
        await GameManager.Instance.LoadLevel(GameState.MainMenu);
    }

    public async void OnRestartClicked()
    {
        GameState run = StateManager.CurrentState;
        await GameManager.Instance.LoadLevel(run);
    }

    public async void OnSandboxClicked()
    {
        await GameManager.Instance.LoadLevel(GameState.Sandbox);
    }

    public async void OnTutorialClicked()
    {
        await GameManager.Instance.LoadLevel(GameState.Tutorial);
    }
}
}
