using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class AudioFeedbackTests
{
    static readonly Vector3 Spawn = new Vector3(1.5f, 1.02f, 0.5f);

    TestLevel level;
    GameObject progressObject;
    GameObject pageObject;
    System.Func<DimensionMode, bool> refuse;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        // The validator list is static, so a leftover entry would refuse every switch in the next test.
        if (refuse != null) DimensionManager.Validators.Remove(refuse);
        if (progressObject != null) Object.DestroyImmediate(progressObject);
        if (pageObject != null) Object.DestroyImmediate(pageObject);
        level.Destroy();
        Time.timeScale = 1f;
    }

    IEnumerator StartLevel()
    {
        level.Floor(0, 5);
        level.Start(Spawn);
        yield return level.WaitForGround();
    }

    [Test]
    public void TheFeedbackInstallsItselfWhenPlayStarts()
    {
        Assert.IsNotNull(AudioFeedback.Instance, "No AudioFeedback exists after the scene loaded.");
    }

    [Test]
    public void EveryCueHasAClipInResources()
    {
        foreach (AudioCue cue in System.Enum.GetValues(typeof(AudioCue)))
            Assert.IsTrue(AudioFeedback.Instance.HasClip(cue), $"The clip of {cue} was not found in Resources/Audio.");
    }

    [UnityTest]
    public IEnumerator ASwitchPlaysTheSoundOfTheNewView()
    {
        yield return StartLevel();
        // LastCue survives from earlier tests, so each check also needs a new play.
        int before = AudioFeedback.Instance.PlayCount;
        Assert.IsTrue(level.Manager.Toggle());
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "The switch to 2D played no sound.");
        Assert.AreEqual(AudioCue.SwitchTo2D, AudioFeedback.Instance.LastCue);
        yield return TestLevel.WaitForTransition();
        Assert.IsTrue(level.Manager.Toggle());
        Assert.AreEqual(before + 2, AudioFeedback.Instance.PlayCount, "The switch back to 3D played no sound.");
        Assert.AreEqual(AudioCue.SwitchTo3D, AudioFeedback.Instance.LastCue);
    }

    [UnityTest]
    public IEnumerator ARefusedSwitchPlaysTheRefusedSoundAndNotTheSwitchSound()
    {
        yield return StartLevel();
        refuse = _ => false;
        DimensionManager.Validators.Add(refuse);
        int before = AudioFeedback.Instance.PlayCount;
        Assert.IsFalse(level.Manager.Toggle());
        Assert.AreEqual(AudioCue.SwitchRefused, AudioFeedback.Instance.LastCue);
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "A refused switch played more than one sound.");
    }

    [UnityTest]
    public IEnumerator ARespawnPlaysItsSound()
    {
        yield return StartLevel();
        // The test player is built without the respawn component, so add it like the prefab has it.
        var respawn = level.Player.gameObject.AddComponent<PlayerRespawn>();
        int before = AudioFeedback.Instance.PlayCount;
        respawn.Respawn();
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "The respawn played no sound.");
        Assert.AreEqual(AudioCue.Respawn, AudioFeedback.Instance.LastCue);
    }

    [UnityTest]
    public IEnumerator OnlyARisingPageCountPlaysThePageSound()
    {
        yield return StartLevel();
        // Read the count before the level progress exists, because its Start announces 0 of 0 pages on the next frame.
        int before = AudioFeedback.Instance.PlayCount;
        progressObject = new GameObject("LevelProgress");
        var progress = progressObject.AddComponent<LevelProgress>();
        yield return null;
        Assert.AreEqual(before, AudioFeedback.Instance.PlayCount, "The first announcement of the page count played a sound.");
        progress.Collect();
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "A collected page played no sound.");
        Assert.AreEqual(AudioCue.PageCollected, AudioFeedback.Instance.LastCue);
    }

    [UnityTest]
    public IEnumerator ASecondLevelStartsCountingPagesFromZeroAgain()
    {
        yield return StartLevel();
        progressObject = new GameObject("LevelProgress");
        progressObject.AddComponent<LevelProgress>().Collect();
        yield return null;
        // A restart loads the level again, so a new LevelProgress announces 0 and its first page must be heard.
        Object.DestroyImmediate(progressObject);
        progressObject = new GameObject("LevelProgress");
        var second = progressObject.AddComponent<LevelProgress>();
        yield return null;
        int before = AudioFeedback.Instance.PlayCount;
        second.Collect();
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "The first page of the second level was silent.");
    }

    [UnityTest]
    public IEnumerator FinishingTheLevelPlaysItsSound()
    {
        yield return StartLevel();
        progressObject = new GameObject("LevelProgress");
        var progress = progressObject.AddComponent<LevelProgress>();
        yield return null;
        int before = AudioFeedback.Instance.PlayCount;
        progress.TryComplete(requireAllPages: true);
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount, "Finishing the level played no sound.");
        Assert.AreEqual(AudioCue.LevelComplete, AudioFeedback.Instance.LastCue, "With no page to collect the exit should finish the level.");
    }

    [UnityTest]
    public IEnumerator AnExitThatStillNeedsPagesPlaysTheRefusedSound()
    {
        yield return StartLevel();
        // A page in the scene before LevelProgress starts is counted, so the exit has to refuse.
        pageObject = new GameObject("Page");
        pageObject.AddComponent<BoxCollider>().isTrigger = true;
        pageObject.AddComponent<PagePickup>();
        progressObject = new GameObject("LevelProgress");
        var progress = progressObject.AddComponent<LevelProgress>();
        yield return null;
        int before = AudioFeedback.Instance.PlayCount;
        progress.TryComplete(requireAllPages: true);
        Assert.AreEqual(AudioCue.ExitRefused, AudioFeedback.Instance.LastCue);
        Assert.AreEqual(before + 1, AudioFeedback.Instance.PlayCount);
    }
}
