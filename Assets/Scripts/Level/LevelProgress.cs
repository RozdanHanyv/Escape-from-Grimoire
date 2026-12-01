using System;
using UnityEngine;

// Counts the pages of the level and decides when the level is complete.
// A level scene holds one LevelProgress. The count is taken in Start, after every Awake, so the order of creation does not matter.
// Completing the level stops the game clock with Time.timeScale = 0, and the clock is restored when this object goes away.
public class LevelProgress : MonoBehaviour
{
    public static LevelProgress Instance { get; private set; }

    /// <summary>Raised when a page is picked up. The arguments are the pages collected and the pages in the level.</summary>
    public static event Action<int, int> PagesChanged;

    /// <summary>Raised once, when the player reaches the exit with every page.</summary>
    public static event Action Completed;

    /// <summary>Raised when the player reaches the exit while pages are still missing.</summary>
    public static event Action ExitRefused;

    public int Total { get; private set; }
    public int Collected { get; private set; }
    public bool IsComplete { get; private set; }
    public bool HasAllPages => Collected >= Total;

    /// <summary>The game time since the level started, in seconds. It stops when the level is paused and when it is complete, because it counts scaled time.</summary>
    public float Elapsed { get; private set; }

    /// <summary>The scene that the progress is kept under. It is the scene of this object, and a test may set it.</summary>
    public string SceneName { get => sceneName ?? gameObject.scene.name; set => sceneName = value; }

    /// <summary>True after the level was completed with a time shorter than every saved one.</summary>
    public bool NewBestTime { get; private set; }

    /// <summary>The shortest saved time of this level in seconds after the run, or 0 when the level is not tracked.</summary>
    public float BestTime { get; private set; }

    string sceneName;
    float timeScaleBefore = 1f;

    void Update()
    {
        if (!IsComplete) Elapsed += Time.deltaTime;
    }

    void Awake() => Instance = this;

    void Start()
    {
        Total = FindObjectsByType<PagePickup>(FindObjectsInactive.Exclude).Length;
        PagesChanged?.Invoke(Collected, Total);
    }

    void OnDestroy()
    {
        if (IsComplete) Time.timeScale = timeScaleBefore;
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Counts one page. It returns false, and the page should stay in the scene, when the level is already complete.
    /// A page that appeared after Start was not in the count, so it raises the total.
    /// </summary>
    public bool Collect()
    {
        if (IsComplete) return false;
        Collected++;
        Total = Mathf.Max(Total, Collected);
        GameProgress.RecordPages(SceneName, Collected, Total);
        PagesChanged?.Invoke(Collected, Total);
        return true;
    }

    /// <summary>Called by the exit. It completes the level when every page is collected, or when the exit does not ask for them.</summary>
    public void TryComplete(bool requireAllPages)
    {
        if (IsComplete) return;
        if (requireAllPages && !HasAllPages)
        {
            ExitRefused?.Invoke();
            return;
        }
        IsComplete = true;
        NewBestTime = GameProgress.RecordCompletion(SceneName, Elapsed, Collected, Total);
        BestTime = GameProgress.BestTime(SceneName);
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        Completed?.Invoke();
    }
}
