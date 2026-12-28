# Architecture

```
Triad.Core   rules only, no UnityEngine reference
   ^         MatchSimulation owns all match state
Triad.Game   Unity side: input, bodies, map, sound, interface
   ^         MatchRuntime hosts the simulation and forwards requests
Triad.Editor project setup menu
Triad.Tests  edit-mode tests for Triad.Core
```

`Triad.Core` cannot see Unity, so rules and presentation cannot mix by accident. Faction
rules exist only in `FactionRelations`; `CombatSystem` is the only caller that turns them
into damage. `Combatant.Faction` has no setter, so a disguise cannot change it.

Folders follow the design document. The small `.asmref` files put `Teams`, `Combat`,
`Match`, `Scoring`, `AI/Logic`, `Abilities/Logic` and `Map/Logic` into `Triad.Core`.

## Networking plan (not built)

Selected: **Netcode for GameObjects** with Unity Transport. It is Unity's own solution for
GameObject projects, supports server authority, and suits 12 players. Netcode for Entities
would mean rewriting the project around ECS, and no other framework should be mixed in.

The server will run `MatchSimulation` unchanged. The calls that become server requests are
already in one place, on `MatchRuntime`: `Attack`, `UseAbility`, `CompleteObjective`. Clients
will get results back and never decide damage, eliminations, score, team or cooldowns.

One rule to keep: a client must not be sent another player's true faction while that player
is disguised. Send `FactionSeenBy(viewer)` instead, or a modified client could expose Mimics.

## Scripts

No script needs references assigned in the Inspector. `TriadBootstrap` is the only one placed
in a scene; it creates the others and their required components.

| Script (under Assets/_TRIAD) | Purpose |
|---|---|
| `Editor/TriadProjectSetup.cs` | Creates the scene, balance asset and base materials. |
| `Scripts/AI/BotBrain.cs` | Runs one bot: senses, asks BotDecision for a state, then acts it out. |
| `Scripts/AI/BotMotor.cs` | Moves a bot over the NavMesh under the same speed and stamina rules as people. |
| `Scripts/AI/BotSenses.cs` | What a bot can see and what it believes about it. |
| `Scripts/AI/Logic/BotDecision.cs` | State-machine transition rules. |
| `Scripts/AI/Logic/BotState.cs` | The ten AI states. |
| `Scripts/AI/Logic/MimicPersonalityProfile.cs` | Tunable behaviour for one Mimic personality. |
| `Scripts/AI/Logic/ObservationBuffer.cs` | What a Mimic saw a Seeker do, replayed with a delay. |
| `Scripts/AI/Logic/SuspicionMemory.cs` | One bot's private suspicions. |
| `Scripts/AI/Logic/TargetSelector.cs` | Picks prey and threats from what a bot sees. |
| `Scripts/Abilities/AbilityEffects.cs` | World effects of abilities. |
| `Scripts/Abilities/DecoyEmitter.cs` | Plays footsteps that bots and people can both hear, then disappears. |
| `Scripts/Abilities/Logic/AbilitySystem.cs` | Owns ability cooldowns, so a client cannot fire an ability early. |
| `Scripts/Audio/SoundBank.cs` | Placeholder sounds, synthesised at start-up so no audio files are needed. |
| `Scripts/Audio/SuspenseDirector.cs` | Ambience, and a heartbeat when a predator is close. |
| `Scripts/Audio/VoiceDirector.cs` | Voice deception with placeholder audio: fictional written lines shown as captions over a murmur. |
| `Scripts/Bootstrap/CameraSetup.cs` | Shared camera settings. |
| `Scripts/Bootstrap/GameConfigAsset.cs` | Inspector-editable balance sheet. |
| `Scripts/Bootstrap/SessionOptions.cs` | Choices that survive a scene reload, and settings that survive a restart. |
| `Scripts/Bootstrap/TriadBootstrap.cs` | The only component the scene needs. |
| `Scripts/Combat/AttackResult.cs` | What the server decided about one swing. |
| `Scripts/Combat/CombatSystem.cs` | Validates every attack in the game. |
| `Scripts/Core/Cooldown.cs` | A timer measured against the authoritative match clock. |
| `Scripts/Core/GameConfig.cs` | Every balance value in the game. |
| `Scripts/Core/StaminaPool.cs` | Sprint fuel, shared by human players and bots so both obey the same limits. |
| `Scripts/Map/Logic/BlacksiteLayout.cs` | The map as text, plus tile queries. |
| `Scripts/Map/Runtime/FacilityDoor.cs` | A sliding door. |
| `Scripts/Map/Runtime/Interactable.cs` | Anything a player can use with E. |
| `Scripts/Map/Runtime/LevelBuilder.cs` | Turns BlacksiteLayout into geometry, lights, doors, stations and a NavMesh, and answers questions about places (spawns, flee points, patrol points). |
| `Scripts/Map/Runtime/LightingDirector.cs` | Failing facility lights, and the red alert of the final minute. |
| `Scripts/Map/Runtime/ObjectiveStation.cs` | A data terminal. |
| `Scripts/Match/CampingMonitor.cs` | Anti-camping: reports players who stay in one spot for too long. |
| `Scripts/Match/MatchController.cs` | The match clock and its state machine. |
| `Scripts/Match/MatchResult.cs` | Winner and final team scores. |
| `Scripts/Match/MatchSimulation.cs` | The complete authoritative match. |
| `Scripts/Match/MatchState.cs` | The seven match states. |
| `Scripts/Match/Runtime/MatchRuntime.cs` | Hosts the authoritative simulation and connects it to the world. |
| `Scripts/Match/Runtime/PacingDirector.cs` | Anti-camping and anti-stalemate: quiet matches get louder. |
| `Scripts/Player/CharacterAppearance.cs` | Placeholder body made of primitives, with a walk cycle and disguise tells. |
| `Scripts/Player/CharacterLook.cs` | A complete visual identity: body, clothing, colours and accessories. |
| `Scripts/Player/FactionStyle.cs` | Colours and names. |
| `Scripts/Player/FirstPersonController.cs` | Human movement and camera: walk, sprint, crouch, jump, mouse look. |
| `Scripts/Player/HitDetection.cs` | Finds who a swing touches. |
| `Scripts/Player/ICharacterMotor.cs` | What the game needs from anything that moves a character. |
| `Scripts/Player/MaterialLibrary.cs` | Coloured copies of two base materials, cached by colour. |
| `Scripts/Player/PlayerActions.cs` | Turns the human player's key presses into requests to the match. |
| `Scripts/Player/PlayerInputReader.cs` | Every key the game reads, in one place. |
| `Scripts/Player/PrimitiveFactory.cs` | Creates coloured primitives. |
| `Scripts/Player/TriadCharacter.cs` | Links one Combatant in the rules to a body in the world. |
| `Scripts/Scoring/EncounterTracker.cs` | Watches each prey-predator pair. |
| `Scripts/Scoring/ObjectiveTracker.cs` | Each team may complete each data station once, so no team can block another. |
| `Scripts/Scoring/ScoreReason.cs` | Reasons points are awarded. |
| `Scripts/Scoring/ScoreSystem.cs` | Server-owned score ledger. |
| `Scripts/Teams/Combatant.cs` | Authoritative state of one participant, human or bot. |
| `Scripts/Teams/DisguiseState.cs` | A Mimic's stolen identity. |
| `Scripts/Teams/DisguiseSystem.cs` | Starts and ends disguises, and decides when a disguise slips. |
| `Scripts/Teams/Faction.cs` | How one faction sees another. |
| `Scripts/Teams/FactionRelations.cs` | The one place the predator-prey circle is defined. |
| `Scripts/Teams/Roster.cs` | Everyone currently in the match. |
| `Scripts/Teams/TeamAssigner.cs` | Fills three equal teams, honouring preferences while there is room. |
| `Scripts/UI/HudView.cs` | The in-game HUD. |
| `Scripts/UI/MenuView.cs` | Main menu, team choice and settings. |
| `Scripts/UI/PauseView.cs` | Esc menu. |
| `Scripts/UI/ScoreTableView.cs` | The Tab scoreboard, and the full results screen after the match. |
| `Scripts/UI/SettingsControls.cs` | Mouse and volume steppers, shared by the main menu and the pause menu. |
| `Scripts/UI/UiFactory.cs` | Builds uGUI elements from code, all in one style. |
| `Scripts/UI/UiRoot.cs` | Decides which screen is showing and who owns the mouse. |
| `Tests/EditMode/BotLogicTests.cs` | NUnit tests. |
| `Tests/EditMode/DisguiseTests.cs` | NUnit tests. |
| `Tests/EditMode/FactionAndCombatTests.cs` | NUnit tests. |
| `Tests/EditMode/MapTests.cs` | NUnit tests. |
| `Tests/EditMode/MatchAndScoringTests.cs` | NUnit tests. |
| `Tests/EditMode/TestMatch.cs` | A small match with two players per team and known ids. |
