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
    public void SetUp() => level = new TestLevel();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        // A failed test could leave the pause on, which would stop the clock of every later test.
        if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused) PauseMenu.Instance.Toggle();
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        level.Destroy();
        Time.timeScale = 1f;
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

    [UnityTest]
    public IEnumerator ToggleStopsTheClockAndShowsTheMenuAndTogglingAgainResumes()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        Assert.IsTrue(PauseMenu.Instance.IsPaused);
        Assert.IsTrue(PauseMenu.Instance.OverlayVisible, "The menu is not on screen while paused.");
        Assert.AreEqual(0f, Time.timeScale);

        PauseMenu.Instance.Toggle();
        Assert.IsFalse(PauseMenu.Instance.IsPaused);
        Assert.IsFalse(PauseMenu.Instance.OverlayVisible);
        Assert.AreEqual(1f, Time.timeScale);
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
    public IEnumerator LoadingAnotherSceneEndsThePause()
    {
        yield return StartLevel();
        PauseMenu.Instance.Toggle();
        Assert.AreEqual(0f, Time.timeScale);
        var load = SceneManager.LoadSceneAsync("LevelTest", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        extraScene = SceneManager.GetSceneByName("LevelTest");
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "The pause lasted over a scene load.");
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(PauseMenu.Instance.OverlayVisible);
    }
}
