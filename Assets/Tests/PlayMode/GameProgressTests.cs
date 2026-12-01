using NUnit.Framework;

public class GameProgressTests
{
    ISettingsStore previousStore;

    [SetUp]
    public void SetUp()
    {
        previousStore = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    [TearDown]
    public void TearDown() => GameSettings.Store = previousStore;

    [TestCase(0f, "0:00.0")]
    [TestCase(65.34f, "1:05.3")]
    [TestCase(599.99f, "9:59.9")]
    [TestCase(3600f, "60:00.0")]
    [TestCase(-3f, "0:00.0")]
    public void ATimeShowsMinutesSecondsAndCutTenths(float seconds, string expected) =>
        Assert.AreEqual(expected, GameProgress.FormatTime(seconds));

    [Test]
    public void OnlyALevelWithATitleIsTracked()
    {
        Assert.IsTrue(GameProgress.IsTracked("Level1"));
        Assert.IsFalse(GameProgress.IsTracked("LevelTest"));
        Assert.IsFalse(GameProgress.IsTracked(null));
        Assert.IsFalse(GameProgress.IsTracked(string.Empty));
    }

    [Test]
    public void ALevelThatWasNeverPlayedHasNoRecord()
    {
        Assert.IsFalse(GameProgress.IsCleared("Level1"));
        Assert.AreEqual(0f, GameProgress.BestTime("Level1"));
        Assert.AreEqual(0, GameProgress.BestPages("Level1"));
        Assert.AreEqual(0, GameProgress.TotalPages("Level1"));
    }

    [Test]
    public void TheFirstClearIsABestTimeAndASlowerRunKeepsTheOldOne()
    {
        Assert.IsTrue(GameProgress.RecordCompletion("Level1", 50f, 3, 3), "The first clear is a new best.");
        Assert.IsTrue(GameProgress.IsCleared("Level1"));
        Assert.AreEqual(50f, GameProgress.BestTime("Level1"), 0.0001f);
        Assert.IsFalse(GameProgress.RecordCompletion("Level1", 60f, 3, 3), "A slower run is not a new best.");
        Assert.AreEqual(50f, GameProgress.BestTime("Level1"), 0.0001f);
        Assert.IsTrue(GameProgress.RecordCompletion("Level1", 40f, 3, 3), "A faster run is a new best.");
        Assert.AreEqual(40f, GameProgress.BestTime("Level1"), 0.0001f);
    }

    [Test]
    public void AnEqualTimeIsNotANewBest()
    {
        GameProgress.RecordCompletion("Level1", 50f, 3, 3);
        Assert.IsFalse(GameProgress.RecordCompletion("Level1", 50f, 3, 3));
    }

    [Test]
    public void ThePagesKeepTheHighestCountAndTheLatestTotal()
    {
        GameProgress.RecordPages("Level2", 2, 5);
        GameProgress.RecordPages("Level2", 1, 5);
        Assert.AreEqual(2, GameProgress.BestPages("Level2"));
        GameProgress.RecordPages("Level2", 4, 6);
        Assert.AreEqual(4, GameProgress.BestPages("Level2"));
        Assert.AreEqual(6, GameProgress.TotalPages("Level2"));
        Assert.IsFalse(GameProgress.IsCleared("Level2"), "Collecting pages does not clear the level.");
    }

    [Test]
    public void ASceneWithoutATitleWritesNothing()
    {
        GameProgress.RecordPages("LevelTest", 3, 3);
        Assert.IsFalse(GameProgress.RecordCompletion("LevelTest", 10f, 3, 3));
        Assert.IsFalse(GameSettings.Store.HasKey("Progress.LevelTest.Cleared"));
        Assert.IsFalse(GameSettings.Store.HasKey("Progress.LevelTest.Pages"));
        Assert.IsFalse(GameSettings.Store.HasKey("Progress.LevelTest.Best"));
    }

    [Test]
    public void ALevelOpensWhenTheLevelBeforeItIsCleared()
    {
        var order = new[] { "Level1", "Level2", "Level3" };
        Assert.IsTrue(GameProgress.IsUnlocked(order, 0), "The first level is always open.");
        Assert.IsFalse(GameProgress.IsUnlocked(order, 1));
        Assert.IsFalse(GameProgress.IsUnlocked(order, 2));
        GameProgress.RecordCompletion("Level1", 10f, 1, 1);
        Assert.IsTrue(GameProgress.IsUnlocked(order, 1));
        Assert.IsFalse(GameProgress.IsUnlocked(order, 2), "Clearing level 1 must not open level 3.");
        GameProgress.RecordCompletion("Level2", 10f, 1, 1);
        Assert.IsTrue(GameProgress.IsUnlocked(order, 2));
    }

    [Test]
    public void ARowOfATestListIsNeverLocked()
    {
        var order = new string[] { null, null, null };
        for (int i = 0; i < order.Length; i++) Assert.IsTrue(GameProgress.IsUnlocked(order, i));
        Assert.IsTrue(GameProgress.IsUnlocked(order, 7), "A row outside the list is not locked.");
    }

    [Test]
    public void AResetForgetsTheLevelsButKeepsTheSettings()
    {
        GameSettings.MusicVolume = 0.5f;
        GameProgress.RecordCompletion("Level1", 10f, 3, 3);
        GameProgress.RecordPages("Level2", 2, 4);
        GameProgress.ResetAll();
        Assert.IsFalse(GameProgress.IsCleared("Level1"));
        Assert.AreEqual(0f, GameProgress.BestTime("Level1"));
        Assert.AreEqual(0, GameProgress.BestPages("Level2"));
        Assert.AreEqual(0, GameProgress.TotalPages("Level2"));
        Assert.AreEqual(0.5f, GameSettings.MusicVolume, 0.0001f, "The reset changed a setting.");
    }

    [Test]
    public void ARecordAndAResetRaiseTheChangedEvent()
    {
        int raised = 0;
        System.Action count = () => raised++;
        GameProgress.Changed += count;
        try
        {
            GameProgress.RecordCompletion("Level1", 10f, 3, 3);
            GameProgress.ResetAll();
        }
        finally
        {
            GameProgress.Changed -= count;
        }
        Assert.GreaterOrEqual(raised, 2);
    }
}
