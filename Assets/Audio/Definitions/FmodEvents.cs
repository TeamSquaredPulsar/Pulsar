using FMODUnity;
using NaughtyAttributes;
using UnityEngine;

namespace Pulsar.Audio
{
/// <summary>
/// A Scriptable Object that is used to map all of the events references
/// in Fmod to C# properties.
/// This means we can rename, change, and move FMOD events around in FmodStudio
/// without having to worry about breaking references in game. We can just
/// update this one reference in the Editor and have anything that wants that
/// sound use it.
/// </summary>
[CreateAssetMenu(fileName = "FmodEvents",
    menuName = "Pulsar/Audio/FmodEvents")]
public class FmodEvents : ScriptableObject
{
    public static FmodEvents Instance { get;  private set; }

    private void OnEnable()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this);
        }
        else if  (Instance != this)
        {
            Debug.LogWarning("Multiple FmodEvents instances have been found. Destroying newest.");
            DestroyImmediate(this);
        }
    }

    [field: BoxGroup("BGM")]
    [field: SerializeField]
    public EventReference BGM { get; private set; }

    [field: BoxGroup("Damage")]
    [field: SerializeField]
    public EventReference ShipHit { get; private set; }

    [field: BoxGroup("Damage")]
    [field: SerializeField]
    public EventReference ShipReduceState { get; private set; }

    [field: BoxGroup("Damage")]
    [field: SerializeField]
    public EventReference ShipDestroy { get; private set; }

    [field: BoxGroup("Attack")]
    [field: SerializeField]
    public EventReference ShootLight { get; private set; }

    [field: BoxGroup("Attack")]
    [field: SerializeField]
    public EventReference ShootHeavy { get; private set; }

    [field: BoxGroup("Rocket")]
    [field: SerializeField]
    public EventReference RocketExplode { get; private set; }

    [field: BoxGroup("Rocket")]
    [field: SerializeField]
    public EventReference RocketMove { get; private set; }

    [field: BoxGroup("UI")]
    [field: SerializeField]
    public EventReference ButtonClick { get; private set; }

    [field: BoxGroup("Inputs")]
    [field: SerializeField]
    public EventReference Thrust { get; private set; }

    [field: BoxGroup("Inputs")]
    [field: SerializeField]
    public EventReference Attach { get; private set; }

    [field: BoxGroup("Inputs")]
    [field: SerializeField]
    public EventReference Detach { get; private set; }
}
}
