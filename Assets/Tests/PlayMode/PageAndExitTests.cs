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

    // Ends the level at once, so the end screen can be read.
    IEnumerator EndLevel()
    {
        level.Floor(0, 11);
        level.Start(Spawn);
        progressObject = new GameObject("LevelProgress");
        progress = progressObject.AddComponent<LevelProgress>();
        hud = progressObject.AddComponent<LevelHud>();
        yield return null;
        progress.TryComplete(false);
    }

    LevelHud hud;

    [UnityTest]
    public IEnumerator TheEndScreenOffersRetryMainMenuAndExitForTheMouse()
    {
        level.Floor(0, 11);
        level.Start(Spawn);
        progressObject = new GameObject("LevelProgress");
        progress = progressObject.AddComponent<LevelProgress>();
        hud = progressObject.AddComponent<LevelHud>();
        yield return null;
        Assert.IsFalse(hud.EndMenuShows, "The choices of the end screen show while the level runs.");

        progress.TryComplete(false);
        Assert.IsTrue(hud.EndMenuShows);
        Assert.IsTrue(hud.EndDimShows, "The end screen has no dark tint behind its text.");
        // The end screen looks like the pause pop up: the Annie font, a black panel and white choices.
        Assert.IsTrue(hud.EndPanelShows, "The end screen has no black panel.");
        var canvasObject = GameObject.Find("LevelHudCanvas").transform;
        var panel = canvasObject.Find("EndPanel");
        var message = (RectTransform)canvasObject.Find("Message");
        Assert.AreEqual(new Vector2(640f, 640f), ((RectTransform)panel).sizeDelta, "The panel does not fit the message, the result line and the four choices.");
        Assert.Less(panel.GetSiblingIndex(), message.GetSiblingIndex(), "The panel is drawn over the message.");
        Assert.AreEqual(new Vector2(0f, 240f), message.anchoredPosition, "The message is not at the head of the panel.");
        Assert.AreEqual(96, message.GetComponent<Text>().fontSize);
        StringAssert.Contains("Annie", hud.HudFont.name, "The HUD fell back to the built in font.");
        foreach (var text in GameObject.Find("LevelHudCanvas").GetComponentsInChildren<Text>(true))
            Assert.AreSame(hud.HudFont, text.font, text.name + " uses another font.");
        // Next level is greyed out in the test scene, which has no level after it, so only the open choices are white.
        for (int i = 0; i < hud.EndOptions.Count; i++)
            Assert.AreEqual(hud.EndOptions.IsEnabled(i) ? Color.white : OptionList.DisabledColor, hud.EndOptions.TextAt(i).color, hud.EndOptions.Labels[i] + " has the wrong color.");
        CollectionAssert.AreEqual(new[] { "Next level", "Retry", "Main Menu", "Exit" }, hud.EndOptions.Labels);
        Assert.IsFalse(hud.EndOptions.IsEnabled(LevelHud.NextChoice), "Next level is open in the test scene, which has no level after it.");
        Assert.AreEqual(-1, hud.EndOptions.Highlighted);
        Assert.IsTrue(hud.EndOptions.IsEnabled(LevelHud.MainMenuChoice), "Main Menu is greyed out although the MainMenu scene is in the build list.");
        Assert.IsNotNull(GameObject.Find("LevelHudCanvas").GetComponent<GraphicRaycaster>(), "The end screen cannot be reached by the mouse.");
        Assert.IsNotNull(GameObject.Find("EndMenu/Retry").GetComponent<MenuOption>());
    }

    // The end screen used to answer R, Enter, M and the gamepad. Now no key may restart, load a level or leave it.
    [UnityTest]
    public IEnumerator NoKeyDoesAnythingOnTheEndScreen()
    {
        var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        try
        {
            yield return EndLevel();
            int sceneBefore = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
            // Wait past the old delay of 0.4 seconds, after which the old end screen read its keys.
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var key in new[] { UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.Enter, UnityEngine.InputSystem.Key.M, UnityEngine.InputSystem.Key.Space })
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null;
            }
            Assert.AreEqual(sceneBefore, UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex, "A key loaded a scene from the end screen.");
            Assert.IsTrue(hud.EndMenuShows);
        }
        finally
        {
            UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
        }
    }

    // The tutorial will come on its own later, so a level shows no hint about the switch key.
    [UnityTest]
    public IEnumerator ALevelShowsNoHintAboutTheSwitchKey()
    {
        yield return StartLevel(1, withHud: true);
        Assert.IsNull(GameObject.Find("InputHint"), "The level still builds the hint about the switch key.");
    }
}
