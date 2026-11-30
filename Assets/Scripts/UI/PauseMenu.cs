using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pauses a level with Escape or the Start button of a gamepad. A paused level shows a short menu, R restarts the level and M goes to the main menu.
// It creates itself when play starts and keeps one instance across scene loads, like AudioFeedback. It only works in a scene that has a DimensionManager, which every level has,
// so the main menu and the end screen of a level cannot be paused.
// Pausing sets Time.timeScale to 0, and the player, the platforms and the physics stop. The view switch is blocked while paused.
public class PauseMenu : MonoBehaviour
{
    /// <summary>The scene that M loads. It has to be in the build list.</summary>
    public const string MenuScene = "MainMenu";

    public static PauseMenu Instance { get; private set; }

    public bool IsPaused { get; private set; }

    /// <summary>True while the pause menu is on screen. A test hook next to IsPaused.</summary>
    public bool OverlayVisible => overlay != null && overlay.activeSelf;

    GameObject overlay;
    float timeScaleBefore = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("PauseMenu");
        DontDestroyOnLoad(holder);
        holder.AddComponent<PauseMenu>();
    }

    /// <summary>A level can be paused while it runs, and not when it is over or when no level is loaded.</summary>
    public static bool CanPause =>
        DimensionManager.Instance != null && !(LevelProgress.Instance != null && LevelProgress.Instance.IsComplete);

    /// <summary>True while a level is paused. The input of the game checks this before it acts.</summary>
    public static bool Paused => Instance != null && Instance.IsPaused;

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
        BuildOverlay();
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (IsPaused) Resume();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (PausePressed()) Toggle();
        else if (IsPaused)
        {
            if (RestartPressed()) Restart();
            else if (MenuPressed()) GoToMenu();
        }
    }

    /// <summary>Pauses a running level or resumes a paused one. It does nothing when the level cannot be paused.</summary>
    public void Toggle()
    {
        if (IsPaused) Resume();
        else if (CanPause) Pause();
    }

    void Pause()
    {
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        IsPaused = true;
        overlay.SetActive(true);
    }

    void Resume()
    {
        Time.timeScale = timeScaleBefore;
        AudioListener.pause = false;
        IsPaused = false;
        overlay.SetActive(false);
    }

    // Another scene replaces the level that was paused, so the clock and the sound go back to normal.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsPaused) return;
        IsPaused = false;
        AudioListener.pause = false;
        Time.timeScale = 1f;
        overlay.SetActive(false);
    }

    void Restart()
    {
        Resume();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void GoToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MenuScene)) return;
        Resume();
        SceneManager.LoadScene(MenuScene);
    }

    static bool PausePressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return key || pad;
    }

    static bool RestartPressed() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;

    static bool MenuPressed() => Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;

    void BuildOverlay()
    {
        // A sorting order above the HUD, so the dim covers the page count as well.
        var canvas = UiBuilder.MakeCanvas(transform, "PauseCanvas", 10);
        overlay = canvas.gameObject;
        UiBuilder.MakeDim(overlay.transform, "Dim", new Color(0f, 0f, 0f, 0.6f));
        UiBuilder.MakeText(overlay.transform, "Title", 96, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f)).text = "Paused";
        UiBuilder.MakeText(overlay.transform, "Resume", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f)).text = "Esc or Start to resume";
        UiBuilder.MakeText(overlay.transform, "Restart", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f)).text = "R to restart the level";
        UiBuilder.MakeText(overlay.transform, "Menu", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f)).text = "M for the main menu";
        overlay.SetActive(false);
    }
}
