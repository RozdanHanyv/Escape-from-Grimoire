using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Builds the plain canvases and texts of the runtime screens, so a scene needs no UI objects.
// The text uses the built in font and the canvas scales with a 1920 by 1080 reference and matches the screen height.
// The menus call EnablePointer so the mouse can reach them, and their choices are built by OptionList.
public static class UiBuilder
{
    public static Canvas MakeCanvas(Transform parent, string name, int sortingOrder = 0)
    {
        var canvasObject = new GameObject(name);
        canvasObject.transform.SetParent(parent, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        // Match the height, so a wide screen shows the same vertical layout and only gains width.
        scaler.matchWidthOrHeight = 1f;
        return canvas;
    }

    public static Text MakeText(Transform parent, string name, int size, TextAnchor alignment, Vector2 anchor, Vector2 position)
    {
        var textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        var text = textObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1200f, 120f);
        return text;
    }

    /// <summary>A full screen tint behind the text of a screen.</summary>
    public static Image MakeDim(Transform parent, string name, Color color)
    {
        var dimObject = new GameObject(name);
        dimObject.transform.SetParent(parent, false);
        var image = dimObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }

    /// <summary>A plain box of this size in the middle of the parent, such as the frame of a pop up.</summary>
    public static Image MakePanel(Transform parent, string name, Vector2 size, Color color)
    {
        var panelObject = new GameObject(name);
        panelObject.transform.SetParent(parent, false);
        var image = panelObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        return image;
    }

    /// <summary>
    /// Lets the mouse reach the texts of this canvas. The canvas gets a GraphicRaycaster, and the game gets one EventSystem that lives
    /// across scene loads, because the menus of several scenes need one and two event systems in a scene log a warning.
    /// </summary>
    public static void EnablePointer(Canvas canvas)
    {
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;
        var eventSystemObject = new GameObject("EventSystem");
        Object.DontDestroyOnLoad(eventSystemObject);
        eventSystemObject.AddComponent<EventSystem>();
        // The project reads input only through the Input System, so the old StandaloneInputModule would throw. No menu text is a Selectable,
        // so the Submit and Navigate actions of this module find nothing to act on and only the pointer is used.
        eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }
}
