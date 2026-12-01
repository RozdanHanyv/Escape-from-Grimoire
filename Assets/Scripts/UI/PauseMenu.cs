using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Pauses a level with Escape or the Start button of a gamepad, and the same key resumes it. A paused level shows a pop up with three choices, Return, Main Menu and Exit.
// The choices are for the mouse only: the choice under the pointer is highlighted and a left click picks it. No other key does anything in the pop up.
// It creates itself when play starts and keeps one instance across scene loads, like AudioFeedback. It only works in a scene that has a DimensionManager, which every level has,
// so the main menu and the end screen of a level cannot be paused.
// Pausing sets Time.timeScale to 0, and the player, the platforms and the physics stop. The view switch is blocked while paused.
public class PauseMenu : MonoBehaviour
{
    /// <summary>The scene that Main Menu loads. It has to be in the build list.</summary>
    public const string MenuScene = "MainMenu";

    /// <summary>The positions of the choices in Options.</summary>
    public const int ReturnChoice = 0, MainMenuChoice = 1, ExitChoice = 2;

    // Plain black like the title of the main menu, a little see through so the paused level still shows at the edge of the pop up.
    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.95f);

    /// <summary>The font of the pop up, the same Annie Use Your Telescope as the main menu. The built in font stands in when it is missing.</summary>
    public Font MenuFont { get; private set; }

    public static PauseMenu Instance { get; private set; }

    public bool IsPaused { get; private set; }

    /// <summary>True while the pause menu is on screen. A test hook next to IsPaused.</summary>
    public bool OverlayVisible => overlay != null && overlay.activeSelf;

    /// <summary>The choices of the pop up, in the order of ReturnChoice, MainMenuChoice and ExitChoice.</summary>
    public OptionList Options { get; private set; }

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

    /// <summary>A level can be paused while it runs, and not when it is over, when no level is loaded or when something else already stopped the clock.</summary>
    public static bool CanPause =>
        DimensionManager.Instance != null && Time.timeScale > 0f && !(LevelProgress.Instance != null && LevelProgress.Instance.IsComplete);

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
        // Main Menu only makes sense when the scene can be loaded, so it is greyed out otherwise.
        Options.SetEnabled(MainMenuChoice, Application.CanStreamedLevelBeLoaded(MenuScene));
        // The pointer may have left a choice while the pop up was hidden, which sends no exit event, so start with nothing highlighted.
        Options.Highlight(-1);
        overlay.SetActive(true);
        // A press just before the pause is still in the jump buffer, and the buffer would run on after the pause because the clock stood still.
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null) player.ClearJumpBuffer();
    }

    void Resume()
    {
        Time.timeScale = timeScaleBefore;
        AudioListener.pause = false;
        IsPaused = false;
        // The overlay can be gone already when the object is destroyed at the end of play, so check it.
        if (overlay != null) overlay.SetActive(false);
    }

    // Another scene replaces the level that was paused, so the clock and the sound go back to normal.
    // An additive scene does not replace the level, so it leaves the pause alone.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (IsPaused && mode == LoadSceneMode.Single) Resume();
    }

    void GoToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MenuScene)) return;
        Resume();
        SceneManager.LoadScene(MenuScene);
    }

    // Quit closes a build and does nothing in the editor, so in the editor the pause stays on.
    static void Quit() => Application.Quit();

    static bool PausePressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return key || pad;
    }

    void BuildOverlay()
    {
        // A sorting order above the HUD, so the dim covers the page count as well.
        var canvas = UiBuilder.MakeCanvas(transform, "PauseCanvas", 10);
        UiBuilder.EnablePointer(canvas);
        overlay = canvas.gameObject;
        UiBuilder.MakeDim(overlay.transform, "Dim", new Color(0f, 0f, 0f, 0.6f));
        // The pop up is a dark box in the middle, so the paused level stays visible around it.
        var panel = UiBuilder.MakePanel(overlay.transform, "Panel", new Vector2(640f, 540f), PanelColor).transform;
        var center = new Vector2(0.5f, 0.5f);
        MenuFont = Resources.Load<Font>(MainMenu.FontResource);
        if (MenuFont == null)
        {
            Debug.LogWarning($"PauseMenu: no font at Resources/{MainMenu.FontResource}, so the pop up uses the built in font.", this);
            MenuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        var title = UiBuilder.MakeText(panel, "Title", 96, TextAnchor.MiddleCenter, center, new Vector2(0f, 180f));
        title.font = MenuFont;
        title.text = "Paused";

        // The choices are white like the ones of the main menu, so the highlight is the bold face and the "> " in front.
        Options = new OptionList { Font = MenuFont, Idle = Color.white };
        Options.Add(panel, "Return", "Return", 64, center, new Vector2(0f, 40f), Resume);
        Options.Add(panel, "MainMenu", "Main Menu", 64, center, new Vector2(0f, -60f), GoToMenu);
        Options.Add(panel, "Exit", "Exit", 64, center, new Vector2(0f, -160f), Quit);
        overlay.SetActive(false);
    }
}
