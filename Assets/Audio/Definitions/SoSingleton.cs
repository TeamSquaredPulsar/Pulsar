using UnityEngine;

namespace Pulsar.Audio
{
public abstract class SoSingleton<T> : ScriptableObject
    where T : ScriptableObject
{
    private static T _instance;

    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<T>($"Audio/{typeof(T).Name}");
            }

            return _instance;
        }
    }
}
}
