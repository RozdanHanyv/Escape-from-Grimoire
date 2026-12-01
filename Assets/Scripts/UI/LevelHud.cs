using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The on screen text of a level. It builds its own canvas, so a scene only needs this component on any object.
// It shows the page count, the title of the level in the corner (when LevelCatalog has one), a hint when the exit is closed, and the end screen.
// The end screen offers three choices for the mouse, Retry, Main Menu and Exit. The choice under the pointer is highlighted and a left click picks it.
// No key and no gamepad button does anything on the end screen.
public class LevelHud : MonoBehaviour
{
    /// <summary>The positions of the choices in EndOptions.</summary>
    public const int RetryChoice = 0, MainMenuChoice = 1, ExitChoice = 2;

    [SerializeField] float hintSeconds = 2.5f;

    Text pageText, titleText, centerText;
    Image endDim;
    GameObject endMenu;
    float hintUntil = float.NegativeInfinity;

    /// <summary>True when the dark tint behind the end screen shows.</summary>
    public bool EndDimShows => endDim.enabled;

    /// <summary>True while the choices of the end screen show.</summary>
    public bool EndMenuShows => endMenu.activeSelf;

    /// <summary>Retry, Main Menu and Exit, in the order of RetryChoice, MainMenuChoice and ExitChoice.</summary>
    public OptionList EndOptions { get; private set; }

    /// <summary>The level name in the corner, such as "Level 2: Gate Hall".</summary>
    public string TitleText => titleText.text;

    void Awake() => BuildCanvas();

    void OnEnable()
    {
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
    }

    void OnDisable()
    {
        LevelProgress.PagesChanged -= OnPagesChanged;
        LevelProgress.ExitRefused -= OnExitRefused;
        LevelProgress.Completed -= OnCompleted;
    }

    void Update()
    {
        // The hint is timed with unscaled time, because the clock stops when the level ends.
        if (centerText.text.Length > 0 && !endMenu.activeSelf && Time.unscaledTime > hintUntil) centerText.text = string.Empty;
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
        endDim.enabled = true;
        // Main Menu only makes sense when the scene can be loaded, so it is greyed out otherwise.
        EndOptions.SetEnabled(MainMenuChoice, MenuAvailable);
        // The pointer may already rest where a choice appears, and that sends no enter event until it moves, so start with nothing highlighted.
        EndOptions.Highlight(-1);
        endMenu.SetActive(true);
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
        pageText = UiBuilder.MakeText(canvasObject.transform, "PageCount", 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -30f));
        pageText.text = string.Empty;
        // The scene of the HUD and not the active scene, because a test loads a level on top of its own scene.
        titleText = UiBuilder.MakeText(canvasObject.transform, "LevelTitle", 28, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -85f));
        // Only a scene with a title shows one, so LevelTest and the scene of a test runner show nothing.
        titleText.text = LevelCatalog.Title(gameObject.scene.name) == null ? string.Empty : LevelCatalog.ListName(gameObject.scene.name);
        // A black outline keeps the white corner texts readable over the bright painted sky.
        foreach (var corner in new[] { pageText, titleText })
        {
            var cornerOutline = corner.gameObject.AddComponent<Outline>();
            cornerOutline.effectColor = Color.black;
            cornerOutline.effectDistance = new Vector2(2f, -2f);
        }
        centerText = UiBuilder.MakeText(canvasObject.transform, "Message", 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f));
        centerText.text = string.Empty;

        // The choices live under one object that stays off until the level ends, so the mouse cannot pick them during play.
        endMenu = new GameObject("EndMenu", typeof(RectTransform));
        endMenu.transform.SetParent(canvasObject.transform, false);
        var center = new Vector2(0.5f, 0.5f);
        EndOptions = new OptionList();
        EndOptions.Add(endMenu.transform, "Retry", "Retry", 56, center, new Vector2(0f, -20f), Retry);
        EndOptions.Add(endMenu.transform, "MainMenu", "Main Menu", 56, center, new Vector2(0f, -110f), LoadMenu);
        EndOptions.Add(endMenu.transform, "Exit", "Exit", 56, center, new Vector2(0f, -200f), Quit);
        endMenu.SetActive(false);
    }
}
