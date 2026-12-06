using UnityEngine;

namespace Pulsar.Audio
{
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
        Debug.Log("ValidatingSO");
        if (Instance != null && Instance != this)
        {
            Debug.Log("Destroying SO");
            Destroy(this);
            return;
        }
        Debug.Log($"SO: {typeof(T).Name}");
        Instance = this as T;
        DontDestroyOnLoad(this);
    }
}
}
