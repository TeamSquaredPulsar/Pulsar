using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Saves and loads input binding overrides through PlayerPrefs and notifies listeners when bindings are saved.
/// </summary>
public static class InputBindingStore
{
    private const string k_Key = "Pulsar.InputBindings";
    public static event Action Changed;

    public static void Load(InputActionAsset asset)
    {
        asset.RemoveAllBindingOverrides();
        if (!PlayerPrefs.HasKey(k_Key))
        {
            return;
        }

        try
        {
            asset.LoadBindingOverridesFromJson(PlayerPrefs.GetString(k_Key));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not load saved controls: {exception.Message}");
        }
    }

    public static void Save(InputActionAsset asset)
    {
        PlayerPrefs.SetString(k_Key, asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
