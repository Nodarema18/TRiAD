# TRIAD: HUNT OR HIDE - instructions for Copilot

First-person, three-faction stealth/horror. Unity 6000.3.29f1, Built-in Render Pipeline,
legacy Input Manager, uGUI. Review notes and open items: `Docs/COPILOT_REVIEW.md`.

## Rules that must never break
- Hiders hunt Mimics. Seekers hunt Hiders. Mimics hunt Seekers. Never reverse it.
  Only `Assets/_TRIAD/Scripts/Teams/FactionRelations.cs` defines this.
- What a viewer sees is decided only by `Teams/PerceptionResolver.cs`. Appearance never
  changes faction, combat or hitboxes.
- The UI, captions and audio must not reveal a disguised Mimic to Seekers.
- `Triad.Core` has `noEngineReferences`: no `UnityEngine` there. Folders join it by `.asmref`.
- Balance values live in `Core/GameConfig.cs`; do not hard-code them elsewhere.

## Way of working
- Inspect only relevant files. Do not rewrite working systems or create a new project.
- Never say a test passed unless it ran. Report PASSED, FAILED or NOT TESTED.
- After every change, update `Docs/COPILOT_REVIEW.md`: files, reason, test result.
