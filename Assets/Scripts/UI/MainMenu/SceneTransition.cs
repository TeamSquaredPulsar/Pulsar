using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Pulsar.UI
{
/// <summary>
/// Runs scene loading behind a persistent fade overlay and blocks UI interaction during transitions.
/// </summary>
public class SceneTransition : MonoBehaviour
{
    [SerializeField][Min(0f)] private float fadeDuration = 0.35f;

    private static SceneTransition s_instance;

    private CanvasGroup _overlayGroup;
    private bool _isTransitioning;

    private static bool IsTransitioning => s_instance != null && s_instance._isTransitioning;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (s_instance == null)
        {
            Create();
        }
    }

    private void Awake()
    {
        if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        s_instance = this;
        DontDestroyOnLoad(gameObject);
        _overlayGroup = GetComponent<CanvasGroup>();
        _overlayGroup.alpha = 0f;
        _overlayGroup.blocksRaycasts = false;
        GetComponent<Canvas>().sortingOrder = short.MaxValue;
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
        }
    }

    public static async Task Run(Func<Task> loadScene)
    {
        if (IsTransitioning)
        {
            return;
        }

        if (s_instance == null)
        {
            Create();
        }

        if (s_instance == null)
        {
            await loadScene();
            return;
        }

        await s_instance.Transition(loadScene);
    }

    private static void Create()
    {
        GameObject prefab = Resources.Load<GameObject>("SceneTransition");
        if (prefab == null)
        {
            Debug.LogWarning("SceneTransition prefab could not be loaded.");
            return;
        }

        Instantiate(prefab);
    }

    private async Task Transition(Func<Task> loadScene)
    {
        _isTransitioning = true;
        _overlayGroup.blocksRaycasts = true;
        try
        {
            await Fade(_overlayGroup.alpha, 1f);
            await Awaitable.NextFrameAsync();
            await loadScene();
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            await Fade(1f, 0f);
        }
        finally
        {
            if (_overlayGroup != null)
            {
                _overlayGroup.alpha = 0f;
                _overlayGroup.blocksRaycasts = false;
            }

            _isTransitioning = false;
        }
    }

    private async Awaitable Fade(float from, float to)
    {
        _overlayGroup.alpha = from;
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            await Awaitable.NextFrameAsync();
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            _overlayGroup.alpha = Mathf.SmoothStep(from, to, elapsed / fadeDuration);
        }

        _overlayGroup.alpha = to;
    }
}

}
