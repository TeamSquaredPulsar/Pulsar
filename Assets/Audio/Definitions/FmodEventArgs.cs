namespace Pulsar.Audio
{
public enum VolumeChannel{
    Master,
    Music,
    Sfx,
}
public static class FmodEventParameterNames
{
    public const string MasterVolumeName = "GlobalVolume";
    public const string MusicVolumeName = "MusicVolume";
    public const string SfxVolumeName = "SFXVolume";
}
}
