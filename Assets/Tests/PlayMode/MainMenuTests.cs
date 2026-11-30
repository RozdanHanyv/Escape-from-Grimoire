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

    [Test]
    public void TheListHoldsEveryScenePastTheMenuInBuildOrder()
    {
        var menu = MakeMenu();
        int count = SceneManager.sceneCountInBuildSettings - 1;
        Assert.Greater(count, 0, "The build list holds no scene after the menu.");
        Assert.AreEqual(count, menu.LevelNames.Count);
        Assert.AreEqual(1, menu.SelectedBuildIndex);
        for (int i = 0; i < count; i++)
            Assert.AreEqual(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i + 1)), menu.LevelNames[i]);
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
        Assert.AreEqual(2, menu.SelectedBuildIndex);
    }

    [Test]
    public void OnlyTheMarkedRowHasTheMarkerSign()
    {
        var menu = MakeMenu();
        menu.Move(1);
        int marked = 0;
        for (int i = 0; i < menu.LevelNames.Count; i++)
        {
            var row = Child(menu, "LevelList/Row" + i).GetComponent<UnityEngine.UI.Text>();
            bool hasSign = row.text.StartsWith("> ");
            if (hasSign) marked++;
            Assert.AreEqual(i == 1, hasSign, "Row " + i + " has the wrong marker: " + row.text);
        }
        Assert.AreEqual(1, marked);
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
}
