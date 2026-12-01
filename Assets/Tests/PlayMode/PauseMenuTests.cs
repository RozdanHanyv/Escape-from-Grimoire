using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PauseMenuTests
{
    static readonly Vector3 Spawn = new Vector3(1.5f, 1.02f, 0.5f);

    TestLevel level;
    GameObject progressObject;
    Scene extraScene;

    [SetUp]
    public void SetUp()
    {
        // The walk and the jump checks depend on the frame time, so keep the longest frame short.
        Time.maximumDeltaTime = 0.02f;
        level = new TestLevel();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        // A failed test could leave the pause on, which would stop the clock of every later test.
        if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused) PauseMenu.Instance.Toggle();
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        level.Destroy();
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Time.maximumDeltaTime = 1f / 3f;
        if (extraScene.IsValid() && extraScene.isLoaded)
        {
            var unload = SceneManager.UnloadSceneAsync(extraScene);
            while (unload != null && !unload.isDone) yield return null;
        }
    }

    IEnumerator StartLevel()
    {
        level.Floor(0, 5);
        level.Start(Spawn);
        yield return level.WaitForGround();
    }

    [Test]
    public void ThePauseMenuInstallsItselfWhenPlayStarts()
    {
        Assert.IsNotNull(PauseMenu.Instance, "No PauseMenu exists after the scene loaded.");
    }

    // The pop up follows the look of the main menu: the Annie Use Your Telescope font, a black panel and white choices.
    [Test]
    public void ThePopUpHasTheLookOfTheMainMenu()
    {
        var menu = PauseMenu.Instance;
        Assert.IsNotNull(menu.MenuFont);
        StringAssert.Contains("Annie", menu.MenuFont.name, "The font in Resources was not found, so the pop up fell back to the built in font.");
        var canvas = menu.transform.Find("PauseCanvas");
        foreach (var text in canvas.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            Assert.AreSame(menu.MenuFont, text.font, text.name + " uses another font.");
        var panel = canvas.Find("Panel").GetComponent<UnityEngine.UI.Image>().color;
        Assert.AreEqual(Color.black, new Color(panel.r, panel.g, panel.b), "The panel is not plain black.");
        foreach (var name in new[] { "Return", "MainMenu", "Exit" })
        {
            var choice = menu.Options.TextAt(System.Array.IndexOf(new[] { "Return", "MainMenu", "Exit" }, name));
            Assert.AreEqual(Color.white, choice.color, name + " is not white.");
        }
    }

    [UnityTest]
    public IEnumerator ToggleStopsTheClockAndShowsTheMenuAndTogglingAgainResumes()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        Assert.IsTrue(PauseMenu.Instance.IsPaused);
        Assert.IsTrue(PauseMenu.Instance.OverlayVisible, "The menu is not on screen while paused.");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(AudioListener.pause, "The sound kept playing while paused.");

        PauseMenu.Instance.Toggle();
        Assert.IsFalse(PauseMenu.Instance.IsPaused);
        Assert.IsFalse(PauseMenu.Instance.OverlayVisible);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause, "The sound stayed paused after the resume.");
    }

    [UnityTest]
    public IEnumerator ThePopUpOffersReturnMainMenuAndExitWithNothingHighlighted()
    {
        yield return StartLevel();
        var options = PauseMenu.Instance.Options;
        CollectionAssert.AreEqual(new[] { "Return", "Main Menu", "Exit" }, options.Labels);
        PauseMenu.Instance.Toggle();
        Assert.AreEqual(-1, options.Highlighted);
        Assert.IsTrue(options.IsEnabled(PauseMenu.MainMenuChoice), "Main Menu is greyed out although the MainMenu scene is in the build list.");

        // The pointer can leave a choice while the pop up is hidden, which sends no exit event, so a new pause must not keep the old highlight.
        options.Highlight(PauseMenu.ExitChoice);
        PauseMenu.Instance.Toggle();
        PauseMenu.Instance.Toggle();
        Assert.AreEqual(-1, options.Highlighted, "A new pause kept the highlight of the last one.");
    }

    [UnityTest]
    public IEnumerator ALeftClickOnReturnResumesTheLevel()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        var canvas = PauseMenu.Instance.transform.Find("PauseCanvas");
        Assert.IsNotNull(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "The pop up cannot be reached by the mouse.");
        var click = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        canvas.Find("Panel/Return").GetComponent<MenuOption>().OnPointerClick(click);
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "A click on Return did not resume.");
        Assert.IsFalse(PauseMenu.Instance.OverlayVisible);
        Assert.AreEqual(1f, Time.timeScale);
    }

    // The pop up is for the mouse only. Escape resumes, but Enter, Space, R, M and S no longer pick a choice, restart or open the settings.
    [UnityTest]
    public IEnumerator KeysOtherThanEscapeDoNothingWhilePaused()
    {
        var keyboard = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        try
        {
            yield return StartLevel();
            string sceneBefore = SceneManager.GetActiveScene().name;
            PauseMenu.Instance.Toggle();
            foreach (var key in new[] { UnityEngine.InputSystem.Key.Enter, UnityEngine.InputSystem.Key.Space, UnityEngine.InputSystem.Key.R, UnityEngine.InputSystem.Key.M, UnityEngine.InputSystem.Key.S })
            {
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return null;
            }
            Assert.IsTrue(PauseMenu.Instance.IsPaused, "A key other than Escape ended the pause.");
            Assert.IsFalse(SettingsMenu.IsOpen, "S opened the settings, which are hidden for now.");
            Assert.AreEqual(sceneBefore, SceneManager.GetActiveScene().name, "A key loaded a scene.");

            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
            yield return null;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState());
            yield return null;
            Assert.IsFalse(PauseMenu.Instance.IsPaused, "Escape did not resume the level.");
        }
        finally
        {
            UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard);
        }
    }

    [UnityTest]
    public IEnumerator ResumingRestoresTheTimeScaleThatWasSet()
    {
        yield return StartLevel();
        Time.timeScale = 0.5f;
        PauseMenu.Instance.Toggle();
        PauseMenu.Instance.Toggle();
        Assert.AreEqual(0.5f, Time.timeScale, "Resume set the clock to 1 and lost the slow motion.");
    }

    [UnityTest]
    public IEnumerator ThePlayerStandsStillWhilePaused()
    {
        yield return StartLevel();
        level.Player.debugMove = Vector2.right;
        yield return new WaitForSeconds(0.3f);
        float x = level.Player.transform.position.x;
        Assert.That(x, Is.GreaterThan(Spawn.x + 0.3f), "The player did not walk before the pause.");

        PauseMenu.Instance.Toggle();
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(level.Player.transform.position.x, Is.EqualTo(x).Within(0.001f), "The player moved while the game was paused.");
    }

    [UnityTest]
    public IEnumerator AJumpPressedWhilePausedIsNotRememberedForAfterTheResume()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        level.Player.debugJump = true;
        yield return null;
        PauseMenu.Instance.Toggle();
        // A remembered press would be used at once, because the player is on the ground.
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.IsTrue(level.Player.IsGrounded, "A press from the pause made the player jump after the resume.");
        Assert.That(level.Player.Velocity.y, Is.LessThan(1f));
    }

    [Test]
    public void ThereIsNothingToPauseWhenNoLevelIsLoaded()
    {
        // No DimensionManager exists in this test, like in the main menu.
        Assert.IsFalse(PauseMenu.CanPause);
        PauseMenu.Instance.Toggle();
        Assert.IsFalse(PauseMenu.Instance.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator AFinishedLevelCannotBePaused()
    {
        yield return StartLevel();
        progressObject = new GameObject("LevelProgress");
        var progress = progressObject.AddComponent<LevelProgress>();
        yield return null;
        progress.TryComplete(requireAllPages: false);
        Assert.IsFalse(PauseMenu.CanPause);
        PauseMenu.Instance.Toggle();
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "The end screen was paused.");
    }

    [UnityTest]
    public IEnumerator AClockThatIsAlreadyStoppedCannotBePaused()
    {
        yield return StartLevel();
        Time.timeScale = 0f;
        PauseMenu.Instance.Toggle();
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "A level whose clock was stopped by something else was paused, and the resume would start it.");
        Time.timeScale = 1f;
    }

    [UnityTest]
    public IEnumerator AnAdditiveSceneLeavesThePauseAlone()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        var load = SceneManager.LoadSceneAsync("LevelTest", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        extraScene = SceneManager.GetSceneByName("LevelTest");
        Assert.IsTrue(PauseMenu.Instance.IsPaused, "A scene that was added on top ended the pause.");
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator LoadingAnotherSceneInsteadOfTheLevelEndsThePause()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        Assert.AreEqual(0f, Time.timeScale);
        var load = SceneManager.LoadSceneAsync(PauseMenu.MenuScene, LoadSceneMode.Single);
        while (!load.isDone) yield return null;
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "The pause lasted over a scene that replaced the level.");
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(AudioListener.pause);
        Assert.IsFalse(PauseMenu.Instance.OverlayVisible);
    }

    [UnityTest]
    public IEnumerator AJumpPressedJustBeforeThePauseIsForgotten()
    {
        yield return StartLevel();
        // The player hangs a hand above the floor, so it lands within the jump buffer after the press.
        level.Player.Teleport(new Vector3(Spawn.x, 1.07f, Spawn.z));
        level.Player.debugJump = true;
        yield return null;
        PauseMenu.Instance.Toggle();
        PauseMenu.Instance.Toggle();
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(level.Player.IsGrounded);
        Assert.That(level.Player.transform.position.y, Is.LessThan(1.2f), "A press from before the pause made the player jump after the resume.");
    }
}
