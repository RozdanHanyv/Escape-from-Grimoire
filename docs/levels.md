# Levels

This page lists the level scenes and the limits to design them by. The scenes are in `Assets/Scenes` and are in the build list of `ProjectSettings/EditorBuildSettings.asset`. The main menu loads the scene after it in that list.

| Scene | What it is |
| --- | --- |
| `MainMenu` | The title screen. |
| `LevelTest` | A small test level with one of each object. The play mode tests of the scene use it. |
| `Level1` | The first real level, 140 blocks long on 13 lanes, made by FhmiSddq. |
| `Level2` | "Gate Hall", about 100 blocks long on 5 lanes, with 5 pages. It teaches the lane wall, the 2D bridge, the 3D pedestal, the stair that exists only in 2D and the spike field. |

## Limits of the player

These numbers come from the `Player` prefab (`jumpHeight` 1.2, `moveSpeed` 5, `gravity` 25, capsule 1.9 high and 0.7 wide). Design inside them, because a puzzle that needs more cannot be solved.

- A jump rises 1.2 blocks, so the player climbs a step of 1 block and cannot climb a wall of 2.
- A jump on flat ground covers about 3.1 blocks sideways, so a gap of 3 blocks can be crossed and a gap of 4 cannot. A gap that ends higher than it starts is shorter, a rise of 1 block leaves about 2.2 blocks.
- A hazard is 0.5 high. The player stays above that for about 0.47 seconds of a jump, which is 2.4 blocks of travel. One hazard (1 block wide, 1.7 blocks with the capsule) can be jumped over. Two hazards side by side (2.7 blocks) cannot, so keep a gap between them.
- The capsule needs about 2 blocks of free height above a surface to stand on it. Surfaces that are one block above each other over the same X range cannot be used as a stair.
- A page trigger is 1 block high. A player standing on a surface at height `h` reaches a page whose trigger bottom is below `h + 1.9 + 1.2` in the air.

## How a puzzle forces a view

- A wall that spans every lane but one blocks 2D, because the 2D view flattens all lanes into one. In 3D the player walks around it through the open lane.
- A `Gate2D` is solid only in 2D and a `Gate3D` only in 3D, see the section on gates in `architecture.md`. A pit with a `Gate2D` bridge forces 2D, and a pedestal made of a `Gate3D` forces 3D.
- A stair whose steps sit in lanes that are 4 apart is climbed in 2D, where every lane is flattened, and not in 3D, where the sideways jump between two steps is longer than the player can make.
- A field of hazards wider than the jump forces the player over a `Gate2D` bridge that sits above it.
- A trigger on the Default layer, such as a hazard, a checkpoint or the exit, works in both views. Its Z size has to cover all the lanes of the level.

## Building a level

1. Copy a level scene that has a player, a camera, a `DimensionManager`, a `LevelProgress` with a `LevelHud` and a `Grid` with the `FlatColliderBuilder`.
2. Paint blocks into the `Layer_Z<n>` tilemaps with the block brush, or place `Block` prefabs below them at `(x + 0.5, y + 0.5)` in the layer. The layer object is at Z = n.
3. Place the prefabs from `Assets/Prefabs/Level` outside the `Grid`. They are `Page`, `ExitPortal`, `Checkpoint`, `Hazard`, `Gate2D`, `Gate3D` and `MovingPlatform`.
4. Add the scene to the build list.
5. Write a test that plays each puzzle. `LevelBot` in `Assets/Tests/PlayMode` loads a scene, teleports the player to a section and walks it with the debug input, and `LevelTwoTests` is an example. Test the view that solves a puzzle and, where a wrong view could work by accident, test that it does not.
