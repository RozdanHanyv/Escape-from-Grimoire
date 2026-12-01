using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The on screen text of a level. It builds its own canvas, so a scene only needs this component on any object.
// It shows the page count, the title of the level in the corner (when LevelCatalog has one), a hint when the exit is closed, the line of the
// current TutorialHint at the bottom, the list of controls in the top left, and the end screen.
// The end screen shows the time of the run and offers four choices for the mouse, Next level, Retry, Main Menu and Exit.
// The choice under the pointer is highlighted and a left click picks it. Next level is greyed out on the last level.
// No key and no gamepad button does anything on the end screen.
public class LevelHud : MonoBehaviour
{
    /// <summary>The positions of the choices in EndOptions.</summary>
    public const int NextChoice = 0, RetryChoice = 1, MainMenuChoice = 2, ExitChoice = 3;

    // The end screen is a black panel in the middle. The message sits at the head, then the result line, then the four choices 90 apart.
    const float EndPanelHeight = 640f, EndMessageY = 240f, EndResultY = 160f;
    const float EndFirstChoiceY = 70f, EndChoicePitch = 90f;

    [SerializeField] float hintSeconds = 2.5f;

    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.55f);

    [Tooltip("Shows the list of controls in the top left corner while the level runs.")]
    [SerializeField] bool showControls = true;

    Text pageText, titleText, timerText, centerText, resultText, tutorialText, controlsText;
    Image tutorialPanel, controlsPanel;
    bool usingGamepad;
    int shownTenth = -1;
    Image endDim, endPanel;
    Font font;
    GameObject endMenu;
    float hintUntil = float.NegativeInfinity;
    bool showsTimer;

    /// <summary>True when the dark tint behind the end screen shows.</summary>
    public bool EndDimShows => endDim.enabled;

    /// <summary>True when the black panel under the end screen shows.</summary>
    public bool EndPanelShows => endPanel.enabled;

    /// <summary>The font of every text of the HUD, the same Annie Use Your Telescope as the menus. The built in font stands in when it is missing.</summary>
    public Font HudFont => font;

    /// <summary>True while the choices of the end screen show.</summary>
    public bool EndMenuShows => endMenu.activeSelf;

    /// <summary>The line under "You escaped" with the time of the run, such as "Time 1:05.3  New best time". It is empty while the level runs and for a scene without a title.</summary>
    public string ResultText => resultText.text;

    /// <summary>The level that Next level loads, or null on the last level and in a scene that is not a level.</summary>
    public string NextScene => LevelCatalog.NextScene(gameObject.scene.name);

    /// <summary>Next level, Retry, Main Menu and Exit, in the order of NextChoice, RetryChoice, MainMenuChoice and ExitChoice.</summary>
    public OptionList EndOptions { get; private set; }

    /// <summary>The level name in the corner, such as "Level 2: Gate Hall".</summary>
    public string TitleText => titleText.text;

    /// <summary>The running time in the top right corner, such as "1:05.3". It is empty for a scene without a title, such as LevelTest.</summary>
    public string TimerText => timerText.text;

    /// <summary>The line of the current TutorialHint at the bottom of the screen, or an empty string.</summary>
    public string TutorialText => tutorialText.text;

    /// <summary>The list of controls in the top left corner, with its color tags, or an empty string when it is off.</summary>
    public string ControlsText => controlsText.text;

    void Awake() => BuildCanvas();

    void OnEnable()
    {
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
        TutorialHint.Changed += ShowTutorial;
        ShowTutorial();
    }

    void OnDisable()
    {
        LevelProgress.PagesChanged -= OnPagesChanged;
        LevelProgress.ExitRefused -= OnExitRefused;
        LevelProgress.Completed -= OnCompleted;
        TutorialHint.Changed -= ShowTutorial;
    }

    void Update()
    {
        if (showsTimer && LevelProgress.Instance != null)
        {
            // The text changes ten times a second at most, so build the string only when the tenth changes.
            int tenth = Mathf.FloorToInt(Mathf.Max(0f, LevelProgress.Instance.Elapsed) * 10f);
            if (tenth != shownTenth)
            {
                shownTenth = tenth;
                timerText.text = GameProgress.FormatTime(LevelProgress.Instance.Elapsed);
            }
        }
        // The hint is timed with unscaled time, because the clock stops when the level ends.
        if (centerText.text.Length > 0 && !endMenu.activeSelf && Time.unscaledTime > hintUntil) centerText.text = string.Empty;

        // The tutorial names the keys of the device that was used last, so a player who picks up a gamepad sees its buttons.
        bool gamepad = usingGamepad;
        if (KeyboardUsed()) gamepad = false;
        else if (GamepadUsed()) gamepad = true;
        if (gamepad != usingGamepad)
        {
            usingGamepad = gamepad;
            ShowTutorial();
            ShowControls();
        }
    }

    static bool KeyboardUsed() => Keyboard.current != null && Keyboard.current.anyKey.isPressed;

    static bool GamepadUsed()
    {
        var pad = Gamepad.current;
        if (pad == null) return false;
        return pad.leftStick.ReadValue().sqrMagnitude > 0.04f || pad.buttonSouth.isPressed || pad.buttonNorth.isPressed || pad.startButton.isPressed;
    }

    // The end screen covers the level, so the tutorial line goes away with it.
    void ShowTutorial()
    {
        if (tutorialText == null) return;
        var hint = TutorialHint.Current;
        tutorialText.text = hint != null && !endMenu.activeSelf ? hint.Text(usingGamepad) : string.Empty;
        FitPanel(tutorialPanel, tutorialText, new Vector2(80f, 36f));
    }

    // The keys of the device that was used last, as the README lists them. The pause key is read in code and not from the input actions.
    void ShowControls()
    {
        if (controlsText == null) return;
        bool show = showControls && !endMenu.activeSelf;
        controlsText.text = !show ? string.Empty : usingGamepad
            ? Line("Move", "Left stick") + "\n" + Line("Jump", "A") + "\n" + Line("Switch 2D / 3D", "Y") + "\n" + Line("Pause", "Start")
            : Line("Move", "WASD") + "\n" + Line("Jump", "Space") + "\n" + Line("Switch 2D / 3D", "Tab") + "\n" + Line("Pause", "Esc");
        FitPanel(controlsPanel, controlsText, new Vector2(32f, 24f));
    }

    static string Line(string action, string key) => $"{action}  <color=#FFD54A>[{key}]</color>";

    // Anchors a box at a corner or an edge, with its pivot on the same point, so it grows away from that edge.
    static void PinPanel(Image panel, Vector2 anchor, Vector2 position)
    {
        var rect = panel.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
    }

    // Sizes the box to the text it backs, and hides it when the text is empty.
    static void FitPanel(Image panel, Text text, Vector2 padding)
    {
        panel.enabled = text.text.Length > 0;
        if (panel.enabled) panel.rectTransform.sizeDelta = new Vector2(text.preferredWidth + padding.x, text.preferredHeight + padding.y);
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
        // The end screen is a black panel like the pause pop up, so the message moves up and grows to sit at the head of it.
        centerText.fontSize = 96;
        centerText.rectTransform.anchoredPosition = new Vector2(0f, EndMessageY);
        resultText.text = ResultLine();
        endDim.enabled = true;
        endPanel.enabled = true;
        // Next level only makes sense when the scene after this one can be loaded.
        EndOptions.SetEnabled(NextChoice, NextAvailable);
        // Main Menu only makes sense when the scene can be loaded, so it is greyed out otherwise.
        EndOptions.SetEnabled(MainMenuChoice, MenuAvailable);
        // The pointer may already rest where a choice appears, and that sends no enter event until it moves, so start with nothing highlighted.
        EndOptions.Highlight(-1);
        endMenu.SetActive(true);
        ShowTutorial();
        ShowControls();
    }

    // The time of the run, and then either the new best or the best so far. A level that is not tracked has no record, so it shows only the time.
    string ResultLine()
    {
        var progress = LevelProgress.Instance;
        if (progress == null || !showsTimer) return string.Empty;
        string line = "Time " + GameProgress.FormatTime(progress.Elapsed);
        if (progress.NewBestTime) return line + "  New best time";
        return progress.BestTime > 0f ? line + "  Best " + GameProgress.FormatTime(progress.BestTime) : line;
    }

    bool NextAvailable => NextScene != null && Application.CanStreamedLevelBeLoaded(NextScene);

    void LoadNext()
    {
        if (!NextAvailable) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(NextScene);
    }

    static void LoadMenu()
    {
        if (!MenuAvailable) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(PauseMenu.MenuScene);
    }

    static void Retry()
    {
        // The progress object restores the clock when it is destroyed, but load after resetting it to be safe.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Quit closes a build and does nothing in the editor.
    static void Quit() => Application.Quit();

    void BuildCanvas()
    {
        var canvas = UiBuilder.MakeCanvas(transform, "LevelHudCanvas");
        UiBuilder.EnablePointer(canvas);
        var canvasObject = canvas.gameObject;
        // A dark tint behind the end screen, so the white text reads over any level background. It is the first child, so the texts draw above it.
        endDim = UiBuilder.MakeDim(canvasObject.transform, "EndDim", new Color(0f, 0f, 0f, 0.6f));
        endDim.enabled = false;
        // The panel of the end screen, black like the pop up of the pause menu. It is drawn after the tint and before the texts.
        endPanel = UiBuilder.MakePanel(canvasObject.transform, "EndPanel", new Vector2(640f, EndPanelHeight), Color.black);
        endPanel.enabled = false;
        font = Resources.Load<Font>(MainMenu.FontResource);
        if (font == null)
        {
            Debug.LogWarning($"LevelHud: no font at Resources/{MainMenu.FontResource}, so the HUD uses the built in font.", this);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        pageText = UiBuilder.MakeText(canvasObject.transform, "PageCount", 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -30f));
        pageText.text = string.Empty;
        // The scene of the HUD and not the active scene, because a test loads a level on top of its own scene.
        titleText = UiBuilder.MakeText(canvasObject.transform, "LevelTitle", 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -85f));
        // Only a scene with a title shows one, so LevelTest and the scene of a test runner show nothing.
        titleText.text = LevelCatalog.Title(gameObject.scene.name) == null ? string.Empty : LevelCatalog.ListName(gameObject.scene.name);
        // A black outline keeps the white corner texts readable over the bright painted sky.
        // The timer sits in the top right corner, and only a level with a title shows it, like the title in the left corner.
        timerText = UiBuilder.MakeText(canvasObject.transform, "LevelTimer", 40, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-40f, -30f));
        showsTimer = LevelCatalog.Title(gameObject.scene.name) != null;
        timerText.text = showsTimer ? GameProgress.FormatTime(0f) : string.Empty;
        foreach (var corner in new[] { pageText, titleText, timerText })
        {
            var cornerOutline = corner.gameObject.AddComponent<Outline>();
            cornerOutline.effectColor = Color.black;
            cornerOutline.effectDistance = new Vector2(2f, -2f);
        }
        centerText = UiBuilder.MakeText(canvasObject.transform, "Message", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f));
        centerText.text = string.Empty;
        // The same black outline keeps the hint readable over the bright sky, because the thin font is lighter than the built in one.
        var messageOutline = centerText.gameObject.AddComponent<Outline>();
        messageOutline.effectColor = Color.black;
        messageOutline.effectDistance = new Vector2(2f, -2f);
        // The controls list sits in the top left under the corner texts, on a dark box so the keys read over any background.
        controlsPanel = UiBuilder.MakePanel(canvasObject.transform, "ControlsPanel", Vector2.zero, PanelColor);
        PinPanel(controlsPanel, new Vector2(0f, 1f), new Vector2(28f, -135f));
        controlsText = UiBuilder.MakeText(canvasObject.transform, "Controls", 34, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(44f, -147f));
        // The tutorial line sits low in the middle, under the player and away from the exit hint and the corner texts.
        // It is large and on a dark box, so a player can read it at a glance while moving.
        tutorialPanel = UiBuilder.MakePanel(canvasObject.transform, "TutorialPanel", Vector2.zero, PanelColor);
        PinPanel(tutorialPanel, new Vector2(0.5f, 0f), new Vector2(0f, 50f));
        tutorialText = UiBuilder.MakeText(canvasObject.transform, "Tutorial", 60, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0f, 68f));
        tutorialText.text = string.Empty;
        foreach (var text in new[] { controlsText, tutorialText })
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(2f, -2f);
        }
        // The result line of the end screen has the same outline as the message, and it is empty until the level ends.
        resultText = UiBuilder.MakeText(canvasObject.transform, "Result", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, EndResultY));
        resultText.text = string.Empty;
        var resultOutline = resultText.gameObject.AddComponent<Outline>();
        resultOutline.effectColor = Color.black;
        resultOutline.effectDistance = new Vector2(2f, -2f);
        foreach (var text in new[] { pageText, titleText, timerText, centerText, resultText, tutorialText, controlsText }) text.font = font;

        // The choices live under one object that stays off until the level ends, so the mouse cannot pick them during play.
        endMenu = new GameObject("EndMenu", typeof(RectTransform));
        endMenu.transform.SetParent(canvasObject.transform, false);
        var center = new Vector2(0.5f, 0.5f);
        // The choices are white like the ones of the menus, at the places of the pause pop up.
        EndOptions = new OptionList { Font = font, Idle = Color.white };
        EndOptions.Add(endMenu.transform, "Next", "Next level", 64, center, new Vector2(0f, EndFirstChoiceY), LoadNext);
        EndOptions.Add(endMenu.transform, "Retry", "Retry", 64, center, new Vector2(0f, EndFirstChoiceY - EndChoicePitch), Retry);
        EndOptions.Add(endMenu.transform, "MainMenu", "Main Menu", 64, center, new Vector2(0f, EndFirstChoiceY - 2f * EndChoicePitch), LoadMenu);
        EndOptions.Add(endMenu.transform, "Exit", "Exit", 64, center, new Vector2(0f, EndFirstChoiceY - 3f * EndChoicePitch), Quit);
        endMenu.SetActive(false);
        // The lists read endMenu to stay hidden on the end screen, so they are filled after it exists.
        ShowControls();
        ShowTutorial();
    }
}
