using System.Collections.Generic;
using UnityEngine;

public enum AudioCue
{
    SwitchTo2D,
    SwitchTo3D,
    SwitchRefused,
    PageCollected,
    Respawn,
    ExitRefused,
    LevelComplete,
}

// Plays a short sound for each event of the game. It listens to the static events of the other scripts, so no scene needs to hold it.
// It creates itself when play starts and keeps one instance across scene loads, which also covers a restart of the level.
// The clips are loaded by name from a Resources folder, see ClipPaths. A missing clip is skipped with one warning and the game goes on.
public class AudioFeedback : MonoBehaviour
{
    static readonly Dictionary<AudioCue, string> ClipPaths = new Dictionary<AudioCue, string>
    {
        { AudioCue.SwitchTo2D, "Audio/maximize_003" },
        { AudioCue.SwitchTo3D, "Audio/minimize_003" },
        { AudioCue.SwitchRefused, "Audio/error_004" },
        { AudioCue.PageCollected, "Audio/pluck_001" },
        { AudioCue.Respawn, "Audio/drop_002" },
        { AudioCue.ExitRefused, "Audio/error_002" },
        { AudioCue.LevelComplete, "Audio/confirmation_004" },
    };

    [SerializeField, Range(0f, 1f)] float volume = 0.6f;

    readonly Dictionary<AudioCue, AudioClip> clips = new Dictionary<AudioCue, AudioClip>();
    AudioSource source;
    int collectedPages;

    public static AudioFeedback Instance { get; private set; }

    /// <summary>The volume of a cue. It is the base volume scaled by the effects volume of the settings.</summary>
    public float CueVolume => volume * GameSettings.EffectsVolume;

    /// <summary>The cue that was played last. A test hook, because a played clip cannot be read back from the source.</summary>
    public AudioCue? LastCue { get; private set; }

    /// <summary>How many cues were played since this object was created.</summary>
    public int PlayCount { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("AudioFeedback");
        DontDestroyOnLoad(holder);
        holder.AddComponent<AudioFeedback>();
    }

    public bool HasClip(AudioCue cue) => clips.TryGetValue(cue, out var clip) && clip != null;

    /// <summary>Plays one cue. It counts as played even when its clip is missing, so the events can be tested without audio files.</summary>
    public void Play(AudioCue cue)
    {
        LastCue = cue;
        PlayCount++;
        if (clips.TryGetValue(cue, out var clip) && clip != null) source.PlayOneShot(clip, CueVolume);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Awake runs before OnEnable, so a disabled duplicate never subscribes while it waits to be destroyed.
            enabled = false;
            Destroy(gameObject);
            return;
        }
        Instance = this;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        foreach (var pair in ClipPaths)
        {
            var clip = Resources.Load<AudioClip>(pair.Value);
            if (clip == null) Debug.LogWarning($"AudioFeedback: no clip at Resources/{pair.Value}.wav for {pair.Key}, so it stays silent.", this);
            clips[pair.Key] = clip;
        }
    }

    void OnEnable()
    {
        DimensionManager.Changed += OnDimensionChanged;
        DimensionManager.ToggleBlocked += OnToggleBlocked;
        PlayerRespawn.Respawned += OnRespawned;
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
    }

    void OnDisable()
    {
        DimensionManager.Changed -= OnDimensionChanged;
        DimensionManager.ToggleBlocked -= OnToggleBlocked;
        PlayerRespawn.Respawned -= OnRespawned;
        LevelProgress.PagesChanged -= OnPagesChanged;
        LevelProgress.ExitRefused -= OnExitRefused;
        LevelProgress.Completed -= OnCompleted;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnDimensionChanged(DimensionMode mode) => Play(mode == DimensionMode.Mode2D ? AudioCue.SwitchTo2D : AudioCue.SwitchTo3D);

    void OnToggleBlocked(DimensionMode _) => Play(AudioCue.SwitchRefused);

    void OnRespawned(PlayerRespawn _) => Play(AudioCue.Respawn);

    // LevelProgress announces the count once at the start of a level, so only a higher count is a pickup.
    void OnPagesChanged(int collected, int _)
    {
        if (collected > collectedPages) Play(AudioCue.PageCollected);
        collectedPages = collected;
    }

    void OnExitRefused() => Play(AudioCue.ExitRefused);

    void OnCompleted() => Play(AudioCue.LevelComplete);
}
