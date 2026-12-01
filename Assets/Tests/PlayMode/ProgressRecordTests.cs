using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The timer of a level, the records that it writes when the level ends, and the timer that the HUD shows.
public class ProgressRecordTests
{
    ISettingsStore previousStore;
    GameObject progressObject;
    LevelBot bot;

    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        if (bot != null) yield return bot.Unload();
        Time.timeScale = 1f;
        GameSettings.Store = previousStore;
    }

    LevelProgress MakeProgress(string scene)
    {
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        progressObject = new GameObject("LevelProgress");
        progressObject.SetActive(false);
        var progress = progressObject.AddComponent<LevelProgress>();
        if (scene != null) progress.SceneName = scene;
        progressObject.SetActive(true);
        return progress;
    }

    [UnityTest]
    public IEnumerator TheTimerCountsGameTimeAndStopsWhenTheClockStops()
    {
        var progress = MakeProgress("Level1");
        yield return new WaitForSeconds(0.4f);
        float running = progress.Elapsed;
        Assert.That(running, Is.InRange(0.2f, 0.8f), "The timer does not follow the game time.");
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(running, progress.Elapsed, 0.0001f, "The timer ran while the game was paused.");
    }

    [UnityTest]
    public IEnumerator TheTimerStopsWhenTheLevelIsComplete()
    {
        var progress = MakeProgress("Level1");
        yield return new WaitForSeconds(0.2f);
        progress.TryComplete(false);
        float atTheEnd = progress.Elapsed;
        Time.timeScale = 1f;
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(atTheEnd, progress.Elapsed, 0.0001f, "The timer went on after the level was complete.");
    }

    [UnityTest]
    public IEnumerator ClearingALevelSavesTheTimeAndASlowerRunKeepsTheBest()
    {
        var first = MakeProgress("Level1");
        yield return new WaitForSeconds(0.2f);
        first.TryComplete(false);
        Assert.IsTrue(first.NewBestTime, "The first clear was not a new best.");
        Assert.IsTrue(GameProgress.IsCleared("Level1"));
        float best = GameProgress.BestTime("Level1");
        Assert.AreEqual(first.Elapsed, best, 0.0001f);
        Time.timeScale = 1f;

        var second = MakeProgress("Level1");
        yield return new WaitForSeconds(0.6f);
        second.TryComplete(false);
        Assert.IsFalse(second.NewBestTime, "A slower run was called a new best.");
        Assert.AreEqual(best, second.BestTime, 0.0001f);
        Assert.AreEqual(best, GameProgress.BestTime("Level1"), 0.0001f);
    }

    [UnityTest]
    public IEnumerator EveryPageIsSavedWhenItIsCollected()
    {
        var progress = MakeProgress("Level1");
        yield return null;
        progress.Collect();
        progress.Collect();
        Assert.AreEqual(2, GameProgress.BestPages("Level1"));
        Assert.AreEqual(2, GameProgress.TotalPages("Level1"));
        Assert.IsFalse(GameProgress.IsCleared("Level1"), "Pages alone must not clear the level.");
    }

    [UnityTest]
    public IEnumerator ASceneWithoutATitleSavesNothing()
    {
        var progress = MakeProgress(null);
        yield return null;
        Assert.IsFalse(GameProgress.IsTracked(progress.SceneName), "The scene of the test runner counts as a level.");
        progress.Collect();
        progress.TryComplete(false);
        Assert.IsFalse(progress.NewBestTime);
        Assert.AreEqual(0f, progress.BestTime);
        string name = progress.SceneName;
        Assert.IsFalse(GameSettings.Store.HasKey("Progress." + name + ".Cleared"));
        Assert.IsFalse(GameSettings.Store.HasKey("Progress." + name + ".Pages"));
    }

    [UnityTest]
    public IEnumerator ALevelWithATitleShowsARunningTimerInTheCorner()
    {
        bot = new LevelBot();
        yield return bot.Load("Level2");
        var hud = Object.FindAnyObjectByType<LevelHud>();
        yield return new WaitForSeconds(0.5f);
        StringAssert.IsMatch(@"^0:00\.[1-9]$", hud.TimerText, "The corner timer does not show the running time.");
    }

    [UnityTest]
    public IEnumerator TheTestSceneShowsNoTimer()
    {
        bot = new LevelBot();
        yield return bot.Load("LevelTest");
        yield return new WaitForSeconds(0.2f);
        Assert.AreEqual(string.Empty, Object.FindAnyObjectByType<LevelHud>().TimerText);
    }

    // The end screen of a level shows the time of the run and the best time.
    [UnityTest]
    public IEnumerator TheEndScreenShowsTheTimeAndAFirstClearIsANewBest()
    {
        bot = new LevelBot();
        yield return bot.Load("Level2");
        var hud = Object.FindAnyObjectByType<LevelHud>();
        Assert.AreEqual(string.Empty, hud.ResultText, "The result line shows while the level runs.");
        yield return new WaitForSeconds(0.3f);
        LevelProgress.Instance.TryComplete(false);
        StringAssert.IsMatch(@"^Time 0:00\.\d  New best time$", hud.ResultText);
    }

    [UnityTest]
    public IEnumerator ASlowerRunShowsTheBestTimeAndNotANewBest()
    {
        // A best that no run can beat, so a slow frame on a loaded machine cannot turn the run into a new best.
        GameProgress.RecordCompletion("Level2", 0.0001f, 0, 0);
        bot = new LevelBot();
        yield return bot.Load("Level2");
        var hud = Object.FindAnyObjectByType<LevelHud>();
        yield return new WaitForSeconds(0.4f);
        LevelProgress.Instance.TryComplete(false);
        StringAssert.IsMatch(@"^Time 0:00\.\d  Best 0:00\.0$", hud.ResultText);
        StringAssert.DoesNotContain("New best", hud.ResultText);
    }

    [UnityTest]
    public IEnumerator TheTestSceneShowsNoResultLine()
    {
        bot = new LevelBot();
        yield return bot.Load("LevelTest");
        var hud = Object.FindAnyObjectByType<LevelHud>();
        LevelProgress.Instance.TryComplete(false);
        Assert.AreEqual(string.Empty, hud.ResultText);
    }
}
