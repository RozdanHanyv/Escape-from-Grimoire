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

    [TearDown]
    public void TearDown()
    {
        if (menuObject != null) Object.DestroyImmediate(menuObject);
        Time.timeScale = 1f;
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

    // The title text is light and the painted sky behind it is bright, so a tint sits between them.
    [Test]
    public void TheTitleScreenHasATintBehindItsTextThatCoversTheScreen()
    {
        var menu = MakeMenu();
        var dim = Child(menu, "TitleScreen/Dim");
        Assert.IsNotNull(dim, "The title screen has no tint behind its text.");
        Assert.AreEqual(0, dim.GetSiblingIndex(), "The tint must be drawn first, behind the text.");
        var image = dim.GetComponent<Image>();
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
        foreach (string needle in new[] { "FIVE DUCK GAMES", "Kenney", "Quantum Mana Studio", "MAKOOTO" })
            StringAssert.Contains(needle, all.ToString(), "The credits do not name " + needle);
    }

    // Enter has no level list behind it. It loads the first level straight away, which has to be a scene of the build list.
    [Test]
    public void EnterLoadsLevel1AndLevel1IsInTheBuildList()
    {
        var menu = MakeMenu();
        Assert.AreEqual("Level1", menu.FirstLevel);
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded(menu.FirstLevel), "Level1 is not in the build list, so Enter would do nothing.");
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
