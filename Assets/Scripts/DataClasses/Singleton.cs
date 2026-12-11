using UnityEngine;

namespace Pulsar.DataClasses
{
/// <summary>
/// Creates a Singleton from a MonoBehaviour.
///
/// Because MonoBehaviours can exist in multiple scenes and be loaded at runtime,
/// this uses Highlander rules, and the newer one will self-destruct.
/// </summary>
/// <typeparam name="T"></typeparam>
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    public static T Instance { get; private set; }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this as T;
        DontDestroyOnLoad(gameObject);
    }
}
}
