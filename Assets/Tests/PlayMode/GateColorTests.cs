using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// The solid gate of the flat view has to stand out against the painted sky and the sea, which are light and mid blue.
// The darkest part of the picture that a 2D camera shows behind a gate is the sea below the floor, with a relative luminance of about 0.235.
// The sky texture has a few darker spots (down to 0.19) that the camera rarely frames. A gate with a relative luminance of 0.045 or less keeps
// at least 3 to 1 against 0.235, because (0.235 + 0.05) / (0.045 + 0.05) is 3.0. The shipped color has a luminance of 0.0435.
// The earlier light blue (0.35, 0.65, 1) had a luminance of about 0.37, which gives about 1.0 to 1.3 to 1 against the sky behind most gates.
public class GateColorTests
{
    const float MaxLuminance = 0.045f;

    static readonly string[] Scenes = { "Level2", "Level3", "Level4", "Level5", "Level6", "Level7", "Level8" };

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
                    var color = renderer.sharedMaterial.GetColor("_BaseColor");
                    float luminance = Luminance(color);
                    Assert.LessOrEqual(luminance, MaxLuminance, $"{scene} {gate.name} is too light to see against the sky, its luminance is {luminance:0.000}.");
                    // The upper limit alone would also pass black, so the gate has to stay blue.
                    Assert.Greater(color.b, color.r * 3f, $"{scene} {gate.name} is no longer blue.");
                    Assert.Greater(color.b, color.g * 2f, $"{scene} {gate.name} is no longer blue.");
                }
                checkedGates++;
            }
            yield return bot.Unload();
        }
        Assert.GreaterOrEqual(checkedGates, 4, "Too few Gate2D were found in the levels to check.");
    }
}
