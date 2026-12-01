using System;
using System.Collections.Generic;
using UnityEngine;

// One line of help that teaches a control at the place where the level needs it. LevelHud draws the newest hint that shows.
// A hint shows while the player stands in its trigger volume, or once when a switch is refused or a checkpoint is reached,
// and it hides for good when the player does what it asks, so a player who already knows the controls only sees it briefly.
// Keep the volume off the World3D and Flat2D layers (Default is fine), like a Checkpoint, and make it reach every lane.
public class TutorialHint : MonoBehaviour
{
    public enum ShowWhen { PlayerInside, SwitchRefused, CheckpointReached }
    public enum HideWhen { PlayerLeaves, PlayerMoves, PlayerJumps, PlayerSwitches, AfterSeconds }
    public enum ViewFilter { Any, Only2D, Only3D }

    // The speed above which the player counts as moving, so a push of the stick and not a bump does it.
    const float MoveSpeed = 1f;

    [Tooltip("The text while the player uses the keyboard.")]
    [SerializeField, TextArea] string keyboardText;
    [Tooltip("The text while the player uses a gamepad. Empty uses the keyboard text.")]
    [SerializeField, TextArea] string gamepadText;
    [SerializeField] ShowWhen showWhen = ShowWhen.PlayerInside;
    [SerializeField] HideWhen hideWhen = HideWhen.PlayerLeaves;
    [Tooltip("Shows the hint only in this view, so a hint that asks for a switch does not show in the view it asks for.")]
    [SerializeField] ViewFilter view = ViewFilter.Any;
    [Tooltip("How long the hint shows when it hides after some seconds.")]
    [SerializeField, Min(0.1f)] float seconds = 5f;
    [Tooltip("The shortest time the hint stays once it shows, so a player who does the action at once can still read it.")]
    [SerializeField, Min(0f)] float minSeconds = 2.5f;

    static readonly List<TutorialHint> showing = new List<TutorialHint>();

    /// <summary>Raised when a hint starts or stops showing.</summary>
    public static event Action Changed;

    /// <summary>The hint shown last that still shows, or null.</summary>
    public static TutorialHint Current => showing.Count > 0 ? showing[showing.Count - 1] : null;

    public bool IsShowing { get; private set; }

    /// <summary>True once the player did what the hint asks. A done hint does not show again until the scene loads again.</summary>
    public bool IsDone { get; private set; }

    PlayerController player;
    Collider volume;
    bool inside;
    bool hidePending;
    float shownAt, hideAt;

    /// <summary>The text for the device the player uses.</summary>
    public string Text(bool gamepad) => gamepad && !string.IsNullOrEmpty(gamepadText) ? gamepadText : keyboardText;

    /// <summary>Sets up a hint built from code, such as in a test. A scene sets the same fields in the Inspector.</summary>
    public void Setup(string keyboard, string gamepad, ShowWhen show, HideWhen hide, ViewFilter onlyIn = ViewFilter.Any,
        float showSeconds = 5f, float shortestSeconds = 0f)
    {
        keyboardText = keyboard;
        gamepadText = gamepad;
        showWhen = show;
        hideWhen = hide;
        view = onlyIn;
        seconds = showSeconds;
        minSeconds = shortestSeconds;
    }

    // Reset covers a component added in the editor, Awake covers a collider that was added or swapped later.
    void Reset()
    {
        if (TryGetComponent<Collider>(out var box)) box.isTrigger = true;
    }

    void Awake()
    {
        if (TryGetComponent(out volume)) volume.isTrigger = true;
        else if (showWhen == ShowWhen.PlayerInside) Debug.LogWarning("TutorialHint: a hint that shows inside a volume needs a collider.", this);
    }

    void OnEnable()
    {
        PlayerController.Jumped += OnJumped;
        DimensionManager.Changed += OnDimensionChanged;
        DimensionManager.ToggleBlocked += OnToggleBlocked;
        Checkpoint.Reached += OnCheckpointReached;
    }

    void OnDisable()
    {
        PlayerController.Jumped -= OnJumped;
        DimensionManager.Changed -= OnDimensionChanged;
        DimensionManager.ToggleBlocked -= OnToggleBlocked;
        Checkpoint.Reached -= OnCheckpointReached;
        SetShowing(false);
    }

    // The volume is tested against the middle of the player each frame instead of trigger messages, because a player who starts
    // inside gets no enter and a respawn moves the player out without an exit.
    bool PlayerInside()
    {
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player == null || volume == null || !volume.enabled) return false;
        return volume.bounds.Contains(player.transform.position + Vector3.up * 0.9f);
    }

    void Update()
    {
        // A hide waits until the hint has been up for minSeconds.
        if (IsShowing && hidePending && Time.time >= shownAt + minSeconds) SetShowing(false);
        if (IsDone) return;
        inside = showWhen == ShowWhen.PlayerInside && PlayerInside();

        if (showWhen == ShowWhen.PlayerInside)
        {
            bool want = inside && ViewMatches();
            if (want && (!IsShowing || hidePending)) Show();
            else if (!want && IsShowing && !hidePending)
            {
                // Leaving is what a PlayerLeaves hint waits for. Any other hint shows again when the player comes back.
                if (hideWhen == HideWhen.PlayerLeaves && !inside) Complete();
                else Hide();
            }
            if (IsDone) return;
        }

        if (!IsShowing || hidePending) return;
        if (hideWhen == HideWhen.AfterSeconds && Time.time >= hideAt) Complete();
        else if (hideWhen == HideWhen.PlayerMoves && player != null)
        {
            Vector3 v = player.Velocity;
            if (new Vector2(v.x, v.z).magnitude > MoveSpeed) Complete();
        }
    }

    bool ViewMatches()
    {
        if (view == ViewFilter.Any) return true;
        bool is2D = DimensionManager.Mode == DimensionMode.Mode2D;
        return view == ViewFilter.Only2D ? is2D : !is2D;
    }

    void OnJumped(PlayerController _)
    {
        if (IsShowing && hideWhen == HideWhen.PlayerJumps) Complete();
    }

    void OnDimensionChanged(DimensionMode _)
    {
        if (IsShowing && hideWhen == HideWhen.PlayerSwitches) Complete();
    }

    void OnToggleBlocked(DimensionMode _)
    {
        if (showWhen == ShowWhen.SwitchRefused && !IsDone && ViewMatches()) Show();
    }

    void OnCheckpointReached(Checkpoint _)
    {
        if (showWhen == ShowWhen.CheckpointReached && !IsDone && ViewMatches()) Show();
    }

    void Complete()
    {
        IsDone = true;
        Hide();
    }

    void Show()
    {
        hidePending = false;
        SetShowing(true);
    }

    // The hint goes now when it has been up long enough, or at shownAt + minSeconds otherwise.
    void Hide()
    {
        if (!IsShowing) return;
        hidePending = true;
        if (Time.time >= shownAt + minSeconds) SetShowing(false);
    }

    void SetShowing(bool show)
    {
        if (!show) hidePending = false;
        if (IsShowing == show) return;
        IsShowing = show;
        showing.Remove(this);
        if (show)
        {
            showing.Add(this);
            // Game time, because the pause menu stops the clock and the hint should not run out behind it.
            shownAt = Time.time;
            hideAt = shownAt + seconds;
        }
        Changed?.Invoke();
    }
}
