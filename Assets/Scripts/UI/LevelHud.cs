using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The on screen text of a level. It builds its own canvas, so a scene only needs this component on any object.
// It shows the page count, a hint when the exit is closed, and the end screen with a restart key.
public class LevelHud : MonoBehaviour
{
    [SerializeField] float hintSeconds = 2.5f;

    Text pageText, centerText, restartText;
    float hintUntil = float.NegativeInfinity;

    void Awake() => BuildCanvas();

    void OnEnable()
    {
        LevelProgress.PagesChanged += OnPagesChanged;
        LevelProgress.ExitRefused += OnExitRefused;
        LevelProgress.Completed += OnCompleted;
    }

    void OnDisable()
    {
        LevelProgress.PagesChanged -= OnPagesChanged;
        LevelProgress.ExitRefused -= OnExitRefused;
        LevelProgress.Completed -= OnCompleted;
    }

    void Update()
    {
        // The hint is timed with unscaled time, because the clock stops when the level ends.
        if (centerText.text.Length > 0 && !restartText.enabled && Time.unscaledTime > hintUntil) centerText.text = string.Empty;

        if (LevelProgress.Instance != null && LevelProgress.Instance.IsComplete && RestartPressed()) Restart();
    }

    void OnPagesChanged(int collected, int total) => pageText.text = $"Pages {collected}/{total}";

    void OnExitRefused()
    {
        centerText.text = "The exit needs every page";
        hintUntil = Time.unscaledTime + hintSeconds;
    }

    void OnCompleted()
    {
        centerText.text = "You escaped";
        restartText.text = "Press R or Start to play again";
        restartText.enabled = true;
    }

    static bool RestartPressed()
    {
        bool key = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
        bool pad = Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame;
        return key || pad;
    }

    static void Restart()
    {
        // The progress object restores the clock when it is destroyed, but load after resetting it to be safe.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void BuildCanvas()
    {
        var canvasObject = new GameObject("LevelHudCanvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        pageText = MakeText(canvasObject.transform, "PageCount", font, 40, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(40f, -30f));
        pageText.text = "Pages 0/0";
        centerText = MakeText(canvasObject.transform, "Message", font, 72, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f));
        centerText.text = string.Empty;
        restartText = MakeText(canvasObject.transform, "Restart", font, 36, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f));
        restartText.enabled = false;
    }

    static Text MakeText(Transform parent, string name, Font font, int size, TextAnchor alignment, Vector2 anchor, Vector2 position)
    {
        var textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        var text = textObject.AddComponent<Text>();
        text.font = font;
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
}
