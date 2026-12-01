using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen, the list of the levels and the credits. It builds its own canvas, so the MainMenu scene only needs this component on one object.
// The title follows the menu design: a black screen with the name of the game at the top left, the picture under it and three choices
// on the right, Enter, Credit and Exit, in the Annie Use Your Telescope font. Until the picture is set in titleArt, a placeholder frame stands in for it.
// The menu is for the mouse only. The choice under the pointer is highlighted and a left click picks it. No key and no gamepad button does anything here.
// Enter opens the list of the levels, Credit opens the credits and Exit quits. Back at the bottom of the list and of the credits goes back to the title.
// The list has the look of the title. A level opens when the level before it is cleared, and a locked row is greyed out and cannot be picked.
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
    const int LevelSize = 52, LevelStatusSize = 34;
    // The first row sits under the name of the list and the rows are 0.07 apart, so eight rows and Back fit above the bottom edge.
    // A wide row, such as one with the pages and the time, then never reaches the name, even on a screen narrower than 16:9.
    const float LevelTop = 0.66f, LevelPitch = 0.07f, LevelBackSize = 56f;
    // The first row lies where Enter was, so a second click of a double click on Enter must not pick it.
    const float LevelClickDelay = 0.25f;
    const int CreditSize = 34;
    const float CreditTop = 262f, CreditPitch = 40f;

    /// <summary>The positions of the choices in TitleOptions.</summary>
    public const int EnterChoice = 0, CreditChoice = 1, ExitChoice = 2;

    [SerializeField, Tooltip("The picture on the left of the title. While it is empty, a placeholder frame shows where it goes.")]
    Sprite titleArt;

    GameObject titleScreen;
    GameObject creditsScreen;
    GameObject levelsScreen;
    Transform levelRows;
    float levelsOpenedAt;
    readonly List<string> levelScenes = new List<string>();

    /// <summary>The name of the game on the title, at the top left.</summary>
    public Text Title { get; private set; }

    /// <summary>The font of every text of the menu, or the built in font when the font asset is missing.</summary>
    public Font MenuFont { get; private set; }

    /// <summary>Enter, Credit and Exit, in the order of EnterChoice, CreditChoice and ExitChoice.</summary>
    public OptionList TitleOptions { get; private set; }

    /// <summary>The one choice of the credits, Back.</summary>
    public OptionList CreditOptions { get; private set; }

    /// <summary>The levels of the list and Back after them. It is rebuilt each time the list opens, so it shows the progress that is saved.</summary>
    public OptionList LevelOptions { get; private set; }

    /// <summary>The scene of each level of the list, in the order of the rows of LevelOptions.</summary>
    public IReadOnlyList<string> LevelScenes => levelScenes;

    /// <summary>The picture slot on the left of the title. It shows titleArt, or a faint frame with a label while titleArt is empty.</summary>
    public Image Art { get; private set; }

    public bool IsCreditsOpen => creditsScreen.activeSelf;

    public bool IsLevelsOpen => levelsScreen.activeSelf;

    /// <summary>False for a quarter of a second after the list opens, so the second click of a double click on Enter does not pick the row under it.</summary>
    public bool LevelRowsAcceptClicks => Time.unscaledTime - levelsOpenedAt >= LevelClickDelay;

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

    /// <summary>Shows the list of the levels. A level opens when the level before it is cleared, and the first one is always open.</summary>
    public void OpenLevels()
    {
        RebuildLevelRows();
        levelsOpenedAt = Time.unscaledTime;
        Show(levelsScreen);
    }

    public void CloseLevels() => Show(titleScreen);

    /// <summary>Loads a level of the list and returns true when the load started. It does nothing for a scene that is not in the list or is locked.</summary>
    public bool LoadLevel(string scene)
    {
        int index = levelScenes.IndexOf(scene);
        if (index < 0 || !GameProgress.IsUnlocked(levelScenes, index)) return false;
        SceneManager.LoadScene(scene);
        return true;
    }

    void ShowCredits(bool open) => Show(open ? creditsScreen : titleScreen);

    // One screen shows at a time.
    void Show(GameObject screen)
    {
        titleScreen.SetActive(screen == titleScreen);
        creditsScreen.SetActive(screen == creditsScreen);
        levelsScreen.SetActive(screen == levelsScreen);
        // A pointer that leaves a text of a screen that is being hidden sends no exit event, so clear every highlight by hand.
        TitleOptions.Highlight(-1);
        CreditOptions.Highlight(-1);
        LevelOptions?.Highlight(-1);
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
        BuildLevelsScreen(canvas.transform);
        Show(titleScreen);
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
        TitleOptions.Add(titleScreen.transform, "Enter", "Enter", ChoiceSize, new Vector2(ChoicesRightEdge, ChoiceHeights[0]), Vector2.zero, OpenLevels);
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

    // The list of the levels has the look of the title: the same black screen, the name at the top left, and white choices that line up on the right.
    void BuildLevelsScreen(Transform canvas)
    {
        levelsScreen = MakeScreen(canvas, "LevelsScreen");
        UiBuilder.MakeDim(levelsScreen.transform, "Dim", TitleBackground);
        var header = UiBuilder.MakeText(levelsScreen.transform, "Title", TitleSize, TextAnchor.MiddleLeft, TitleAnchor, Vector2.zero);
        header.rectTransform.pivot = new Vector2(0f, 0.5f);
        header.font = MenuFont;
        header.text = "Levels";
    }

    // The rows are made again each time the list opens, because the saved progress can change between two visits.
    void RebuildLevelRows()
    {
        if (levelRows != null)
        {
            // Renamed and hidden at once, because Destroy waits for the end of the frame and the names would clash with the new rows.
            levelRows.name = "OldRows";
            levelRows.gameObject.SetActive(false);
            Destroy(levelRows.gameObject);
        }
        var rowsObject = new GameObject("Rows", typeof(RectTransform));
        rowsObject.transform.SetParent(levelsScreen.transform, false);
        var rect = (RectTransform)rowsObject.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        levelRows = rowsObject.transform;

        levelScenes.Clear();
        levelScenes.AddRange(LevelCatalog.Scenes());
        LevelOptions = new OptionList { Font = MenuFont, Alignment = TextAnchor.MiddleRight, Idle = Color.white };
        for (int i = 0; i < levelScenes.Count; i++)
        {
            string scene = levelScenes[i];
            bool open = GameProgress.IsUnlocked(levelScenes, i);
            string status = StatusOf(scene, open);
            string label = LevelCatalog.ListName(scene) + (status.Length > 0 ? $"  <size={LevelStatusSize}>{status}</size>" : string.Empty);
            LevelOptions.Add(levelRows, scene, label, LevelSize, new Vector2(ChoicesRightEdge, LevelTop - LevelPitch * i), Vector2.zero, () => { if (LevelRowsAcceptClicks) LoadLevel(scene); });
            if (!open) LevelOptions.SetEnabled(i, false);
        }
        float backHeight = Mathf.Max(0.07f, LevelTop - LevelPitch * levelScenes.Count - 0.02f);
        LevelOptions.Add(levelRows, "Back", "Back", (int)LevelBackSize, new Vector2(ChoicesRightEdge, backHeight), Vector2.zero, CloseLevels);
    }

    // A locked level says so. A cleared one shows its pages and its best time, and a level with only some pages shows them.
    static string StatusOf(string scene, bool open)
    {
        // The grey of a locked row is dark, so the word that says why gets a lighter grey of its own.
        if (!open) return "<color=#9A9A9A>Locked</color>";
        int total = GameProgress.TotalPages(scene);
        if (GameProgress.IsCleared(scene))
        {
            string time = GameProgress.FormatTime(GameProgress.BestTime(scene));
            return total > 0 ? $"Cleared {Mathf.Min(GameProgress.BestPages(scene), total)}/{total} pages  {time}" : $"Cleared  {time}";
        }
        int pages = GameProgress.BestPages(scene);
        return pages > 0 ? $"{Mathf.Min(pages, total)}/{total} pages" : string.Empty;
    }
}
