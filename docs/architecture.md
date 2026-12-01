# Architecture

The game is one level that can be played in two ways. In 3D mode the player walks through the cubes with a perspective camera. In 2D mode the same cubes are flattened onto the front plane, and the player walks along them with an orthographic camera. This page explains how the runtime scripts make that work together.

## Components

| Script | Lives on | Job |
| --- | --- | --- |
| `DimensionManager` | An empty object in the scene | Holds the current mode and the transition value, switches the collision layers, and runs the checks before a switch. |
| `PlayerController` | The `Player` prefab | Moves a `CharacterController` and registers the check that refuses an unsafe switch to 2D. |
| `DimensionCamera` | The main camera | Follows the player and blends between the perspective view and the orthographic view. |
| `FlatColliderBuilder` | The `Grid` that holds the level | Builds the 2D collision from the cubes when the scene starts. |
| `PlayerRespawn` | The `Player` prefab | Moves the player back to the respawn point after a fall. |
| `Checkpoint` | A trigger volume in the level | Makes the player respawn at its spawn point after the player touches it. |
| `MovingPlatform` | A block outside the `Grid` | Slides between two points and carries the player in both views. |
| `DeathZone` | A trigger volume in the level | Sends the player to the respawn point on touch. The `Hazard` prefab is a `DeathZone` over a red block. |
| `LevelProgress`, `PagePickup`, `ExitPortal` | The level scene | Count the pages and the time, collect the pages, decide when the level is complete and save the result with `GameProgress`. |
| `LevelHud` | The level scene | Shows the page count, the level title, the timer, the list of controls, the exit hint, the line of the current tutorial hint and the end screen with the time, Next level, Retry, Main Menu and Exit. |
| `TutorialHint` | A trigger volume in the level, or any object | Teaches one control where the level needs it, through a line at the bottom of `LevelHud`, and hides for good once the player does what it asks. |
| `PauseMenu` | Creates itself when play starts | Pauses a level with `Esc` or Start and offers Return, Main Menu and Exit in a pop up for the mouse. |
| `MainMenu` | The `MainMenu` scene | Shows the title of the menu design, with the name of the game, the title art and Enter, Credit and Exit for the mouse, the list of the levels and the credits. Enter opens the list of the levels. |
| `LevelCatalog` | A static class | Holds the title of each level for the corner of the level. |
| `DimensionGate` | A block outside the `Grid` | Makes a block solid and visible in only one of the two views. |
| `AudioFeedback` | Creates itself when play starts | Plays a short sound for a switch, a refused switch, a death, a respawn, a new checkpoint, a jump, a landing, a footstep, a page, a refused exit and the end of a level. |
| `PlayerOutline` | Creates itself when play starts | Draws a white outline around the whole silhouette of the player, like a paper cut out. |
| `PaperBackdrop` | Creates itself when play starts | Puts a sheet of graph paper behind the level in place of the sky. |
| `PlayerShadow` | Creates itself when play starts | Draws a soft shadow on the ground under the feet of the player. |
| `MusicPlayer` | Creates itself when play starts | Loops one music track in every scene, with a short fade-in. |
| `SettingsMenu` | Creates itself when play starts | Shows the settings screen. No menu opens it for now. It sets the music volume, the effects volume, fullscreen and the camera shake. |

The scripts talk through static members of `DimensionManager`, so there are almost no scene references between them. The camera has its target, and the manager and the player each have the input asset. The player also holds a camera transform for its 3D movement and falls back to `Camera.main` when it is empty.

## Layers and collision

Three layers drive everything.

- `World3D` holds the cube colliders of the level.
- `Flat2D` holds the projected colliders that `FlatColliderBuilder` creates.
- `Player` is the layer of the player.

`DimensionManager` changes the collision matrix with `Physics.IgnoreLayerCollision` each time the mode changes.

| Mode | Player and `World3D` | Player and `Flat2D` |
| --- | --- | --- |
| 3D | Collide | Ignored |
| 2D | Ignored | Collide |

The manager restores the 3D setting when it is destroyed, because `IgnoreLayerCollision` edits the project collision matrix in the editor and the change would stay after Play mode. If one of the three layers does not exist, the manager does nothing and the collision stays as it was.

## Switching modes

A switch starts in `DimensionManager.Toggle()`, which the `ToggleDimension` input action calls.

1. The call is ignored while a transition plays.
2. The functions in the static list `DimensionManager.Validators` are asked in order whether the target mode is allowed. The first one that says no stops the check, the event `ToggleBlocked` is raised and the switch does not happen. `DimensionCamera` listens to that event and shakes the camera sideways for a short time (see the camera section). Nothing else listens, so there is no sound and no message yet.
3. `SetMode` stores the new mode, changes the collision layers and raises the event `Changed`.

`PlayerController` adds one validator while it is enabled. It refuses a switch to 2D when the player capsule would overlap a `Flat2D` collider. That happens when a block in another Z layer lines up with the player seen from the front. It refuses a switch to 3D when the capsule would overlap a `World3D` collider. A normal block does not cause that, because its projected copy would have stopped the player in 2D first, so a `DimensionGate` that is solid in 3D is the usual cause. A `World3D` collider that `FlatColliderBuilder` skips can cause it too, such as a box that was inactive at the start, a collider that is not a box, or one outside the `Grid`. The capsule is shrunk a little for these tests, so standing on the floor or touching a wall does not count as an overlap.

`SetMode` also exists to force a mode. It skips the validators and it is not stopped by a transition in progress. When the scene has no player, nothing refuses a switch to 2D, because the player is the only validator. If the action `Player/ToggleDimension` is missing from the input asset, the manager logs a warning and the key does nothing.

## Dimension gates

A `DimensionGate` is a block that is solid in only one of the two views. Its `solidIn` field names the view. The gate moves its colliders to `World3D` for a 3D gate and to `Flat2D` for a 2D gate, and the collision table above does the rest. The player ignores a 3D gate in 2D, and a 2D gate in 3D.

- The renderers of the gate are on only in the view where it is solid, so the player sees what can be stood on. In the other view a thin outline of the gate shows where it stands, so the player can see what to switch for. The outline is six thin `LineRenderer` strokes along the twelve edges of the box around the gate. Two closed loops draw the front and the back, and four single segments draw the edges along Z, so the straight-on 2D camera never sees a stroke turn back on itself. The color is the color of the gate made darker, so that it is easier to see against the sky and the pale blocks. It is not as strong as a solid gate, and on the darker sky and the sea it is only moderately visible. It is built once when the gate wakes up, so a gate must not move or turn. Clear `showOutline` on a gate that should not have one. The outline has no collider. The change happens when the mode changes, before the transition finishes. The width is the field `outlineWidth`, 0.08 blocks by default and 0.16 on the `Gate3D` prefab, because its orange line has the least contrast against the sky in 2D. A wider line stands further out, by half its width (and never less than 0.04), so its inner edge stays flush with the gate. A wider line is easier to spot but has the same contrast, which stays below 3 to 1 for the orange line against the sea behind some gates.
- A gate must stay outside the `Grid`. `FlatColliderBuilder` projects the `World3D` colliders below the `Grid`, and a gate that was projected would be solid in 2D as well. The gate logs a warning when it finds itself below the builder.
- The gate acts on every collider and renderer below it, including triggers and a renderer that another script turned off, so it should be a plain block.
- A 2D gate is a real block in 2D, so a switch to 2D is refused while the player overlaps it, like for a projected block. A switch to 3D is refused while the player overlaps a 3D gate.
- A gate that vanishes under the player at a switch leaves the player on whatever the new view has, and the player falls when nothing is there.
- The prefabs `Gate2D` (blue) and `Gate3D` (orange) in `Assets/Prefabs/Level` hold one gate with a unit cube. Scale the root to size a gate. `LevelTest` uses one `Gate2D` block at x = 9.5 as a step that exists only in 2D, next to the three block column at x = 10.5, so the player climbs the step and then the column to Page 2 at y = 5. It also has one `Gate3D` pedestal under Page 3. A plain jump in 3D cannot reach either page. Every standing surface of a stair needs about 2 blocks of free height above it for the capsule, so gates must not be stacked one block apart over the same x range. `LevelTestSceneTests` plays the real scene to keep Page 2 reachable in 2D and out of reach in 3D.
- `SetSolidIn` changes the view of a gate from code and moves the colliders again.

## Moving platforms and hazards

A `MovingPlatform` is a block that slides between its start and `start + travel`, waits at each end, and goes back. It needs a child with a `BoxCollider` on the `World3D` layer, which is the platform in 3D. At start the platform builds a second `BoxCollider` on the `Flat2D` layer below that child, stretched along Z like the colliders of `FlatColliderBuilder`, so the platform is solid in 2D as well and the copy moves with the block. The prefab is `Assets/Prefabs/Level/MovingPlatform.prefab` and the green block is 2 by 0.5 by 1.5.

- Keep the platform outside the `Grid`. `FlatColliderBuilder` projects the colliders once, at start, so a moving block below it would leave its copy behind.
- Use a travel with Z at 0 for a platform that the player uses in 2D, because the player is locked to one Z there.
- The platform moves in `FixedUpdate` and keeps `Delta`, the move of the last step. `PlayerController.OnControllerColliderHit` remembers an up facing surface that belongs to a platform, and the next `FixedUpdate` adds `Delta` to the move of the player. A player that jumps off stops being carried after one step.
- The platform runs before the player in each physics step (`DefaultExecutionOrder(-50)`) and syncs its colliders with `Physics.SyncTransforms` right after it moves, so the player moves against the new position of the platform and not the old one.
- The platform starts from where it stands when it is enabled, so a platform that was placed by code after `Awake` starts from the new place. A disabled platform stops, and its `Delta` is zero, so a player on it is not carried on.
- The `Block` child may be scaled. Do not rotate it around X or Y, because its 2D copy is long along the local Z axis of the block.
- The platform does not push the player sideways out of its way. A platform that closes on a wall presses the player into it through the normal collision.
- `Teleport` clears the platform, so a respawn does not carry a player that was on one.
- A lift that rises from a floor needs a `PlatformColumn` on a second child, so the space under a raised lift is solid and nobody can stand under it. The column hangs from the underside of the body and stretches every physics step so its bottom stays at a fixed height, inside the floor or at the bottom of a pit. It runs right after the platform (`DefaultExecutionOrder(-49)`) and syncs the colliders again. Its fields are `body`, the block that is the body of the platform, and `bottomY`, the world height of the bottom, which is 0.5 in Level3. Give it the material of the body and make it 0.02 smaller than the body on each side in X and Z, so the part inside the floor does not share a face with the floor and flicker. `MovingPlatform` makes a 2D copy of every `World3D` box below it, so the column gets its own 2D copy that stretches with it. The column updates only in play mode, so after a change to a lift in the editor, press Play to see it. `Configure` sets both fields from code. Level3 uses it on `Lift_Tower` and `Lift_Bridge`. Level4 uses it on its `Lift_Tower` with `bottomY` at -3, the height of the death zone, because that lift rises over a pit and not out of a floor.

A hazard is a `DeathZone`, a trigger that calls `PlayerRespawn.Respawn` on touch. The `Hazard` prefab puts one over a low red block. The trigger is 1 wide, 0.5 high and 10 long along Z, so it reaches the lanes from Z = -5 to 5, and the red block is 0.9 by 0.5 by 0.9. A trigger on the Default layer works in both views, but it is not projected like a block, so a hazard in a level with more lanes needs a longer trigger. The `Hazard` prefab sets `limitDepthIn3D`, so in 3D the zone only kills a player whose capsule overlaps the lane of the red block (`depthIn3D`, 0.9 blocks, centered on the trigger). A player who steps to another lane walks past it, and the zone checks every physics step, so a player who steps into the lane from beside it still dies. Enter and Stay can both fire for one overlap, so a lane limited zone respawns the player at most once for each physics step. In 2D the view is flat and the zone kills at any depth. A pit `DeathZone` leaves `limitDepthIn3D` off and kills in every lane. `LevelTest` has a hazard at x = 4.5 before the step to the column and a lift at x = 0.9 that rises 2 blocks and shows the carry.

## The transition

`DimensionManager.Blend2D` runs from 0 (fully 3D) to 1 (fully 2D). It moves toward the target at a constant speed, so a full switch takes `transitionDuration`, which is 0.6 seconds by default. It uses unscaled time, so it keeps moving when `Time.timeScale` is 0. `IsTransitioning` is true while the blend has not reached its target.

During a transition the player ignores the move and jump input, and gravity keeps working. The input is frozen so that the player does not walk while the view is changing. The blend uses unscaled time so that a pause with `Time.timeScale` at 0 does not freeze a switch halfway.

## The camera

`DimensionCamera` reads `Blend2D`, applies a smooth step to it and uses the result for everything.

- The position blends between the 3D offset and the 2D offset from the smoothed focus point, which follows the target with `SmoothDamp`.
- The rotation only pitches, and never yaws. The 3D view is a one-point perspective, and the 2D view looks straight ahead.
- The projection blends from perspective to orthographic through the projection matrix. A plain blend of the two matrices would keep almost all of the perspective until the very end, so the blend weight uses the distance to the focus point. The remaining perspective then falls off evenly. Outside the transition the camera uses the normal perspective or orthographic mode.
- When `ToggleBlocked` is raised, the camera adds a sideways offset that swings 8 times a second, peaks at about 0.25 blocks and fades out linearly over 0.3 seconds. It uses unscaled time like the transition. A new refusal during a shake restarts it.

The offsets, the pitch, the field of view, the orthographic size and the shake values are serialized fields. The values in the scene replace the defaults in the script. The current scene has no shake values yet, so it uses the script defaults.

## The player outline

`PlayerOutline` draws a white ring around the player, in the style of a paper cut out or a sticker. The player is a rig of 14 sprites (`Assets/ThirdParty/Wizard2DCharacter`), so an outline per sprite would also draw lines between the limbs and the body. The outline follows the whole silhouette instead.

1. A second camera, `SilhouetteCamera`, renders only the `Player` layer into a texture the size of the screen, on a clear background, before the level camera renders.
2. Right before it renders (`RenderPipelineManager.beginCameraRendering`), it copies the position, the rotation, the clip planes and the projection matrix of the level camera. That runs after every `LateUpdate`, so it follows `DimensionCamera` through the shake and the blend between 2D and 3D, when the level camera uses a blended matrix.
3. A quad in the world, `OutlineQuad`, draws the texture with the `EscapeFromGrimoire/PlayerOutline` shader (`Assets/Shaders`). Right before the level camera renders, the quad moves to the centre of the sprites of the player, turns to face the level camera, and grows to the widest side of the sprites plus `PlayerOutline.Margin` (0.75 blocks) on each side. The shader reads the texture at the place of each pixel on the screen and keeps only the pixels near the silhouette and outside it, so the level camera still draws the player itself. It looks in 16 directions at three distances, and a cutoff on the alpha skips the soft fringe of the sprites.

- The material is `Assets/Shaders/Resources/PlayerOutline.mat`, which is loaded by name, so a build includes the shader. Its `_Thickness` is 8 pixels on a screen 1080 pixels high and grows and shrinks with the height of the screen. `_EdgeWidth` above zero adds a thin dark line (`_EdgeColor`) around the white ring, the second style of the references. The runtime uses a copy of the material, so a change in play mode does not touch the asset.
- The quad stands at the depth of the player and the shader tests the depth of the world (`ZTest LEqual`) without writing it. A block, the grass or a short grass plant in front of the player hides the ring the way it hides the sprites, and the ring hides nothing. The plants write depth because their material cuts out its clear pixels instead of blending them.
- The quad is on the Default layer, so the level camera draws it and the silhouette camera, which sees only the `Player` layer, does not. It has no collider and casts no shadow, and its material is in the transparent queue, so it draws after the blocks and the plants.
- It shows only in a scene with a `DimensionCamera` and a `PlayerController`, so the main menu has none. It looks again after every scene load and unload, and it turns off when the level camera or the player is gone.
- The texture follows the size of the screen and is made again when the window changes size.

## The player shadow

`PlayerShadow` draws a soft dark ellipse on the ground under the feet of the player, so the sprite does not float over the blocks. It is not a real shadow and no light makes it.

- The shadow is a quad that faces the level camera, with the `EscapeFromGrimoire/PlayerShadow` shader (`Assets/Shaders`), which draws the ellipse without a texture. The material is `Assets/Shaders/Resources/PlayerShadow.mat`, and the runtime uses a copy of it.
- Right before the level camera renders, a sphere as wide as the feet of the player (0.3 blocks) is cast down from the feet for the ground, up to 30 blocks, so a ledge that the player still stands on is found. In the 3D mode it looks only at the `World3D` colliders, and in the 2D mode only at the flattened `Flat2D` colliders, the same layers that the player collides with, so the shadow lies on the ground that the player really stands over. The quad is put at that height, at the x of the player. Over a gap in the floor there is no ground below for a moment. The shadow then stays at the height of the last ground that it found, and fades to half of its strength over a quarter of a second, while the player is within 6 blocks sideways of that ground, in the same view (2D or 3D), and not more than 0.1 blocks lower than it, so it does not blink out during a jump across a void. The shadow follows the player sideways, and its size and fade by height are measured from that held ground. When the player falls under that ground or leaves it more than 6 blocks behind, and there is no ground below, the shadow is hidden and stays hidden until ground is found again. A scene load or unload also forgets the held ground.
- The shadow is 1.3 blocks wide next to the ground and shrinks to 0.6 blocks, and fades from an alpha of 0.6 to 0.12, as the player rises to 8 blocks over the ground. Its height is half of its width, and its centre is 0.04 blocks over the ground.
- The quad stands 0.55 blocks in front of the lane of the player, which is just in front of the face of the blocks of that lane. The depth test then hides it behind a block of a lane in front of it. It is drawn just before the transparent sprites, so the sprites of the player are over it.
- The quad is on the Default layer with no collider and no shadow of its own. The silhouette camera of the outline sees only the `Player` layer, so it does not draw it. It shows only in a scene with a `DimensionCamera` and a player.

## The paper backdrop

`PaperBackdrop` puts a sheet of graph paper behind every level, so the level reads as cut paper on a sheet. The sheet is a quad at z = 30 (`PaperBackdrop.Depth`), behind the deepest lane of any level, which is lane 12 of Level1.

- The `EscapeFromGrimoire/PaperBackdrop` shader (`Assets/Shaders`) draws the grid without a texture. The lines are placed in world units, one cell per block (`_CellSize` 1) with a darker line every 5 cells (`_MajorEvery`), so in the 2D view they run along the edges of the blocks. Their width is in pixels, from the screen derivative of the position, so they stay as thin at any distance and on any screen. Low noise shades the sheet as if it had been crumpled and smoothed out (`_Crumple`), and fine noise adds the grain (`_Grain`). The material is `Assets/Shaders/Resources/PaperBackdrop.mat`, and the runtime uses a copy of it.
- Right before the level camera renders, the quad moves and grows to cover what the camera sees at its depth, with a tenth more on each side (`Overscan`) for the shake. It solves where each of the four corners of the view meets the plane of the sheet from the view projection matrix of the camera, with no ray, so it fits the 3D view, the 2D view and the blended projection of the switch between them, where the view rays do not start from one point. The grid stays put in the world while the quad moves, so the sheet drifts a little behind the level in the 3D view.
- It is unlit, so the paper keeps its color whatever the light. While the sheet shows, the camera clears to the paper color and does not draw the sky, so a pixel that the sheet misses for a frame, such as in the middle of the switch between 2D and 3D, shows paper and not the sky. The camera gets its old clear back when the sheet hides. The sky stays in the scene settings, so the ambient light of the level, which comes from the sky, does not change.
- The quad is on the Default layer and has no collider and no shadow. The silhouette camera of the outline sees only the `Player` layer, so it does not draw the sheet.
- It shows in a scene with a `DimensionCamera` and in the `MainMenu` scene, which it fits to the main camera. The title of the menu is plain black and covers it, and the credits sit on it in a dark panel. It looks again after every scene load and unload.

## Building the 2D collision

`FlatColliderBuilder` runs in `Awake` with an execution order of -200, which is before `DimensionManager` at -100. The 2D colliders therefore exist before any `Start` method, the first validator check and the first physics step.

1. It collects every `BoxCollider` below the `Grid` that is on the `World3D` layer. A deactivated object is skipped, so a block that is switched off at the start gets no flat collider.
2. It turns each one into whole cells on the front plane from the size of the box and the scale of the object. The Z position is ignored, so cubes in different Z layers land in the same cells.
3. It merges adjacent cells into boxes, and creates each box on the `Flat2D` layer under a child object named `FlatColliders`. A box is 1000 units deep, so it stops the player at any Z.

The builder assumes that the edges of the boxes sit on the integer grid, and it ignores rotation. A scaled box is followed as long as its edges stay on the grid. It builds once at the start. After a change to the level at run time, call `Rebuild()`. A `GrassBlock` is projected like any block, because its root has the box collider and its face quads have none, and the plants have no collider at all, so they are never projected.

## The player

`PlayerController` moves a `CharacterController` that is 2 blocks tall.

- In 3D mode the input is relative to the camera on the ground plane, which works because the camera never yaws. In 2D mode only the horizontal input counts, and the Z position stays at the value it had when the switch happened, or at the starting value when the scene starts in 2D. A switch to 2D first moves a player whose center is outside the Z range of the solid `World3D` colliders, for example one who jumped off the edge of the lanes, to the edge of that range, and checks the switch at that place. A gate covers the lanes, so a player on the range always meets it. The range is read once and only a switch clamps it, so a scene that starts in 2D keeps its starting Z. The lock keeps the player in the plane that the 2D view shows.
- A jump sets the vertical speed from the jump height and the gravity, so the apex is about the serialized jump height. The height must stay above 1 to climb a 1-block ledge and below 2 to be stopped by a 2-block wall.
- Coyote time and the jump buffer are 0.1 seconds each.
- A hit on the head stops the upward speed.

`useDebugInput`, `debugMove` and `debugJump` replace the keyboard. They are meant for ad hoc editor scripts and tests, and the play mode tests use them through `TestLevel`. `debugJump` clears itself after one read and `debugMove` stays until it is changed.

## Respawn

`PlayerRespawn` keeps a respawn point, which is the start position of the player until a `Checkpoint` replaces it. Each physics step it compares the player's Y position with the respawn point. When the player is more than `fallLimit` blocks below it (15 by default), the player goes back to the point. The limit is relative to the respawn point, so a level needs no height of its own. The price is that a floor more than `fallLimit` blocks below the respawn point counts as a fall, so a level that descends further than that needs a `Checkpoint` on the way down.

`PlayerController.Teleport` does the move. It switches the `CharacterController` off for the move, clears the speed and the jump timers, and moves the Z lock of the 2D view to the new position. Before the move `PlayerRespawn` raises the static event `Died`, and after it the event `Respawned`, and `DimensionCamera` snaps to the player when the event names its target.

A `Checkpoint` is a trigger collider with an optional spawn point transform. It must stay off the `World3D` and `Flat2D` layers, because those are switched off for the player in one of the two views and `FlatColliderBuilder` would turn a `World3D` collider into a solid wall. The Default layer works. Any touch replaces the respawn point, so walking back onto an earlier checkpoint makes it the respawn point again. In the 2D view the trigger only fires when its volume reaches the Z position of the player. The `Checkpoint` prefab shows a nested `Lilac`, a plant with no collider, in place of the old flag.

## The goal of a level

A level scene can hold a `LevelProgress`, a few `PagePickup` objects, an `ExitPortal` and a `LevelHud`.

- `LevelProgress` counts the active `PagePickup` objects in `Start`, so the order of creation does not matter. It raises the static events `PagesChanged`, `ExitRefused` and `Completed`.
- `LevelProgress` also keeps `Elapsed`, the time of the run. It counts scaled time, so it stops on the pause menu, and it stops when the level is complete. Each collected page and the completion are saved with `GameProgress`, and `NewBestTime` says whether the run beat the saved best. The exit of Level1 does not need every page (`requireAllPages` is off), so Level1 can be cleared with pages missing.
- A `PagePickup` is a trigger. When the player touches it, it tells `LevelProgress` and switches itself off. Only its first child, the visual, turns and bobs, because a turning trigger would change its reach.
- An `ExitPortal` is a trigger that calls `LevelProgress.TryComplete`. With `requireAllPages` on, which is the default, it raises `ExitRefused` while pages are missing. Otherwise the level is complete once, and `Completed` is raised.
- The exit shows a crayon swirl that the team drew (`Assets/Level/Textures/PortalSwirl.jpg`) on the `Portal` material, with a white tint so the colors stay as drawn and a tiling of 1 by 2 so the swirl is not stretched on the tall front face. The top face, which the 3D view shows, is not square, so the swirl is stretched there.
- Completing the level sets `Time.timeScale` to 0, so the player, the pages and the physics stop. `LevelProgress` restores the old value when it is destroyed. The transition and the shake use unscaled time, so a switch of the view still plays on the end screen. The camera follow uses scaled time and stands still.
- A collected page stays collected after a respawn, because the pages are only reset when the scene reloads. A page that appears after `Start` is counted when it is collected and raises the total.
- `LevelHud` builds its own canvas with the legacy `Text` component and the Annie Use Your Telescope font of the menus (`LevelHud.HudFont`, the built in font stands in when it is missing), so a scene needs no UI objects. It shows the page count, a hint for two and a half seconds when the exit is refused, and the end screen. The end screen shows "You escaped", a line with the time of the run and four white choices for the mouse over a dark tint and a black panel like the one of the pause pop up, Next level, Retry, Main Menu and Exit. The line reads "Time 1:05.3  New best time" for a run that beat the saved best (the first clear counts), and "Time 1:09.0  Best 1:05.3" for a slower run. A scene without a title in `LevelCatalog` shows no line. Next level loads the level after this one in the list (`LevelCatalog.NextScene`) and is greyed out on the last level, in a scene that is not in the list, and when the next scene is not in the build list. Retry reloads the scene, Main Menu loads the `MainMenu` scene and is greyed out when that scene cannot be loaded, and Exit quits the game and does nothing in the editor. The choices sit under one object, `EndMenu`, that is off while the level runs, so the mouse cannot pick them during play. No key does anything on the end screen. A level without a page counter shows no counter. The line at the bottom shows the newest `TutorialHint` that shows, in large text on a dark box, see below. The top left corner lists the controls under the title, Move, Jump, Switch 2D / 3D and Pause with their keys in brackets, on a dark box. It names the keys of the device that was used last and goes away on the end screen, and `showControls` turns it off for a level.
- `TutorialHint` teaches one control. A hint shows while the middle of the player is inside its collider (checked each frame against the bounds, so a start inside the volume and a respawn out of it work without trigger messages), or once when a switch is refused or a checkpoint is reached. It hides for good when the player moves, jumps, switches, leaves the volume or after some seconds, whichever the hint asks for, so a done hint does not come back until the scene loads again. Once it shows, a hint stays at least `minSeconds` (2.5 in Level1), so a player who does the action at once can still read it, and a hint that hides after some seconds shows 5 by default. A hint can show only in 2D or only in 3D, so a hint that asks for the switch does not show in the view it asks for. It has a keyboard text and a gamepad text, and `LevelHud` picks the one of the device that was used last. Keep the volume off the World3D and Flat2D layers like a `Checkpoint`. Level1 holds six under its `Tutorial` object: move and pause on the start platform, jump before the first stone, the switch to 2D over the stones, the switch back to 3D on the landing, a refused switch and the first checkpoint.

The triggers need the same care as a `Checkpoint`. They must stay off the `World3D` and `Flat2D` layers, and the volume must reach the Z position of the player in the 2D view.

## Sound

`AudioFeedback` listens to the static events of the other scripts, so no scene holds it and no script calls it. It creates itself after the first scene loads, keeps one instance across scene loads, and puts one `AudioSource` on its own object.

| Event | Cue |
| --- | --- |
| `DimensionManager.Changed` to 2D or to 3D | `SwitchTo2D`, `SwitchTo3D` |
| `DimensionManager.ToggleBlocked` | `SwitchRefused` |
| `PlayerRespawn.Died`, raised before the player is moved | `Death` |
| `PlayerRespawn.Respawned` | `Respawn` |
| `Checkpoint.Reached`, raised when the respawn point changes to a new checkpoint and not when the player touches the current one again | `Checkpoint` |
| `PlayerController.Jumped` | `Jump` |
| `PlayerController.Landed`, after at least 0.2 seconds in the air | `Land` |
| `PlayerController.Stepped`, every 1.6 blocks that the player really moves on the ground, without the carry of a platform | `Footstep` |
| `LevelProgress.PagesChanged` with a higher count | `PageCollected` |
| `LevelProgress.ExitRefused` | `ExitRefused` |
| `LevelProgress.Completed` | `LevelComplete` |

- Each cue maps to a clip that is loaded by name from `Resources/Audio`. The clips are in the `Resources/Audio` folders of `Assets/ThirdParty/KenneyInterfaceSounds`, `KenneyImpactSounds`, `KenneyRpgAudio` and `FreesoundLevelUp` (the checkpoint sound, an mp3), see `docs/credits.md`. A footstep rotates through three clips and plays at half volume, and a landing plays at 0.8 of the volume. A death plays its hit and then the respawn sound in the same frame. There is no sound for the lifts yet. To change a sound, replace the file or change its path in `ClipPaths`.
- A missing clip logs one warning at start and that cue stays silent. The cue still counts as played, so the event tests do not need the audio files.
- The source plays one shot clips and ignores `Time.timeScale`, so the sound of the end of a level is heard while the game is stopped.
- The first announcement of `PagesChanged` at the start of a level does not play a sound, because the count did not rise.
- The base volume is 0.6 in `AudioFeedback.cs`. Each cue plays at that volume times the effects volume of the settings, see `GameSettings` below. The music is a separate script, see `MusicPlayer` below.

`MusicPlayer` creates itself the same way and keeps one instance across scene loads, so the track runs on through the menu, the levels and a restart without starting over. It puts one looping `AudioSource` on its own object, loads the track `Music/dreaming_world` from a `Resources` folder (`Assets/ThirdParty/OpenTracksDreamingWorld`, see `docs/credits.md`), fades it in over 1.5 seconds with unscaled time and plays it at a volume of 0.3. The track is loud (its loudness is set to about -11 LUFS when it is converted, because the original is much quieter), so the volume is set low. A missing clip logs one warning and the game stays silent. Pausing pauses the audio, so the music stops while the game is paused and goes on afterwards. The volume of the source is the base volume times the music volume of the settings times the fade-in, and it follows a change of the setting at once.

## Pause and menus

`GameSettings` is a static class that holds the choices of the player and saves them with `PlayerPrefs` under the keys `Settings.MusicVolume`, `Settings.EffectsVolume`, `Settings.Fullscreen` and `Settings.CameraShake`. A volume goes from 0 to 1 in steps of 0.1 and defaults to 1. The camera shake defaults to on. Until the player chooses, the fullscreen row shows the current window. After a choice it shows the saved value, and a player build applies the choice at the start and at every change. The editor ignores it. Every setter and a swap of the store raise the `Changed` event, which `MusicPlayer` uses to update the volume of its source and `SettingsMenu` uses to redraw its rows. Tests swap the store for a `MemorySettingsStore` (`GameSettings.Store`), so they never touch the saved preferences of the machine. `TestStoreFixture` does this once for the whole PlayMode run, and a test that sets its own store puts the previous one back in its teardown. `ISettingsStore` also has `DeleteKey`.

`GameProgress` is a static class that saves what the player achieved in each level in the same store, under the keys `Progress.<scene>.Best`, `Progress.<scene>.Cleared`, `Progress.<scene>.Pages` and `Progress.<scene>.Total`. Only a scene with a title in `LevelCatalog` is tracked, so `LevelTest` and the scenes of tests write nothing. The best time is the shortest time of a cleared run. The pages are the most that a run collected. A level opens when the level before it in the list is cleared (`IsUnlocked`), and the first level is always open. The keys use the name of the scene, so a renamed scene starts with no record. `ResetAll` forgets every scene of the build list and leaves the settings. `FormatTime` cuts the tenth and does not round it.

`SettingsMenu` creates itself the same way and keeps one instance across scene loads. It is hidden for now: the menus are for the mouse only, this screen still reads only keys, and no menu opens it. `OpenScreen` stays for a mouse version, and the saved settings still apply. On its screen `Up` and `Down` choose a row and `Left` and `Right` change it, with `A` and `D` or the d-pad as well. `Enter`, `Space` or the South button flips a switch or leaves through the back row, and `Esc`, Start or the East button goes back. `DimensionCamera` skips the sideways shake of a refused switch when the camera shake is off. The labels and the values are two left aligned columns of fixed width, so the rows do not shift when the marker moves. The dim is opaque. The music is silent while the game is paused (`AudioListener.pause`).

`PauseMenu` creates itself after the first scene loads and keeps one instance across scene loads, like `AudioFeedback`. `Esc` or the Start button pauses a level and resumes a paused one. A paused level shows a pop up, a black box in the middle of the screen, drawn like the title of the main menu with the Annie Use Your Telescope font (`PauseMenu.MenuFont`, the built in font stands in when it is missing) and white choices, with three choices for the mouse, Return, Main Menu and Exit. Return resumes, Main Menu loads the scene named `MainMenu` and is greyed out when that scene cannot be loaded, and Exit quits the game, which does nothing in the editor. No other key does anything while paused.

- Every pause starts with nothing highlighted. A pointer that leaves a choice while the pop up is hidden sends no exit event, so the highlight is cleared when the pop up opens.

- A level can be paused only when a `DimensionManager` exists and the level is not complete. The main menu has no manager, and the end screen has its own choices, so neither one can be paused.
- Pausing stores `Time.timeScale`, sets it to 0 and pauses the audio. Resuming restores the stored value. The player, the platforms and the physics stop with the clock.
- The switch action of the input system is ignored while paused, and `PlayerController` does not remember a jump press while the clock is stopped. Without that guard the press would be used when the game goes on.
- Loading any scene ends the pause. The pause menu then sets the clock to 1 and hides itself, so a restart or the menu never starts with a stopped clock.
- `MainMenu` is in the `MainMenu` scene, which is the first scene of the build list. It builds its canvas with three screens, the title, the list of the levels and the credits. The title follows the menu design. It is a plain black screen with the name of the game, Escape from Grimoire, at the top left, the title art under it, and three choices on the right, Enter, Credit and Exit, lined up on their right edge. Every text of the menu uses the Annie Use Your Telescope font, which is loaded by name from `Assets/ThirdParty/AnnieUseYourTelescope/Resources/Fonts`, and the built in font stands in when it is missing. The choices are white like in the design, so the one under the pointer shows as bold with a `> ` in front. The places are fractions of the screen, measured on the 1920 by 1080 frame of the design, so a wider or narrower screen keeps the same layout. The picture is the `titleArt` sprite of the component, which the scene sets to `Assets/UI/MainMenuArt.png`. The art keeps its aspect inside its slot. While `titleArt` is empty, a faint frame with the words "Character art goes here" stands in for it. Enter opens the list of the levels, which has the look of the title. It is a black screen with the word Levels at the place of the name, and one white choice for each level on the right edge, then Back. The levels are the scenes with a title in `LevelCatalog`, in the order of the build list (`LevelCatalog.Scenes`). A row shows the name of the level and, in smaller type, "Locked", or "Cleared" with the best pages and the best time, or the pages so far. A level opens when the level before it is cleared (`GameProgress.IsUnlocked`), and a locked row is greyed out and cannot be picked. The rows are made again each time the list opens, so they show the saved progress. A pick loads the scene. The rows ignore a click for a quarter of a second after the list opens, because the first row lies where Enter was and a double click on Enter must not start a level. Back goes back to the title. Credit opens the credits, and Exit quits the game and does nothing in the editor. The credits name the four members of the team with their student numbers, as the cover of the project report does, and then the outside packs of `docs/credits.md`, so a new pack needs a line in `MainMenu.CreditLines` as well. Back at the bottom goes back to the title. The menu is for the mouse only, and no key or gamepad button does anything on it. Opening the menu sets the clock to 1.
- `UiBuilder` makes the canvases and the texts of `LevelHud`, `PauseMenu` and `MainMenu`. The text uses the built in font, except in `MainMenu`, `PauseMenu` and `LevelHud`, which set their own, and the canvas scales from 1920 by 1080 and matches the screen height, so a wide screen gains width and keeps the same vertical layout, and a screen narrower than 16:9 gets a narrower canvas.
- `OptionList` is the short list of choices of the title, the list of the levels, the credits, the pause pop up and the end screen. The choice under the pointer is white, bold and starts with `> `, the others carry the same `> ` drawn clear so the names do not shift, and a disabled choice is darker and cannot be picked. `MenuOption` sits on each choice and reports the pointer entering, leaving and a left click. It is not a `Button`, because a `Button` is selected by a click and the Submit action of the event system would then press it again on `Enter` or `Space`.
- `UiBuilder.EnablePointer` gives a canvas a `GraphicRaycaster` and makes one `EventSystem` with an `InputSystemUIInputModule` that lives across scene loads. The project reads input only through the Input System, so the old `StandaloneInputModule` would not work. A scene should not hold its own `EventSystem`, or there would be two.
- The pause key is read straight from the keyboard and the gamepad in code, so it is not in the input actions asset.

## Order of events at start

1. `FlatColliderBuilder.Awake` builds the 2D colliders. `PlayerRespawn.Awake` stores the start position as the first respawn point.
2. `DimensionManager.Awake` stores the start mode (3D by default), sets the blend and applies the collision layers.
3. `PlayerController` registers its validator and its listener when it is enabled.
4. `DimensionCamera` subscribes to the respawn event when it is enabled, and `DimensionCamera.Start` snaps to the player.

## Known limits

- The 2D collision assumes box edges on the integer grid and does not follow a rotated cube.
- A refused switch, to 2D or to 3D, shakes the camera and plays a sound. There is no message.
- A respawn gives no feedback on screen. `LevelTest` has one `Checkpoint`, at x = 9.5, and the start position is the respawn point before the player reaches it.
- The move and jump actions are read without a warning, so a missing `Player/Move` or `Player/Jump` action makes the player stand still. A second `DimensionManager` in a scene silently replaces the first one.
- `DimensionManager.Mode` reports 3D when no manager exists in the scene, and `Blend2D` reports 0.
- The static validator list and the static events live as long as the domain. This project skips the domain reload on entering Play mode (`m_EnterPlayModeOptions` in `ProjectSettings/EditorSettings.asset`), so they survive between Play sessions. `PlayerController`, `DimensionManager` and `DimensionCamera` clean up in `OnDisable` and `OnDestroy`, and any new listener or validator must do the same.
