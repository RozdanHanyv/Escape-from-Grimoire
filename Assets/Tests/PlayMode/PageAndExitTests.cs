using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Utils;
using UnityEngine.UI;

public class PageAndExitTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(1.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;
    GameObject progressObject;
    LevelProgress progress;
    readonly System.Collections.Generic.List<GameObject> extras = new System.Collections.Generic.List<GameObject>();

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        foreach (var extra in extras) if (extra != null) Object.DestroyImmediate(extra);
        extras.Clear();
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        level.Destroy();
        Time.timeScale = 1f;
    }

    GameObject Trigger<T>(string name, Vector3 position) where T : Component
    {
        var triggerObject = new GameObject(name) { layer = 0 };
        triggerObject.transform.position = position;
        var box = triggerObject.AddComponent<BoxCollider>();
        box.size = new Vector3(1f, 2f, 3f);
        box.center = new Vector3(0f, 1f, 0f);
        triggerObject.AddComponent<T>();
        extras.Add(triggerObject);
        return triggerObject;
    }

    // The pages and the exit exist before LevelProgress, which counts the pages in Start.
    IEnumerator StartLevel(int pages, bool withHud = false)
    {
        level.Floor(0, 11);
        level.Start(Spawn);
        // The first two pages lie on the way to the exit at x = 10.5. A third page lies behind the exit and cannot be reached before it.
        float[] pageX = { 3.5f, 5.5f, 12.5f };
        for (int i = 0; i < pages; i++) Trigger<PagePickup>($"Page{i}", new Vector3(pageX[i], FloorTop, 0.5f));
        Trigger<ExitPortal>("Exit", new Vector3(10.5f, FloorTop, 0.5f));
        progressObject = new GameObject("LevelProgress");
        progress = progressObject.AddComponent<LevelProgress>();
        if (withHud) progressObject.AddComponent<LevelHud>();
        yield return null;
        yield return level.WaitForGround();
    }

    // Walks right until the condition holds. The clock stops when the level ends, so a position cannot be the end condition.
    IEnumerator WalkUntil(System.Func<bool> done)
    {
        level.Player.debugMove = Vector2.right;
        float until = Time.unscaledTime + 5f;
        while (!done() && Time.unscaledTime < until) yield return null;
        level.Player.debugMove = Vector2.zero;
        Assert.IsTrue(done(), "The player did not reach the goal in time.");
    }

    [UnityTest]
    public IEnumerator PagesAreCountedAndPickedUpOnTouch()
    {
        yield return StartLevel(3);
        Assert.AreEqual(3, progress.Total);
        Assert.AreEqual(0, progress.Collected);

        yield return WalkUntil(() => progress.Collected >= 2);
        Assert.AreEqual(2, progress.Collected, "The two pages on the way should be collected.");
        Assert.IsFalse(extras[0].activeSelf, "A collected page should disappear.");
        Assert.IsFalse(extras[1].activeSelf, "A collected page should disappear.");
        Assert.IsTrue(extras[2].activeSelf, "A page that was not touched should stay.");
    }

    [UnityTest]
    public IEnumerator ThePickupAreaStaysTheSameWhileThePageSpins()
    {
        // The visual child must exist before the component, because PagePickup picks it up in Awake.
        var page = new GameObject("SpinningPage") { layer = 0 };
        extras.Add(page);
        page.transform.position = new Vector3(8.5f, FloorTop, 0.5f);
        new GameObject("Visual").transform.SetParent(page.transform, false);
        page.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 1.5f);
        page.AddComponent<PagePickup>();
        var box = page.GetComponent<BoxCollider>();
        var before = box.bounds.extents;
        yield return new WaitForSeconds(0.4f);
        Assert.That(box.bounds.extents, Is.EqualTo(before).Using(Vector3EqualityComparer.Instance), "The trigger grew or shrank while the page turned.");
        Assert.AreNotEqual(0f, page.transform.GetChild(0).localEulerAngles.y, "The visual should be turning.");
    }

    [UnityTest]
    public IEnumerator APageStaysCollectedAfterARespawn()
    {
        yield return StartLevel(2);
        level.Player.gameObject.AddComponent<PlayerRespawn>();
        yield return WalkUntil(() => progress.Collected >= 1);

        level.Player.GetComponent<PlayerRespawn>().Respawn();
        yield return null;
        Assert.AreEqual(1, progress.Collected, "A respawn must not give the page back.");
        Assert.IsFalse(extras[0].activeSelf, "The collected page should stay gone after a respawn.");
    }

    [UnityTest]
    public IEnumerator APageIsNotCountedAfterTheLevelIsComplete()
    {
        yield return StartLevel(2);
        yield return WalkUntil(() => progress.IsComplete);

        // The clock is stopped, so no trigger can fire. The pickup relies on this answer to stay in the scene.
        Assert.IsFalse(progress.Collect(), "A page must not be counted after the end.");
        Assert.AreEqual(2, progress.Collected);
    }

    [UnityTest]
    public IEnumerator APageThatAppearsAfterTheStartRaisesTheTotal()
    {
        yield return StartLevel(0);
        Assert.AreEqual(0, progress.Total);

        Assert.IsTrue(progress.Collect());
        Assert.AreEqual(1, progress.Collected);
        Assert.AreEqual(1, progress.Total, "A page that was not in the count should raise the total.");
    }

    [UnityTest]
    public IEnumerator TheExitStaysClosedUntilEveryPageIsCollected()
    {
        yield return StartLevel(3);
        int refused = 0;
        System.Action count = () => refused++;
        LevelProgress.ExitRefused += count;
        try
        {
            yield return WalkUntil(() => refused > 0);
        }
        finally
        {
            LevelProgress.ExitRefused -= count;
        }
        Assert.IsFalse(progress.IsComplete, "The exit opened with a page missing.");
        Assert.Greater(refused, 0, "The refused exit was not reported.");
        Assert.AreEqual(1f, Time.timeScale, "The game stopped although the level is not complete.");
    }

    [UnityTest]
    public IEnumerator TouchingTheExitWithEveryPageCompletesTheLevelOnceAndStopsTheClock()
    {
        yield return StartLevel(2);
        int completed = 0;
        System.Action count = () => completed++;
        LevelProgress.Completed += count;
        try
        {
            yield return WalkUntil(() => progress.IsComplete);
        }
        finally
        {
            LevelProgress.Completed -= count;
        }
        Assert.IsTrue(progress.IsComplete, "The level should be complete.");
        Assert.AreEqual(1, completed, "The completion should be reported once.");
        Assert.AreEqual(0f, Time.timeScale, "The clock should stop at the end.");

        Object.DestroyImmediate(progressObject);
        progressObject = null;
        Assert.AreEqual(1f, Time.timeScale, "The clock should come back when the progress object is gone.");
    }

    [UnityTest]
    public IEnumerator TheHudShowsThePageCountAndTheEndScreen()
    {
        yield return StartLevel(2, withHud: true);
        var pageText = GameObject.Find("PageCount").GetComponent<Text>();
        var message = GameObject.Find("Message").GetComponent<Text>();
        Assert.AreEqual("Pages 0/2", pageText.text);

        yield return WalkUntil(() => progress.IsComplete);
        Assert.AreEqual("Pages 2/2", pageText.text);
        Assert.AreEqual("You escaped", message.text);
    }

    [UnityTest]
    public IEnumerator TheHudShowsNoCounterInALevelWithoutPages()
    {
        yield return StartLevel(0, withHud: true);
        yield return null;
        var pageText = GameObject.Find("PageCount").GetComponent<Text>();
        Assert.AreEqual(string.Empty, pageText.text, "A level with no pages shows a counter.");
    }

    // Ends the level at once with the HUD placed at a build index, so the end screen can be read for a level with or without a next one.
    IEnumerator EndLevelAt(int buildIndex)
    {
        level.Floor(0, 11);
        level.Start(Spawn);
        progressObject = new GameObject("LevelProgress");
        progress = progressObject.AddComponent<LevelProgress>();
        progressObject.SetActive(false);
        hud = progressObject.AddComponent<LevelHud>();
        hud.CurrentBuildIndex = buildIndex;
        progressObject.SetActive(true);
        yield return null;
        progress.TryComplete(false);
    }

    LevelHud hud;

    [UnityTest]
    public IEnumerator TheEndScreenOffersTheNextLevelAndTheMenuWhenThereIsAnotherLevel()
    {
        // Build index 2 is Level1 in the build list, and the levels after it follow.
        yield return EndLevelAt(2);
        Assert.AreEqual(3, hud.NextLevelBuildIndex, "The next level after Level1 is not the next scene of the build list.");
        StringAssert.Contains("R or Start to play again", hud.EndScreenText);
        StringAssert.Contains("Enter or the South button for the next level", hud.EndScreenText);
        StringAssert.Contains("M or the East button for the main menu", hud.EndScreenText);
    }

    [UnityTest]
    public IEnumerator TheEndScreenOfTheLastLevelOffersNoNextLevel()
    {
        yield return EndLevelAt(UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings - 1);
        Assert.AreEqual(-1, hud.NextLevelBuildIndex);
        StringAssert.DoesNotContain("next level", hud.EndScreenText);
        StringAssert.Contains("R or Start to play again", hud.EndScreenText);
        StringAssert.Contains("M or the East button for the main menu", hud.EndScreenText);
    }

    [TestCase(-1, -1)]
    [TestCase(0, 2)]
    [TestCase(1, 2)]
    [TestCase(2, 3)]
    [TestCase(3, 4)]
    public void TheNextLevelSkipsTheTestSceneAndAScenePastTheListHasNone(int from, int expected)
    {
        Assert.AreEqual("MainMenu", System.IO.Path.GetFileNameWithoutExtension(UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(0)));
        Assert.AreEqual("LevelTest", System.IO.Path.GetFileNameWithoutExtension(UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(1)));
        Assert.AreEqual(expected, MainMenu.FindNextLevel(from));
    }

    [Test]
    public void ThereIsNoLevelAfterTheLastScene()
    {
        Assert.AreEqual(-1, MainMenu.FindNextLevel(UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings));
    }

    [UnityTest]
    public IEnumerator AKeyHeldAtTheExitDoesNotSkipTheEndScreen()
    {
        var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        try
        {
            yield return EndLevelAt(2);
            Assert.AreEqual(3, hud.NextLevelBuildIndex);
            int sceneBefore = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            Assert.IsTrue(hud.EndDimShows, "The end screen has no dark tint behind its text.");
            // Enter pressed in the frames right after the level ended must not load the next level.
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Enter));
            yield return null;
            yield return null;
            Assert.AreEqual(sceneBefore, UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex, "A key held at the exit loaded the next level.");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null;
        }
        finally
        {
            UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
        }
    }

    // The hint about the switch key shows in the first level of a session only, and it goes away when the player switches.
    [UnityTest]
    public IEnumerator TheFirstLevelOfASessionHintsAtTheSwitchKeyAndTheSwitchHidesIt()
    {
        LevelHud.InputHintShown = false;
        try
        {
            yield return StartLevel(1, withHud: true);
            var firstHud = progressObject.GetComponent<LevelHud>();
            Assert.IsTrue(firstHud.InputHintShows, "The first level of a session shows no hint.");
            var text = GameObject.Find("InputHint").GetComponent<Text>().text;
            StringAssert.Contains("Tab", text);
            StringAssert.Contains("2D and 3D", text);
            level.Manager.SetMode(DimensionMode.Mode2D);
            yield return null;
            Assert.IsFalse(firstHud.InputHintShows, "Switching the view did not hide the hint.");
        }
        finally
        {
            LevelHud.InputHintShown = false;
        }
    }

    [UnityTest]
    public IEnumerator ASecondLevelInTheSameSessionShowsNoHint()
    {
        LevelHud.InputHintShown = true;
        try
        {
            yield return StartLevel(1, withHud: true);
            Assert.IsFalse(progressObject.GetComponent<LevelHud>().InputHintShows, "A later level shows the hint again.");
        }
        finally
        {
            LevelHud.InputHintShown = false;
        }
    }
}
