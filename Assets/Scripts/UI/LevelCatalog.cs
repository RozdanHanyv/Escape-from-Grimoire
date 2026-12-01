using System.Collections.Generic;

// The title of each level, shown in the level list and in the corner of the level. A scene that is not in the table has no title,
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

    /// <summary>The name that the level list and the level corner show, such as "Level 2: Gate Hall", or only "Level 2" when there is no title.</summary>
    public static string ListName(string sceneName)
    {
        string number = MainMenu.DisplayName(sceneName);
        string title = Title(sceneName);
        return title == null ? number : number + ": " + title;
    }
}
