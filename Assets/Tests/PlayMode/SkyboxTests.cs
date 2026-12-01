using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// The levels and the main menu share one painted day sky, the default procedural sky was replaced.
public class SkyboxTests
{
    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
        // The menu test loads its scene on its own, so a failure in the middle must not leave it loaded.
        var menu = SceneManager.GetSceneByName("MainMenu");
        if (menu.IsValid() && menu.isLoaded)
        {
            var unload = SceneManager.UnloadSceneAsync(menu);
            while (unload != null && !unload.isDone) yield return null;
        }
    }

    IEnumerator CheckSky(string scene)
    {
        yield return bot.Load(scene);
        // The levels load next to the runner scene, and RenderSettings belongs to the active scene only.
        var runner = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(SceneManager.GetSceneByName(scene));
        var sky = RenderSettings.skybox;
        var skyName = sky != null ? sky.name : null;
        var texture = sky != null ? sky.GetTexture("_MainTex") : null;
        SceneManager.SetActiveScene(runner);
        Assert.IsNotNull(sky, scene + " has no sky.");
        Assert.AreEqual("Sky0002_Day", skyName, scene + " does not use the painted day sky.");
        Assert.IsNotNull(texture, "The sky of " + scene + " lost its texture.");
    }

    [UnityTest]
    public IEnumerator LevelOneUsesThePaintedSky() { yield return CheckSky("Level1"); }

    [UnityTest]
    public IEnumerator LevelTwoUsesThePaintedSky() { yield return CheckSky("Level2"); }

    [UnityTest]
    public IEnumerator LevelThreeUsesThePaintedSky() { yield return CheckSky("Level3"); }

    [UnityTest]
    public IEnumerator LevelFourUsesThePaintedSky() { yield return CheckSky("Level4"); }

    [UnityTest]
    public IEnumerator LevelFiveUsesThePaintedSky() { yield return CheckSky("Level5"); }

    [UnityTest]
    public IEnumerator LevelSixUsesThePaintedSky() { yield return CheckSky("Level6"); }

    [UnityTest]
    public IEnumerator LevelSevenUsesThePaintedSky() { yield return CheckSky("Level7"); }

    [UnityTest]
    public IEnumerator LevelEightUsesThePaintedSky() { yield return CheckSky("Level8"); }

    [UnityTest]
    public IEnumerator TheMainMenuDrawsThePaintedSkyBehindItsText()
    {
        // The paper sheet changes the clear of the camera of a scene that it binds to, so it is off while the scene asset is read.
        var backdrop = PaperBackdrop.Instance;
        if (backdrop != null) backdrop.enabled = false;
        // The menu has no player, so it loads on its own and not through LevelBot.
        var load = SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        // The scene just loaded is the last one. A name lookup would find an earlier MainMenu that another test left loaded, such as the pause menu tests do.
        var menu = SceneManager.GetSceneAt(SceneManager.sceneCount - 1);
        Assert.AreEqual("MainMenu", menu.name);
        var runner = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(menu);
        var skyName = RenderSettings.skybox != null ? RenderSettings.skybox.name : null;
        SceneManager.SetActiveScene(runner);
        Camera camera = null;
        foreach (var root in menu.GetRootGameObjects())
        {
            camera = root.GetComponentInChildren<Camera>();
            if (camera != null) break;
        }
        var clearFlags = camera != null ? camera.clearFlags : CameraClearFlags.Nothing;
        var unload = SceneManager.UnloadSceneAsync(menu);
        while (!unload.isDone) yield return null;
        if (backdrop != null) backdrop.enabled = true;
        Assert.AreEqual("Sky0002_Day", skyName, "The menu does not use the painted day sky.");
        Assert.IsNotNull(camera, "The menu scene has no camera.");
        Assert.AreEqual(CameraClearFlags.Skybox, clearFlags, "The menu camera paints a flat color and not the sky.");
    }
}
