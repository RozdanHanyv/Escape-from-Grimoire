using UnityEngine;
using UnityEngine.UI;

// Builds the plain canvases and texts of the runtime screens, so a scene needs no UI objects.
// The text uses the built in font and the canvas scales with a 1920 by 1080 reference and matches the screen height.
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
}
