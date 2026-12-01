using NUnit.Framework;

// One memory store for the whole run of the PlayMode tests. A level that a test plays records its time and its pages, and without this
// the records would go to the real preferences of the machine and change which levels are open in the menu. A class that needs its own empty
// store swaps it in and puts back the store that it found.
[SetUpFixture]
public class TestStoreFixture
{
    ISettingsStore before;

    [OneTimeSetUp]
    public void UseAMemoryStore()
    {
        before = GameSettings.Store;
        GameSettings.Store = new MemorySettingsStore();
    }

    [OneTimeTearDown]
    public void PutTheStoreBack() => GameSettings.Store = before;
}
