using System.Collections.Generic;
using UnityEngine;

// Builds the 2D-mode collision: every World3D block under this Grid is projected onto the XY plane
// (its Z is ignored) and turned into box colliders stretched far along Z on the Flat2D layer.
// Adjacent cells in a row are merged into one collider. Built at runtime, so it always matches the painted level.
[DefaultExecutionOrder(-200)]
public class FlatColliderBuilder : MonoBehaviour
{
    [SerializeField] string sourceLayer = "World3D";
    [SerializeField] string flatLayer = "Flat2D";
    [SerializeField, Min(1f)] float depth = 1000f;

    Transform root;

    public int ColliderCount => root != null ? root.childCount : 0;

    void Awake() => Rebuild();

    public void Rebuild()
    {
        int src = LayerMask.NameToLayer(sourceLayer);
        int dst = LayerMask.NameToLayer(flatLayer);
        if (src < 0 || dst < 0)
        {
            Debug.LogError($"FlatColliderBuilder: layer '{sourceLayer}' or '{flatLayer}' is missing.", this);
            return;
        }

        // Collect occupied (x, y) cells from every source box collider, ignoring Z.
        var rows = new Dictionary<int, SortedSet<int>>();
        foreach (var box in GetComponentsInChildren<BoxCollider>())
        {
            if (box.gameObject.layer != src) continue;
            Transform t = box.transform;
            Vector3 center = t.TransformPoint(box.center);
            Vector3 size = Vector3.Scale(box.size, t.lossyScale);
            int x0 = Mathf.RoundToInt(center.x - Mathf.Abs(size.x) * 0.5f);
            int x1 = Mathf.RoundToInt(center.x + Mathf.Abs(size.x) * 0.5f);
            int y0 = Mathf.RoundToInt(center.y - Mathf.Abs(size.y) * 0.5f);
            int y1 = Mathf.RoundToInt(center.y + Mathf.Abs(size.y) * 0.5f);
            for (int y = y0; y < y1; y++)
            {
                if (!rows.TryGetValue(y, out var row)) rows[y] = row = new SortedSet<int>();
                for (int x = x0; x < x1; x++) row.Add(x);
            }
        }

        if (root != null) Destroy(root.gameObject);
        var go = new GameObject("FlatColliders") { layer = dst, hideFlags = HideFlags.DontSave };
        root = go.transform;
        root.SetParent(transform, false);
        root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        root.localScale = Vector3.one;

        // One collider per horizontal run of adjacent cells.
        foreach (var pair in rows)
        {
            int y = pair.Key;
            int start = int.MinValue, prev = int.MinValue;
            foreach (int x in pair.Value)
            {
                if (start == int.MinValue) { start = prev = x; continue; }
                if (x == prev + 1) { prev = x; continue; }
                AddRun(start, prev, y, dst);
                start = prev = x;
            }
            if (start != int.MinValue) AddRun(start, prev, y, dst);
        }
    }

    void AddRun(int xStart, int xEnd, int y, int layer)
    {
        int length = xEnd - xStart + 1;
        var go = new GameObject($"Flat_y{y}_x{xStart}-{xEnd}") { layer = layer, hideFlags = HideFlags.DontSave };
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(xStart + length * 0.5f, y + 0.5f, 0f);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(length, 1f, depth);
    }
}
