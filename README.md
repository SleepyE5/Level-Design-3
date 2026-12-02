# Level Design 3 - Group 8

Built in **Unity 6000.0.80f1** (URP 2D). Use exactly this version so scenes and prefabs don't get upgraded.

## Getting the project

1. Install [Git LFS](https://git-lfs.com), then run once:
   ```bash
   git lfs install
   ```
2. Clone:
   ```bash
   git clone https://github.com/SleepyE5/Level-Design-3.git
   ```
3. In Unity Hub: **Add > Add project from disk** and pick the cloned folder. The first open takes a few minutes while Unity rebuilds the Library.
4. Open `Assets/_Project/Scenes/MainMenu.unity` and press Play.

If sprites show up pink or missing, LFS wasn't installed before cloning. Run `git lfs pull` in the project folder.

## Where things are

| Folder | What's in it |
|---|---|
| `Assets/_Project/Scripts` | Player, level, UI and core scripts |
| `Assets/_Project/Prefabs` | Shared prefabs (player, platforms, hazards, UI) |
| `Assets/_Project/Levels/<Level>` | Each level's scene, profile, art, audio and prefab variants |
| `Assets/_Project/Scenes` | Main menu |

## Who works where

| Level | Scene | Owner |
|---|---|---|
| Level 1 | `Levels/Level1_Intro/Level1_Intro.unity` | |
| Level 2 | `Levels/Level2_Mid/Level2_Mid.unity` | Enrico |
| Level 3 | `Levels/Level3_Finale/Level3_Finale.unity` | |

Level 1 and Level 3 start as empty starter scenes with the player, camera, UI, checkpoint, kill zone and exit already set up. Build your level in your own scene and leave those systems in place. All four scenes are already in the build list.

## Camera bounds

Place `Assets/_Project/Prefabs/Level/CameraBounds.prefab` in a level with an orthographic camera using `CameraFollow2D`. Resize its **Box Collider 2D** with **Edit Collider** or the **Size** fields to cover the area the camera may show. The cyan outline appears in the Scene view, not in the game. Keep the zone axis-aligned.

While the player is inside a zone, the camera follows toward a position constrained by that rectangle. Overlapping zones of equal **Priority** blend their limits as the player moves through them; overlap them generously for a longer transition. Higher-priority zones take precedence. Outside all zones, the camera follows normally.

The camera favours smooth movement over strictly hiding everything outside the rectangles, so it may show outside them while blending or following. Adjust **Boundary Blend Distance** on the camera to change how far inside a zone the blending happens, and **Smooth Time** to change how quickly the camera follows. Check transitions in both directions in play mode.

The rectangle must be at least as large as the camera view at your target screen sizes. If it is too small, the camera centers on that axis, the view extends beyond the rectangle, and a warning appears in the Console. Bounds do not hide objects that are already inside the visible area.


## Vine-breakable walls

Place `Assets/_Project/Prefabs/Level/VineBreakableWall.prefab` in a level with vine swinging enabled. The wall breaks when the player is still attached to a vine and hits it hard enough; glancing along it or dashing into it will not break it. Adjust **Min Impact Speed**, visuals, sound, and break event in the Inspector. The wall returns when the player respawns.

Vines wrap around obstacles on the Ground and ClimbableWall layers. Configure **Obstacle Layers** on the player's `VineSwing2D` component for other solid platforms. The player cannot grab an anchor through an obstacle, and the vine releases if no valid path remains.

## Crate buttons

Place `Assets/_Project/Prefabs/Level/CrateButton.prefab` on a flat, horizontal floor, with its origin and the bottom of its trigger at the floor surface. Keep it upright; resize it horizontally to adjust its coverage. The thin trigger and indicator do not support the crate, so the floor must continue under the button. Use `Crate_Push.prefab` or another enabled `ParkourCrate2D` in **Pushable** mode with a solid collider and simulated Rigidbody2D.

Wire **On Pressed** and **On Released** on the button component to your mechanisms in the Inspector (for example, open and close a door). The indicator changes from orange to green. The button stays pressed while any qualifying crate collider overlaps it with its bottom near the sensor's floor-level base; players, other crate modes, and side contact from below do not activate it. **Height Tolerance** controls the allowed vertical difference in world units; keep it small and position the sensor carefully. The overlap is checked each physics step, including for crates already on the button at startup. Disabling or resetting a pressed button fires **On Released**; after a reset or re-enable, it checks the crates again on the next physics step.

## Crane swing platforms

Place `Assets/_Project/Prefabs/Level/CraneSwingPlatform.prefab` at the lowest point of its swing. Select it to preview its motion and swing arc, then drag the pivot handle vertically to line it up with your crane artwork. Adjust **Rope Length**, **Swing Angle**, **Cycle Duration**, and **Phase Offset** in the Inspector. The platform stays level as it swings, and the cable is visual only.

## Sci-fi tileset

The tileset is in `Assets/_Project/Art/Tiles/sci-fi_tileset`. Tiles are 32x32 pixels, so one tile is one unit.

### Basic setup

1. Open **Window > 2D > Tile Palette** and pick **SciFi_Tileset_Solid** (ground and walls) or **SciFi_Tileset_Decor** (props) from the dropdown.
2. In your scene, create **GameObject > 2D Object > Tilemap > Rectangular**.
3. On the new Tilemap's **Tilemap Renderer**, set **Order in Layer** to -5 so the player and props draw in front.
4. Paint with the brush (B), fill a box with (U) and erase with (D):
   - stone tiles with the yellow trim on every side that faces open air
   - the plain dark tile inside big blocks
5. To make the tiles solid, add **Tilemap Collider 2D** to the Tilemap and set the object's layer to **Ground**.

For wall-jump walls and other gameplay blocks, keep using `Platform.prefab` / `WallJumpBlock.prefab` for the collision. Turn off their **Sprite Renderer** and paint tiles over them.

The sky and city background are under **Main Camera > SciFi_Backdrop**.

## Rules to avoid merge conflicts

- Only edit your own level folder and scene.
- Tell the group before changing a shared prefab or script, and push it quickly.
- Pull before you start, commit small, push often.
- Always commit `.meta` files with their asset.
- Don't commit `Library`, `Temp`, `Logs`, `UserSettings` or `obj` (already in `.gitignore`).
