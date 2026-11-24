# Escape from Grimoire

A block-world platformer in Unity where the player switches between a 2D side view and a free 3D view. The level is built from cubes, and the same cubes work as a 3D level and as a flattened 2D level.

## How it plays

- The camera switches between a perspective view (raised, pitched down, never yawed) and an orthographic front view. The two views blend with a short transition.
- In 3D mode the player moves on the ground plane relative to the camera. In 2D mode the player moves left and right only, and the Z position is locked.
- In 2D mode every block is projected onto the front plane, so blocks that sit in different Z layers act as one wall. Switching to 2D is refused when the player would end up inside a projected block.
- The capsule is 2 blocks tall and a jump reaches a little over 1 block, so a 1-block ledge needs a jump and a 2-block wall blocks the player.

## Stack

- Unity 6000.6.7f1 with the Universal Render Pipeline 17.6.0
- Input System 1.20.1
- 2D Animation 16.0.1 and 2D Tilemap Extras 9.0.1
- The "Wizard - 2D Character" asset for the player visual

The exact package versions are in `Packages/manifest.json`.

## Getting started

1. Install Unity 6000.6.7f1 with Unity Hub.
2. In Unity Hub, choose Add, then "Add project from disk", and select this folder.
3. Open `Assets/Scenes/LevelTest.unity` and press Play.

The first import takes a while, because Unity builds the `Library` folder, which is not part of the repository.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | `W` `A` `S` `D` or the arrow keys | Left stick |
| Jump | `Space` | South button |
| Switch 2D and 3D | `Tab` | North button |

The bindings are in `Assets/InputSystem_Actions.inputactions`.

## Project layout

- `Assets/Scripts/Core` holds `DimensionManager`, which owns the current mode, the transition value and the collision layer switching.
- `Assets/Scripts/Player` holds `PlayerController`, the movement on a `CharacterController`.
- `Assets/Scripts/Camera` holds `DimensionCamera`, the follow camera that blends between the two views.
- `Assets/Scripts/Level` holds `FlatColliderBuilder`, which builds the 2D collision from the cubes when the scene starts.
- `Assets/Level` holds the level tools, which are the block prefab, the material, the brush, the palette and the editor menu.
- `Assets/Scenes` holds `LevelTest` and `SampleScene`.

## Editing the level

The level is a `Grid` with one `Tilemap` for each Z layer, named `Layer_Z<n>`. Blocks are painted with the Block Brush from the `Blocks` palette.

- `Tools/Level/Add Z Layer (front)` and `Tools/Level/Add Z Layer (back)` add a Tilemap in front of or behind the existing layers.
- `Tools/Level/Active Layer: Back (+Z)` and `Tools/Level/Active Layer: Front (-Z)` step through the layers. The shortcuts are `Ctrl+Shift+]` and `Ctrl+Shift+[`.

The collision layers are `World3D` for the blocks, `Flat2D` for the projected colliders and `Player` for the player. They are defined in `ProjectSettings/TagManager.asset`.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the branch, commit and pull request rules and for the Unity specific notes.

## License

This repository does not have a license file yet.
