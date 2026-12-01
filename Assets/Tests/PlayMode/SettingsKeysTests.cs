using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

// The settings screen shares Esc, Enter and S with the title screen and the pause menu, so these tests press the real keys.
public class SettingsKeysTests
{
    static readonly Vector3 Spawn = new Vector3(1.5f, 1.02f, 0.5f);

    GameObject menuObject;
    TestLevel level;
    Keyboard keyboard;
    readonly System.Collections.Generic.List<MainMenu> switchedOff = new System.Collections.Generic.List<MainMenu>();

    [SetUp]
    public void SetUp()
    {
        GameSettings.Store = new MemorySettingsStore();
        keyboard = InputSystem.AddDevice<Keyboard>();
        // An earlier test class may have loaded the real menu scene, and its title would also answer the S of these tests.
        foreach (var stray in Object.FindObjectsByType<MainMenu>(FindObjectsInactive.Exclude))
        {
            if (!stray.enabled) continue;
            stray.enabled = false;
            switchedOff.Add(stray);
        }
    }

    [TearDown]
    public void TearDown()
    {
        if (SettingsMenu.Instance != null) SettingsMenu.Instance.Close();
        if (PauseMenu.Instance != null && PauseMenu.Instance.IsPaused) PauseMenu.Instance.Toggle();
        if (menuObject != null) Object.DestroyImmediate(menuObject);
        if (level != null) level.Destroy();
        level = null;
        foreach (var stray in switchedOff)
            if (stray != null) stray.enabled = true;
        switchedOff.Clear();
        InputSystem.RemoveDevice(keyboard);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        GameSettings.Store = null;
    }

    // Presses a key through the virtual keyboard and lets two frames pass, so a menu sees it as pressed this frame once.
    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    MainMenu MakeMenu()
    {
        menuObject = new GameObject("MainMenu");
        menuObject.SetActive(false);
        var menu = menuObject.AddComponent<MainMenu>();
        menu.MenuBuildIndex = 0;
        menuObject.SetActive(true);
        return menu;
    }

    [UnityTest]
    public IEnumerator SOnTheTitleOpensTheSettingsAndEscapeClosesThemWithoutLeavingTheTitle()
    {
        var menu = MakeMenu();
        yield return null;
        yield return Press(Key.S);
        Assert.IsTrue(SettingsMenu.IsOpen, "S on the title did not open the settings.");
        Assert.AreEqual(SettingsMenu.Row.MusicVolume, SettingsMenu.Instance.Selected, "The S that opened the screen also moved the marker.");
        yield return Press(Key.Escape);
        Assert.IsFalse(SettingsMenu.IsOpen, "Escape did not close the settings.");
        Assert.IsFalse(menu.IsLevelSelectOpen);
        Assert.IsFalse(menu.IsControlsOpen);
    }

    [UnityTest]
    public IEnumerator EnterOnTheBackRowClosesTheSettingsAndDoesNotOpenTheLevelList()
    {
        var menu = MakeMenu();
        yield return null;
        yield return Press(Key.S);
        yield return Press(Key.UpArrow);
        Assert.AreEqual(SettingsMenu.Row.Back, SettingsMenu.Instance.Selected, "Up from the first row did not wrap to Back.");
        yield return Press(Key.Enter);
        Assert.IsFalse(SettingsMenu.IsOpen, "Enter on the Back row did not close the settings.");
        Assert.IsFalse(menu.IsLevelSelectOpen, "The Enter that closed the settings also opened the level list.");
    }

    [UnityTest]
    public IEnumerator SDoesNotOpenTheSettingsWhileALevelRunsButDoesFromThePauseMenu()
    {
        level = new TestLevel();
        level.Floor(0, 5);
        level.Start(Spawn);
        yield return level.WaitForGround();
        yield return Press(Key.S);
        Assert.IsFalse(SettingsMenu.IsOpen, "S opened the settings while the level was running.");
        PauseMenu.Instance.Toggle();
        Assert.IsTrue(PauseMenu.Instance.IsPaused);
        yield return Press(Key.S);
        Assert.IsTrue(SettingsMenu.IsOpen, "S in the pause menu did not open the settings.");
        yield return Press(Key.Escape);
        Assert.IsFalse(SettingsMenu.IsOpen);
        Assert.IsTrue(PauseMenu.Instance.IsPaused, "The Escape that closed the settings also resumed the level.");
        yield return Press(Key.Escape);
        Assert.IsFalse(PauseMenu.Instance.IsPaused, "A second Escape did not resume the level.");
    }
}
