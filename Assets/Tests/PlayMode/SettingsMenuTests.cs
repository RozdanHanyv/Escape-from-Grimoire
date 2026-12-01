using NUnit.Framework;
using UnityEngine;

public class SettingsMenuTests
{
    SettingsMenu menu;
    ISettingsStore previousStore;

    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
        menu = SettingsMenu.Instance;
        Assert.IsNotNull(menu, "No SettingsMenu exists after the scene loaded.");
    }

    [TearDown]
    public void TearDown()
    {
        if (menu != null) menu.Close();
        GameSettings.Store = previousStore;
    }

    [Test]
    public void TheScreenInstallsItselfAndIsClosedAtFirst()
    {
        Assert.IsFalse(SettingsMenu.IsOpen);
        Assert.AreEqual(1, Object.FindObjectsByType<SettingsMenu>(FindObjectsInactive.Include).Length);
    }

    [Test]
    public void OpeningShowsTheFiveRowsAndMarksTheFirstOne()
    {
        menu.Open();
        Assert.IsTrue(SettingsMenu.IsOpen);
        var rows = menu.RowTexts;
        Assert.AreEqual(5, rows.Count);
        Assert.AreEqual("> Music volume   100%", rows[0]);
        Assert.AreEqual("  Effects volume   100%", rows[1]);
        Assert.AreEqual("  Camera shake   On", rows[3]);
        Assert.AreEqual("  Back", rows[4]);
    }

    [Test]
    public void TheMarkerMovesAndWrapsAtBothEnds()
    {
        menu.Open();
        menu.Move(-1);
        Assert.AreEqual(SettingsMenu.Row.Back, menu.Selected);
        menu.Move(1);
        Assert.AreEqual(SettingsMenu.Row.MusicVolume, menu.Selected);
        menu.Move(1);
        Assert.AreEqual(SettingsMenu.Row.EffectsVolume, menu.Selected);
    }

    [Test]
    public void LeftAndRightChangeAVolumeInStepsOfTenPercent()
    {
        menu.Open();
        menu.Adjust(-1);
        menu.Adjust(-1);
        Assert.AreEqual(0.8f, GameSettings.MusicVolume, 0.0001f);
        StringAssert.Contains("80%", menu.RowTexts[0]);
        menu.Adjust(1);
        Assert.AreEqual(0.9f, GameSettings.MusicVolume, 0.0001f);
        menu.Move(1);
        menu.Adjust(-1);
        Assert.AreEqual(0.9f, GameSettings.EffectsVolume, 0.0001f);
        Assert.AreEqual(0.9f, GameSettings.MusicVolume, 0.0001f, "A change of the effects volume moved the music volume.");
    }

    [Test]
    public void AVolumeStopsAtZeroAndAtOneHundredPercent()
    {
        menu.Open();
        for (int i = 0; i < 15; i++) menu.Adjust(-1);
        Assert.AreEqual(0f, GameSettings.MusicVolume, 0.0001f);
        for (int i = 0; i < 15; i++) menu.Adjust(1);
        Assert.AreEqual(1f, GameSettings.MusicVolume, 0.0001f);
    }

    [Test]
    public void EnterFlipsASwitchAndLeftOrRightFlipsItToo()
    {
        menu.Open();
        menu.Move(3);
        Assert.AreEqual(SettingsMenu.Row.CameraShake, menu.Selected);
        menu.Activate();
        Assert.IsFalse(GameSettings.CameraShake);
        StringAssert.Contains("Off", menu.RowTexts[3]);
        menu.Adjust(-1);
        Assert.IsTrue(GameSettings.CameraShake);
    }

    [Test]
    public void EnterOnAVolumeRowChangesNothing()
    {
        menu.Open();
        menu.Activate();
        Assert.AreEqual(1f, GameSettings.MusicVolume, 0.0001f);
        Assert.IsTrue(SettingsMenu.IsOpen);
    }

    [Test]
    public void EnterOnTheBackRowClosesTheScreenAndRemembersTheFrame()
    {
        menu.Open();
        menu.Move(-1);
        menu.Activate();
        Assert.IsFalse(SettingsMenu.IsOpen);
        Assert.IsTrue(SettingsMenu.ClosedThisFrame, "The menu below must skip its input in the frame in which the screen closed.");
    }

    [Test]
    public void OpeningAgainStartsOnTheFirstRow()
    {
        menu.Open();
        menu.Move(2);
        menu.Close();
        menu.Open();
        Assert.AreEqual(SettingsMenu.Row.MusicVolume, menu.Selected);
    }
}
