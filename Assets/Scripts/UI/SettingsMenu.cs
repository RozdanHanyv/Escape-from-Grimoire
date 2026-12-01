using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The settings screen. It is an overlay on top of the main menu or the pause menu, and it creates itself when play starts like PauseMenu.
// It is hidden for now: the main menu and the pause menu are for the mouse only and offer no way to open it, and this screen still reads only keys.
// OpenScreen stays, so a mouse version can open it again, and the saved settings still apply.
// Up and Down (W and S, the D-pad) move the marker, Left and Right (A and D, the D-pad) change the value, Enter or the South button toggles
// a switch, and Escape or the East button closes it. It reads the keys with unscaled time, so it works while a level is paused.
// The menu that opened it must not act on the same key press, so it checks IsOpen and ClosedThisFrame before it reads input.
public class SettingsMenu : MonoBehaviour
{
    public enum Row { MusicVolume, EffectsVolume, Fullscreen, CameraShake, Back }

    // Opaque, so the title or the pause menu below cannot show through the rows as ghost text.
    static readonly Color Dim = Color.black;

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
            return plainRows.ToArray();
        }
    }

    GameObject overlay;
    readonly List<Text> rows = new List<Text>();
    readonly List<Text> values = new List<Text>();
    readonly List<string> plainRows = new List<string>();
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

    static string LabelOf(Row row)
    {
        switch (row)
        {
            case Row.MusicVolume: return "Music volume";
            case Row.EffectsVolume: return "Effects volume";
            case Row.Fullscreen: return "Fullscreen";
            case Row.CameraShake: return "Camera shake";
            default: return "Back";
        }
    }

    static string ValueOf(Row row)
    {
        switch (row)
        {
            case Row.MusicVolume: return Percent(GameSettings.MusicVolume);
            case Row.EffectsVolume: return Percent(GameSettings.EffectsVolume);
            case Row.Fullscreen: return OnOff(GameSettings.Fullscreen);
            case Row.CameraShake: return OnOff(GameSettings.CameraShake);
            default: return "";
        }
    }

    void Refresh()
    {
        plainRows.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = (Row)i;
            bool marked = row == Selected;
            string label = LabelOf(row);
            string value = ValueOf(row);
            // The unmarked rows carry the same "> " as the marked row but drawn clear, so every label starts at the same x and the rows do not shift when the marker moves.
            rows[i].text = (marked ? "> " : "<color=#00000000>> </color>") + label;
            values[i].text = value;
            rows[i].fontStyle = values[i].fontStyle = marked ? FontStyle.Bold : FontStyle.Normal;
            plainRows.Add((marked ? "> " : "  ") + label + (value.Length > 0 ? "   " + value : ""));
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

    // The labels and the values are two left aligned columns of fixed width, so the block stays still when the marker moves and the values line up.
    const float LabelWidth = 480f;
    const float ValueWidth = 240f;
    const float LabelCenterX = -60f;
    const float ValueCenterX = 310f;

    Text MakeCell(string name, float centerX, float width, float y)
    {
        var cell = UiBuilder.MakeText(overlay.transform, name, 48, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(centerX, y));
        cell.rectTransform.sizeDelta = new Vector2(width, 70f);
        return cell;
    }

    void BuildOverlay()
    {
        // A sorting order above the pause menu, so the screen covers it when it opens from there.
        var canvas = UiBuilder.MakeCanvas(transform, "SettingsCanvas", 20);
        overlay = canvas.gameObject;
        UiBuilder.MakeDim(overlay.transform, "Dim", Dim);
        UiBuilder.MakeText(overlay.transform, "Header", 80, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f)).text = "Settings";
        for (int i = 0; i < System.Enum.GetValues(typeof(Row)).Length; i++)
        {
            float y = 150f - 90f * i;
            rows.Add(MakeCell("Row" + i, LabelCenterX, LabelWidth, y));
            values.Add(MakeCell("Value" + i, ValueCenterX, ValueWidth, y));
        }
        UiBuilder.MakeText(overlay.transform, "Hint", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -400f)).text =
            "Up and Down to choose, Left and Right to change, Enter to flip a switch";
        UiBuilder.MakeText(overlay.transform, "HintBack", 32, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -450f)).text =
            "Esc, Start or the East button (B or Circle) to go back. D-pad on a gamepad.";
        Refresh();
        overlay.SetActive(false);
    }
}
