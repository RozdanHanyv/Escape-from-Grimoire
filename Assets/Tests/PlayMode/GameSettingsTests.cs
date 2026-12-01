using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class GameSettingsTests
{
    static readonly Vector3 Spawn = new Vector3(2.5f, 1.02f, 0.5f);

    TestLevel level;
    GameObject cameraObject;

    // A memory store keeps the tests away from the real preferences of the machine, and the teardown puts the previous store back.
    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    ISettingsStore previousStore;

    [TearDown]
    public void TearDown()
    {
        if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        if (level != null) level.Destroy();
        level = null;
        GameSettings.Store = previousStore;
    }

    [Test]
    public void TheDefaultsAreFullVolumeAndTheShakeOn()
    {
        Assert.AreEqual(1f, GameSettings.MusicVolume, 0.0001f);
        Assert.AreEqual(1f, GameSettings.EffectsVolume, 0.0001f);
        Assert.IsTrue(GameSettings.CameraShake);
    }

    [Test]
    public void AVolumeSnapsToTenPercentAndStaysBetweenZeroAndOne()
    {
        GameSettings.MusicVolume = 0.234f;
        Assert.AreEqual(0.2f, GameSettings.MusicVolume, 0.0001f);
        GameSettings.MusicVolume = 1.7f;
        Assert.AreEqual(1f, GameSettings.MusicVolume, 0.0001f);
        GameSettings.EffectsVolume = -0.4f;
        Assert.AreEqual(0f, GameSettings.EffectsVolume, 0.0001f);
    }

    [Test]
    public void TenStepsOfTenPercentGoFromZeroToOneWithoutDrift()
    {
        GameSettings.MusicVolume = 0f;
        for (int i = 0; i < 10; i++) GameSettings.MusicVolume = GameSettings.MusicVolume + GameSettings.VolumeStep;
        Assert.AreEqual(1f, GameSettings.MusicVolume, 0.0001f);
    }

    [Test]
    public void AChangeIsSavedInTheStoreAndRaisesTheEvent()
    {
        int raised = 0;
        System.Action count = () => raised++;
        GameSettings.Changed += count;
        try
        {
            GameSettings.MusicVolume = 0.5f;
            GameSettings.EffectsVolume = 0.3f;
            GameSettings.CameraShake = false;
            GameSettings.Fullscreen = !GameSettings.Fullscreen;
        }
        finally
        {
            GameSettings.Changed -= count;
        }
        Assert.AreEqual(4, raised);
        Assert.AreEqual(0.5f, GameSettings.Store.GetFloat("Settings.MusicVolume", -1f), 0.0001f);
        Assert.AreEqual(0, GameSettings.Store.GetInt("Settings.CameraShake", -1));
    }

    [UnityTest]
    public IEnumerator TheMusicVolumeScalesTheTrackAndFollowsAChangeAfterTheFade()
    {
        var music = MusicPlayer.Instance;
        float end = Time.realtimeSinceStartup + 6f;
        while (music.CurrentVolume < music.TargetVolume - 0.001f && Time.realtimeSinceStartup < end) yield return null;
        float full = music.CurrentVolume;
        Assert.Greater(full, 0f, "The track did not fade in.");
        GameSettings.MusicVolume = 0.5f;
        Assert.AreEqual(full * 0.5f, music.CurrentVolume, 0.001f, "The volume of the track did not follow the setting.");
        GameSettings.MusicVolume = 0f;
        Assert.AreEqual(0f, music.CurrentVolume, 0.0001f, "The music was not silent at zero.");
    }

    [Test]
    public void TheEffectsVolumeScalesTheVolumeOfACue()
    {
        float full = AudioFeedback.Instance.CueVolume;
        Assert.Greater(full, 0f);
        GameSettings.EffectsVolume = 0.5f;
        Assert.AreEqual(full * 0.5f, AudioFeedback.Instance.CueVolume, 0.0001f);
        GameSettings.EffectsVolume = 0f;
        Assert.AreEqual(0f, AudioFeedback.Instance.CueVolume, 0.0001f);
    }

    DimensionCamera StartScene()
    {
        level = new TestLevel();
        level.Floor(0, 5);
        level.Start(Spawn);
        cameraObject = new GameObject("Camera");
        cameraObject.AddComponent<Camera>();
        var follow = cameraObject.AddComponent<DimensionCamera>();
        follow.Target = level.Player.transform;
        return follow;
    }

    IEnumerator WidestShake(DimensionCamera follow)
    {
        follow.Shake();
        float widest = 0f;
        float until = Time.unscaledTime + 0.25f;
        while (Time.unscaledTime < until)
        {
            yield return null;
            widest = Mathf.Max(widest, Mathf.Abs(follow.CurrentShakeOffset));
        }
        shake = widest;
    }

    float shake;

    [UnityTest]
    public IEnumerator TheCameraShakesWhenTheSettingIsOnAndStaysStillWhenItIsOff()
    {
        var follow = StartScene();
        yield return level.WaitForGround();
        GameSettings.CameraShake = true;
        yield return WidestShake(follow);
        Assert.Greater(shake, 0.05f, "The camera did not shake with the setting on.");
        yield return new WaitForSecondsRealtime(0.4f);
        GameSettings.CameraShake = false;
        yield return WidestShake(follow);
        Assert.AreEqual(0f, shake, 0.0001f, "The camera shook with the setting off.");
        Assert.AreEqual(0f, follow.CurrentShakeOffset, 0.0001f);
    }
}
