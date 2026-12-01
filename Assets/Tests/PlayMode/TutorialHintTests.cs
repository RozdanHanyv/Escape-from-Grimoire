using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class TutorialHintTests
{
    // The player stands on the floor, whose top is at y = 1.
    const float FloorTop = 1f;
    static readonly Vector3 Spawn = new Vector3(2.5f, FloorTop + 0.02f, 0.5f);

    TestLevel level;
    GameObject hudObject, hintObject;
    LevelHud hud;

    [SetUp]
    public void SetUp() => level = new TestLevel();

    [TearDown]
    public void TearDown()
    {
        if (hintObject != null) Object.DestroyImmediate(hintObject);
        if (hudObject != null) Object.DestroyImmediate(hudObject);
        level.Destroy();
    }

    // A volume on the Default layer around x from 0 to 5 that reaches every lane, like the hints of Level1.
    TutorialHint AddVolumeHint(string text, TutorialHint.HideWhen hide, TutorialHint.ViewFilter view = TutorialHint.ViewFilter.Any)
    {
        hintObject = new GameObject("Hint") { layer = 0 };
        hintObject.transform.position = new Vector3(2.5f, 2f, 0.5f);
        hintObject.AddComponent<BoxCollider>().size = new Vector3(5f, 4f, 20f);
        var hint = hintObject.AddComponent<TutorialHint>();
        hint.Setup(text, "Pad " + text, TutorialHint.ShowWhen.PlayerInside, hide, view);
        return hint;
    }

    IEnumerator StartLevel()
    {
        level.Floor(0, 9);
        level.Start(Spawn);
        hudObject = new GameObject("Hud");
        hud = hudObject.AddComponent<LevelHud>();
        yield return level.WaitForGround();
        yield return null;
    }

    [UnityTest]
    public IEnumerator AHintShowsInsideItsVolumeAndGoesForGoodAfterTheJumpItAsksFor()
    {
        var hint = AddVolumeHint("Space: jump", TutorialHint.HideWhen.PlayerJumps);
        yield return StartLevel();

        Assert.IsTrue(hint.IsShowing, "The hint did not show while the player stands in its volume.");
        Assert.AreEqual("Space: jump", hud.TutorialText);

        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(hint.IsDone, "The jump did not finish the hint.");
        Assert.AreEqual(string.Empty, hud.TutorialText);

        // The player lands in the same volume, and a done hint stays hidden.
        yield return level.WaitForGround();
        yield return new WaitForSeconds(0.2f);
        Assert.IsFalse(hint.IsShowing);
        Assert.AreEqual(string.Empty, hud.TutorialText);
    }

    [UnityTest]
    public IEnumerator AHintThatAsksForTheSwitchShowsOnlyInTheViewBeforeIt()
    {
        var hint = AddVolumeHint("Tab: back to 3D", TutorialHint.HideWhen.PlayerSwitches, TutorialHint.ViewFilter.Only2D);
        yield return StartLevel();
        Assert.IsFalse(hint.IsShowing, "A hint for 2D showed in 3D.");

        Assert.IsTrue(level.Manager.Toggle());
        yield return TestLevel.WaitForTransition();
        yield return null;
        Assert.IsTrue(hint.IsShowing, "The hint did not show in 2D.");
        Assert.IsFalse(hint.IsDone, "Entering the view of the hint must not count as doing what it asks.");

        Assert.IsTrue(level.Manager.Toggle());
        yield return null;
        Assert.IsTrue(hint.IsDone, "The switch back did not finish the hint.");
        Assert.AreEqual(string.Empty, hud.TutorialText);
    }

    [UnityTest]
    public IEnumerator AHintThatWaitsForTheExitGoesWhenThePlayerWalksOut()
    {
        var hint = AddVolumeHint("Esc: pause", TutorialHint.HideWhen.PlayerLeaves);
        yield return StartLevel();
        Assert.IsTrue(hint.IsShowing);

        level.Player.debugMove = Vector2.right;
        float until = Time.time + 3f;
        while (level.Player.transform.position.x < 6f && Time.time < until) yield return null;
        level.Player.debugMove = Vector2.zero;
        yield return null;

        Assert.IsTrue(hint.IsDone, "Leaving the volume did not finish the hint.");
        Assert.AreEqual(string.Empty, hud.TutorialText);
    }

    // A player who jumps at once must still get time to read the hint, so it stays up for its shortest time.
    [UnityTest]
    public IEnumerator ADoneHintStaysUpForItsShortestTime()
    {
        var hint = AddVolumeHint("Space: jump", TutorialHint.HideWhen.PlayerJumps);
        hint.Setup("Space: jump", null, TutorialHint.ShowWhen.PlayerInside, TutorialHint.HideWhen.PlayerJumps, shortestSeconds: 1f);
        yield return StartLevel();
        Assert.IsTrue(hint.IsShowing);

        level.Player.debugJump = true;
        yield return new WaitForSeconds(0.3f);
        Assert.IsTrue(hint.IsDone, "The jump did not finish the hint.");
        Assert.IsTrue(hint.IsShowing, "The hint went before its shortest time.");
        Assert.AreEqual("Space: jump", hud.TutorialText);

        yield return new WaitForSeconds(1f);
        Assert.IsFalse(hint.IsShowing, "The hint stayed after its shortest time.");
        Assert.AreEqual(string.Empty, hud.TutorialText);
    }

    [UnityTest]
    public IEnumerator TheHudListsTheControlsWithTheSwitchKey()
    {
        yield return StartLevel();
        StringAssert.Contains("Switch 2D / 3D", hud.ControlsText);
        StringAssert.Contains("[Tab]", hud.ControlsText);
        StringAssert.Contains("[Space]", hud.ControlsText);
        StringAssert.Contains("[Esc]", hud.ControlsText);
    }

    [UnityTest]
    public IEnumerator ARefusedSwitchShowsItsHintForAFewSeconds()
    {
        hintObject = new GameObject("RefusedHint");
        var hint = hintObject.AddComponent<TutorialHint>();
        hint.Setup("Step out of the block first", null, TutorialHint.ShowWhen.SwitchRefused, TutorialHint.HideWhen.AfterSeconds, showSeconds: 0.5f);

        // A block three lanes in front lines up with the player in 2D, so the switch is refused.
        level.Block(2, 1, -3);
        yield return StartLevel();
        Assert.IsFalse(hint.IsShowing);

        Assert.IsFalse(level.Manager.Toggle(), "The switch was not refused.");
        yield return null;
        Assert.IsTrue(hint.IsShowing);
        Assert.AreEqual("Step out of the block first", hud.TutorialText, "A hint without a gamepad text shows the keyboard text.");

        yield return new WaitForSeconds(0.7f);
        Assert.IsTrue(hint.IsDone);
        Assert.AreEqual(string.Empty, hud.TutorialText);
    }
}
