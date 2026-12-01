using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MusicPlayerTests
{
    [Test]
    public void TheMusicInstallsItselfAndStartsTheTrackWhenPlayStarts()
    {
        Assert.IsNotNull(MusicPlayer.Instance, "No MusicPlayer exists after the scene loaded.");
        Assert.IsTrue(MusicPlayer.Instance.Started, "The track was not found in Resources/Music, so nothing plays.");
    }

    [Test]
    public void TheTrackLoopsOnOneAudioSource()
    {
        Assert.IsTrue(MusicPlayer.Instance.Loops, "The track does not loop.");
        Assert.AreEqual(1, MusicPlayer.Instance.GetComponents<AudioSource>().Length);
    }

    [Test]
    public void TheMusicIsQuieterThanTheSoundEffects()
    {
        // The effects play at 0.6, and the track is loud (its mean level is about -11 dB), so a higher value would cover them.
        Assert.That(MusicPlayer.Instance.TargetVolume, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.4f));
    }

    [UnityTest]
    public IEnumerator ALoadedSceneKeepsTheSameInstanceInsteadOfStartingAnotherTrack()
    {
        var first = MusicPlayer.Instance;
        var load = SceneManager.LoadSceneAsync("Level1", LoadSceneMode.Additive);
        while (!load.isDone) yield return null;
        yield return null;
        var scene = SceneManager.GetSceneByName("Level1");
        Assert.AreSame(first, MusicPlayer.Instance);
        Assert.AreEqual(1, Object.FindObjectsByType<MusicPlayer>(FindObjectsInactive.Include).Length, "A second music player was created.");
        var unload = SceneManager.UnloadSceneAsync(scene);
        while (unload != null && !unload.isDone) yield return null;
    }
}
