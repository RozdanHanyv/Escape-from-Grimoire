using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public enum FinishAction
{
    /// <summary>Reload the current scene, so the player is back at the start.</summary>
    RestartLevel,
    /// <summary>Load the scene named in Scene Name, e.g. the main menu.</summary>
    LoadSceneByName,
    /// <summary>Load the next scene in Build Settings, wrapping back to the first one.</summary>
    LoadNextBuildIndex,
}

// Trigger at the end of a stage. When the player touches it, the stage is finished and, after a short
// delay, the scene given by Action is loaded. Hook UI or sound up through On Finished or the static Reached event.
[RequireComponent(typeof(BoxCollider))]
public class FinishZone : MonoBehaviour
{
    /// <summary>Raised once when the player reaches the finish.</summary>
    public static event Action Reached;

    [SerializeField] FinishAction action = FinishAction.RestartLevel;
    [Tooltip("Used when Action is LoadSceneByName, for example MainMenu. The scene must be listed in Build Settings.")]
    [SerializeField] string sceneName = "MainMenu";
    [SerializeField, Min(0f)] float delay = 1f;
    [Tooltip("Turns the PlayerController off when the finish is reached, so the player stops responding to input.")]
    [SerializeField] bool freezePlayer = true;
    [SerializeField] UnityEvent onFinished;

    bool finished;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (finished) return;
        // The player is found by its controller, not by tag, so this works while the prefab is Untagged.
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        finished = true;
        if (freezePlayer) player.enabled = false;
        Reached?.Invoke();
        onFinished?.Invoke();
        StartCoroutine(LoadAfterDelay());
    }

    IEnumerator LoadAfterDelay()
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        Load();
    }

    void Load()
    {
        switch (action)
        {
            case FinishAction.LoadSceneByName:
                if (!string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName))
                {
                    SceneManager.LoadScene(sceneName);
                    return;
                }
                Debug.LogWarning($"FinishZone: scene '{sceneName}' is not in Build Settings, restarting the level instead.", this);
                Restart();
                return;

            case FinishAction.LoadNextBuildIndex:
                int count = SceneManager.sceneCountInBuildSettings;
                int next = SceneManager.GetActiveScene().buildIndex + 1;
                if (count > 0 && next >= count) next = 0;
                if (next >= 0 && next < count)
                {
                    SceneManager.LoadScene(next);
                    return;
                }
                Restart();
                return;

            default:
                Restart();
                return;
        }
    }

    void Restart()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
            return;
        }

#if UNITY_EDITOR
        // The scene is not in Build Settings: in the editor, reload it by path anyway.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        Debug.LogError($"FinishZone: scene '{scene.name}' is not in Build Settings, so it can't be reloaded.", this);
#endif
    }
}
