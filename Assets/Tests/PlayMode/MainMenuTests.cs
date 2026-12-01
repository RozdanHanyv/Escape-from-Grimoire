using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MainMenuTests
{
    GameObject menuObject;
    ISettingsStore previousStore;

    // The list of the levels reads the saved progress, so each test starts with an empty store and puts the old one back.
    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    [TearDown]
    public void TearDown()
    {
        if (menuObject != null) Object.DestroyImmediate(menuObject);
        Time.timeScale = 1f;
        GameSettings.Store = previousStore;
    }

    MainMenu MakeMenu()
    {
        menuObject = new GameObject("MainMenu");
        return menuObject.AddComponent<MainMenu>();
    }

    static Transform Child(MainMenu menu, string path) => menu.transform.Find("MainMenuCanvas/" + path);

    static PointerEventData Pointer(PointerEventData.InputButton button = PointerEventData.InputButton.Left) =>
        new PointerEventData(EventSystem.current) { button = button };

    [Test]
    public void TheMenuBuildsItsTitle()
    {
        var menu = MakeMenu();
        Assert.AreEqual("Escape from Grimoire", menu.Title.text);
    }

    [Test]
    public void EveryTextOfTheMenuUsesTheAnnieUseYourTelescopeFont()
    {
        var menu = MakeMenu();
        Assert.IsNotNull(menu.MenuFont);
        StringAssert.Contains("Annie", menu.MenuFont.name, "The font in Resources was not found, so the menu fell back to the built in font.");
        foreach (var text in menu.GetComponentsInChildren<Text>(true))
            Assert.AreSame(menu.MenuFont, text.font, text.name + " uses another font.");
    }

    // The design: a black screen, the name at the top left above the picture, and the choices lined up on their right edge on the right.
    [Test]
    public void TheTitleFollowsTheDesign()
    {
        var menu = MakeMenu();
        Assert.AreEqual(Color.black, Child(menu, "TitleScreen/Dim").GetComponent<Image>().color, "The title screen is not plain black.");

        var title = menu.Title.rectTransform;
        var art = (RectTransform)Child(menu, "TitleScreen/Art");
        Assert.AreEqual(TextAnchor.MiddleLeft, menu.Title.alignment);
        Assert.That(title.anchorMin.y, Is.GreaterThan(art.anchorMax.y), "The name is not above the picture.");
        Assert.That(title.anchorMin.x, Is.LessThan(art.anchorMax.x), "The name does not start over the picture, at the left.");

        float rightEdge = -1f;
        float lastY = float.MaxValue;
        foreach (var name in new[] { "Enter", "Credit", "Exit" })
        {
            var choice = Child(menu, "TitleScreen/" + name).GetComponent<Text>();
            Assert.AreEqual(TextAnchor.MiddleRight, choice.alignment, name + " is not right aligned.");
            Assert.AreEqual(1f, choice.rectTransform.pivot.x, name + " does not line up on its right edge.");
            if (rightEdge < 0f) rightEdge = choice.rectTransform.anchorMin.x;
            Assert.AreEqual(rightEdge, choice.rectTransform.anchorMin.x, 1e-4f, name + " is not in line with the other choices.");
            Assert.Less(choice.rectTransform.anchorMin.y, lastY, name + " is not below the choice before it.");
            lastY = choice.rectTransform.anchorMin.y;
            Assert.AreEqual(Color.white, choice.color, name + " is not white like in the design.");
        }
    }

    // The real scene holds the picture of the design in the titleArt field, so the placeholder does not show.
    [UnityTest]
    public IEnumerator TheMainMenuSceneShowsTheTitleArt()
    {
        var load = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        var scene = SceneManager.GetSceneByName("MainMenu");
        MainMenu menu = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            menu = root.GetComponentInChildren<MainMenu>();
            if (menu != null) break;
        }
        var sprite = menu != null ? menu.Art.sprite : null;
        bool placeholder = menu != null && Child(menu, "TitleScreen/Art/Placeholder").gameObject.activeSelf;
        var unload = SceneManager.UnloadSceneAsync(scene);
        while (!unload.isDone) yield return null;
        Assert.IsNotNull(menu, "The MainMenu scene has no MainMenu component.");
        Assert.IsNotNull(sprite, "The MainMenu scene has no title art.");
        Assert.AreEqual("MainMenuArt", sprite.texture.name);
        Assert.IsFalse(placeholder, "The placeholder shows over the title art.");
    }

    // The title text is light, so a full screen black sheet sits behind it and covers the sky.
    [Test]
    public void TheTitleScreenHasATintBehindItsTextThatCoversTheScreen()
    {
        var menu = MakeMenu();
        var dim = Child(menu, "TitleScreen/Dim");
        Assert.IsNotNull(dim, "The title screen has no tint behind its text.");
        Assert.AreEqual(0, dim.GetSiblingIndex(), "The tint must be drawn first, behind the text.");
        var image = dim.GetComponent<Image>();
        Assert.IsFalse(image.raycastTarget);
        // The sheet is opaque in the design, and anything under 0.6 would let the bright sky show through the white text.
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
        MakeMenu();
        Assert.AreEqual(1f, Time.timeScale, "The menu kept the clock of a paused level.");
    }

    [Test]
    public void TheCanvasMatchesTheScreenHeightSoAWideScreenKeepsTheLayout()
    {
        var menu = MakeMenu();
        var scaler = menu.transform.Find("MainMenuCanvas").GetComponent<CanvasScaler>();
        Assert.AreEqual(1f, scaler.matchWidthOrHeight);
    }

    [Test]
    public void TheTitleOffersEnterCreditAndExitWithNothingHighlighted()
    {
        var menu = MakeMenu();
        CollectionAssert.AreEqual(new[] { "Enter", "Credit", "Exit" }, menu.TitleOptions.Labels);
        Assert.AreEqual(-1, menu.TitleOptions.Highlighted, "A choice is highlighted before the pointer reached it.");
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf);
        Assert.IsFalse(Child(menu, "CreditsScreen").gameObject.activeSelf);
    }

    // The menu is for the mouse only, so the title holds the picture, the name and the three choices, and no line of hints.
    [Test]
    public void TheTitleShowsNoHintText()
    {
        var menu = MakeMenu();
        foreach (var text in Child(menu, "TitleScreen").GetComponentsInChildren<Text>(true))
        {
            string name = text.name;
            Assert.That(name == "Title" || name == "Placeholder" || name == "Enter" || name == "Credit" || name == "Exit", "The title shows an extra text: " + name);
        }
    }

    // The sketch of the menu has the picture on the left and the choices on the right.
    [Test]
    public void ThePictureSlotSitsLeftOfTheChoicesAndShowsAPlaceholderWithoutArt()
    {
        var menu = MakeMenu();
        var art = (RectTransform)Child(menu, "TitleScreen/Art");
        Assert.IsNotNull(art, "The title has no picture slot.");
        Assert.That(art.anchorMax.x, Is.LessThan(0.6f), "The picture slot reaches into the right side where the choices are.");
        foreach (var choice in new[] { "Enter", "Credit", "Exit" })
            Assert.That(((RectTransform)Child(menu, "TitleScreen/" + choice)).anchorMin.x, Is.GreaterThan(art.anchorMax.x), choice + " is not right of the picture.");
        Assert.IsTrue(Child(menu, "TitleScreen/Art/Placeholder").gameObject.activeSelf, "The placeholder label is hidden although no art is set.");
        Assert.IsNull(menu.Art.sprite);
    }

    [Test]
    public void ThePointerHighlightsAChoiceOnlyWhileItIsOverIt()
    {
        var menu = MakeMenu();
        Assert.IsNotNull(menu.transform.Find("MainMenuCanvas").GetComponent<GraphicRaycaster>(), "The canvas cannot be reached by the mouse.");
        Assert.IsNotNull(Object.FindAnyObjectByType<EventSystem>(), "No event system exists for the mouse.");

        var credit = Child(menu, "TitleScreen/Credit").GetComponent<MenuOption>();
        Assert.IsTrue(credit.GetComponent<Text>().raycastTarget);
        credit.OnPointerEnter(Pointer());
        Assert.AreEqual(MainMenu.CreditChoice, menu.TitleOptions.Highlighted);
        StringAssert.StartsWith("> ", menu.TitleOptions.TextAt(MainMenu.CreditChoice).text);
        StringAssert.StartsWith("<color=#00000000>> </color>", menu.TitleOptions.TextAt(MainMenu.EnterChoice).text);
        Assert.IsFalse(menu.IsCreditsOpen, "Hovering alone opened the credits.");

        credit.OnPointerExit(Pointer());
        Assert.AreEqual(-1, menu.TitleOptions.Highlighted, "The highlight stayed after the pointer left.");
    }

    [Test]
    public void ALeftClickOnCreditOpensTheCreditsAndBackReturnsToTheTitle()
    {
        var menu = MakeMenu();
        var credit = Child(menu, "TitleScreen/Credit").GetComponent<MenuOption>();
        credit.OnPointerClick(Pointer(PointerEventData.InputButton.Right));
        Assert.IsFalse(menu.IsCreditsOpen, "A right click picked Credit.");

        credit.OnPointerEnter(Pointer());
        credit.OnPointerClick(Pointer());
        Assert.IsTrue(menu.IsCreditsOpen, "A left click on Credit did not open the credits.");
        Assert.IsFalse(Child(menu, "TitleScreen").gameObject.activeSelf);

        Child(menu, "CreditsScreen/Back").GetComponent<MenuOption>().OnPointerClick(Pointer());
        Assert.IsFalse(menu.IsCreditsOpen, "Back did not go back to the title.");
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf);
        Assert.AreEqual(-1, menu.TitleOptions.Highlighted, "Credit was still highlighted after coming back, although the pointer is on Back.");
    }

    [Test]
    public void TheCreditsNameEveryOutsidePack()
    {
        var menu = MakeMenu();
        var all = new System.Text.StringBuilder();
        foreach (var text in Child(menu, "CreditsScreen").GetComponentsInChildren<Text>(true)) all.AppendLine(text.text);
        foreach (string needle in new[] { "FIVE DUCK GAMES", "Kenney", "Quantum Mana Studio", "Kamaboko Sachiko", "CrayonCraft", "Kimberly Geswein", "hand drawn by the team", "rhodesmas" })
            StringAssert.Contains(needle, all.ToString(), "The credits do not name " + needle);
    }

    // The credits sit on the graph paper of the levels, with a dark panel under the white text. The title stays plain black.
    [Test]
    public void TheCreditsSitOnThePaperInADarkPanelAndTheTitleCoversIt()
    {
        var cameraObject = new GameObject("MenuCamera") { tag = "MainCamera" };
        cameraObject.AddComponent<Camera>();
        try
        {
            var menu = MakeMenu();
            PaperBackdrop.Instance.Bind();
            Assert.AreEqual(cameraObject.GetComponent<Camera>(), PaperBackdrop.Instance.ViewCamera, "The sheet did not take the camera of the menu.");
            Assert.IsTrue(PaperBackdrop.Instance.IsShowing, "The paper does not show in the main menu scene.");

            var credits = Child(menu, "CreditsScreen");
            Assert.IsNull(credits.Find("Dim"), "The credits still have a full screen tint, which hides the paper.");
            var panel = credits.Find("Panel");
            Assert.IsNotNull(panel, "The credits have no dark panel behind the text.");
            var color = panel.GetComponent<Image>().color;
            Assert.Less(color.r + color.g + color.b, 0.6f, "The panel is not dark, so the white text loses contrast.");
            Assert.GreaterOrEqual(color.a, 0.9f, "The panel is see through, so the paper lowers the contrast of the white text.");
            var size = ((RectTransform)panel).sizeDelta;
            Assert.Less(size.x, 1920f, "The panel covers the whole width, so no paper shows.");
            Assert.Less(size.y, 1080f, "The panel covers the whole height, so no paper shows.");

            var title = Child(menu, "TitleScreen/Dim").GetComponent<Image>();
            Assert.AreEqual(1f, title.color.a, "The title is not opaque, so the paper shows through the home screen.");
        }
        finally
        {
            Object.DestroyImmediate(menuObject);
            Object.DestroyImmediate(cameraObject);
            if (PaperBackdrop.Instance != null) PaperBackdrop.Instance.Bind();
        }
    }

    [Test]
    public void TheCreditsNameEveryMemberOfTheTeamWithTheStudentNumber()
    {
        var menu = MakeMenu();
        var all = new System.Text.StringBuilder();
        foreach (var text in Child(menu, "CreditsScreen").GetComponentsInChildren<Text>(true)) all.AppendLine(text.text);
        foreach (string needle in new[]
        {
            "Dafid Rosydan Hanif - 245150200111029",
            "Syafa Hadyan Rasendriya - 245150207111047",
            "Muhammad Fahmi Siddiq Aqsha - 245150200111030",
        })
            StringAssert.Contains(needle, all.ToString(), "The credits do not name " + needle);
        StringAssert.DoesNotContain("to come", all.ToString(), "A placeholder line is still in the credits.");
        // A member who left the team is not credited, with the name or with the student number.
        StringAssert.DoesNotContain("Rasya", all.ToString(), "A member who left the team is still in the credits.");
        StringAssert.DoesNotContain("245150207111026", all.ToString(), "The student number of a member who left the team is still in the credits.");
    }

    // Thirteen lines have to end above Back and stay under the header, or the last pack would sit on the button.
    [Test]
    public void EveryCreditLineSitsBetweenTheHeaderAndBack()
    {
        var menu = MakeMenu();
        var screen = Child(menu, "CreditsScreen");
        float headerBottom = ((RectTransform)screen.Find("Header")).anchoredPosition.y - 40f;
        float backTop = ((RectTransform)screen.Find("Back")).anchoredPosition.y + 35f;
        for (int i = 0; i < MainMenu.CreditLines.Length; i++)
        {
            var line = screen.Find("Line" + i);
            Assert.IsNotNull(line, "The credits have no text for line " + i);
            float y = ((RectTransform)line).anchoredPosition.y;
            Assert.Less(y + 17f, headerBottom, "Line " + i + " touches the header.");
            Assert.Greater(y - 17f, backTop, "Line " + i + " touches Back.");
        }
    }

    // Enter opens the list of the levels, and the list is made from the build list, so Level1 has to be in it.
    [Test]
    public void EnterOpensTheListAndLevel1IsInTheBuildList()
    {
        var menu = MakeMenu();
        Assert.IsFalse(menu.IsLevelsOpen, "The list was open before Enter.");
        menu.TitleOptions.Pick(MainMenu.EnterChoice);
        Assert.IsTrue(menu.IsLevelsOpen, "Enter did not open the list of the levels.");
        Assert.IsFalse(Child(menu, "TitleScreen").gameObject.activeSelf, "The title stayed on screen behind the list.");
        Assert.AreEqual("Level1", menu.LevelScenes[0]);
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Level1"), "Level1 is not in the build list, so the first row would do nothing.");
    }

    [Test]
    public void TheListHasARowForEachLevelOfTheBuildListAndThenBack()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        CollectionAssert.AreEqual(LevelCatalog.Scenes(), menu.LevelScenes);
        Assert.AreEqual(menu.LevelScenes.Count + 1, menu.LevelOptions.Count);
        Assert.AreEqual("Back", menu.LevelOptions.Labels[menu.LevelOptions.Count - 1]);
        for (int i = 0; i < menu.LevelScenes.Count; i++)
            StringAssert.Contains(LevelCatalog.ListName(menu.LevelScenes[i]), menu.LevelOptions.Labels[i]);
    }

    [Test]
    public void OnlyTheFirstLevelIsOpenBeforeAnythingIsCleared()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        Assert.IsTrue(menu.LevelOptions.IsEnabled(0), "Level 1 is locked.");
        StringAssert.DoesNotContain("Locked", menu.LevelOptions.Labels[0]);
        for (int i = 1; i < menu.LevelScenes.Count; i++)
        {
            Assert.IsFalse(menu.LevelOptions.IsEnabled(i), menu.LevelScenes[i] + " is open before the level before it is cleared.");
            StringAssert.Contains("Locked", menu.LevelOptions.Labels[i]);
        }
        Assert.IsTrue(menu.LevelOptions.IsEnabled(menu.LevelOptions.Count - 1), "Back is greyed out.");
    }

    [Test]
    public void ClearingALevelOpensTheNextOneAndTheListShowsTheResult()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        Assert.IsFalse(menu.LevelOptions.IsEnabled(1));
        GameProgress.RecordCompletion("Level1", 65.3f, 3, 5);
        menu.CloseLevels();
        menu.OpenLevels();
        Assert.IsTrue(menu.LevelOptions.IsEnabled(1), "Clearing Level 1 did not open Level 2.");
        Assert.IsFalse(menu.LevelOptions.IsEnabled(2), "Clearing Level 1 also opened Level 3.");
        StringAssert.Contains("Cleared 3/5 pages", menu.LevelOptions.Labels[0]);
        StringAssert.Contains("1:05.3", menu.LevelOptions.Labels[0]);
    }

    [Test]
    public void OpeningTheListAgainDoesNotStackRows()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        int count = menu.LevelOptions.Count;
        menu.CloseLevels();
        menu.OpenLevels();
        Assert.AreEqual(count, menu.LevelOptions.Count);
        int live = 0;
        foreach (var text in menu.GetComponentsInChildren<Text>(false))
            if (text.name == "Back" && text.transform.IsChildOf(Child(menu, "LevelsScreen"))) live++;
        Assert.AreEqual(1, live, "An old row stayed active under the new ones.");
    }

    [Test]
    public void ALockedLevelDoesNotLoadAndBackReturnsToTheTitle()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        string before = SceneManager.GetActiveScene().name;
        Assert.IsFalse(menu.LoadLevel("Level2"), "A locked level started to load.");
        Assert.IsFalse(menu.LoadLevel("MainMenu"), "A scene that is not in the list started to load.");
        menu.LevelOptions.Pick(1);
        Assert.AreEqual(before, SceneManager.GetActiveScene().name, "A locked level was loaded.");
        menu.LevelOptions.Pick(menu.LevelOptions.Count - 1);
        Assert.IsFalse(menu.IsLevelsOpen, "Back did not leave the list.");
        Assert.IsTrue(Child(menu, "TitleScreen").gameObject.activeSelf, "Back did not show the title.");
    }

    [UnityTest]
    public IEnumerator TheRowsIgnoreAClickRightAfterTheListOpens()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        Assert.IsFalse(menu.LevelRowsAcceptClicks, "The rows take a click on the frame that the list opens.");
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsTrue(menu.LevelRowsAcceptClicks, "The rows never take a click.");
    }

    // The rows start under the name, stay apart and stay above Back, whatever the width. A ninth level that does not fit makes this fail.
    [Test]
    public void TheRowsSitUnderTheNameAndAboveBack()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        float screen = 1080f;
        float nameBottom = (menu.Title.rectTransform.anchorMin.y * screen) - menu.Title.fontSize * 0.55f;
        int back = menu.LevelOptions.Count - 1;
        for (int i = 0; i < back; i++)
        {
            var row = menu.LevelOptions.TextAt(i);
            float top = row.rectTransform.anchorMin.y * screen + row.fontSize * 0.6f;
            float bottom = row.rectTransform.anchorMin.y * screen - row.fontSize * 0.6f;
            Assert.Less(top, nameBottom, row.name + " reaches the name of the list.");
            var below = menu.LevelOptions.TextAt(i + 1);
            float belowTop = below.rectTransform.anchorMin.y * screen + below.fontSize * 0.6f;
            Assert.Greater(bottom, belowTop, row.name + " touches the row under it.");
        }
        Assert.Greater(menu.LevelOptions.TextAt(back).rectTransform.anchorMin.y, 0.03f, "Back is off the bottom of the screen.");
    }

    // The list wears the look of the title: a black screen, the name at the top left in the same size, and white choices on the right edge.
    [Test]
    public void TheListHasTheLookOfTheTitle()
    {
        var menu = MakeMenu();
        menu.OpenLevels();
        Assert.AreEqual(Color.black, Child(menu, "LevelsScreen/Dim").GetComponent<Image>().color);
        var header = Child(menu, "LevelsScreen/Title").GetComponent<Text>();
        Assert.AreEqual("Levels", header.text);
        Assert.AreEqual(menu.Title.fontSize, header.fontSize);
        Assert.AreEqual(menu.Title.rectTransform.anchorMin, header.rectTransform.anchorMin, "The name is not at the place of the title.");
        for (int i = 0; i < menu.LevelOptions.Count; i++)
        {
            var text = menu.LevelOptions.TextAt(i);
            Assert.AreSame(menu.MenuFont, text.font, text.name + " uses another font.");
            Assert.AreEqual(TextAnchor.MiddleRight, text.alignment, text.name + " is not right aligned.");
            Assert.AreEqual(menu.TitleOptions.TextAt(0).rectTransform.anchorMin.x, text.rectTransform.anchorMin.x, 0.0001f, text.name + " is off the right edge of the choices.");
        }
        for (int i = 1; i < menu.LevelOptions.Count; i++)
            Assert.Less(menu.LevelOptions.TextAt(i).rectTransform.anchorMin.y, menu.LevelOptions.TextAt(i - 1).rectTransform.anchorMin.y, "The rows are not in order from the top.");
    }

    [Test]
    public void ADisabledChoiceIsNeitherHighlightedNorPicked()
    {
        var menu = MakeMenu();
        menu.TitleOptions.SetEnabled(MainMenu.CreditChoice, false);
        menu.TitleOptions.Highlight(MainMenu.CreditChoice);
        Assert.AreEqual(-1, menu.TitleOptions.Highlighted);
        menu.TitleOptions.Pick(MainMenu.CreditChoice);
        Assert.IsFalse(menu.IsCreditsOpen, "A disabled choice was picked.");
    }

    // Presses a key through a virtual keyboard and lets two frames pass, so the menu would see it as pressed this frame once.
    static IEnumerator Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    // Enter, Space, the arrows, C, S and Escape used to drive this menu. Now none of them may pick a choice, open a screen or load a scene.
    [UnityTest]
    public IEnumerator NoKeyPicksAChoiceOrLeavesTheMenu()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            var menu = MakeMenu();
            string sceneBefore = SceneManager.GetActiveScene().name;
            yield return null;
            foreach (var key in new[] { Key.Enter, Key.Space, Key.DownArrow, Key.C, Key.S, Key.Escape })
                yield return Press(keyboard, key);
            Assert.IsFalse(menu.IsCreditsOpen, "A key opened the credits.");
            Assert.IsFalse(SettingsMenu.IsOpen, "A key opened the settings, which are hidden for now.");
            Assert.AreEqual(-1, menu.TitleOptions.Highlighted, "A key moved the highlight.");
            Assert.AreEqual(sceneBefore, SceneManager.GetActiveScene().name, "A key loaded a scene.");
            Assert.IsTrue(menu.gameObject.activeInHierarchy);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }
}
