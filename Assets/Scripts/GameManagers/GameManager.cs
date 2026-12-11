using System;
using System.Threading.Tasks;
using Audune.Utils.Dictionary;
using NaughtyAttributes;
using Pulsar.Audio;
using Pulsar.DataClasses;
using Pulsar.Player;
using Pulsar.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Pulsar
{
/// <summary>
/// Used to control data flow between game elements and scenes.
/// Handles loading of scenes, adjusting the game state, and initializing
/// the audio.
/// </summary>
public class GameManager : Singleton<GameManager>
{
    [BoxGroup("References")]
    [SerializeField]
    [RequiredType(typeof(PlayerController))]
    private GameObject playerPrefab;

    [BoxGroup("References")]
    [SerializeField]
    private FmodEvents fmodEvents;

    [SerializeField]
    [SerializableDictionaryOptions(keyHeader = "State",
        valueHeader = "Scene")]
    private SerializableDictionary<GameState, SceneReference> scenes = new();

    protected override void Awake()
    {
        base.Awake();
        StateManager.GameStateChanged += OnGameStateChange;
        AudioManager.FmodEvents = fmodEvents;
    }

    private void Start()
    {
        AudioManager.StartBGM();
    }

    private void OnDestroy()
    {
        StateManager.GameStateChanged -= OnGameStateChange;
    }

    private void OnGameStateChange(GameState obj)
    {
        //Handle case-specific logic here.
        switch (obj)
        {
            case GameState.Sandbox:
            case GameState.Tutorial:
            case GameState.Playing:
                HandleGameStart();
                break;
            case GameState.GameOver:
            case GameState.MainMenu:
            case GameState.Loading:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(obj), obj, null);
        }
    }

    private void HandleGameStart()
    {
        Instantiate(playerPrefab, Vector3.zero, Quaternion.identity);
    }

    public async Task LoadLevel(GameState levelState)
    {
        if (!scenes.TryGetValue(levelState, out SceneReference scene))
        {
            throw new InvalidOperationException(
                $"No scene found for state {levelState}!");
        }

        await SceneTransition.Run(() => LoadLevelScene(levelState, scene));
    }

    private async Task LoadLevelScene(
        GameState levelState,
        SceneReference scene)
    {
        StateManager.SetCurrentState(GameState.Loading);

        AsyncOperationHandle<SceneInstance> sceneLoading
            = Addressables.LoadSceneAsync(scene);
        await sceneLoading.Task;
        if (sceneLoading.Status != AsyncOperationStatus.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to load {scene.SceneName}!");
        }

        StateManager.SetCurrentState(levelState);
    }

}
}
