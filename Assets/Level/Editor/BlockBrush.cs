using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEngine;

// GameObjectBrush hides asset instances from the Tile Palette dropdown.
// This subclass shows its assets (e.g. Assets/Level/Brushes/BlockBrush.asset) instead.
[CustomGridBrush(false, true, false, "Block Brush")]
[CreateAssetMenu(fileName = "BlockBrush", menuName = "Level/Block Brush")]
public class BlockBrush : GameObjectBrush
{
}

[CustomEditor(typeof(BlockBrush))]
public class BlockBrushEditor : GameObjectBrushEditor
{
}
