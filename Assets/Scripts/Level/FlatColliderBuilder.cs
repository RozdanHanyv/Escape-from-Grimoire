using System.Collections.Generic;
using UnityEngine;

// Builds the 2D-mode collision: every World3D block under this Grid is projected onto the XY plane
// (its Z is ignored) and turned into box colliders stretched far along Z on the Flat2D layer.
// Adjacent cells are merged into rectangles (row runs first, then runs with the same x range stacked), so a wall of
// uniform width has no internal seams for the CharacterController to catch on. The cover is greedy and not minimal, and
// side faces can still have a seam where the width changes between rows. Built at runtime, so it always matches the painted level.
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

        // Split every row into horizontal runs, then stack runs that share the same x range on consecutive rows.
        var ys = new List<int>(rows.Keys);
        ys.Sort();
        var open = new Dictionary<(int x0, int x1), (int y0, int y1)>();
        foreach (int y in ys)
        {
            var next = new Dictionary<(int x0, int x1), (int y0, int y1)>();
            foreach (var run in RunsOf(rows[y]))
            {
                if (open.TryGetValue(run, out var span) && span.y1 == y - 1)
                {
                    next[run] = (span.y0, y);
                    open.Remove(run);
                }
                else
                {
                    next[run] = (y, y);
                }
            }
            // Whatever is still in "open" was not continued by this row (a different x range, or a gap row), so it is complete.
            foreach (var pair in open) AddRect(pair.Key.x0, pair.Key.x1, pair.Value.y0, pair.Value.y1, dst);
            open = next;
        }
        foreach (var pair in open) AddRect(pair.Key.x0, pair.Key.x1, pair.Value.y0, pair.Value.y1, dst);
    }

    static List<(int x0, int x1)> RunsOf(SortedSet<int> cells)
    {
        var runs = new List<(int x0, int x1)>();
        int start = int.MinValue, prev = int.MinValue;
        foreach (int x in cells)
        {
            if (start == int.MinValue) { start = prev = x; continue; }
            if (x == prev + 1) { prev = x; continue; }
            runs.Add((start, prev));
            start = prev = x;
        }
        if (start != int.MinValue) runs.Add((start, prev));
        return runs;
    }

    void AddRect(int xStart, int xEnd, int yStart, int yEnd, int layer)
    {
        int width = xEnd - xStart + 1;
        int height = yEnd - yStart + 1;
        var go = new GameObject($"Flat_y{yStart}-{yEnd}_x{xStart}-{xEnd}") { layer = layer, hideFlags = HideFlags.DontSave };
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(xStart + width * 0.5f, yStart + height * 0.5f, 0f);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(width, height, depth);
    }
}
