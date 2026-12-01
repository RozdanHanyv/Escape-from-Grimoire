using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine.SceneManagement;

// The title of each level, shown in the corner of the level. A scene that is not in the table has no title,
// so a new level shows only its number until a title is added here. A test checks that every level of the build list has one.
public static class LevelCatalog
{
    static readonly Dictionary<string, string> Titles = new Dictionary<string, string>
    {
        { "Level1", "The Maze" },
        { "Level2", "Gate Hall" },
        { "Level3", "Rising Ground" },
        { "Level4", "Timing Hall" },
        { "Level5", "Gate Maze" },
        { "Level6", "Hazard Garden" },
        { "Level7", "The Long Way" },
        { "Level8", "The Grimoire" },
    };

    /// <summary>The title of a scene, or null when it has none.</summary>
    public static string Title(string sceneName) => sceneName != null && Titles.TryGetValue(sceneName, out var title) ? title : null;

    /// <summary>
    /// The scenes of the levels in the order of the build list. A scene counts as a level when it has a title here, so the main menu and LevelTest are left out.
    /// The levels open in this order, and the list of the main menu and the Next choice of the end screen use it.
    /// </summary>
    public static List<string> Scenes()
    {
        var scenes = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scene = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (Title(scene) != null) scenes.Add(scene);
        }
        return scenes;
    }

    /// <summary>The level after this one in the build list, or null when this is the last level or not a level.</summary>
    public static string NextScene(string sceneName)
    {
        var scenes = Scenes();
        int index = sceneName == null ? -1 : scenes.IndexOf(sceneName);
        return index >= 0 && index + 1 < scenes.Count ? scenes[index + 1] : null;
    }

    /// <summary>The name that the level corner shows, such as "Level 2: Gate Hall", or only "Level 2" when there is no title.</summary>
    public static string ListName(string sceneName)
    {
        string number = DisplayName(sceneName);
        string title = Title(sceneName);
        return title == null ? number : number + ": " + title;
    }

    /// <summary>Puts a space before a capital letter or a digit that follows a lower case letter, so Level1 becomes Level 1.</summary>
    public static string DisplayName(string sceneName) => Regex.Replace(sceneName, "(?<=[a-z])(?=[A-Z0-9])", " ");
}
