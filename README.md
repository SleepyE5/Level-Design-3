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

## No-dash zones

Place `Assets/_Project/Prefabs/Level/NoDashZone.prefab` in the level and resize or rotate it over the area where dashing should be blocked. Its translucent red sprite marks the restricted area. Alternatively, add a trigger collider and `NoDashZone2D` component to the same level object.

The player cannot start a dash inside the zone, and an active dash stops at its boundary. Zones can overlap, be rotated, and be enabled or disabled during play. They do not prevent normal movement, jumping, or other abilities. Cover the full shortcut, including any route around the zone; this does not replace solid level boundaries or required gates.

## Vine-breakable walls

Place `Assets/_Project/Prefabs/Level/VineBreakableWall.prefab` in a level with vine swinging enabled. The wall breaks when the player is still attached to a vine and hits it hard enough; glancing along it or dashing into it will not break it. Adjust **Min Impact Speed**, visuals, sound, and break event in the Inspector. The wall returns when the player respawns.

Vines wrap around obstacles on the Ground and ClimbableWall layers. Configure **Obstacle Layers** on the player's `VineSwing2D` component for other solid platforms. The player cannot grab an anchor through an obstacle, and the vine releases if no valid path remains.

## Crate buttons

Place `Assets/_Project/Prefabs/Level/CrateButton.prefab` on a flat, horizontal floor, with its origin and the bottom of its trigger at the floor surface. Keep it upright; resize it horizontally to adjust its coverage. The thin trigger and indicator do not support the crate, so the floor must continue under the button. Use `Crate_Push.prefab` or another enabled `ParkourCrate2D` in **Pushable** mode with a solid collider and simulated Rigidbody2D.

Wire **On Pressed** and **On Released** on the button component to your mechanisms in the Inspector (for example, open and close a door). The indicator changes from orange to green. The button stays pressed while any qualifying crate collider overlaps it with its bottom near the sensor's floor-level base; players, other crate modes, and side contact from below do not activate it. **Height Tolerance** controls the allowed vertical difference in world units; keep it small and position the sensor carefully. The overlap is checked each physics step, including for crates already on the button at startup. Disabling or resetting a pressed button fires **On Released**; after a reset or re-enable, it checks the crates again on the next physics step.

## Crane swing platforms

Place `Assets/_Project/Prefabs/Level/CraneSwingPlatform.prefab` at the lowest point of its swing. Select it to preview its motion and swing arc, then drag the pivot handle vertically to line it up with your crane artwork. Adjust **Rope Length**, **Swing Angle**, **Cycle Duration**, and **Phase Offset** in the Inspector. The platform stays level as it swings, and the cable is visual only.

## Rules to avoid merge conflicts

- Only edit your own level folder and scene.
- Tell the group before changing a shared prefab or script, and push it quickly.
- Pull before you start, commit small, push often.
- Always commit `.meta` files with their asset.
- Don't commit `Library`, `Temp`, `Logs`, `UserSettings` or `obj` (already in `.gitignore`).
