using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Where the settings are kept. The game uses PlayerPrefs, and a test swaps in a memory store so it never touches the real preferences.</summary>
public interface ISettingsStore
{
    bool HasKey(string key);
    float GetFloat(string key, float fallback);
    void SetFloat(string key, float value);
    int GetInt(string key, int fallback);
    void SetInt(string key, int value);
    void DeleteKey(string key);
}

sealed class PlayerPrefsStore : ISettingsStore
{
    public bool HasKey(string key) => PlayerPrefs.HasKey(key);
    public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
    public void SetFloat(string key, float value) { PlayerPrefs.SetFloat(key, value); PlayerPrefs.Save(); }
    public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
    public void SetInt(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
    public void DeleteKey(string key) { PlayerPrefs.DeleteKey(key); PlayerPrefs.Save(); }
}

/// <summary>A store that lives only in memory, for tests.</summary>
public sealed class MemorySettingsStore : ISettingsStore
{
    readonly Dictionary<string, float> floats = new Dictionary<string, float>();
    readonly Dictionary<string, int> ints = new Dictionary<string, int>();
    public bool HasKey(string key) => floats.ContainsKey(key) || ints.ContainsKey(key);
    public float GetFloat(string key, float fallback) => floats.TryGetValue(key, out var value) ? value : fallback;
    public void SetFloat(string key, float value) => floats[key] = value;
    public int GetInt(string key, int fallback) => ints.TryGetValue(key, out var value) ? value : fallback;
    public void SetInt(string key, int value) => ints[key] = value;
    public void DeleteKey(string key) { floats.Remove(key); ints.Remove(key); }
}

// The settings of the player. They are saved between sessions in PlayerPrefs, and every script that uses one reads it here when it needs it
// and listens to Changed to update what it already shows or plays. The values are read each time, so a script never holds an old copy.
public static class GameSettings
{
    public const float VolumeStep = 0.1f;
    public const float DefaultVolume = 1f;

    const string MusicKey = "Settings.MusicVolume";
    const string EffectsKey = "Settings.EffectsVolume";
    const string FullscreenKey = "Settings.Fullscreen";
    const string CameraShakeKey = "Settings.CameraShake";

    static ISettingsStore store = new PlayerPrefsStore();

    /// <summary>Raised after any setting changed.</summary>
    public static event Action Changed;

    /// <summary>Replaces the store. A test sets a MemorySettingsStore and puts the old one back at the end. Null restores PlayerPrefs.</summary>
    public static ISettingsStore Store
    {
        get => store;
        set
        {
            store = value ?? new PlayerPrefsStore();
            Changed?.Invoke();
        }
    }

    // The editor runs with the domain reload off, so a store of an earlier play session would otherwise stay.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        store = new PlayerPrefsStore();
        Changed = null;
    }

    // The window mode is only applied once, when the game starts, so a player build keeps the choice of the last session.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyAtStart() => ApplyFullscreen();

    /// <summary>The volume of the music track from 0 to 1. The track has its own base volume, and this scales it.</summary>
    public static float MusicVolume
    {
        get => Mathf.Clamp01(store.GetFloat(MusicKey, DefaultVolume));
        set => SetVolume(MusicKey, value);
    }

    /// <summary>The volume of the sound effects from 0 to 1.</summary>
    public static float EffectsVolume
    {
        get => Mathf.Clamp01(store.GetFloat(EffectsKey, DefaultVolume));
        set => SetVolume(EffectsKey, value);
    }

    /// <summary>True for fullscreen. Until the player chooses, it follows the window that the game started in.</summary>
    public static bool Fullscreen
    {
        get => store.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        set
        {
            store.SetInt(FullscreenKey, value ? 1 : 0);
            ApplyFullscreen();
            Changed?.Invoke();
        }
    }

    /// <summary>True when the camera shakes after a refused switch of the view.</summary>
    public static bool CameraShake
    {
        get => store.GetInt(CameraShakeKey, 1) != 0;
        set
        {
            store.SetInt(CameraShakeKey, value ? 1 : 0);
            Changed?.Invoke();
        }
    }

    /// <summary>Rounds a volume to the nearest step of 0.1 and keeps it between 0 and 1, so ten presses go from 0 to 100 percent without a float drift.</summary>
    public static float Snap(float volume) => Mathf.Clamp01(Mathf.Round(volume / VolumeStep) * VolumeStep);

    static void SetVolume(string key, float value)
    {
        store.SetFloat(key, Snap(value));
        Changed?.Invoke();
    }

    // The editor ignores a change of the window mode, and a choice that the player never made must not change the window.
    static void ApplyFullscreen()
    {
        if (Application.isEditor || !store.HasKey(FullscreenKey)) return;
        Screen.fullScreen = store.GetInt(FullscreenKey, 1) != 0;
    }
}
