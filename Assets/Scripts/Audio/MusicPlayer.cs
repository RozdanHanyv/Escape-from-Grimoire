using UnityEngine;

// Plays one looping music track in every scene, the menu and the levels. It creates itself when play starts and keeps one instance across scene loads,
// so a restart of a level or a return to the menu does not restart the track. The clip is loaded by name from a Resources folder, see ClipPath.
// A missing clip logs one warning and the game stays silent. The fade-in uses unscaled time, so it also runs while the game is paused.
public class MusicPlayer : MonoBehaviour
{
    const string ClipPath = "Music/tanukichi_adventure";

    [SerializeField, Range(0f, 1f)] float volume = 0.3f;
    [SerializeField, Min(0f)] float fadeInSeconds = 1.5f;

    AudioSource source;
    float elapsed;

    public static MusicPlayer Instance { get; private set; }

    /// <summary>True when the clip was found and the track was started. A test hook, because a source that plays cannot be read back without an audio device.</summary>
    public bool Started { get; private set; }

    public bool Loops => source != null && source.loop;

    /// <summary>The volume that the track reaches after the fade-in. It is the base volume of the track scaled by the music volume of the settings.</summary>
    public float TargetVolume => volume * GameSettings.MusicVolume;

    /// <summary>The volume of the source right now, which is lower than TargetVolume during the fade-in.</summary>
    public float CurrentVolume => source != null ? source.volume : 0f;

    /// <summary>The volume at a time since the start, rising in a straight line over the fade time.</summary>
    public static float FadedVolume(float target, float fadeSeconds, float elapsedSeconds) =>
        fadeSeconds <= 0f ? target : target * Mathf.Clamp01(elapsedSeconds / fadeSeconds);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("MusicPlayer");
        DontDestroyOnLoad(holder);
        holder.AddComponent<MusicPlayer>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Subscribed here and not in OnEnable, because Update turns the component off after the fade and the volume must still follow the settings.
        GameSettings.Changed += ApplyVolume;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.clip = Resources.Load<AudioClip>(ClipPath);
        if (source.clip == null)
        {
            Debug.LogWarning($"MusicPlayer: no clip at Resources/{ClipPath}, so the game stays without music.", this);
            enabled = false;
            return;
        }
        source.Play();
        Started = true;
    }

    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        ApplyVolume();
        if (elapsed >= fadeInSeconds) enabled = false;
    }

    // The fade-in and the setting both scale the track, so the source volume is always their product.
    void ApplyVolume()
    {
        if (source != null) source.volume = FadedVolume(TargetVolume, fadeInSeconds, elapsed);
    }

    void OnDestroy()
    {
        GameSettings.Changed -= ApplyVolume;
        if (Instance == this) Instance = null;
    }
}
