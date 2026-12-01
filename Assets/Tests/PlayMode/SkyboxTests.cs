using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The three levels share one painted day sky, the default procedural sky was replaced.
public class SkyboxTests
{
    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    IEnumerator CheckSky(string scene)
    {
        yield return bot.Load(scene);
        var sky = RenderSettings.skybox;
        Assert.IsNotNull(sky, scene + " has no sky.");
        Assert.AreEqual("Sky0002_Day", sky.name, scene + " does not use the painted day sky.");
        Assert.IsNotNull(sky.GetTexture("_MainTex"), "The sky of " + scene + " lost its texture.");
    }

    [UnityTest]
    public IEnumerator LevelOneUsesThePaintedSky() { yield return CheckSky("Level1"); }

    [UnityTest]
    public IEnumerator LevelTwoUsesThePaintedSky() { yield return CheckSky("Level2"); }

    [UnityTest]
    public IEnumerator LevelThreeUsesThePaintedSky() { yield return CheckSky("Level3"); }
}
