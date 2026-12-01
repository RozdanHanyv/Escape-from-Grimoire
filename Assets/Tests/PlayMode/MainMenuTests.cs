using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MainMenuTests
{
    GameObject menuObject;

    [TearDown]
    public void TearDown()
    {
        if (menuObject != null) Object.DestroyImmediate(menuObject);
        Time.timeScale = 1f;
    }

    [Test]
    public void TheMenuBuildsItsTitleAndPrompt()
    {
        menuObject = new GameObject("MainMenu");
        var menu = menuObject.AddComponent<MainMenu>();
        Assert.AreEqual("Escape from Grimoire", menu.Title.text);
        StringAssert.Contains("level", menu.Prompt.text);
    }

    // The title text is light and the painted sky behind it is bright, so a tint sits between them.
    [Test]
    public void TheTitleScreenHasATintBehindItsTextThatCoversTheScreen()
    {
        menuObject = new GameObject("MainMenu");
        var menu = menuObject.AddComponent<MainMenu>();
        var dim = Child(menu, "TitleScreen/Dim");
        Assert.IsNotNull(dim, "The title screen has no tint behind its text.");
        Assert.AreEqual(0, dim.GetSiblingIndex(), "The tint must be drawn first, behind the text.");
        var image = dim.GetComponent<UnityEngine.UI.Image>();
        Assert.IsFalse(image.raycastTarget);
        // About 0.65 keeps white text above 4.5 to 1 on the lightest clouds of the sky, 0.55 did not.
        Assert.That(image.color.a, Is.GreaterThanOrEqualTo(0.6f));
        var rect = (RectTransform)dim;
        var screen = (RectTransform)Child(menu, "TitleScreen");
        Assert.AreEqual(Vector2.zero, screen.anchorMin);
        Assert.AreEqual(Vector2.one, screen.anchorMax);
        Assert.AreEqual(Vector2.zero, rect.anchorMin);
        Assert.AreEqual(Vector2.one, rect.anchorMax);
    }

    [Test]
    public void OpeningTheMenuStartsTheClockAgain()
    {
        Time.timeScale = 0f;
        menuObject = new GameObject("MainMenu");
        menuObject.AddComponent<MainMenu>();
        Assert.AreEqual(1f, Time.timeScale, "The menu kept the clock of a paused level.");
    }

    // The menu scene is the first scene of the build list. The index is set before Awake builds the list.
    MainMenu MakeMenu()
    {
        menuObject = new GameObject("MainMenu");
        menuObject.SetActive(false);
        var menu = menuObject.AddComponent<MainMenu>();
        menu.MenuBuildIndex = 0;
        menuObject.SetActive(true);
        return menu;
    }

    static Transform Child(MainMenu menu, string path) => menu.transform.Find("MainMenuCanvas/" + path);

    // The build index of the row, found by the shown name, so the test does not assume which scenes the list hides.
    static int FindBuildIndex(MainMenu menu, int row)
    {
        for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++)
            if (LevelCatalog.ListName(SceneName(i)) == menu.LevelNames[row]) return i;
        return -1;
    }

    static string SceneName(int buildIndex) => System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));

    [Test]
    public void TheListHoldsEveryScenePastTheMenuInBuildOrderExceptLevelTest()
    {
        var menu = MakeMenu();
        var expected = new System.Collections.Generic.List<int>();
        for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++)
            if (SceneName(i) != "LevelTest") expected.Add(i);
        Assert.Greater(expected.Count, 0, "The build list holds no level after the menu.");
        Assert.AreEqual(expected.Count, menu.LevelNames.Count);
        Assert.AreEqual(expected[0], menu.SelectedBuildIndex);
        for (int i = 0; i < expected.Count; i++)
            Assert.AreEqual(LevelCatalog.ListName(SceneName(expected[i])), menu.LevelNames[i]);
        CollectionAssert.DoesNotContain(menu.LevelNames, "Level Test");
        CollectionAssert.DoesNotContain(menu.LevelNames, "LevelTest");
    }

    [TestCase("Level1", "Level 1")]
    [TestCase("Level12", "Level 12")]
    [TestCase("MainMenu", "Main Menu")]
    [TestCase("Intro", "Intro")]
    [TestCase("LEVEL1", "LEVEL1")]
    [TestCase("Level1B", "Level 1B")]
    [TestCase("", "")]
    public void ANameGetsASpaceBeforeACapitalOrADigit(string sceneName, string shown)
    {
        Assert.AreEqual(shown, MainMenu.DisplayName(sceneName));
    }

    [Test]
    public void TheTitleShowsFirstAndTheListOpensAndClosesAgain()
    {
        var menu = MakeMenu();
        Assert.IsFalse(menu.IsLevelSelectOpen);
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf);
        Assert.IsFalse(Child(menu, "LevelList").gameObject.activeSelf);
        menu.OpenLevelSelect();
        Assert.IsFalse(Child(menu, "TitleScreen").gameObject.activeSelf);
        Assert.IsTrue(Child(menu, "LevelList").gameObject.activeSelf);
        menu.CloseLevelSelect();
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf);
    }

    [Test]
    public void TheMarkerMovesAndWrapsAtBothEnds()
    {
        var menu = MakeMenu();
        int last = menu.LevelNames.Count - 1;
        menu.Move(-1);
        Assert.AreEqual(last, menu.Selected, "Up from the first row did not wrap to the last.");
        menu.Move(1);
        Assert.AreEqual(0, menu.Selected, "Down from the last row did not wrap to the first.");
        menu.Move(1);
        Assert.AreEqual(1, menu.Selected);
        Assert.AreEqual(menu.SelectedBuildIndex, FindBuildIndex(menu, 1));
    }

    [Test]
    public void OnlyTheMarkedRowHasTheMarkerSign()
    {
        var menu = MakeMenu();
        menu.Move(1);
        int marked = 0;
        for (int i = 0; i < System.Math.Min(menu.LevelNames.Count, 8); i++)
        {
            var row = Child(menu, "LevelList/Row" + i).GetComponent<UnityEngine.UI.Text>();
            bool hasSign = row.text.StartsWith("> ");
            if (hasSign) marked++;
            Assert.AreEqual(i == 1, hasSign, "Row " + i + " has the wrong marker: " + row.text);
        }
        Assert.AreEqual(1, marked);
    }

    [TestCase(0, 5, 8, 0)]
    [TestCase(4, 5, 8, 0)]
    [TestCase(0, 12, 8, 0)]
    [TestCase(3, 12, 8, 0)]
    [TestCase(5, 12, 8, 1)]
    [TestCase(11, 12, 8, 4)]
    [TestCase(8, 9, 8, 1)]
    public void TheWindowKeepsTheMarkedRowOnScreen(int selected, int total, int rows, int expectedFirst)
    {
        int first = MainMenu.FirstVisible(selected, total, rows);
        Assert.AreEqual(expectedFirst, first);
        Assert.That(selected, Is.InRange(first, first + System.Math.Min(rows, total) - 1), "The marked row is outside the window.");
    }

    [Test]
    public void AShortListShowsNoCounterAndKeepsTheNamesLeftAligned()
    {
        var menu = MakeMenu();
        Assume.That(menu.LevelNames.Count, Is.LessThanOrEqualTo(8), "This test needs a build list that fits in the rows.");
        Assert.AreEqual(string.Empty, Child(menu, "LevelList/Counter").GetComponent<UnityEngine.UI.Text>().text);
        Assert.AreEqual(TextAnchor.MiddleLeft, Child(menu, "LevelList/Row0").GetComponent<UnityEngine.UI.Text>().alignment);
    }

    [Test]
    public void TheCanvasMatchesTheScreenHeightSoAWideScreenKeepsTheLayout()
    {
        var menu = MakeMenu();
        var scaler = menu.transform.Find("MainMenuCanvas").GetComponent<UnityEngine.UI.CanvasScaler>();
        Assert.AreEqual(1f, scaler.matchWidthOrHeight);
    }

    static string[] Names(int count)
    {
        var names = new string[count];
        for (int i = 0; i < count; i++) names[i] = "Name " + i;
        return names;
    }

    static string RowText(MainMenu menu, int row) => Child(menu, "LevelList/Row" + row).GetComponent<UnityEngine.UI.Text>().text;

    static bool RowShows(MainMenu menu, int row) => Child(menu, "LevelList/Row" + row).gameObject.activeSelf;

    [Test]
    public void ALongListShowsEightRowsAndACounterAndScrollsWithTheMarker()
    {
        var menu = MakeMenu();
        menu.UseLevels(Names(12));
        var counter = Child(menu, "LevelList/Counter").GetComponent<UnityEngine.UI.Text>();
        for (int i = 0; i < 8; i++) Assert.IsTrue(RowShows(menu, i), "Row " + i + " is hidden.");
        StringAssert.EndsWith("Name 0", RowText(menu, 0));
        StringAssert.EndsWith("Name 7", RowText(menu, 7));
        StringAssert.StartsWith("> ", RowText(menu, 0));
        Assert.AreEqual("1 of 12", counter.text);

        menu.Move(-1);
        Assert.AreEqual(11, menu.Selected);
        StringAssert.EndsWith("Name 4", RowText(menu, 0), "The window did not scroll to the end of the list.");
        StringAssert.EndsWith("Name 11", RowText(menu, 7));
        StringAssert.StartsWith("> ", RowText(menu, 7));
        Assert.AreEqual("12 of 12", counter.text);

        menu.Move(1);
        Assert.AreEqual(0, menu.Selected, "Down from the last row did not wrap to the first.");
        StringAssert.EndsWith("Name 0", RowText(menu, 0));

        for (int i = 0; i < 6; i++) menu.Move(1);
        Assert.AreEqual(6, menu.Selected);
        StringAssert.EndsWith("Name 2", RowText(menu, 0));
        StringAssert.StartsWith("> ", RowText(menu, 4));
        Assert.AreEqual("7 of 12", counter.text);
    }

    [Test]
    public void AShortListHidesTheRowsItDoesNotUseAndShowsNoCounter()
    {
        var menu = MakeMenu();
        menu.UseLevels(Names(3));
        for (int i = 0; i < 3; i++) Assert.IsTrue(RowShows(menu, i));
        for (int i = 3; i < 8; i++) Assert.IsFalse(RowShows(menu, i), "Row " + i + " shows with no level.");
        Assert.AreEqual(string.Empty, Child(menu, "LevelList/Counter").GetComponent<UnityEngine.UI.Text>().text);
    }

    [Test]
    public void AnEmptyListShowsTheMessageAndNoRows()
    {
        var menu = MakeMenu();
        menu.UseLevels(new string[0]);
        Assert.IsTrue(Child(menu, "LevelList/Empty").gameObject.activeSelf);
        for (int i = 0; i < 8; i++) Assert.IsFalse(RowShows(menu, i));
        Assert.AreEqual(-1, menu.SelectedBuildIndex);
        menu.Move(1);
        Assert.AreEqual(0, menu.Selected);
    }

    [Test]
    public void TheNamesStartAtTheSameXWhateverRowHasTheMarker()
    {
        var menu = MakeMenu();
        menu.UseLevels(Names(3));
        var row0 = Child(menu, "LevelList/Row0").GetComponent<UnityEngine.UI.Text>();
        var row1 = Child(menu, "LevelList/Row1").GetComponent<UnityEngine.UI.Text>();
        // A marked row and an unmarked row hold the same prefix glyphs, so the text before the name has the same width.
        string marked = row0.text;
        string unmarked = row1.text;
        StringAssert.StartsWith("> ", marked);
        StringAssert.StartsWith("<color=#00000000>> </color>", unmarked);
        Assert.AreEqual(row0.rectTransform.sizeDelta.x, row1.rectTransform.sizeDelta.x, 0.01f, "The rows have different widths.");
    }

    [Test]
    public void TheControlsScreenOpensAndClosesAndTheTitleNamesItsKey()
    {
        var menu = MakeMenu();
        StringAssert.Contains("C or the West button", Child(menu, "TitleScreen/Controls").GetComponent<UnityEngine.UI.Text>().text);
        Assert.IsFalse(Child(menu, "ControlsScreen").gameObject.activeSelf);
        menu.OpenControls();
        Assert.IsTrue(menu.IsControlsOpen);
        Assert.IsTrue(Child(menu, "ControlsScreen").gameObject.activeSelf);
        Assert.IsFalse(Child(menu, "TitleScreen").gameObject.activeSelf);
        Assert.IsFalse(Child(menu, "LevelList").gameObject.activeSelf);
        menu.CloseControls();
        Assert.IsFalse(menu.IsControlsOpen);
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf);
    }

    [Test]
    public void TheControlsScreenListsEveryActionWithItsKeyAndItsButton()
    {
        var menu = MakeMenu();
        // Each row of the table is checked cell by cell against the bindings in the input asset and the scripts, as written by hand here.
        string[][] expected =
        {
            new[] { "Move", "W A S D or the arrow keys", "Left stick" },
            new[] { "Jump", "Space", "South button (A or Cross)" },
            new[] { "Switch 2D and 3D", "Tab", "North button (Y or Triangle)" },
            new[] { "Pause", "Esc", "Start" },
        };
        Assert.AreEqual(expected.Length, MainMenu.ControlRows.Length);
        for (int r = 0; r < expected.Length; r++)
            for (int c = 0; c < 3; c++)
                Assert.AreEqual(expected[r][c], Child(menu, $"ControlsScreen/Row{r}Col{c}").GetComponent<UnityEngine.UI.Text>().text, $"Row {r} column {c} is wrong.");
        var all = new System.Text.StringBuilder();
        foreach (var text in Child(menu, "ControlsScreen").GetComponentsInChildren<UnityEngine.UI.Text>(true)) all.AppendLine(text.text);
        foreach (string needle in new[] { "Action", "Keyboard", "Gamepad", "Collect every page", "R restarts the level", "M goes to the main menu", "no gamepad button" })
            StringAssert.Contains(needle, all.ToString(), "The controls screen does not show " + needle);
    }

    [Test]
    public void TheControlsTableStaysInsideAFourByThreeScreen()
    {
        var menu = MakeMenu();
        // A 4:3 screen gives a canvas 1440 wide, so every cell must lie within 720 of the center.
        foreach (var rect in Child(menu, "ControlsScreen").GetComponentsInChildren<RectTransform>(true))
        {
            if (!rect.name.StartsWith("Head") && !rect.name.StartsWith("Row")) continue;
            float left = rect.anchoredPosition.x - rect.sizeDelta.x / 2f;
            float right = rect.anchoredPosition.x + rect.sizeDelta.x / 2f;
            Assert.That(left, Is.GreaterThanOrEqualTo(-690f), rect.name + " starts too far left.");
            Assert.That(right, Is.LessThanOrEqualTo(690f), rect.name + " ends too far right.");
        }
    }

    // The lines below the table are all centered, so two of them at the same height would print over each other.
    [Test]
    public void NoTwoCenteredLinesOfTheControlsScreenShareAHeight()
    {
        var menu = MakeMenu();
        var lines = new System.Collections.Generic.List<UnityEngine.UI.Text>();
        foreach (var text in Child(menu, "ControlsScreen").GetComponentsInChildren<UnityEngine.UI.Text>(true))
        {
            // The cells of the table are Head0 to Head2 and Row0Col0 and so on. The header line "Header" is a centered line like the rest.
            bool cell = (text.name.StartsWith("Head") && char.IsDigit(text.name[text.name.Length - 1])) || text.name.StartsWith("Row");
            if (!cell) lines.Add(text);
        }
        Assert.Greater(lines.Count, 5);
        for (int i = 0; i < lines.Count; i++)
            for (int j = i + 1; j < lines.Count; j++)
            {
                float gap = Mathf.Abs(lines[i].rectTransform.anchoredPosition.y - lines[j].rectTransform.anchoredPosition.y);
                Assert.That(gap, Is.GreaterThanOrEqualTo(48f), lines[i].name + " and " + lines[j].name + " are drawn over each other.");
            }
    }

    [Test]
    public void TheControlsColumnsStartAtTheSameXOnEveryRow()
    {
        var menu = MakeMenu();
        for (int c = 0; c < 3; c++)
        {
            float x = Child(menu, "ControlsScreen/Head" + c).GetComponent<RectTransform>().anchoredPosition.x;
            for (int r = 0; r < MainMenu.ControlRows.Length; r++)
                Assert.AreEqual(x, Child(menu, $"ControlsScreen/Row{r}Col{c}").GetComponent<RectTransform>().anchoredPosition.x, 0.01f, $"Row {r} column {c} is not in line with its heading.");
        }
    }

    [UnityTest]
    public IEnumerator CAndEscapeOpenAndCloseTheControlsWithoutLeavingTheMenu()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            var menu = MakeMenu();
            yield return null;
            yield return Press(keyboard, Key.C);
            Assert.IsTrue(menu.IsControlsOpen, "C on the title did not open the controls.");
            Assert.IsFalse(menu.IsLevelSelectOpen);
            yield return Press(keyboard, Key.Enter);
            Assert.IsTrue(menu.IsControlsOpen, "Enter on the controls screen left it.");
            Assert.IsFalse(menu.IsLevelSelectOpen, "Enter on the controls screen opened the level list.");
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(menu.IsControlsOpen, "Escape on the controls did not go back to the title.");
            Assert.IsTrue(menu.gameObject.activeInHierarchy);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    [Test]
    public void ALevelThatIsNotInTheListIsNotLoaded()
    {
        var menu = MakeMenu();
        string before = SceneManager.GetActiveScene().name;
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not in the level list"));
        menu.LoadLevel(999);
        Assert.AreEqual(before, SceneManager.GetActiveScene().name);
    }

    // Presses a key through a virtual keyboard and lets two frames pass, so the menu sees it as pressed this frame once.
    static IEnumerator Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    [UnityTest]
    public IEnumerator TheKeysOpenTheListMoveTheMarkerAndGoBackWithoutQuitting()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            var menu = MakeMenu();
            int sceneBefore = SceneManager.GetActiveScene().buildIndex;
            yield return null;
            yield return Press(keyboard, Key.Enter);
            Assert.IsTrue(menu.IsLevelSelectOpen, "Enter on the title did not open the list.");
            Assert.AreEqual(sceneBefore, SceneManager.GetActiveScene().buildIndex, "Enter on the title loaded a level.");
            Assert.AreEqual(0, menu.Selected);
            yield return Press(keyboard, Key.DownArrow);
            Assert.AreEqual(1, menu.Selected, "Down did not move the marker.");
            yield return Press(keyboard, Key.W);
            Assert.AreEqual(0, menu.Selected, "W did not move the marker up.");
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(menu.IsLevelSelectOpen, "Escape on the list did not go back to the title.");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    // The expected rows of the other tests use LevelCatalog, so this one pins two rows to their literal text.
    [Test]
    public void TheRowsShowTheNumberAndTheTitle()
    {
        Assert.AreEqual("Level 1: The Maze", LevelCatalog.ListName("Level1"));
        Assert.AreEqual("Level 5: Gate Maze", LevelCatalog.ListName("Level5"));
    }
}
