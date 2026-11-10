using System.Linq;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.Tilemaps;

// Helpers for painting cube levels: one Tilemap per Z layer under a Grid.
public static class LevelLayerMenu
{
    const string Prefix = "Layer_Z";

    static Grid FindGrid()
    {
        var active = GridPaintingState.scenePaintTarget;
        if (active != null)
        {
            var g = active.GetComponentInParent<Grid>();
            if (g != null) return g;
        }
        return Object.FindFirstObjectByType<Grid>();
    }

    static Tilemap[] Layers(Grid grid) =>
        grid.GetComponentsInChildren<Tilemap>(true)
            .Where(t => t.name.StartsWith(Prefix))
            .OrderBy(t => t.transform.localPosition.z)
            .ToArray();

    static void Activate(Tilemap t)
    {
        GridPaintingState.scenePaintTarget = t.gameObject;
        Selection.activeGameObject = t.gameObject;
        EditorGUIUtility.PingObject(t.gameObject);
    }

    [MenuItem("Tools/Level/Add Z Layer (front)")]
    static void AddLayerFront() => AddLayer(true);

    [MenuItem("Tools/Level/Add Z Layer (back)")]
    static void AddLayerBack() => AddLayer(false);

    static void AddLayer(bool front)
    {
        var grid = FindGrid();
        if (grid == null) { Debug.LogWarning("No Grid in scene."); return; }
        var layers = Layers(grid);
        int z = layers.Length == 0 ? 0
            : front ? Mathf.RoundToInt(layers.First().transform.localPosition.z) - 1
                    : Mathf.RoundToInt(layers.Last().transform.localPosition.z) + 1;

        var go = new GameObject(Prefix + z);
        Undo.RegisterCreatedObjectUndo(go, "Add Z Layer");
        go.transform.SetParent(grid.transform, false);
        go.transform.localPosition = new Vector3(0, 0, z);
        var tm = go.AddComponent<Tilemap>();
        tm.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
        go.transform.SetSiblingIndex(System.Array.IndexOf(Layers(grid), tm));
        Activate(tm);
    }

    [MenuItem("Tools/Level/Active Layer: Back (+Z) %#]")]
    static void NextBack() => Step(+1);

    [MenuItem("Tools/Level/Active Layer: Front (-Z) %#[")]
    static void NextFront() => Step(-1);

    static void Step(int dir)
    {
        var grid = FindGrid();
        if (grid == null) return;
        var layers = Layers(grid);
        if (layers.Length == 0) return;
        var current = GridPaintingState.scenePaintTarget;
        int i = System.Array.FindIndex(layers, t => t.gameObject == current);
        i = i < 0 ? 0 : Mathf.Clamp(i + dir, 0, layers.Length - 1);
        Activate(layers[i]);
    }
}
