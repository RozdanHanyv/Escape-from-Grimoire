using NUnit.Framework;
using UnityEngine;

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
        StringAssert.Contains("play", menu.Prompt.text);
    }

    [Test]
    public void OpeningTheMenuStartsTheClockAgain()
    {
        Time.timeScale = 0f;
        menuObject = new GameObject("MainMenu");
        menuObject.AddComponent<MainMenu>();
        Assert.AreEqual(1f, Time.timeScale, "The menu kept the clock of a paused level.");
    }
}
