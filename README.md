# Astra for Clone Drone in the Danger Zone

Game integration for **Clone Drone in the Danger Zone** (`kurozu-z.clonedrone`).

## What it does

- **Follows your local robot:** locates `CharacterTracker` / `FirstPersonMover` with local control (ignoring the decorative bowman on the title screen), tracks `PlayerCameraManager` / `Camera.main`, uses the game's environment layer mask (`PhysicsManager._environmentLayerMask`), scales Astra to the mech's standing height (`MatchPlayerHeight = 0.85`), and holds politely beside you while the Upgrade UI is open.
- **Astra Link (`[integration.link]`):** shares live context (`phase`, `mode`, `level_id`, `tier`, `skill_points`, `clones_left`, `upgrade_ui_open`, `enemies_alive`), events (`goal_reached`, `player_died`), and tools so Astra's AI can advise which upgrade to pick for the current or upcoming level:
  - `get_level_overview` — mode, level ID, current/next difficulty tier, grouped threats.
  - `get_level_enemies` — enemy counts and armor/boss breakdown.
  - `get_build_summary` — owned upgrades, remaining skill points, clones, limb/armor damage.
  - `get_available_upgrades` — unlockable upgrades currently allowed by `UpgradeManager` with costs.
  - `come_here` — walks Astra closer to the player.

## Raw animation parameters

Declared via `DeclareParam` (in addition to Astra's built-in `speed` and `airborne`):

| Name | Type | Meaning |
|---|---|---|
| `jetpack` | `Bool` | True while the player's jetpack is active. |
| `crawling` | `Bool` | True when knocked down or crawling without legs. |
| `falling` | `Bool` | True while falling. |
| `jumping` | `Bool` | True while jumping. |
| `aiming` | `Bool` | True while slow-motion bow aiming is active. |
| `in_upgrade_room` | `Bool` | True while on the upgrade platform or viewing Upgrade UI. |

## Install

In Astra → **Workshop → Games**, paste `https://github.com/kurozu-z/AstraCloneDrone` (once published) or load from this project folder in Developer Mode after building `astra-gi.zip`:

```bash
bash tools/fetch.sh
dotnet build -c Release
bash tools/make-astra-gi.sh
```
