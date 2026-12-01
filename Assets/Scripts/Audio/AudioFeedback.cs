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
    Jump,
    Land,
    Footstep,
    Death,
    Checkpoint,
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
        { AudioCue.Jump, "Audio/cloth2" },
        { AudioCue.Land, "Audio/impactSoft_medium_000" },
        { AudioCue.Death, "Audio/impactPunch_medium_000" },
        { AudioCue.Checkpoint, "Audio/handleCoins" },
    };

    // A footstep rotates through these clips, so a run of steps does not repeat one sound.
    static readonly string[] FootstepPaths = { "Audio/footstep_concrete_000", "Audio/footstep_concrete_001", "Audio/footstep_concrete_002" };

    // The steps and the landing are quieter than the rest, because they come often.
    static float Scale(AudioCue cue) => cue == AudioCue.Footstep ? 0.5f : cue == AudioCue.Land ? 0.8f : 1f;

    [SerializeField, Range(0f, 1f)] float volume = 0.6f;

    readonly Dictionary<AudioCue, AudioClip> clips = new Dictionary<AudioCue, AudioClip>();
    readonly AudioClip[] footsteps = new AudioClip[FootstepPaths.Length];
    readonly Dictionary<AudioCue, int> counts = new Dictionary<AudioCue, int>();
    AudioSource source;
    int collectedPages;
    int footstepIndex;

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

    /// <summary>How many times this cue was played since this object was created. A test hook.</summary>
    public int CountOf(AudioCue cue) => counts.TryGetValue(cue, out int count) ? count : 0;

    public bool HasClip(AudioCue cue)
    {
        if (cue == AudioCue.Footstep) return System.Array.TrueForAll(footsteps, clip => clip != null);
        return clips.TryGetValue(cue, out var clip) && clip != null;
    }

    /// <summary>Plays one cue. It counts as played even when its clip is missing, so the events can be tested without audio files.</summary>
    public void Play(AudioCue cue)
    {
        LastCue = cue;
        PlayCount++;
        counts[cue] = CountOf(cue) + 1;
        AudioClip clip = null;
        if (cue == AudioCue.Footstep) clip = footsteps[footstepIndex++ % footsteps.Length];
        else clips.TryGetValue(cue, out clip);
        if (clip != null) source.PlayOneShot(clip, CueVolume * Scale(cue));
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
            if (clip == null) Debug.LogWarning($"AudioFeedback: no clip at Resources/{pair.Value} for {pair.Key}, so it stays silent.", this);
            clips[pair.Key] = clip;
        }
        for (int i = 0; i < FootstepPaths.Length; i++)
        {
            footsteps[i] = Resources.Load<AudioClip>(FootstepPaths[i]);
            if (footsteps[i] == null) Debug.LogWarning($"AudioFeedback: no clip at Resources/{FootstepPaths[i]} for a footstep, so it stays silent.", this);
        }
    }

    void OnEnable()
    {
        DimensionManager.Changed += OnDimensionChanged;
        DimensionManager.ToggleBlocked += OnToggleBlocked;
        PlayerRespawn.Respawned += OnRespawned;
        PlayerRespawn.Died += OnDied;
        Checkpoint.Reached += OnCheckpointReached;
        PlayerController.Jumped += OnJumped;
        PlayerController.Landed += OnLanded;
        PlayerController.Stepped += OnStepped;
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
    }

    void OnDisable()
    {
        DimensionManager.Changed -= OnDimensionChanged;
        DimensionManager.ToggleBlocked -= OnToggleBlocked;
        PlayerRespawn.Respawned -= OnRespawned;
        PlayerRespawn.Died -= OnDied;
        Checkpoint.Reached -= OnCheckpointReached;
        PlayerController.Jumped -= OnJumped;
        PlayerController.Landed -= OnLanded;
        PlayerController.Stepped -= OnStepped;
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

    void OnDied(PlayerRespawn _) => Play(AudioCue.Death);

    void OnCheckpointReached(Checkpoint _) => Play(AudioCue.Checkpoint);

    void OnJumped(PlayerController _) => Play(AudioCue.Jump);

    void OnLanded(PlayerController _) => Play(AudioCue.Land);

    void OnStepped(PlayerController _) => Play(AudioCue.Footstep);

    // LevelProgress announces the count once at the start of a level, so only a higher count is a pickup.
    void OnPagesChanged(int collected, int _)
    {
        if (collected > collectedPages) Play(AudioCue.PageCollected);
        collectedPages = collected;
    }

    void OnExitRefused() => Play(AudioCue.ExitRefused);

    void OnCompleted() => Play(AudioCue.LevelComplete);
}
