using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MusicPlayerTests
{
    // The volume and the saved settings of the machine must not change these checks.
    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    ISettingsStore previousStore;

    [TearDown]
    public void TearDown() => GameSettings.Store = previousStore;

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
    public void TheMusicVolumeIsLow()
    {
        // The track is loud (its mean level is set to about -11 LUFS), so a high volume would cover the sound effects.
        Assert.That(MusicPlayer.Instance.TargetVolume, Is.GreaterThan(0f).And.LessThanOrEqualTo(0.4f));
    }

    [Test]
    public void TheFadeInRisesInAStraightLineAndEndsAtTheTargetVolume()
    {
        Assert.AreEqual(0f, MusicPlayer.FadedVolume(0.3f, 1.5f, 0f), 0.0001f);
        Assert.AreEqual(0.15f, MusicPlayer.FadedVolume(0.3f, 1.5f, 0.75f), 0.0001f);
        Assert.AreEqual(0.3f, MusicPlayer.FadedVolume(0.3f, 1.5f, 1.5f), 0.0001f);
        Assert.AreEqual(0.3f, MusicPlayer.FadedVolume(0.3f, 1.5f, 10f), 0.0001f, "The volume went past the target.");
        Assert.AreEqual(0.3f, MusicPlayer.FadedVolume(0.3f, 0f, 0f), 0.0001f, "A fade of zero seconds has to start at the full volume.");
    }

    [UnityTest]
    public IEnumerator TheLiveTrackFadesInUntilItReachesItsTargetVolume()
    {
        var music = MusicPlayer.Instance;
        float end = Time.realtimeSinceStartup + 6f;
        while (music.CurrentVolume < music.TargetVolume - 0.001f && Time.realtimeSinceStartup < end) yield return null;
        Assert.AreEqual(music.TargetVolume, music.CurrentVolume, 0.001f, "The fade-in never reached the target volume.");
    }

    // A second MusicPlayer, for example from a scene that holds one, must not start another track.
    [UnityTest]
    public IEnumerator AnExtraMusicPlayerDestroysItselfAndLeavesTheFirstOneAlone()
    {
        var first = MusicPlayer.Instance;
        var extra = new GameObject("ExtraMusicPlayer").AddComponent<MusicPlayer>();
        yield return null;
        Assert.AreSame(first, MusicPlayer.Instance, "The extra player replaced the first one.");
        Assert.IsTrue(extra == null, "The extra player was not destroyed.");
        Assert.AreEqual(1, Object.FindObjectsByType<MusicPlayer>(FindObjectsInactive.Include).Length, "A second music player is alive.");
        Assert.AreEqual(1, first.GetComponents<AudioSource>().Length);
    }
}
