namespace Pulsar.Audio
{
public enum VolumeChannel{
    Master,
    Music,
    SFX,
}
public static class FmodEventParameterNames
{
    public const string k_MasterVolumeName = "GlobalVolume";
    public const string k_MusicVolumeName = "MusicVolume";
    public const string k_SfxVolumeName = "SFXVolume";
}
}
