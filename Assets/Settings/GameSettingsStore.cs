// Author: Tuan
// Summary: Loads and saves game preferences as JSON and applies display and audio settings at runtime.

using System;
using System.IO;
using Pulsar.Audio;
using UnityEngine;
// using Pulsar.Audio;

namespace Pulsar.Settings
{
public static class GameSettingsStore
{
    private const string k_FileName = "gamecof.data";

    private static string FilePath => Path.Combine(Application.persistentDataPath, k_FileName);

    public static event Action<bool, Vector2Int> ScreenChanged;

    private static GameSettings s_current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Application.quitting -= Save;
        s_current = null;
        ScreenChanged = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        Load();
        Application.quitting += Save;
    }

    public static GameSettings Current
    {
        get
        {
            if (s_current == null)
            {
                Load();
            }

            return s_current;
        }
    }

    public static void Load()
    {
        GameSettings loaded = new GameSettings();
        if (File.Exists(FilePath))
        {
            try
            {
                loaded = Deserialize(File.ReadAllText(FilePath));
            }
            catch (Exception exception) when (exception is IOException
                                              || exception is UnauthorizedAccessException
                                              || exception is ArgumentException)
            {
                Debug.LogWarning($"Could not load settings from '{FilePath}': {exception.Message}. Using defaults.");
                loaded = new GameSettings();
            }
        }

        loaded.Normalize();
        s_current = loaded;
        Apply();
        Save();
    }

    private static GameSettings Deserialize(string json)
    {
        GameSettings settings = new GameSettings();
        JsonUtility.FromJsonOverwrite(json, settings);

        return settings;
    }

    public static void Save()
    {
        if (s_current == null)
        {
            return;
        }

        s_current.Normalize();
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(FilePath, JsonUtility.ToJson(s_current, true));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not save settings to '{FilePath}': {exception.Message}");
        }
    }

    public static void Apply()
    {
        if (s_current == null)
        {
            Load();
            return;
        }

        ApplyDisplay();
        GameSettings settings = Current;
        AudioManager.SetVolume(VolumeChannel.Master, settings.masterVolume);
        AudioManager.SetVolume(VolumeChannel.Music, settings.musicVolume);
        AudioManager.SetVolume(VolumeChannel.Sfx, settings.sfxVolume);
    }

    private static void ApplyDisplay()
    {
        GameSettings settings = Current;
        settings.Normalize();
        Screen.SetResolution(settings.resolution.x, settings.resolution.y,
            settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        ScreenChanged?.Invoke(settings.fullscreen, settings.resolution);
    }

    public static void SetFullscreen(bool fullscreen)
    {
        Current.fullscreen = fullscreen;
        ApplyDisplay();
    }

    public static void SetResolution(Vector2Int resolution)
    {
        Current.resolution = resolution;
        ApplyDisplay();
    }

    public static void SetMasterVolume(float volume)
    {
        GameSettings settings = Current;
        settings.masterVolume = volume;
        settings.Normalize();
        AudioManager.SetVolume(VolumeChannel.Master, volume);
    }

    public static void SetMusicVolume(float volume)
    {
        GameSettings settings = Current;
        settings.musicVolume = volume;
        settings.Normalize();
        AudioManager.SetVolume(VolumeChannel.Music, volume);
    }

    public static void SetSfxVolume(float volume)
    {
        GameSettings settings = Current;
        settings.sfxVolume = volume;
        settings.Normalize();
        AudioManager.SetVolume(VolumeChannel.Sfx, volume);
    }
}
}
