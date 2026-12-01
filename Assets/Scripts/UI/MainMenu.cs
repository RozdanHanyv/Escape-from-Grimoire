using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen and the level list. It builds its own canvas, so the MainMenu scene only needs this component on one object.
// On the title, Enter, Space, Start or the South button opens the list, C or the West button opens the controls screen, and Escape quits.
// On the controls screen Escape or the East button goes back to the title.
// The list shows every scene after this one in the build list except the scenes in HiddenScenes, which are for tests.
// A scene is shown by its name with a space before a capital letter or a digit that follows a lowercase letter, so Level1 reads as Level 1.
// Up and Down (or W and S, or the D-pad) move the marker.
// Enter, Space, Start or the South button loads the level, and Escape or the East button goes back to the title.
// The list shows at most MaxRows rows and scrolls when there are more.
// The screens are text only and are driven by the keyboard or a gamepad, there is no mouse path.
public class MainMenu : MonoBehaviour
{
    // Scenes that stay in the build list but are not offered to the player.
    static readonly string[] HiddenScenes = { "LevelTest" };

    static readonly Color Dim = new Color(0f, 0f, 0f, 0.85f);
    static readonly Color TitleDim = new Color(0.06f, 0.05f, 0.12f, 0.65f);
    // At most this many rows show at once. A longer list scrolls so the marked row stays on screen.
    const int MaxRows = 8;

    static readonly Color RowColor = new Color(0.72f, 0.72f, 0.72f);

    GameObject titleScreen;
    GameObject listScreen;
    GameObject controlsScreen;
    readonly List<Text> rows = new List<Text>();
    Text counter, emptyText, hintText;
    readonly List<int> levelIndexes = new List<int>();
    readonly List<string> levelNames = new List<string>();

    /// <summary>
    /// The build index of the scene that holds this menu. It is read in Awake, and it is the active scene unless it is set before then.
    /// A test sets it, because the active scene of a test is the runner scene, which has its own build index.
    /// </summary>
    public int MenuBuildIndex { get; set; } = UseActiveScene;

    const int UseActiveScene = -2;

    public Text Title { get; private set; }
    public Text Prompt { get; private set; }
    public bool IsLevelSelectOpen { get; private set; }
    public bool IsControlsOpen { get; private set; }

    /// <summary>The lines of the controls screen, one per row, as action, keyboard keys and gamepad buttons separated by a tab.</summary>
    public static readonly string[] ControlRows =
    {
        "Move\tW A S D or the arrow keys\tLeft stick",
        "Jump\tSpace\tSouth button (A or Cross)",
        "Switch 2D and 3D\tTab\tNorth button (Y or Triangle)",
        "Pause\tEsc\tStart",
    };

    /// <summary>The names of the levels in the list, made from the scene names of the build list and the titles of LevelCatalog.</summary>
    public IReadOnlyList<string> LevelNames => levelNames;

    /// <summary>The row that has the marker.</summary>
    public int Selected { get; private set; }

    /// <summary>The build index of the marked row, or -1 when the list is empty.</summary>
    public int SelectedBuildIndex => levelIndexes.Count == 0 ? -1 : levelIndexes[Selected];

    void Awake()
    {
        // The menu is entered from a paused level, so make sure the clock runs.
        Time.timeScale = 1f;
        CollectLevels();
        BuildCanvas();
    }

    void Update()
    {
        // The settings screen sits on top of the menu, and the Escape that closes it must not also quit the game from the title.
        if (SettingsMenu.IsOpen || SettingsMenu.ClosedThisFrame) return;
        if (IsControlsOpen) UpdateControls();
        else if (IsLevelSelectOpen) UpdateList();
        else UpdateTitle();
    }

    void UpdateTitle()
    {
        if (ConfirmPressed()) OpenLevelSelect();
        else if (ControlsPressed()) OpenControls();
        else if (SettingsPressed()) SettingsMenu.OpenScreen();
        else if (BackPressed()) Application.Quit(); // Quit does nothing in the editor, and a build closes.
    }

    void UpdateControls()
    {
        if (BackPressed()) CloseControls();
    }

    void UpdateList()
    {
        int step = MovePressed();
        if (step != 0) Move(step);
        else if (ConfirmPressed() && levelIndexes.Count > 0) LoadLevel(SelectedBuildIndex);
        else if (BackPressed()) CloseLevelSelect();
    }

    public void OpenLevelSelect()
    {
        IsLevelSelectOpen = true;
        IsControlsOpen = false;
        Show();
    }

    public void OpenControls()
    {
        IsControlsOpen = true;
        IsLevelSelectOpen = false;
        Show();
    }

    public void CloseControls()
    {
        IsControlsOpen = false;
        Show();
    }

    public void CloseLevelSelect()
    {
        IsLevelSelectOpen = false;
        Show();
    }

    /// <summary>Moves the marker by one row and wraps at the ends. It does nothing when the list is empty.</summary>
    public void Move(int step)
    {
        if (levelNames.Count == 0) return;
        Selected = ((Selected + step) % levelNames.Count + levelNames.Count) % levelNames.Count;
        Refresh();
    }

    /// <summary>
    /// Replaces the level list with these names, numbered from build index 1, and marks the first row. A test uses it to try a long list,
    /// because the build list holds only a few scenes. Loading a level from such a list is not meaningful.
    /// </summary>
    public void UseLevels(IReadOnlyList<string> names)
    {
        levelNames.Clear();
        levelIndexes.Clear();
        for (int i = 0; i < names.Count; i++)
        {
            levelNames.Add(names[i]);
            levelIndexes.Add(i + 1);
        }
        Selected = 0;
        RefreshAll();
    }

    /// <summary>Loads the scene with this build index. It logs a warning and stays on the menu when the index is not a level of the list.</summary>
    public void LoadLevel(int buildIndex)
    {
        if (!levelIndexes.Contains(buildIndex))
        {
            Debug.LogWarning($"MainMenu: build index {buildIndex} is not in the level list, so nothing was loaded.", this);
            return;
        }
        SceneManager.LoadScene(buildIndex);
    }

    void CollectLevels()
    {
        // A menu that is not in the build list has index -1, and then every scene of the list counts as a level.
        int menuIndex = MenuBuildIndex == UseActiveScene ? SceneManager.GetActiveScene().buildIndex : MenuBuildIndex;
        for (int i = menuIndex + 1; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string sceneName = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (System.Array.IndexOf(HiddenScenes, sceneName) >= 0) continue;
            levelIndexes.Add(i);
            levelNames.Add(LevelCatalog.ListName(sceneName));
        }
    }

    /// <summary>
    /// The build index of the level that follows this build index in the build list, or -1 when there is none or when the scene is not in the build list. It skips the scenes in HiddenScenes
    /// and the menu scene, so the last level has no next level. The end screen of a level uses it.
    /// </summary>
    public static int FindNextLevel(int currentBuildIndex)
    {
        // A scene that is not in the build list has no place in the order, so it has no next level.
        if (currentBuildIndex < 0) return -1;
        for (int i = currentBuildIndex + 1; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string sceneName = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (sceneName == PauseMenu.MenuScene || System.Array.IndexOf(HiddenScenes, sceneName) >= 0) continue;
            return i;
        }
        return -1;
    }

    /// <summary>Puts a space before a capital letter or a digit that follows a lower case letter, so Level1 becomes Level 1.</summary>
    public static string DisplayName(string sceneName) => Regex.Replace(sceneName, "(?<=[a-z])(?=[A-Z0-9])", " ");

    static bool ConfirmPressed()
    {
        bool key = Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
        bool pad = Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame);
        return key || pad;
    }

    static bool ControlsPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;
        return key || pad;
    }

    static bool SettingsPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.sKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
        return key || pad;
    }

    static bool BackPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        return key || pad;
    }

    static int MovePressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) return 1;
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) return -1;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.down.wasPressedThisFrame) return 1;
            if (pad.dpad.up.wasPressedThisFrame) return -1;
        }
        return 0;
    }

    void BuildCanvas()
    {
        var canvas = UiBuilder.MakeCanvas(transform, "MainMenuCanvas");
        titleScreen = new GameObject("TitleScreen", typeof(RectTransform));
        titleScreen.transform.SetParent(canvas.transform, false);
        var titleRect = (RectTransform)titleScreen.transform;
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
        // The painted sky is bright, so the light text sits on a tint that keeps it above 4.5 to 1.
        UiBuilder.MakeDim(titleScreen.transform, "Dim", TitleDim);
        Title = UiBuilder.MakeText(titleScreen.transform, "Title", 120, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f));
        Title.text = "Escape from Grimoire";
        Prompt = UiBuilder.MakeText(titleScreen.transform, "Prompt", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f));
        Prompt.text = "Press Enter or Start to choose a level";
        UiBuilder.MakeText(titleScreen.transform, "Controls", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -130f)).text = "C or the West button (X or Square) for the controls";
        UiBuilder.MakeText(titleScreen.transform, "Settings", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -180f)).text = "S or the North button (Y or Triangle) for the settings";
        UiBuilder.MakeText(titleScreen.transform, "Quit", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -230f)).text = "Esc to quit";

        BuildControlsScreen(canvas.transform);

        listScreen = new GameObject("LevelList", typeof(RectTransform));
        listScreen.transform.SetParent(canvas.transform, false);
        var listRect = (RectTransform)listScreen.transform;
        listRect.anchorMin = Vector2.zero;
        listRect.anchorMax = Vector2.one;
        listRect.offsetMin = listRect.offsetMax = Vector2.zero;
        UiBuilder.MakeDim(listScreen.transform, "Dim", Dim);
        UiBuilder.MakeText(listScreen.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f)).text = "Choose a level";
        emptyText = UiBuilder.MakeText(listScreen.transform, "Empty", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f));
        emptyText.text = "No levels in the build list.";
        // Rows are 64 px apart from the top. They are left aligned in a box as wide as the widest row, so the block is centered and the names stay put.
        for (int i = 0; i < MaxRows; i++)
            rows.Add(UiBuilder.MakeText(listScreen.transform, "Row" + i, 48, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f - 64f * i)));
        counter = UiBuilder.MakeText(listScreen.transform, "Counter", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f - 64f * MaxRows - 40f));
        hintText = UiBuilder.MakeText(listScreen.transform, "Hint", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f));
        RefreshAll();
        Show();
    }

    void BuildControlsScreen(Transform canvas)
    {
        controlsScreen = new GameObject("ControlsScreen", typeof(RectTransform));
        controlsScreen.transform.SetParent(canvas, false);
        var rect = (RectTransform)controlsScreen.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        UiBuilder.MakeDim(controlsScreen.transform, "Dim", Dim);
        UiBuilder.MakeText(controlsScreen.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f)).text = "Controls";
        UiBuilder.MakeText(controlsScreen.transform, "Goal", 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 270f)).text = "Collect every page, then reach the exit.";

        // Three columns that start at fixed x, so the table lines up. Each column is a left aligned box, centered at its own x.
        float[] centers = { -461f, -68f, 402f };
        float[] widths = { 300f, 430f, 450f };
        string[] heads = { "Action", "Keyboard", "Gamepad" };
        for (int c = 0; c < 3; c++)
        {
            MakeCell("Head" + c, heads[c], centers[c], widths[c], 190f, Color.white);
            controlsScreen.transform.Find("Head" + c).GetComponent<Text>().fontStyle = FontStyle.Bold;
        }
        for (int r = 0; r < ControlRows.Length; r++)
        {
            string[] cells = ControlRows[r].Split('\t');
            for (int c = 0; c < 3; c++) MakeCell($"Row{r}Col{c}", cells[c], centers[c], widths[c], 120f - 64f * r, Color.white);
        }
        UiBuilder.MakeText(controlsScreen.transform, "SwitchHelp2D", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -190f)).text = "Switching to 2D flattens the level into a side view.";
        UiBuilder.MakeText(controlsScreen.transform, "SwitchHelp3D", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -240f)).text = "Switching to 3D lets you walk around walls.";
        UiBuilder.MakeText(controlsScreen.transform, "PauseHelp", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -300f)).text = "In the pause menu R restarts the level and M goes to the main menu.";
        UiBuilder.MakeText(controlsScreen.transform, "PauseNote", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -350f)).text = "Those two keys have no gamepad button.";
        UiBuilder.MakeText(controlsScreen.transform, "PauseSettings", 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f)).text = "In the pause menu S or the North button opens the settings.";
        UiBuilder.MakeText(controlsScreen.transform, "Hint", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -450f)).text = "Esc or the East button to go back";
    }

    void MakeCell(string name, string text, float centerX, float width, float y, Color color)
    {
        var cell = UiBuilder.MakeText(controlsScreen.transform, name, 36, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(centerX, y));
        cell.rectTransform.sizeDelta = new Vector2(width, 56f);
        cell.text = text;
        cell.color = color;
    }

    // The unmarked rows carry the same "> " as the marked row but drawn clear, so every name starts at the same x. The marked row is also bold and white,
    // so the marker does not depend on color alone.
    static string RowText(bool marked, string name) => (marked ? "> " : "<color=#00000000>> </color>") + name;

    void RefreshAll()
    {
        int visible = System.Math.Min(levelNames.Count, MaxRows);
        // Measure the widest row as the marked one, which is bold, and give every row that width so the block of names is centered.
        float widest = 0f;
        foreach (var row in rows) row.fontStyle = FontStyle.Bold;
        for (int i = 0; i < visible; i++)
        {
            rows[0].text = RowText(true, levelNames[i]);
            widest = Mathf.Max(widest, rows[0].preferredWidth);
        }
        foreach (var row in rows) row.rectTransform.sizeDelta = new Vector2(widest + 8f, 64f);
        emptyText.gameObject.SetActive(levelNames.Count == 0);
        hintText.text = levelNames.Count == 0 ? "Esc to go back" : "Up and Down to choose, Enter or Start to play, Esc to go back";
        Refresh();
    }

    void Refresh()
    {
        int visible = System.Math.Min(levelNames.Count, MaxRows);
        int first = FirstVisible(Selected, levelNames.Count, visible);
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].gameObject.SetActive(i < visible);
            if (i >= visible) continue;
            bool marked = first + i == Selected;
            rows[i].text = RowText(marked, levelNames[first + i]);
            rows[i].color = marked ? Color.white : RowColor;
            rows[i].fontStyle = marked ? FontStyle.Bold : FontStyle.Normal;
        }
        // The counter shows only when the list is longer than the rows, and it says where the marker is in the whole list.
        counter.text = levelNames.Count > visible ? $"{Selected + 1} of {levelNames.Count}" : string.Empty;
    }

    /// <summary>The index of the first row that shows. The marked row sits in the middle of the rows where it can, and the window stays inside the list.</summary>
    public static int FirstVisible(int selected, int total, int rows)
    {
        if (total <= rows) return 0;
        return Mathf.Clamp(selected - rows / 2, 0, total - rows);
    }

    void Show()
    {
        titleScreen.SetActive(!IsLevelSelectOpen && !IsControlsOpen);
        listScreen.SetActive(IsLevelSelectOpen);
        controlsScreen.SetActive(IsControlsOpen);
    }
}
