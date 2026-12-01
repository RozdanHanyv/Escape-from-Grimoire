using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// A short vertical list of choices for the runtime menus: Enter, Credit and Exit on the title, Return, Main Menu and Exit in the pause menu,
// and Next level, Retry, Main Menu and Exit on the end screen of a level.
// The menus are for the mouse only. The choice under the pointer is highlighted, and a left click picks it.
// The highlighted choice is white, bold and starts with "> ". The other choices carry the same "> " drawn clear, so a text does not shift when the highlight moves.
// A disabled choice is drawn darker, is never highlighted and cannot be picked.
public class OptionList
{
    public static readonly Color IdleColor = new Color(0.72f, 0.72f, 0.72f);
    public static readonly Color DisabledColor = new Color(0.4f, 0.4f, 0.4f);

    readonly List<Text> texts = new List<Text>();
    readonly List<string> labels = new List<string>();
    readonly List<Action> actions = new List<Action>();
    readonly List<bool> enabled = new List<bool>();

    /// <summary>The choice under the pointer, or -1 when the pointer is over none.</summary>
    public int Highlighted { get; private set; } = -1;
    public int Count => texts.Count;
    public IReadOnlyList<string> Labels => labels;
    public Text TextAt(int index) => texts[index];
    public bool IsEnabled(int index) => enabled[index];

    /// <summary>The font of the choices added after this is set. Null keeps the built in font.</summary>
    public Font Font { get; set; }

    /// <summary>
    /// How the choices added after this is set line up. The anchor of a choice is its centre for a centred choice, its right edge
    /// for a right aligned one and its left edge for a left aligned one, so a column of choices lines up on that edge.
    /// </summary>
    public TextAnchor Alignment { get; set; } = TextAnchor.MiddleCenter;

    /// <summary>The color of a choice that is not highlighted.</summary>
    public Color Idle { get; set; } = IdleColor;

    /// <summary>Adds a choice below the parent. The action runs when the choice is clicked.</summary>
    public Text Add(Transform parent, string name, string label, int size, Vector2 anchor, Vector2 position, Action action)
    {
        var text = UiBuilder.MakeText(parent, name, size, Alignment, anchor, position);
        if (Font != null) text.font = Font;
        text.rectTransform.pivot = new Vector2(PivotX(Alignment), 0.5f);
        // Size the box to the bold highlighted text, the widest form, so the mouse hits the words and not the wide default box.
        text.fontStyle = FontStyle.Bold;
        text.text = Format(true, label);
        text.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 16f, size * 1.25f);
        text.raycastTarget = true;

        int index = texts.Count;
        var option = text.gameObject.AddComponent<MenuOption>();
        option.Entered = () => Highlight(index);
        option.Exited = () => { if (Highlighted == index) Highlight(-1); };
        option.Clicked = () => Pick(index);

        texts.Add(text);
        labels.Add(label);
        actions.Add(action);
        enabled.Add(true);
        Refresh();
        return text;
    }

    /// <summary>
    /// Highlights a choice, or none with -1. A disabled choice is not highlighted.
    /// A menu calls Highlight(-1) when it shows or hides, because a pointer that leaves a hidden text sends no exit event.
    /// </summary>
    public void Highlight(int index)
    {
        Highlighted = index >= 0 && index < Count && enabled[index] ? index : -1;
        Refresh();
    }

    /// <summary>Runs the action of a choice, as a click does. It does nothing for a disabled choice.</summary>
    public void Pick(int index)
    {
        if (index < 0 || index >= Count || !enabled[index]) return;
        actions[index]?.Invoke();
    }

    public void SetEnabled(int index, bool on)
    {
        enabled[index] = on;
        if (!on && Highlighted == index) Highlighted = -1;
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < Count; i++)
        {
            bool lit = i == Highlighted;
            texts[i].text = Format(lit, labels[i]);
            texts[i].color = !enabled[i] ? DisabledColor : lit ? Color.white : Idle;
            texts[i].fontStyle = lit ? FontStyle.Bold : FontStyle.Normal;
        }
    }

    static float PivotX(TextAnchor alignment)
    {
        switch (alignment)
        {
            case TextAnchor.UpperLeft: case TextAnchor.MiddleLeft: case TextAnchor.LowerLeft: return 0f;
            case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: return 1f;
            default: return 0.5f;
        }
    }

    // Every choice holds the same glyphs before its name, drawn clear when it is not highlighted, so the names line up.
    // The highlighted one is also bold and white, so the highlight does not depend on color alone.
    public static string Format(bool highlighted, string label) => (highlighted ? "> " : "<color=#00000000>> </color>") + label;
}
