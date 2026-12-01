using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The on screen text of a level. It builds its own canvas, so a scene only needs this component on any object.
// It shows the page count, the title of the level in the corner (when LevelCatalog has one), a hint when the exit is closed, and the end screen.
// The first level of a session also shows a short hint with the key that switches between 2D and 3D, until the player switches or the time runs out.
// The end screen offers R or Start to play again, Enter or the South button for the next level when there is one, and M or the East button for the main menu.
public class LevelHud : MonoBehaviour
{
    [SerializeField] float hintSeconds = 2.5f;

    Text pageText, titleText, centerText, restartText;
    Image endDim;
    Text inputHint;
    float inputHintUntil = float.NegativeInfinity;
    float completedAt = float.PositiveInfinity;
    float hintUntil = float.NegativeInfinity;

    const int UseActiveScene = -2;

    const float InputHintSeconds = 10f;

    /// <summary>True once a level showed the hint about the switch key in this session, so only the first level of a session shows it. A test sets it back to false.</summary>
    public static bool InputHintShown { get; set; }

    // The editor can enter play mode without reloading the domain, and then a static keeps its value from the last play. Reset it at the start of every play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInputHint() => InputHintShown = false;

    /// <summary>True while the hint about the switch key shows.</summary>
    public bool InputHintShows => inputHint.enabled;

    // Keys are ignored for this long after the level ends, so a key that was held at the exit (the jump button of a gamepad is the same as the next level button) does not skip the end screen.
    const float InputDelay = 0.4f;

    /// <summary>The build index of the level that this HUD belongs to. It is the active scene unless it is set before the level ends. A test sets it.</summary>
    public int CurrentBuildIndex { get; set; } = UseActiveScene;

    /// <summary>The build index that Enter loads on the end screen, or -1 when this is the last level.</summary>
    public int NextLevelBuildIndex { get; private set; } = -1;

    /// <summary>True when the dark tint behind the end screen shows.</summary>
    public bool EndDimShows => endDim.enabled;

    /// <summary>The text of the end screen under the message, empty before the level ends.</summary>
    public string EndScreenText => restartText.text;

    /// <summary>The level name in the corner, such as "Level 2: Gate Hall".</summary>
    public string TitleText => titleText.text;

    void Awake() => BuildCanvas();

    void Start()
    {
        if (InputHintShown) return;
        InputHintShown = true;
        inputHint.enabled = true;
        inputHintUntil = Time.unscaledTime + InputHintSeconds;
    }

    void OnEnable()
    {
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
        DimensionManager.Changed += OnDimensionChanged;
    }

    void OnDisable()
    {
        LevelProgress.PagesChanged -= OnPagesChanged;
        LevelProgress.ExitRefused -= OnExitRefused;
        LevelProgress.Completed -= OnCompleted;
        DimensionManager.Changed -= OnDimensionChanged;
    }

    // The player found the switch, so the hint has done its job.
    void OnDimensionChanged(DimensionMode _) => inputHint.enabled = false;

    void Update()
    {
        if (inputHint.enabled && Time.unscaledTime > inputHintUntil) inputHint.enabled = false;
        // The hint is timed with unscaled time, because the clock stops when the level ends.
        if (centerText.text.Length > 0 && !restartText.enabled && Time.unscaledTime > hintUntil) centerText.text = string.Empty;

        if (LevelProgress.Instance == null || !LevelProgress.Instance.IsComplete) return;
        if (Time.unscaledTime - completedAt < InputDelay) return;
        if (RestartPressed()) Restart();
        else if (NextLevelBuildIndex >= 0 && NextPressed()) Load(NextLevelBuildIndex);
        else if (MenuAvailable && MenuPressed()) Load(PauseMenu.MenuScene);
    }

    static bool MenuAvailable => Application.CanStreamedLevelBeLoaded(PauseMenu.MenuScene);

    // A level without pages has nothing to count, so the counter stays empty there.
    void OnPagesChanged(int collected, int total) => pageText.text = total > 0 ? $"Pages {collected}/{total}" : string.Empty;

    void OnExitRefused()
    {
        centerText.text = "The exit needs every page";
        hintUntil = Time.unscaledTime + hintSeconds;
    }

    void OnCompleted()
    {
        centerText.text = "You escaped";
        completedAt = Time.unscaledTime;
        endDim.enabled = true;
        int current = CurrentBuildIndex == UseActiveScene ? SceneManager.GetActiveScene().buildIndex : CurrentBuildIndex;
        NextLevelBuildIndex = MainMenu.FindNextLevel(current);
        var lines = new System.Collections.Generic.List<string> { "R or Start to play again" };
        if (NextLevelBuildIndex >= 0) lines.Add("Enter or the South button for the next level");
        if (MenuAvailable) lines.Add("M or the East button for the main menu");
        restartText.text = string.Join("\n", lines);
        restartText.enabled = true;
    }

    static bool RestartPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return key || pad;
    }

    static bool NextPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        return key || pad;
    }

    static bool MenuPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        return key || pad;
    }

    static void Load(int buildIndex)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(buildIndex);
    }

    static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    static void Restart()
    {
        // The progress object restores the clock when it is destroyed, but load after resetting it to be safe.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void BuildCanvas()
    {
        var canvas = UiBuilder.MakeCanvas(transform, "LevelHudCanvas");
        var canvasObject = canvas.gameObject;
        // A dark tint behind the end screen, so the white text reads over any level background. It is the first child, so the texts draw above it.
        endDim = UiBuilder.MakeDim(canvasObject.transform, "EndDim", new Color(0f, 0f, 0f, 0.6f));
        endDim.enabled = false;
        pageText = UiBuilder.MakeText(canvasObject.transform, "PageCount", 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -30f));
        pageText.text = string.Empty;
        // The scene of the HUD and not the active scene, because a test loads a level on top of its own scene.
        titleText = UiBuilder.MakeText(canvasObject.transform, "LevelTitle", 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -85f));
        // Only a scene with a title shows one, so LevelTest and the scene of a test runner show nothing.
        titleText.text = LevelCatalog.Title(gameObject.scene.name) == null ? string.Empty : LevelCatalog.ListName(gameObject.scene.name);
        // A black outline keeps the white corner texts readable over the bright painted sky, as for the input hint.
        foreach (var corner in new[] { pageText, titleText })
        {
            var cornerOutline = corner.gameObject.AddComponent<Outline>();
            cornerOutline.effectColor = Color.black;
            cornerOutline.effectDistance = new Vector2(2f, -2f);
        }
        centerText = UiBuilder.MakeText(canvasObject.transform, "Message", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f));
        centerText.text = string.Empty;
        restartText = UiBuilder.MakeText(canvasObject.transform, "Restart", 36, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f));
        restartText.enabled = false;
        inputHint = UiBuilder.MakeText(canvasObject.transform, "InputHint", 36, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 60f));
        inputHint.text = "Tab or the North button (Y or Triangle) switches between 2D and 3D";
        // A black outline keeps the white text readable over any level background.
        var outline = inputHint.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2f, -2f);
        inputHint.enabled = false;
    }
}
