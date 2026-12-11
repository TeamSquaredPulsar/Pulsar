namespace Pulsar.Audio
{
/// <summary>
/// Used by the AudioManager for setting the audio levels. Abstracts away
/// the underlying string so we can change the name of the channels without
/// having to adjust code elsewhere. The AudioManager takes care of mapping
/// these enum values to strings.
/// </summary>
public enum VolumeChannel{
    Master,
    Music,
    Sfx,
}
/// <summary>
/// The string values used by FMOD to control various audio channels.
/// These must be written <b>EXACTLY</b> as they are in FMOD Studio.
/// They are internal and should not be exposed to the wider project.
/// </summary>
internal static class FmodEventParameterNames
{
    public const string MasterVolumeName = "GlobalVolume";
    public const string MusicVolumeName = "MusicVolume";
    public const string SfxVolumeName = "SFXVolume";
}
}
