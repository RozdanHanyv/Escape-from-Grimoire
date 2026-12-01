using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen and the credits. It builds its own canvas, so the MainMenu scene only needs this component on one object.
// The title follows the menu design: a black screen with the name of the game at the top left, the picture under it and three choices
// on the right, Enter, Credit and Exit, in the Annie Use Your Telescope font. Until the picture is set in titleArt, a placeholder frame stands in for it.
// The menu is for the mouse only. The choice under the pointer is highlighted and a left click picks it. No key and no gamepad button does anything here.
// Enter loads the first level, Credit opens the credits and Exit quits. Back at the bottom of the credits goes back to the title.
public class MainMenu : MonoBehaviour
{
    // The credits stand on a dark panel, like the pause menu, so the white text keeps its contrast on the paper behind it.
    static readonly Color CreditsPanelColor = new Color(0.08f, 0.07f, 0.14f, 0.95f);
    static readonly Vector2 CreditsPanelSize = new Vector2(1400f, 880f);
    // The design has a plain black screen behind the title, so the tint is opaque and the sky of the scene does not show.
    static readonly Color TitleBackground = Color.black;
    // The placeholder frame is faint, so it reads as an empty slot and not as part of the final design.
    static readonly Color ArtPlaceholderColor = new Color(1f, 1f, 1f, 0.08f);

    /// <summary>The font of the menu, loaded by name from a Resources folder. The built in font stands in when it is missing.</summary>
    public const string FontResource = "Fonts/AnnieUseYourTelescope-Regular";

    /// <summary>The name of the game as the title shows it.</summary>
    public const string GameTitle = "Escape from Grimoire";

    // The places of the design, as fractions of the screen from the bottom left, measured on the 1920 by 1080 frame of the design.
    // The choices line up on their right edge, like in the design.
    static readonly Vector2 TitleAnchor = new Vector2(0.11f, 0.78f);
    const float ChoicesRightEdge = 0.869f;
    static readonly float[] ChoiceHeights = { 0.665f, 0.483f, 0.293f };
    static readonly Vector2 ArtMin = new Vector2(0.155f, 0.128f);
    static readonly Vector2 ArtMax = new Vector2(0.595f, 0.624f);
    const int TitleSize = 110;
    const int ChoiceSize = 72;
    const int CreditSize = 34;
    const float CreditTop = 262f, CreditPitch = 40f;

    /// <summary>The positions of the choices in TitleOptions.</summary>
    public const int EnterChoice = 0, CreditChoice = 1, ExitChoice = 2;

    [SerializeField, Tooltip("The picture on the left of the title. While it is empty, a placeholder frame shows where it goes.")]
    Sprite titleArt;

    [SerializeField, Tooltip("The scene that Enter loads. It has to be in the build list.")]
    string firstLevel = "Level1";

    GameObject titleScreen;
    GameObject creditsScreen;

    /// <summary>The name of the game on the title, at the top left.</summary>
    public Text Title { get; private set; }

    /// <summary>The font of every text of the menu, or the built in font when the font asset is missing.</summary>
    public Font MenuFont { get; private set; }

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
    /// The lines of the credits screen. The team is named with its student numbers, as on the cover of the project report.
    /// The lines after it follow docs/credits.md, so a new outside pack needs a line here as well.
    /// </summary>
    public static readonly string[] CreditLines =
    {
        "Made by the " + GameTitle + " team",
        "Dafid Rosydan Hanif - 245150200111029",
        "Muhammad Rasya Adi Respati - 245150207111026",
        "Syafa Hadyan Rasendriya - 245150207111047",
        "Muhammad Fahmi Siddiq Aqsha - 245150200111030",
        "",
        "Wizard character: Cute 2D Girl - Wizard by FIVE DUCK GAMES",
        "Sounds by Kenney (www.kenney.nl), CC0",
        "Sky: QMS Cartoon Skybox Pack FREE by Quantum Mana Studio",
        "Music: Dreaming world by Kamaboko Sachiko (OpenTracks)",
        "Block textures: CrayonCraft by Happy_AlexRO",
        "Font: Annie Use Your Telescope by Kimberly Geswein (SIL OFL)",
        "Exit portal drawing: hand drawn by the team",
        "Checkpoint sound: Level Up 01 by rhodesmas (Freesound, CC BY)",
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
        MenuFont = Resources.Load<Font>(FontResource);
        if (MenuFont == null)
        {
            Debug.LogWarning($"MainMenu: no font at Resources/{FontResource}, so the menu uses the built in font.", this);
            MenuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        var canvas = UiBuilder.MakeCanvas(transform, "MainMenuCanvas");
        UiBuilder.EnablePointer(canvas);
        BuildTitleScreen(canvas.transform);
        BuildCreditsScreen(canvas.transform);
        ShowCredits(false);
    }

    void BuildTitleScreen(Transform canvas)
    {
        titleScreen = MakeScreen(canvas, "TitleScreen");
        // The black background of the design. It is drawn first, behind everything else.
        UiBuilder.MakeDim(titleScreen.transform, "Dim", TitleBackground);
        BuildArt(titleScreen.transform);

        // The name starts at its anchor and runs to the right, so its left edge stays put whatever its length.
        Title = UiBuilder.MakeText(titleScreen.transform, "Title", TitleSize, TextAnchor.MiddleLeft, TitleAnchor, Vector2.zero);
        Title.rectTransform.pivot = new Vector2(0f, 0.5f);
        Title.font = MenuFont;
        Title.text = GameTitle;

        // In the design every choice is white, so the highlight is the bold face and the "> " in front of it.
        TitleOptions = new OptionList { Font = MenuFont, Alignment = TextAnchor.MiddleRight, Idle = Color.white };
        TitleOptions.Add(titleScreen.transform, "Enter", "Enter", ChoiceSize, new Vector2(ChoicesRightEdge, ChoiceHeights[0]), Vector2.zero, StartGame);
        TitleOptions.Add(titleScreen.transform, "Credit", "Credit", ChoiceSize, new Vector2(ChoicesRightEdge, ChoiceHeights[1]), Vector2.zero, OpenCredits);
        TitleOptions.Add(titleScreen.transform, "Exit", "Exit", ChoiceSize, new Vector2(ChoicesRightEdge, ChoiceHeights[2]), Vector2.zero, Quit);
    }

    // The slot of the picture, under the name and left of the choices. The art keeps its aspect inside the slot, so a picture of any shape fits without stretching.
    void BuildArt(Transform parent)
    {
        var artObject = new GameObject("Art");
        artObject.transform.SetParent(parent, false);
        Art = artObject.AddComponent<Image>();
        Art.raycastTarget = false;
        var rect = Art.rectTransform;
        rect.anchorMin = ArtMin;
        rect.anchorMax = ArtMax;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        var label = UiBuilder.MakeText(artObject.transform, "Placeholder", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero);
        label.font = MenuFont;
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
        UiBuilder.MakePanel(creditsScreen.transform, "Panel", CreditsPanelSize, CreditsPanelColor);
        var header = UiBuilder.MakeText(creditsScreen.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f));
        header.font = MenuFont;
        header.text = "Credits";
        for (int i = 0; i < CreditLines.Length; i++)
        {
            // 40 pixels apart from 262 pixels above the centre, so the fourteen lines end above Back.
            var line = UiBuilder.MakeText(creditsScreen.transform, "Line" + i, CreditSize, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, CreditTop - CreditPitch * i));
            line.font = MenuFont;
            line.text = CreditLines[i];
        }
        // Back is a list of one, so it lights up under the pointer like the choices of the title.
        CreditOptions = new OptionList { Font = MenuFont, Idle = Color.white };
        CreditOptions.Add(creditsScreen.transform, "Back", "Back", 56, new Vector2(0.5f, 0.5f), new Vector2(0f, -330f), CloseCredits);
    }
}
