using System.Collections.Generic;
using UnityEngine;

namespace Pulsar.Hostile
{
/// <summary>
/// What a RadarBlip is, which decides how RadarUI draws it. Station: big and
/// in its own colour while it's sending enemies, a faint dot once it's quiet.
/// Enemy: a small red dot. Elite: a bigger red dot, so the late elite stands out.
/// </summary>
public enum RadarBlipKind
{
    Station,
    Enemy,
    Elite,
}

/// <summary>
/// Marks something the HUD radar (RadarUI) shows. Every blip that's switched on
/// is in All; the radar reads that list each frame, so nothing else needs to
/// know about the radar. SpaceStation adds one to itself and to every enemy it
/// sends.
/// </summary>
public class RadarBlip : MonoBehaviour
{
    private static readonly List<RadarBlip> s_All = new();

    // Every blip that's switched on right now.
    public static IReadOnlyList<RadarBlip> All => s_All;

    public RadarBlipKind Kind { get; private set; } = RadarBlipKind.Enemy;

    // Drawn in this colour (a station's own colour; enemies use the radar's red).
    public Color Colour { get; private set; } = Color.white;

    // A station that's sending enemies right now. The radar draws it big, in its
    // colour, and pins it to the edge when it's out of range.
    public bool Active { get; private set; }

    // When it last became Active (the radar pulses it for a moment).
    public float ActiveSince { get; private set; }

    public void Setup(RadarBlipKind kind, Color colour)
    {
        Kind = kind;
        Colour = colour;
    }

    public void SetActive(bool active)
    {
        if (active && !Active)
        {
            ActiveSince = Time.time;
        }

        Active = active;
    }

    private void OnEnable()
    {
        s_All.Add(this);
    }

    private void OnDisable()
    {
        s_All.Remove(this);
    }

    // With domain reload switched off, statics survive between Play sessions.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearOnLoad()
    {
        s_All.Clear();
    }
}
}
