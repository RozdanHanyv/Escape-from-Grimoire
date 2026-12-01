using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen and the credits. It builds its own canvas, so the MainMenu scene only needs this component on one object.
// The title has a picture on the left and three choices on the right, Enter, Credit and Exit. Until the picture is set in titleArt, a placeholder frame stands in for it.
// The menu is for the mouse only. The choice under the pointer is highlighted and a left click picks it. No key and no gamepad button does anything here.
// Enter loads the first level, Credit opens the credits and Exit quits. Back at the bottom of the credits goes back to the title.
public class MainMenu : MonoBehaviour
{
    static readonly Color Dim = new Color(0f, 0f, 0f, 0.85f);
    static readonly Color TitleDim = new Color(0.06f, 0.05f, 0.12f, 0.65f);
    // The placeholder frame is faint, so it reads as an empty slot and not as part of the final design.
    static readonly Color ArtPlaceholderColor = new Color(1f, 1f, 1f, 0.08f);

    // The choices of the title, which sit at the right like in the sketch of the menu.
    static readonly Vector2 ChoiceAnchor = new Vector2(0.8f, 0.5f);

    /// <summary>The positions of the choices in TitleOptions.</summary>
    public const int EnterChoice = 0, CreditChoice = 1, ExitChoice = 2;

    [SerializeField, Tooltip("The picture on the left of the title. While it is empty, a placeholder frame shows where it goes.")]
    Sprite titleArt;

    [SerializeField, Tooltip("The scene that Enter loads. It has to be in the build list.")]
    string firstLevel = "Level1";

    GameObject titleScreen;
    GameObject creditsScreen;

    /// <summary>The name of the game on the title. Its place and size are a first draft, to be laid out with the art.</summary>
    public Text Title { get; private set; }

    /// <summary>Enter, Credit and Exit, in the order of EnterChoice, CreditChoice and ExitChoice.</summary>
    public OptionList TitleOptions { get; private set; }

    /// <summary>The one choice of the credits, Back.</summary>
    public OptionList CreditOptions { get; private set; }

    /// <summary>The picture slot on the left of the title. It shows titleArt, or a faint frame with a label while titleArt is empty.</summary>
    public Image Art { get; private set; }

    public bool IsCreditsOpen => creditsScreen.activeSelf;

    /// <summary>The scene that Enter loads.</summary>
    public string FirstLevel => firstLevel;

    /// <summary>
    /// The lines of the credits screen. The team line is a placeholder until the team fills in its names.
    /// The other lines follow docs/credits.md, so a new outside pack needs a line here as well.
    /// </summary>
    public static readonly string[] CreditLines =
    {
        "Made by the Escape from Grimoire team",
        "(team names to come)",
        "",
        "Wizard character: Cute 2D Girl - Wizard by FIVE DUCK GAMES",
        "Interface sounds by Kenney (www.kenney.nl), CC0",
        "Sky: QMS Cartoon Skybox Pack FREE by Quantum Mana Studio",
        "Music: Tanukichi Adventure by MAKOOTO (OpenTracks)",
    };

    void Awake()
    {
        // The menu is entered from a paused level, so make sure the clock runs.
        Time.timeScale = 1f;
        BuildCanvas();
    }

    public void OpenCredits() => ShowCredits(true);
    public void CloseCredits() => ShowCredits(false);

    // Quit closes a build and does nothing in the editor.
    public void Quit() => Application.Quit();

    /// <summary>Loads the first level. It logs a warning and stays on the menu when that scene is not in the build list.</summary>
    public void StartGame()
    {
        if (!Application.CanStreamedLevelBeLoaded(firstLevel))
        {
            Debug.LogWarning($"MainMenu: the scene '{firstLevel}' is not in the build list, so nothing was loaded.", this);
            return;
        }
        SceneManager.LoadScene(firstLevel);
    }

    void ShowCredits(bool open)
    {
        titleScreen.SetActive(!open);
        creditsScreen.SetActive(open);
        // A pointer that leaves a text of a screen that is being hidden sends no exit event, so clear both highlights by hand.
        TitleOptions.Highlight(-1);
        CreditOptions.Highlight(-1);
    }

    static GameObject MakeScreen(Transform canvas, string name)
    {
        var screenObject = new GameObject(name, typeof(RectTransform));
        screenObject.transform.SetParent(canvas, false);
        var rect = (RectTransform)screenObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return screenObject;
    }

    void BuildCanvas()
    {
        var canvas = UiBuilder.MakeCanvas(transform, "MainMenuCanvas");
        UiBuilder.EnablePointer(canvas);
        BuildTitleScreen(canvas.transform);
        BuildCreditsScreen(canvas.transform);
        ShowCredits(false);
    }

    void BuildTitleScreen(Transform canvas)
    {
        titleScreen = MakeScreen(canvas, "TitleScreen");
        // The painted sky is bright, so the light text sits on a tint that keeps it above 4.5 to 1. It is drawn first, behind everything else.
        UiBuilder.MakeDim(titleScreen.transform, "Dim", TitleDim);
        BuildArt(titleScreen.transform);

        Title = UiBuilder.MakeText(titleScreen.transform, "Title", 56, TextAnchor.MiddleCenter, ChoiceAnchor, new Vector2(0f, 250f));
        Title.text = "Escape from Grimoire";

        TitleOptions = new OptionList();
        TitleOptions.Add(titleScreen.transform, "Enter", "Enter", 100, ChoiceAnchor, new Vector2(0f, 70f), StartGame);
        TitleOptions.Add(titleScreen.transform, "Credit", "Credit", 100, ChoiceAnchor, new Vector2(0f, -90f), OpenCredits);
        TitleOptions.Add(titleScreen.transform, "Exit", "Exit", 100, ChoiceAnchor, new Vector2(0f, -250f), Quit);
    }

    // The slot of the picture on the left half. The art keeps its aspect inside the slot, so a picture of any shape fits without stretching.
    void BuildArt(Transform parent)
    {
        var artObject = new GameObject("Art");
        artObject.transform.SetParent(parent, false);
        Art = artObject.AddComponent<Image>();
        Art.raycastTarget = false;
        var rect = Art.rectTransform;
        rect.anchorMin = new Vector2(0.04f, 0.1f);
        rect.anchorMax = new Vector2(0.58f, 0.9f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var label = UiBuilder.MakeText(artObject.transform, "Placeholder", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero);
        label.text = "Character art goes here";
        label.color = new Color(1f, 1f, 1f, 0.6f);

        if (titleArt != null)
        {
            Art.sprite = titleArt;
            Art.color = Color.white;
            Art.preserveAspect = true;
            label.gameObject.SetActive(false);
        }
        else
        {
            Art.color = ArtPlaceholderColor;
        }
    }

    void BuildCreditsScreen(Transform canvas)
    {
        creditsScreen = MakeScreen(canvas, "CreditsScreen");
        UiBuilder.MakeDim(creditsScreen.transform, "Dim", Dim);
        UiBuilder.MakeText(creditsScreen.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f)).text = "Credits";
        for (int i = 0; i < CreditLines.Length; i++)
            UiBuilder.MakeText(creditsScreen.transform, "Line" + i, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f - 60f * i)).text = CreditLines[i];
        // Back is a list of one, so it lights up under the pointer like the choices of the title.
        CreditOptions = new OptionList();
        CreditOptions.Add(creditsScreen.transform, "Back", "Back", 56, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), CloseCredits);
    }
}
