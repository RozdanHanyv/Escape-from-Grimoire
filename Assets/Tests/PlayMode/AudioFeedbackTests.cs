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
    GameObject checkpointObject;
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
        if (checkpointObject != null) Object.DestroyImmediate(checkpointObject);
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
        int deaths = AudioFeedback.Instance.CountOf(AudioCue.Death);
        respawn.Respawn();
        // The fall makes the hit of the death first and then the sound of the new start.
        Assert.AreEqual(before + 2, AudioFeedback.Instance.PlayCount, "The respawn did not play the death and the respawn sound.");
        Assert.AreEqual(deaths + 1, AudioFeedback.Instance.CountOf(AudioCue.Death), "The respawn played no death sound.");
        Assert.AreEqual(AudioCue.Respawn, AudioFeedback.Instance.LastCue);
    }

    // A new checkpoint plays its own sound once. Walking back onto the checkpoint that is already the respawn point plays nothing.
    [UnityTest]
    public IEnumerator ANewCheckpointPlaysItsSoundOnceAndTheSameOneAgainPlaysNothing()
    {
        yield return StartLevel();
        var respawn = level.Player.gameObject.AddComponent<PlayerRespawn>();
        checkpointObject = new GameObject("TestCheckpoint", typeof(BoxCollider));
        checkpointObject.transform.position = new Vector3(10f, 1f, 0.5f);
        var checkpoint = checkpointObject.AddComponent<Checkpoint>();
        int before = AudioFeedback.Instance.CountOf(AudioCue.Checkpoint);
        checkpoint.Touch(respawn);
        Assert.AreEqual(before + 1, AudioFeedback.Instance.CountOf(AudioCue.Checkpoint), "A new checkpoint played no sound.");
        Assert.AreEqual(AudioCue.Checkpoint, AudioFeedback.Instance.LastCue);
        checkpoint.Touch(respawn);
        Assert.AreEqual(before + 1, AudioFeedback.Instance.CountOf(AudioCue.Checkpoint), "The same checkpoint played its sound again.");
        Assert.AreEqual(checkpoint.SpawnPosition, respawn.RespawnPoint);
    }

    [UnityTest]
    public IEnumerator AJumpPlaysTheJumpSoundOnceAndTheLandingPlaysTheLandSound()
    {
        yield return StartLevel();
        int jumps = AudioFeedback.Instance.CountOf(AudioCue.Jump);
        int lands = AudioFeedback.Instance.CountOf(AudioCue.Land);
        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(jumps + 1, AudioFeedback.Instance.CountOf(AudioCue.Jump), "The jump played no sound, or more than one.");
        Assert.AreEqual(lands, AudioFeedback.Instance.CountOf(AudioCue.Land), "The land sound played while the player was still in the air.");
        yield return new WaitForSeconds(0.2f);
        yield return level.WaitForGround();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(lands + 1, AudioFeedback.Instance.CountOf(AudioCue.Land), "The landing after the jump played no sound, or more than one.");
        Assert.AreEqual(jumps + 1, AudioFeedback.Instance.CountOf(AudioCue.Jump));
    }

    [UnityTest]
    public IEnumerator AStartJustAboveTheFloorPlaysNoLandSound()
    {
        int lands = AudioFeedback.Instance.CountOf(AudioCue.Land);
        yield return StartLevel();
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(lands, AudioFeedback.Instance.CountOf(AudioCue.Land), "A start just above the floor played the land sound.");
    }

    [UnityTest]
    public IEnumerator WalkingPlaysAFootstepEveryStepLengthAndStandingPlaysNone()
    {
        level.Floor(0, 40);
        level.Start(Spawn);
        yield return level.WaitForGround();
        int steps = AudioFeedback.Instance.CountOf(AudioCue.Footstep);
        yield return new WaitForSeconds(0.5f);
        Assert.AreEqual(steps, AudioFeedback.Instance.CountOf(AudioCue.Footstep), "Standing still played a footstep.");
        level.Player.debugMove = Vector2.right;
        yield return new WaitForSeconds(1.5f);
        level.Player.debugMove = Vector2.zero;
        // The speed is 5 blocks a second and the step is 1.6 blocks, so 1.5 seconds with the start up make about 4 steps.
        int walked = AudioFeedback.Instance.CountOf(AudioCue.Footstep) - steps;
        Assert.That(walked, Is.InRange(3, 5), "The number of footsteps does not fit the distance that the player walked.");
    }

    [UnityTest]
    public IEnumerator PressingIntoAWallPlaysNoFootsteps()
    {
        // A wall of two blocks that the player cannot climb, 2 blocks to the right of the start.
        level.Floor(0, 10);
        level.Column(4, 1, 3);
        level.Start(Spawn);
        yield return level.WaitForGround();
        level.Player.debugMove = Vector2.right;
        yield return new WaitForSeconds(0.6f);
        int steps = AudioFeedback.Instance.CountOf(AudioCue.Footstep);
        Assert.Less(level.Player.transform.position.x, 4.1f, "The player went through the wall, so the test does not press into it.");
        yield return new WaitForSeconds(1f);
        level.Player.debugMove = Vector2.zero;
        Assert.AreEqual(steps, AudioFeedback.Instance.CountOf(AudioCue.Footstep), "Pressing into a wall played footsteps while the player did not move.");
    }

    [UnityTest]
    public IEnumerator NoFootstepSoundPlaysInTheAirEvenAfterAWalkAtSpeed()
    {
        level.Floor(0, 40);
        level.Start(Spawn);
        yield return level.WaitForGround();
        level.Player.debugMove = Vector2.right;
        yield return new WaitForSeconds(0.5f);
        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(level.Player.IsGrounded, "The player did not leave the ground.");
        int steps = AudioFeedback.Instance.CountOf(AudioCue.Footstep);
        // The flight takes about 0.67 seconds, and 0.45 seconds at 5 blocks a second cover more than one step length.
        yield return new WaitForSeconds(0.45f);
        level.Player.debugMove = Vector2.zero;
        Assert.AreEqual(steps, AudioFeedback.Instance.CountOf(AudioCue.Footstep), "A footstep played while the player was in the air.");
    }

    [UnityTest]
    public IEnumerator ARespawnAfterALongFallPlaysNoLandSound()
    {
        yield return StartLevel();
        var respawn = level.Player.gameObject.AddComponent<PlayerRespawn>();
        level.Player.Teleport(new Vector3(2.5f, 9f, 0.5f));
        yield return new WaitForSeconds(0.4f);
        Assert.IsFalse(level.Player.IsGrounded, "The player landed before the respawn, so the fall was too short for the test.");
        respawn.Respawn();
        int lands = AudioFeedback.Instance.CountOf(AudioCue.Land);
        yield return new WaitForSeconds(0.3f);
        Assert.AreEqual(lands, AudioFeedback.Instance.CountOf(AudioCue.Land), "The respawn played a land sound.");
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
