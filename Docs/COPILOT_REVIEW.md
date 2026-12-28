# Review reference for Copilot - version 2.1

Read `.github/copilot-instructions.md` first. Paths below start at `Assets/_TRIAD/`
unless they start with another folder. `Docs/ARCHITECTURE.md` predates the 2.1 scripts.

## State
| Check | Result |
|---|---|
| 64 rule tests, on a JavaScript translation of the C# | PASSED |
| Custom syntax and type checker (Unity API written from memory) | no problems reported |
| 3 matches and the Impostor Encounter in a simplified non-Unity simulator | PASSED |
| Unity compile, Test Runner, Play mode (2.1) | NOT TESTED |
| Player movement, HUD appearance, 60 FPS, multiplayer | NOT TESTED |

## To review, in order
- [ ] 1. Compile in Unity 6000.3.29f1. Fix each Console error with the smallest change.
- [ ] 2. Run Test Runner > EditMode > Run All (`Tests/EditMode/`).
- [ ] 3. Unity API usage in `Scripts/Visuals/`, `Scripts/Perception/`, `Scripts/Map/Runtime/`, `Scripts/UI/`.
- [ ] 4. Leaks to Seekers: `Scripts/Perception/`, `Scripts/UI/HudView.cs`, `Scripts/Audio/`, `Scripts/Teams/DisguiseSystem.cs`.
- [ ] 5. Play `DEV: IMPOSTOR ENCOUNTER` (`Scripts/Dev/ImpostorEncounter.cs`): keys 1, 2, 3, 4, H.
- [ ] 6. HUD layout at 1920x1080: `Scripts/UI/HudView.cs`, `Scripts/UI/AbilityCard.cs`.
- [ ] 7. Measure FPS with the Profiler: `Scripts/Map/Runtime/`, `Scripts/Visuals/GeometryBatch.cs`.
- [ ] 8. Balance: Seekers won all 3 simulated matches (player idle). Values in `Scripts/Core/GameConfig.cs`.

## Not built yet
Silent Steps, Mimic Trap, Shadow Hide, Hider Tracker, Motion Sensor, Emergency Escape,
usable lockers, security cameras, multiplayer, real character models and animation.

## Files changed in 2.1 (A = added, M = modified)
```
M	Assets/_TRIAD/Editor/TriadProjectSetup.cs
M	Assets/_TRIAD/Scripts/AI/BotBrain.cs
M	Assets/_TRIAD/Scripts/AI/BotSenses.cs
M	Assets/_TRIAD/Scripts/AI/Logic/BotDecision.cs
M	Assets/_TRIAD/Scripts/AI/Logic/SuspicionMemory.cs
M	Assets/_TRIAD/Scripts/Abilities/AbilityEffects.cs
M	Assets/_TRIAD/Scripts/Abilities/Logic/AbilitySystem.cs
M	Assets/_TRIAD/Scripts/Audio/SuspenseDirector.cs
M	Assets/_TRIAD/Scripts/Audio/VoiceDirector.cs
M	Assets/_TRIAD/Scripts/Bootstrap/CameraSetup.cs
M	Assets/_TRIAD/Scripts/Bootstrap/TriadBootstrap.cs
M	Assets/_TRIAD/Scripts/Core/GameConfig.cs
A	Assets/_TRIAD/Scripts/Dev/DeveloperTools.cs
A	Assets/_TRIAD/Scripts/Dev/ImpostorEncounter.cs
A	Assets/_TRIAD/Scripts/Map/Runtime/AmbientMotion.cs
M	Assets/_TRIAD/Scripts/Map/Runtime/FacilityDoor.cs
A	Assets/_TRIAD/Scripts/Map/Runtime/FacilityDresser.cs
A	Assets/_TRIAD/Scripts/Map/Runtime/FacilityPalette.cs
M	Assets/_TRIAD/Scripts/Map/Runtime/LevelBuilder.cs
M	Assets/_TRIAD/Scripts/Map/Runtime/LightingDirector.cs
M	Assets/_TRIAD/Scripts/Map/Runtime/ObjectiveStation.cs
A	Assets/_TRIAD/Scripts/Map/Runtime/SteamVent.cs
M	Assets/_TRIAD/Scripts/Match/MatchSimulation.cs
M	Assets/_TRIAD/Scripts/Match/Runtime/MatchRuntime.cs
A	Assets/_TRIAD/Scripts/Perception/FactionPerceptionController.cs
A	Assets/_TRIAD/Scripts/Perception/PerceptionDirector.cs
A	Assets/_TRIAD/Scripts/Perception/PerceptionView.cs
M	Assets/_TRIAD/Scripts/Player/CharacterAppearance.cs
A	Assets/_TRIAD/Scripts/Player/CharacterBody.cs
M	Assets/_TRIAD/Scripts/Player/CharacterLook.cs
M	Assets/_TRIAD/Scripts/Player/FirstPersonController.cs
A	Assets/_TRIAD/Scripts/Player/HandTool.cs
M	Assets/_TRIAD/Scripts/Player/HitDetection.cs
M	Assets/_TRIAD/Scripts/Player/MaterialLibrary.cs
M	Assets/_TRIAD/Scripts/Player/PlayerActions.cs
M	Assets/_TRIAD/Scripts/Player/TriadCharacter.cs
M	Assets/_TRIAD/Scripts/Scoring/EncounterTracker.cs
M	Assets/_TRIAD/Scripts/Teams/Combatant.cs
M	Assets/_TRIAD/Scripts/Teams/DisguiseState.cs
M	Assets/_TRIAD/Scripts/Teams/DisguiseSystem.cs
A	Assets/_TRIAD/Scripts/Teams/PerceptionResolver.cs
A	Assets/_TRIAD/Scripts/UI/AbilityCard.cs
M	Assets/_TRIAD/Scripts/UI/HudView.cs
M	Assets/_TRIAD/Scripts/UI/MenuView.cs
M	Assets/_TRIAD/Scripts/UI/UiFactory.cs
M	Assets/_TRIAD/Scripts/UI/UiRoot.cs
A	Assets/_TRIAD/Scripts/Visuals/GeometryBatch.cs
A	Assets/_TRIAD/Scripts/Visuals/MeshFactory.cs
A	Assets/_TRIAD/Scripts/Visuals/SignFactory.cs
A	Assets/_TRIAD/Scripts/Visuals/TextureFactory.cs
M	Assets/_TRIAD/Tests/EditMode/BotLogicTests.cs
M	Assets/_TRIAD/Tests/EditMode/DisguiseTests.cs
M	README.md
```
