using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The solid gate of the flat view has to stand out against the painted sky, which is light blue.
// The darkest part of the sky that a 2D camera sees has a relative luminance of about 0.32, so a gate with a relative luminance of 0.08 or less
// keeps at least 3 to 1 against it (0.37 / 0.13). The earlier light blue (0.35, 0.65, 1) had a luminance of about 0.40 and reached only about 1.4 to 1.
public class GateColorTests
{
    const float MaxLuminance = 0.08f;

    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    static float Luminance(Color color)
    {
        var linear = color.linear;
        return 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
    }

    [UnityTest]
    public IEnumerator EveryGate2DIsDarkEnoughToStandOutAgainstTheSky()
    {
        yield return bot.Load("Level5");
        int checkedGates = 0;
        foreach (var gate in Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude))
        {
            if (!gate.name.StartsWith("Gate2D")) continue;
            var renderer = gate.GetComponentInChildren<MeshRenderer>();
            Assert.IsNotNull(renderer, gate.name + " has no renderer.");
            float luminance = Luminance(renderer.sharedMaterial.GetColor("_BaseColor"));
            Assert.LessOrEqual(luminance, MaxLuminance, $"{gate.name} is too light to see against the sky, its luminance is {luminance:0.00}.");
            checkedGates++;
        }
        Assert.Greater(checkedGates, 0, "Level5 has no Gate2D to check.");
    }
}
