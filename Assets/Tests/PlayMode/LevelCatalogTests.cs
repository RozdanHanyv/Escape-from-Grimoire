using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class LevelCatalogTests
{
    static string SceneName(int buildIndex) => Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));

    [Test]
    public void ATitleIsJoinedToTheLevelNumber()
    {
        Assert.AreEqual("Level 2: Gate Hall", LevelCatalog.ListName("Level2"));
        Assert.AreEqual("Gate Hall", LevelCatalog.Title("Level2"));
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
        Assert.AreEqual(shown, LevelCatalog.DisplayName(sceneName));
    }

    [Test]
    public void ALevelWithoutATitleShowsOnlyItsNumber()
    {
        Assert.IsNull(LevelCatalog.Title("Level99"));
        Assert.AreEqual("Level 99", LevelCatalog.ListName("Level99"));
    }

    // A new level in the build list must get a title in LevelCatalog, so the corner of the level never shows a bare number by mistake.
    [Test]
    public void EveryLevelOfTheBuildListHasATitle()
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string name = SceneName(i);
            // The test runner adds its own scene to the build list, so only the scenes that are named like a level count.
            if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^Level[0-9]+$")) continue;
            Assert.IsNotNull(LevelCatalog.Title(name), name + " has no title in LevelCatalog.");
        }
    }

    [Test]
    public void EveryTitleIsUnique()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string title = LevelCatalog.Title(SceneName(i));
            if (title != null) Assert.IsTrue(seen.Add(title), "The title " + title + " is used twice.");
        }
    }

    LevelBot bot;

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (bot != null) yield return bot.Unload();
    }

    [UnityTest]
    public IEnumerator TheLevelShowsItsNameInTheCorner()
    {
        bot = new LevelBot();
        yield return bot.Load("Level2");
        var hud = Object.FindAnyObjectByType<LevelHud>();
        Assert.AreEqual("Level 2: Gate Hall", hud.TitleText);
        Assert.AreEqual("Level2", hud.gameObject.scene.name, "The HUD found is not the one of the loaded level.");
    }

    [UnityTest]
    public IEnumerator TheTestSceneShowsNoTitle()
    {
        bot = new LevelBot();
        yield return bot.Load("LevelTest");
        Assert.AreEqual(string.Empty, Object.FindAnyObjectByType<LevelHud>().TitleText);
    }

    [Test]
    public void TheTitlesOfTheTableAreUnique()
    {
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int level = 1; level <= 20; level++)
        {
            string title = LevelCatalog.Title("Level" + level);
            if (title != null) Assert.IsTrue(seen.Add(title), "The title " + title + " is used twice.");
        }
    }
}
