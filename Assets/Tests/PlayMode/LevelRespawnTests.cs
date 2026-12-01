using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// A fall into a pit of Level4 or Level5 puts the player back on the checkpoint before that pit and not on an earlier one.
// The respawn point is the last checkpoint that the player touched, so each test walks onto the checkpoint first.
public class LevelRespawnTests
{
    LevelBot bot;

    [SetUp]
    public void SetUp() => bot = new LevelBot();

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        yield return bot.Unload();
    }

    static Checkpoint CheckpointAt(float x)
    {
        Checkpoint best = null;
        foreach (var checkpoint in Object.FindObjectsByType<Checkpoint>(FindObjectsInactive.Exclude))
            if (best == null || Mathf.Abs(checkpoint.SpawnPosition.x - x) < Mathf.Abs(best.SpawnPosition.x - x)) best = checkpoint;
        return best;
    }

    // Stands on a checkpoint, then falls into a pit and checks where the player is put back.
    IEnumerator FallAndCheck(string scene, float checkpointX, Vector3 beforePit, bool flat)
    {
        yield return bot.Load(scene);
        var checkpoint = CheckpointAt(checkpointX);
        Assert.That(Mathf.Abs(checkpoint.SpawnPosition.x - checkpointX), Is.LessThan(2f), "No checkpoint near x " + checkpointX);
        yield return bot.Place(new Vector3(checkpoint.SpawnPosition.x - 1f, checkpoint.SpawnPosition.y + 0.05f, 0f), flat: false);
        yield return bot.Walk(Vector2.right, 3f, () => bot.Position.x >= checkpoint.SpawnPosition.x + 0.3f);
        var respawn = bot.Player.GetComponent<PlayerRespawn>();
        Assert.That(respawn.RespawnPoint.x, Is.EqualTo(checkpoint.SpawnPosition.x).Within(0.01f), "The checkpoint was not taken.");

        yield return bot.Place(beforePit, flat);
        yield return bot.Walk(Vector2.right, 6f, () => bot.Respawns > 0);
        Assert.AreEqual(1, bot.Respawns, "The player did not fall into the pit.");
        Assert.That(bot.Position.x, Is.EqualTo(checkpoint.SpawnPosition.x).Within(0.1f), "The player was put back on another checkpoint.");
        Assert.That(bot.Position.y, Is.EqualTo(checkpoint.SpawnPosition.y).Within(0.1f));
    }

    [UnityTest]
    public IEnumerator LevelFourFerryAPitPutsThePlayerBackOnItsCheckpoint() => FallAndCheck("Level4", 8.5f, new Vector3(11.5f, 1.05f, 0f), flat: false);

    [UnityTest]
    public IEnumerator LevelFourTowerPitPutsThePlayerBackOnItsCheckpoint() => FallAndCheck("Level4", 26.5f, new Vector3(31.5f, 1.05f, 0f), flat: false);

    [UnityTest]
    public IEnumerator LevelFiveFirstPitPutsThePlayerBackOnItsCheckpoint() => FallAndCheck("Level5", 31.5f, new Vector3(36.0f, 1.05f, 0f), flat: false);

    [UnityTest]
    public IEnumerator LevelFiveSecondPitPutsThePlayerBackOnItsCheckpoint() => FallAndCheck("Level5", 46.5f, new Vector3(47.0f, 1.05f, 0f), flat: true);
}
