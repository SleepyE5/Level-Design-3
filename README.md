# Level Design 3 - Group 8

2D platformer set in a ruined future city. You play as Mother Nature, climbing the wreckage and bringing the plants back.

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

Full setup notes, prefab list, level metrics and controls are in [SETUP.md](SETUP.md).

## Who works where

| Level | Scene | Owner |
|---|---|---|
| Level 1 | `Levels/Level1_Intro/Level1_Intro.unity` | |
| Level 2 | `Levels/Level2_Mid/Level2_Mid.unity` | Enrico |
| Level 3 | `Levels/Level3_Finale/Level3_Finale.unity` | |

Level 1 and Level 3 scenes don't exist yet. Whoever owns the level creates the scene in their folder and adds it to **File > Build Profiles > Scene List** (MainMenu, Level1_Intro, Level2_Mid, Level3_Finale). Until Level1_Intro exists, use Level Select in the main menu.

## Rules to avoid merge conflicts

- Only edit your own level folder and scene.
- Tell the group before changing a shared prefab or script, and push it quickly.
- Pull before you start, commit small, push often.
- Always commit `.meta` files with their asset.
- Don't commit `Library`, `Temp`, `Logs`, `UserSettings` or `obj` (already in `.gitignore`).
