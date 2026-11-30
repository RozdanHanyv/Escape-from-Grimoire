using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The title screen. It builds its own canvas, so the MainMenu scene only needs this component on one object.
// Enter, Space or a gamepad button starts the game, which loads the scene after this one in the build list, and Escape quits.
public class MainMenu : MonoBehaviour
{
    public Text Title { get; private set; }
    public Text Prompt { get; private set; }

    void Awake()
    {
        // The menu is entered from a paused level, so make sure the clock runs.
        Time.timeScale = 1f;
        BuildCanvas();
    }

    void Update()
    {
        if (PlayPressed()) Play();
        else if (QuitPressed()) Quit();
    }

    /// <summary>Loads the scene after the menu in the build list. It logs a warning when there is none.</summary>
    public void Play()
    {
        int next = SceneManager.GetActiveScene().buildIndex + 1;
        if (next >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogWarning("MainMenu: no scene after the menu in the build list, so there is nothing to play.", this);
            return;
        }
        SceneManager.LoadScene(next);
    }

    static void Quit()
    {
        // Quit does nothing in the editor, and a build closes.
        Application.Quit();
    }

    static bool PlayPressed()
    {
        bool key = Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
        bool pad = Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame);
        return key || pad;
    }

    static bool QuitPressed() => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

    void BuildCanvas()
    {
        var canvas = UiBuilder.MakeCanvas(transform, "MainMenuCanvas");
        Title = UiBuilder.MakeText(canvas.transform, "Title", 120, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f));
        Title.text = "Escape from Grimoire";
        Prompt = UiBuilder.MakeText(canvas.transform, "Prompt", 44, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f));
        Prompt.text = "Press Enter or Start to play";
        UiBuilder.MakeText(canvas.transform, "Quit", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -130f)).text = "Esc to quit";
    }
}
