# Escape from Grimoire

A block-world platformer in Unity where the player switches between a 2D side view and a free 3D view. The level is built from cubes, and the same cubes work as a 3D level and as a flattened 2D level.

## How it plays

- The camera switches between a perspective view (raised, pitched down, never yawed) and an orthographic front view. The two views blend with a short transition.
- In 3D mode the player moves on the ground plane relative to the camera. In 2D mode the player moves left and right only, and the Z position is locked.
- In 2D mode every block is projected onto the front plane, so blocks that sit in different Z layers act as one wall. Switching to 2D is refused when the player would end up inside a projected block.
- A switch is ignored while the 0.6 second transition plays, and player input is frozen during it. A refused switch, to 2D or to 3D, shakes the camera sideways for 0.3 seconds, and nothing else happens yet.
- Three grimoire pages lie in `LevelTest`. Touching a page collects it, and the count shows in the top left corner. The exit portal at the far end opens the end screen only when the player has every page. The end screen stops the game, shows the time of the run and offers Next level, Retry, Main Menu and Exit for the mouse, as the controls below say.
- A gate block is solid in only one view. A 3D gate is drawn and solid in 3D and vanishes in 2D, and a 2D gate is the other way round. A switch is refused while the player overlaps a block that the new view would make solid.
- A player who falls 15 blocks below the last respawn point returns to it. The respawn point is the start position, or the last `Checkpoint` that the player touched.
- The capsule is 2 blocks tall and the jump height is set to 1.4 blocks, so a 1-block ledge needs a jump and a 2-block wall blocks the player.

## Stack

- Unity 6000.6.7f1 with the Universal Render Pipeline 17.6.0
- Input System 1.20.1
- 2D Animation 16.0.1 and 2D Tilemap Extras 9.0.1
- The "Wizard - 2D Character" asset for the player visual, kept in `Assets/ThirdParty/Wizard2DCharacter`
- Block and plant textures from the CrayonCraft resource pack by Happy_AlexRO, kept in `Assets/ThirdParty/CrayonCraft`
- The Annie Use Your Telescope font by Kimberly Geswein for the main menu, kept in `Assets/ThirdParty/AnnieUseYourTelescope`
- MCP for Unity (`com.coplaydev.unity-mcp`), a bridge that lets AI assistants control the editor. It is fetched from GitHub and pinned to one commit in `Packages/manifest.json` and `Packages/packages-lock.json`, so every machine gets the same code. To update it, change the commit in `Packages/manifest.json` and let Unity update the lock file.

The exact package versions are in `Packages/manifest.json`. The sounds and the other files from outside are listed in [docs/credits.md](docs/credits.md).

## Getting started

1. Install Git. Unity needs it to fetch the MCP for Unity package from its Git URL.
2. Install Unity 6000.6.7f1 with Unity Hub.
3. In Unity Hub, choose Add, then "Add project from disk", and select this folder.
4. Open `Assets/Scenes/LevelTest.unity` and press Play.

The first import takes a while, because Unity builds the `Library` folder, which is not part of the repository.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move | `W` `A` `S` `D` or the arrow keys | Left stick |
| Jump | `Space` | South button |
| Switch 2D and 3D | `Tab` | North button |
| Pause and resume | `Esc` | Start |

The menus are for the mouse only: the choice under the pointer is highlighted and a left click picks it, and no key or gamepad button picks a choice. The main menu has the title and the title art (`Assets/UI/MainMenuArt.png`) on the left and Enter, Credit and Exit on the right. Enter opens the list of the levels, where each level opens when the level before it is cleared, Credit shows the credits and Exit quits. `Esc` or Start pauses a level and resumes it, and the pause pop up offers Return, Main Menu and Exit. The end screen of a level shows the time and offers Next level, Retry, Main Menu and Exit, and Next level is greyed out on the last level. The settings screen still exists in the code, but no menu opens it for now. The pause key is read directly in code, and the other bindings are in `Assets/Input/InputSystem_Actions.inputactions`. That asset also holds the actions of the Unity template (Look, Attack, Interact, Crouch, Previous, Next and Sprint). No script reads them yet, and Interact shares the North button with the 2D and 3D switch.

## Project layout

- `Assets/Scripts/Core` holds `DimensionManager`, which owns the current mode, the transition value and the collision layer switching, `GameSettings`, the saved choices of the player, and `GameProgress`, the saved pages, best time and cleared mark of each level.
- `Assets/Scripts/Player` holds `PlayerController`, the movement on a `CharacterController`, and `PlayerRespawn`, which returns the player to the respawn point after a fall.
- `Assets/Scripts/Camera` holds `DimensionCamera`, the follow camera that blends between the two views, and `PlayerOutline`, which draws a white outline around the player, `PaperBackdrop`, the sheet of graph paper behind the level, and `PlayerShadow`, the soft shadow under the feet of the player.
- `Assets/Scripts/Level` holds `FlatColliderBuilder`, which builds the 2D collision from the cubes when the scene starts, `Checkpoint`, the trigger that sets the respawn point, and `PagePickup`, `ExitPortal` and `LevelProgress`, which make up the goal of a level, and `DimensionGate`, a block that is solid in only one view.
- `Assets/Scripts/UI` holds `LevelHud`, the page count, the timer and the end screen, `PauseMenu`, `MainMenu`, `SettingsMenu`, `UiBuilder`, which builds their canvases, and `OptionList` with `MenuOption`, the choices that the mouse picks.
- `Assets/Level` holds the level tools, which are the block, soil and plant materials, the brush, the palette and the editor menu. The scripts in `Assets/Level/Editor` build in their own editor only assembly, `EscapeFromGrimoire.LevelEditor`, so a change to a game script does not recompile them.
- `Assets/Prefabs` holds the prefabs, with `Player.prefab` at the top and `Level/Block.prefab` for the level blocks. `Level` also holds the other blocks, `CrackedStoneBricks`, `GrassBlock`, `Dirt` and `RootedDirt`, and the plants `ShortGrass` and `Lilac`.
- `Assets/Input` holds the input actions asset.
- `Assets/Scenes` holds `MainMenu`, `LevelTest`, `Level1`, `Level2`, `Level3`, `Level4`, `Level5`, `Level6`, `Level7` and `Level8`. The levels and the limits to design them by are in [docs/levels.md](docs/levels.md).
- `Assets/Settings` holds the Universal Render Pipeline assets and volume profiles.
- `Assets/UI` holds the art of the menus, such as `MainMenuArt.png`, the picture of the title.
- `Assets/Shaders` holds the shaders of the project, such as the outline of the player, with their materials in `Assets/Shaders/Resources`.
- `Assets/Tests` holds the play mode tests.
- `Assets/ThirdParty` holds assets from other authors, so they stay apart from the code and assets of this project.

## Editing the level

The level is a `Grid` with one `Tilemap` for each Z layer, named `Layer_Z<n>`. Blocks are painted with the Block Brush from the `Blocks` palette.

- `Tools/Level/Add Z Layer (front)` and `Tools/Level/Add Z Layer (back)` add a Tilemap in front of or behind the existing layers.
- `Tools/Level/Active Layer: Back (+Z)` and `Tools/Level/Active Layer: Front (-Z)` step through the layers. The shortcuts are `Ctrl+Shift+]` and `Ctrl+Shift+[`, and `Cmd+Shift` on macOS.

The collision layers are `World3D` for the blocks, `Flat2D` for the projected colliders and `Player` for the player. They are defined in `ProjectSettings/TagManager.asset`.

## Setting up a new level scene

`LevelTest` has everything below, and a new empty scene has none of it. A new level scene needs these objects.

- A `DimensionManager` with `InputSystem_Actions` assigned.
- Optional, a `LevelProgress` and a `LevelHud` on an object, with the scene in the build list, because Retry on the end screen reloads the scene by its build index, with `PagePickup` and `ExitPortal` prefabs from `Assets/Prefabs/Level`, and a `Checkpoint` prefab. Keep their colliders off the `World3D` and `Flat2D` layers.
- A `Grid` with the `FlatColliderBuilder` component, holding the `Layer_Z<n>` Tilemaps. Blocks must be on the `World3D` layer.
- The `Player` prefab, which is on the `Player` layer.
- A main camera with the `DimensionCamera` component, with the player as its target.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) for the branch, commit and pull request rules and for the Unity specific notes.

## License

This repository does not have a license file yet.
