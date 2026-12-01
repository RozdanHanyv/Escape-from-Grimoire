using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The settings screen. It is an overlay on top of the main menu or the pause menu, and it creates itself when play starts like PauseMenu.
// Up and Down (W and S, the D-pad) move the marker, Left and Right (A and D, the D-pad) change the value, Enter or the South button toggles
// a switch, and Escape or the East button closes it. It reads the keys with unscaled time, so it works while a level is paused.
// The menu that opened it must not act on the same key press, so it checks IsOpen and ClosedThisFrame before it reads input.
public class SettingsMenu : MonoBehaviour
{
    public enum Row { MusicVolume, EffectsVolume, Fullscreen, CameraShake, Back }

    static readonly Color Dim = new Color(0f, 0f, 0f, 0.8f);

    public static SettingsMenu Instance { get; private set; }

    /// <summary>True while the screen is on.</summary>
    public static bool IsOpen => Instance != null && Instance.open;

    /// <summary>True in the frame in which the screen closed. The menu below it skips its own input in that frame, because the same Escape would close or quit it.</summary>
    public static bool ClosedThisFrame => Instance != null && Instance.closedFrame == Time.frameCount;

    /// <summary>The row that has the marker.</summary>
    public Row Selected { get; private set; }

    /// <summary>The text of each row as it is drawn. A test hook.</summary>
    public IReadOnlyList<string> RowTexts
    {
        get
        {
            var list = new List<string>();
            foreach (var text in rows) list.Add(text.text);
            return list;
        }
    }

    GameObject overlay;
    readonly List<Text> rows = new List<Text>();
    bool open;
    int openedFrame = -1;
    int closedFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        // Instance compares equal to null after Unity destroyed it, which is what happens to a leftover from an earlier play session.
        if (Instance != null) return;
        var holder = new GameObject("SettingsMenu");
        DontDestroyOnLoad(holder);
        holder.AddComponent<SettingsMenu>();
    }

    /// <summary>Opens the screen. It does nothing when there is no instance, or when the screen is already open.</summary>
    public static void OpenScreen()
    {
        if (Instance != null) Instance.Open();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildOverlay();
    }

    void OnEnable() => GameSettings.Changed += Refresh;

    void OnDisable() => GameSettings.Changed -= Refresh;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Open()
    {
        if (open) return;
        open = true;
        openedFrame = Time.frameCount;
        Selected = Row.MusicVolume;
        overlay.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        closedFrame = Time.frameCount;
        overlay.SetActive(false);
    }

    void Update()
    {
        // The key that opened the screen is also a key of the screen, so it is skipped in that frame.
        if (!open || openedFrame == Time.frameCount) return;
        int move = MovePressed();
        int adjust = AdjustPressed();
        if (move != 0) Move(move);
        else if (adjust != 0) Adjust(adjust);
        else if (ConfirmPressed()) Activate();
        else if (BackPressed()) Close();
    }

    /// <summary>Moves the marker by one row and wraps at the ends.</summary>
    public void Move(int step)
    {
        int count = System.Enum.GetValues(typeof(Row)).Length;
        Selected = (Row)((((int)Selected + step) % count + count) % count);
        Refresh();
    }

    /// <summary>Changes the marked row, up for a positive direction and down for a negative one. A switch flips whichever way it is pressed.</summary>
    public void Adjust(int direction)
    {
        switch (Selected)
        {
            case Row.MusicVolume: GameSettings.MusicVolume = GameSettings.MusicVolume + direction * GameSettings.VolumeStep; break;
            case Row.EffectsVolume: GameSettings.EffectsVolume = GameSettings.EffectsVolume + direction * GameSettings.VolumeStep; break;
            case Row.Fullscreen: GameSettings.Fullscreen = !GameSettings.Fullscreen; break;
            case Row.CameraShake: GameSettings.CameraShake = !GameSettings.CameraShake; break;
        }
    }

    /// <summary>Enter on the marked row. A switch flips, the back row closes the screen, and a volume row does nothing.</summary>
    public void Activate()
    {
        if (Selected == Row.Back) Close();
        else if (Selected == Row.Fullscreen || Selected == Row.CameraShake) Adjust(1);
    }

    static string Percent(float volume) => Mathf.RoundToInt(volume * 100f) + "%";

    static string OnOff(bool on) => on ? "On" : "Off";

    string TextOf(Row row)
    {
        string marker = row == Selected ? "> " : "  ";
        switch (row)
        {
            case Row.MusicVolume: return marker + "Music volume   " + Percent(GameSettings.MusicVolume);
            case Row.EffectsVolume: return marker + "Effects volume   " + Percent(GameSettings.EffectsVolume);
            case Row.Fullscreen: return marker + "Fullscreen   " + OnOff(GameSettings.Fullscreen);
            case Row.CameraShake: return marker + "Camera shake   " + OnOff(GameSettings.CameraShake);
            default: return marker + "Back";
        }
    }

    void Refresh()
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var row = (Row)i;
            rows[i].text = TextOf(row);
            rows[i].fontStyle = row == Selected ? FontStyle.Bold : FontStyle.Normal;
        }
    }

    static bool ConfirmPressed()
    {
        bool key = Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
        bool pad = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        return key || pad;
    }

    static bool BackPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && (Gamepad.current.buttonEast.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
        return key || pad;
    }

    static int MovePressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) return 1;
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) return -1;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.down.wasPressedThisFrame) return 1;
            if (pad.dpad.up.wasPressedThisFrame) return -1;
        }
        return 0;
    }

    static int AdjustPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) return 1;
            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) return -1;
        }
        var pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.right.wasPressedThisFrame) return 1;
            if (pad.dpad.left.wasPressedThisFrame) return -1;
        }
        return 0;
    }

    void BuildOverlay()
    {
        // A sorting order above the pause menu, so the screen covers it when it opens from there.
        var canvas = UiBuilder.MakeCanvas(transform, "SettingsCanvas", 20);
        overlay = canvas.gameObject;
        UiBuilder.MakeDim(overlay.transform, "Dim", Dim);
        UiBuilder.MakeText(overlay.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f)).text = "Settings";
        for (int i = 0; i < System.Enum.GetValues(typeof(Row)).Length; i++)
            rows.Add(UiBuilder.MakeText(overlay.transform, "Row" + i, 48, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f - 90f * i)));
        UiBuilder.MakeText(overlay.transform, "Hint", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f)).text =
            "Up and Down choose, Left and Right change, Esc or the East button goes back";
        overlay.SetActive(false);
    }
}
