# TRIAD: HUNT OR HIDE

Hiders hunt Mimics. Seekers hunt Hiders. Mimics hunt Seekers.

Milestone 1: a local 12-character match, you and 11 bots, in a greybox BLACKSITE-13.

## Open it

1. In Unity Hub, install **Unity 6000.3.29f1** (6.3 LTS). A later 6000.3 patch is fine.
2. Hub > Add > Add project from disk > choose this folder. Open it.
3. On first open the project creates its scene, balance config and base materials.
   If it does not, use the menu **TRIAD > Set Up Project**.
4. If the Console asks for a restart (input setting changed), restart Unity once.
5. Open `Assets/_TRIAD/Scenes/BLACKSITE13` if it is not already open. Press **Play**.

The scene holds one object, `TRIAD Bootstrap`. Everything else is built from code, so
there are no references to assign by hand.

## Controls

WASD move, mouse look, Shift sprint, Ctrl or C crouch, Space jump, E use (hold at data
stations), left click attack, Q and F abilities, Tab scoreboard, Esc pause, T flashlight.

In the Unity editor use C to crouch, because Ctrl+W and Ctrl+S are editor shortcuts.

## What to try first

| Check | Expected |
|---|---|
| Preparation (15 s) | Your room's doors read SEALED, attacks say COMBAT IS LOCKED |
| Hit your prey from the front, then from behind | Two hits, then one hit |
| Hit an ally or your predator | NO EFFECT, no health lost |
| Main menu > DEV: IMPOSTOR ENCOUNTER | One Mimic seen three ways, with live PASS or FAIL checks |
| Play Mimics, look at a Seeker, press Q | Seekers now see you as that person |
| Play Seekers and watch your "teammates" | Some twitch, flicker, freeze or say the wrong thing |
| Let the clock reach 01:00 | Red lights, three more data stations |
| Let it reach 00:00 | Results screen, Play Again, Return to Menu |

For a short match: **TRIAD > Select Balance Config**, set Match Seconds to 90. Every
balance number is in that asset.

## Tests

Window > General > Test Runner > EditMode > Run All. There are 64.

## Packages

Test Framework (tests), uGUI (interface), Visual Studio Editor (script editing) and
built-in engine modules. Navigation uses the engine's own runtime NavMesh API, so the
AI Navigation package is not needed. Rendering uses the Built-in Render Pipeline.

## Status

| System | State |
|---|---|
| Faction relationships, combat validation, cooldowns, assists | IMPLEMENTED |
| Match states, timer, respawns, results | IMPLEMENTED |
| Scoring with duplicate protection | IMPLEMENTED |
| First-person controller, stamina, interaction | IMPLEMENTED |
| BLACKSITE-13 greybox: 10 areas, 2 floors, ramps, doors, vents | IMPLEMENTED |
| Bots for all three factions, 10-state machine | IMPLEMENTED |
| Dual Reality: Hiders see true Mimics, Seekers see Seekers, Mimics see marked allies | IMPLEMENTED |
| Tells, Identity Crisis, 5 personalities | IMPLEMENTED |
| Impostor Encounter (main menu, editor and development builds only) | IMPLEMENTED |
| Abilities on Q and F: Mimic Detector, Decoy, Search Pulse, Sprint Boost, Copy Identity, False Voice | IMPLEMENTED |
| Data-station objectives, anti-camping, anti-stalemate, safe spawns | IMPLEMENTED |
| Menu, HUD, scoreboard, results, pause, settings | IMPLEMENTED |
| Placeholder synthesised audio, captioned voice lines | IMPLEMENTED (placeholder) |
| Silent Steps, Mimic Trap, Shadow Hide, Hider Tracker, Motion Sensor, Emergency Escape | NOT YET IMPLEMENTED |
| Usable lockers, security cameras | NOT YET IMPLEMENTED (locker banks are cover only) |
| Multiplayer, lobby, reconnection | NOT YET IMPLEMENTED |
| Character models, real animation, recorded audio | NOT YET IMPLEMENTED |

### What was tested, and how

This project was written on a machine without Unity or a C# compiler.

* **Tested:** the 64 rule tests passed, but on a purpose-built translation of the C# to
  JavaScript, not in Unity's Test Runner. They cover factions, combat, timer, scoring,
  disconnects, respawns, disguises, bot decisions and map reachability.
* **Checked, not compiled:** every script went through a purpose-built syntax and type
  checker. Unity's API was described to that checker from memory.
* **Not tested:** anything that needs the engine: movement feel, lighting, navigation,
  bot behaviour in play, interface layout, sound, balance. Full matches were played in a
  simplified simulator, which is not Unity.

## Design decisions worth knowing

* **Eliminated players respawn** after 12 s, or 5 s if the whole team is down. This
  stops one early wipe from deciding the match.
* **The interface never gives a Mimic away.** Hitting an ally and hitting a disguised
  Mimic read the same, encounters with a disguised Mimic score nothing, the heartbeat
  goes by appearance, and Tab lists only your own team.
* **Seeker bots are fooled too.** They judge others by appearance until they have seen
  enough tells or a strike.
* **The Mimic detection bonus is paid when a Hider's scan finds a Mimic**, once per
  Mimic life.

See `Docs/ARCHITECTURE.md` for structure, networking and a list of every script.
