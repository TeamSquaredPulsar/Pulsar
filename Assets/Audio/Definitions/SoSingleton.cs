using UnityEngine;

namespace Pulsar.Audio
{
/// <summary>
/// An abstract Singleton class that is intended to be used by ScriptableObjects.
/// </summary>
public abstract class SoSingleton<T> : ScriptableObject
    where T : ScriptableObject
{
    public static T Instance { get; private set; }

    protected virtual void Awake()
    {
        ValidateSingleton();
    }

    protected virtual void OnEnable()
    {
        ValidateSingleton();
    }

    protected virtual void OnDisable()
    {
        Instance = null;
    }

    private void ValidateSingleton()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this as T;
        DontDestroyOnLoad(this);
    }
}
}
