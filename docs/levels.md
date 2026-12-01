# Levels

This page lists the level scenes and the limits to design them by. The scenes are in `Assets/Scenes` and are in the build list of `ProjectSettings/EditorBuildSettings.asset`. Enter on the main menu opens the list of the levels. The list shows the scenes that have a title in `LevelCatalog`, in the order of the build list. Level 1 is always open, and every other level opens when the level before it is cleared.

| Scene | What it is |
| --- | --- |
| `MainMenu` | The title screen. Enter opens the list of the levels, and a level of the list loads when the level before it is cleared. The end screen of a level offers Next level, which loads the level after it in the list. |
| `LevelTest` | A small test level with one of each object. The play mode tests of the scene use it. |
| `Level1` | The first real level, about 140 blocks long on 13 lanes, made by FhmiSddq. Its maze and its start and checkpoint platforms reach down to y -3, see the section on blocks. |
| `Level2` | "Gate Hall", about 100 blocks long on 5 lanes, with 5 pages. It teaches the lane wall, the 2D bridge, the 3D pedestal, the stair that exists only in 2D and the spike field. |
| `Level3` | About 110 blocks long on 5 lanes, with 5 pages and 5 checkpoints. It teaches the moving platform over a pit and over a spike field, two lifts that carry the player up a tower, a 2D bridge between two towers, a hazard run and a 3D pedestal. |
| `Level4` | "Timing Hall", about 100 blocks long on 5 lanes, with 5 pages and 6 checkpoints. Its ferries and its lift run in lane 4, four lanes away from the ledge the player stands on, so they can only be boarded in 2D. It teaches boarding a ferry at the dock, riding a lift to a tower top, switching back to 3D to go through the door of a lane wall, jumping a patrolling spike on a 2D bridge at the right moment, and an end run with two patrolling spikes. |
| `Level5` | "Gate Maze", about 100 blocks long on 5 lanes, with 5 pages and 6 checkpoints. It has twelve gates and teaches switching views on the plain floor between them. It has three walls that are solid in only one view, a 2D bridge and a 3D bridge over two pits with an island to switch on, a stair that exists only in 2D that leads to a ledge with a wall that is passed in 3D, and three end walls in a row. |
| `Level6` | "Hazard Garden", about 104 blocks long on 5 lanes, with 5 pages and 9 checkpoints. It has six weave fields, a wall that is solid in only 3D with a single hazard behind it, and a 9 block pit with a bridge that exists only in 2D. It teaches that a hazard kills only in its own lane in 3D, so the player weaves through the free lanes of a field, and that the same field is a wall of hazards in 2D. The single hazard behind the wall can also be walked around in 3D. |
| `Level7` | "The Long Way", about 114 blocks long on 5 lanes, with 5 pages and only 5 checkpoints. It is the first hard level. It chains five weave fields whose corridors shift from side to side (one right after the start and one right after the second ferry), a 2D bridge with two hazards on it, a chain of three walls that are solid in 3D, then 2D, then 3D again with a hazard behind each of them, and two ferries over 10 block pits with an island between them. A death sends the player back to the last checkpoint, so a mistake costs up to about 30 blocks of replay. |
| `Level8` | "The Grimoire", about 124 blocks long on 5 lanes, with 5 pages and only 4 checkpoints. It is the hardest level. It adds sweepers, bars of four hazards that move across the lanes. In 3D a sweeper kills only in the lane it is in, so the player waits at the edge of the floor and crosses right behind it, and in 2D it is a wall of hazards that is too wide to jump. The level has five sweepers (two at the start and three in a row), two weave fields, a chain of two walls with a hazard between them, and two ferries over 10 block pits. A death sends the player back to the last checkpoint, which can be up to 35 blocks away. |

## Level names

Each level has a title in `LevelCatalog` (`Assets/Scripts/UI/LevelCatalog.cs`). The level shows it after the number, such as "Level 2: Gate Hall", in the top left corner under the page count, with a black outline. The test scene `LevelTest` has no title, so it shows nothing there. A level that is not in the table shows only its number, and a test fails when a level of the build list has no title. Add the title when you add the scene, and keep every title unique.

## Limits of the player

These numbers come from the `Player` prefab (`jumpHeight` 1.2, `moveSpeed` 5, `gravity` 25, capsule 1.9 high and 0.7 wide). Design inside them, because a puzzle that needs more cannot be solved.

- The prefab asks for a jump of 1.2 blocks, and the fixed physics step makes the real apex about 1.1. The player climbs a step of 1 block and cannot climb a wall of 2.
- A jump on flat ground covers about 3.0 blocks sideways, so a gap of 3 blocks can be crossed and a gap of 4 cannot. A gap that ends higher than it starts is shorter, a rise of 1 block leaves about 2.0 blocks.
- A hazard is 0.5 high. The player stays above that for about 0.47 seconds of a jump, which is 2.4 blocks of travel. One hazard (1 block wide, 1.7 blocks with the capsule) can be jumped over. Two hazards side by side (2.7 blocks) cannot, so keep a gap between them.
- The capsule needs about 2 blocks of free height above a surface to stand on it. Surfaces that are one block above each other over the same X range cannot be used as a stair.
- A page trigger is 1 block high and 1.5 blocks deep in Z, so a level with several lanes has to widen it, or the page is only collected in the lanes near its Z. A player standing on a surface at height `h` reaches a page whose trigger bottom is below about `h + 1.9 + 1.1` in the air.

## How a puzzle forces a view

- A wall that spans every lane but one blocks 2D, because the 2D view flattens all lanes into one. In 3D the player walks around it through the open lane.
- A `Gate2D` is solid only in 2D and a `Gate3D` only in 3D, see the section on gates in `architecture.md`. A pit with a `Gate2D` bridge forces 2D, and a pedestal made of a `Gate3D` forces 3D.
- A stair whose steps sit in lanes that are 4 apart is climbed in 2D, where every lane is flattened, and not in 3D, where the sideways jump between two steps is longer than the player can make.
- A flat ledge in a lane 4 apart (a gap of 3 blocks across the lanes) can still be jumped in 3D, so a platform that must be reached only in 2D also needs its floor in the other lanes to end at least 4 blocks before it. Level4 does that for its ferries and its lift.
- A field of hazards wider than the jump forces the player over a `Gate2D` bridge or a moving platform that sits above it, when the field fills every lane, see the next point.
- A hazard kills in 3D only in the lane of its red block, so a player can step to another lane and walk past it. In 2D it kills at any depth. A field of hazards that must stay an obstacle in 3D needs a hazard in every lane that has a floor. The spike field of `Level2` and the one of `Level3` (7 blocks wide each) have a hazard in each of the 5 lanes. The single hazards of those levels and the patrols of `Level4` stay in lane 0, so they can be sidestepped on purpose. Unity also wrote the default values of the two new `DeathZone` fields into the pit zones of both scenes, which does not change them.
- A sweeper is a `MovingPlatform` with no block and four `Hazard` prefabs as children, and it moves along Z over all five lanes. Its hazards limit their depth to their lane in 3D, and the zone follows the bar every physics step, so a player who stands still in a lane the bar moves into is killed. Wait at the edge of the floor, let the bar pass, and cross behind it. The sweepers of `Level8` move 4 blocks across all five lanes at 3 blocks per second and wait 0.2 seconds at each end, and the gaps between them are 2 blocks wide or more.
- A weave field is four blocks wide and has hazards in three lanes, with the other two lanes next to each other as the corridor. In 3D the player walks through the corridor, and in 2D the field is a wall of hazards that is too wide to jump. Leave a corridor of two lanes, which gives the center of the capsule 1.4 blocks to move in. With one free lane it has only about 0.2 blocks of room on each side, which a person cannot hit. `Level6` uses six of them.
- A trigger on the Default layer, such as a hazard, a checkpoint or the exit, works in both views. Its Z size has to cover all the lanes of the level. The default `Checkpoint` and `ExitPortal` cover 5 lanes from a root at Z 0, and the default `Hazard` trigger is 10 blocks deep, so a wider level needs them resized.

## Building a level

1. Copy a level scene that has a player, a camera, a `DimensionManager`, a `LevelProgress` with a `LevelHud` and a `Grid` with the `FlatColliderBuilder`.
2. Paint blocks into the `Layer_Z<n>` tilemaps with the block brush, or place `Block` prefabs below them at `(x + 0.5, y + 0.5)` in the layer. The layer object is at Z = n.
3. Place the prefabs from `Assets/Prefabs/Level` outside the `Grid`. They are `Page`, `ExitPortal`, `Checkpoint`, `Hazard`, `Gate2D`, `Gate3D` and `MovingPlatform`. The block prefabs `CrackedStoneBricks`, `GrassBlock`, `Dirt` and `RootedDirt` go below the `Grid` like `Block`, and `ShortGrass` may sit on a layer as a plant.
4. Add the scene to the build list.
5. Write a test that plays each puzzle. `LevelBot` in `Assets/Tests/PlayMode` loads a scene, teleports the player to a section and walks it with the debug input, and `LevelTwoTests` is an example. Test the view that solves a puzzle and, where a wrong view could work by accident, test that it does not.

## Blocks

The blocks and the plants use textures from the CrayonCraft pack in `Assets/ThirdParty/CrayonCraft`.

- `Block` is the stone brick block. `CrackedStoneBricks`, `Dirt` and `RootedDirt` are the same cube with another material, and they keep the fileIDs of `Block.prefab`, so a block in a scene changes kind when the GUID of its prefab changes.
- `GrassBlock` keeps the box collider of `Block` and draws its six faces with quads, grass on top, dirt below and grass sides around, because a cube mesh has one material for all faces.
- `ShortGrass` and `Lilac` are plants, two quads crossed at 45 degrees with a cut out material. They have no collider and stay on the Default layer, so the player walks through them and `FlatColliderBuilder` never turns them into a 2D wall. The lilac is 2 blocks tall and marks every checkpoint, through the `Checkpoint` prefab and on the four checkpoints of Level1, which are not prefab instances.

Level1 shows them like this. The maze (x 80 to 104, every lane) and the start and checkpoint platforms (x 0 to 5, 22 to 27 in lane 3, 36 to 41, 68 to 73 and 105 to 110, lanes 0 to 8) reach down to y -3, just above the death zone, so they do not float. Only the blocks that the camera can see were added: a column is filled when the column in front of it or beside it is not part of the platform. The inside and the back are hollow, so a removed front block shows the hollow. The start and checkpoint platforms have a grass top over dirt, with rooted dirt in about half of the first layer, a quarter of the second and a tenth of the rest, and short grass on about a quarter of the grass tops. About 15 percent of the other bricks, the maze and the spiral tower among them, are cracked. The kinds were picked from a fixed seed. The stepping stones at x 51, 52 and 55 stay one block thick, because the 2D view flattens the lanes and a deeper stone would close the 2D path on the floor at y -3 under them. `LevelOneTests` checks the platforms, that path and the plants.

Level2 to Level8 draw the blocks of their `Grid` with `GrassBlock`, one layer of blocks as the levels were built. The three lift pillars (`Column`, two in Level3 and one in Level4), which are prefab instances outside the `Grid` with their own material, keep the stone `Block`. The only plants in these scenes are the lilacs of the checkpoints, and there is no `ShortGrass` yet.

## The sky

Levels 1 to 5 and the main menu use one painted day sky, `Sky0002_Day` from the QMS Cartoon Skybox Pack FREE in `Assets/ThirdParty/QmsCartoonSkybox`. A scene uses it when its `RenderSettings` skybox points at that material and its camera clears to the skybox in the scene asset. While `PaperBackdrop` shows its sheet, it sets the camera to clear to the paper color instead, and gives the clear back when the sheet hides. `LevelTest` keeps the default sky. The title screen of the menu covers the sky with plain black, as the menu design has it. The credits screen shows the sheet of graph paper in place of the sky, with a dark panel under its text. The ambient light of a level comes from its sky, so a darker sky also makes the level darker and needs the ambient light retuned. The pack is under the Asset Store terms, see `docs/credits.md`. In the levels a sheet of graph paper (`PaperBackdrop`, see `architecture.md`) covers the sky and the camera does not draw the sky, while the sky still lights the level.
