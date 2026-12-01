using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// What the player achieved in each level, saved in the same store as the settings. A level is "cleared" once the player completed it at the exit. A level whose exit does not need every page, such as Level1, clears with some pages missing.
// The best time is the shortest time of a cleared run, and the pages are the most that a run collected, so a half played run is kept.
// Only a scene with a title in LevelCatalog is tracked, so LevelTest and the scene of a test never write here.
public static class GameProgress
{
    const string Prefix = "Progress.";
    const string BestKey = "Best";
    const string ClearedKey = "Cleared";
    const string PagesKey = "Pages";
    const string TotalKey = "Total";

    /// <summary>Raised after a record changed or the progress was reset.</summary>
    public static event Action Changed;

    static ISettingsStore Store => GameSettings.Store;

    static string Key(string scene, string name) => Prefix + scene + "." + name;

    /// <summary>True when the scene is a level that the progress is kept for.</summary>
    public static bool IsTracked(string scene) => !string.IsNullOrEmpty(scene) && LevelCatalog.Title(scene) != null;

    public static bool IsCleared(string scene) => Store.GetInt(Key(scene, ClearedKey), 0) != 0;

    /// <summary>The shortest cleared time in seconds, or 0 when the level was never cleared.</summary>
    public static float BestTime(string scene) => IsCleared(scene) ? Store.GetFloat(Key(scene, BestKey), 0f) : 0f;

    /// <summary>The most pages that one run collected, or 0.</summary>
    public static int BestPages(string scene) => Store.GetInt(Key(scene, PagesKey), 0);

    /// <summary>The pages in the level, as the last run counted them, or 0 when the level was never played.</summary>
    public static int TotalPages(string scene) => Store.GetInt(Key(scene, TotalKey), 0);

    /// <summary>Keeps the pages of a run when they are more than the saved ones.</summary>
    public static void RecordPages(string scene, int collected, int total)
    {
        if (!IsTracked(scene)) return;
        bool changed = false;
        if (collected > BestPages(scene))
        {
            Store.SetInt(Key(scene, PagesKey), collected);
            changed = true;
        }
        if (total != TotalPages(scene))
        {
            Store.SetInt(Key(scene, TotalKey), total);
            changed = true;
        }
        if (changed) Changed?.Invoke();
    }

    /// <summary>Marks the level cleared and keeps the time when it is the shortest. It returns true when the time is a new best, which is also true for the first clear.</summary>
    public static bool RecordCompletion(string scene, float seconds, int collected, int total)
    {
        if (!IsTracked(scene)) return false;
        RecordPages(scene, collected, total);
        bool newBest = !IsCleared(scene) || seconds < Store.GetFloat(Key(scene, BestKey), float.MaxValue);
        Store.SetInt(Key(scene, ClearedKey), 1);
        if (newBest) Store.SetFloat(Key(scene, BestKey), seconds);
        Changed?.Invoke();
        return newBest;
    }

    /// <summary>
    /// True when the player may start the level at this place of the list. The first level is always open, and every other level opens when the level before it is cleared.
    /// A null scene name is never locked, which is what a list of test names uses.
    /// No menu uses it now, because the main menu has no level list and the game plays Level 1 only.
    /// The record is kept under the name of the scene, so a renamed scene starts with no record and locks the level after it again.
    /// </summary>
    public static bool IsUnlocked(IReadOnlyList<string> scenesInOrder, int index)
    {
        if (index <= 0 || index >= scenesInOrder.Count) return true;
        if (scenesInOrder[index] == null || scenesInOrder[index - 1] == null) return true;
        return IsCleared(scenesInOrder[index - 1]);
    }

    /// <summary>Forgets the progress of every scene of the build list. The settings stay.</summary>
    public static void ResetAll()
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scene = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            foreach (string name in new[] { BestKey, ClearedKey, PagesKey, TotalKey }) Store.DeleteKey(Key(scene, name));
        }
        Changed?.Invoke();
    }

    /// <summary>A time as minutes, seconds and tenths, such as 1:05.3. A tenth is cut and not rounded, so a time never shows more than it was.</summary>
    public static string FormatTime(float seconds)
    {
        int tenths = Mathf.FloorToInt(Mathf.Max(0f, seconds) * 10f);
        return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";
    }
}
