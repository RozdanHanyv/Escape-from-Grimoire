using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The solid gate of the flat view has to stand out against the painted sky and the sea, which are light and mid blue.
// The darkest background that a 2D camera shows around a gate (the sea below the horizon and the top edge of the sky) has a relative luminance
// of about 0.26. A gate with a relative luminance of 0.05 or less keeps at least 3 to 1 against it, because (0.26 + 0.05) / (0.05 + 0.05) is 3.1.
// The earlier light blue (0.35, 0.65, 1) had a luminance of about 0.37, which is only 1.0 to 1.3 to 1 against the sky that is behind most gates.
public class GateColorTests
{
    const float MaxLuminance = 0.05f;

    static readonly string[] Scenes = { "Level2", "Level3", "Level4", "Level5" };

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

    // Every scene is loaded, because a scene could override the material of one gate and the shared prefab test would not see it.
    [UnityTest]
    public IEnumerator EveryGate2DOfTheLevelsIsDarkEnoughToStandOutAgainstTheSky()
    {
        int checkedGates = 0;
        foreach (var scene in Scenes)
        {
            yield return bot.Load(scene);
            foreach (var gate in Object.FindObjectsByType<DimensionGate>(FindObjectsInactive.Exclude))
            {
                if (!gate.name.StartsWith("Gate2D")) continue;
                foreach (var renderer in gate.GetComponentsInChildren<MeshRenderer>())
                {
                    float luminance = Luminance(renderer.sharedMaterial.GetColor("_BaseColor"));
                    Assert.LessOrEqual(luminance, MaxLuminance, $"{scene} {gate.name} is too light to see against the sky, its luminance is {luminance:0.000}.");
                }
                checkedGates++;
            }
            yield return bot.Unload();
        }
        Assert.GreaterOrEqual(checkedGates, 4, "Too few Gate2D were found in the levels to check.");
    }
}
