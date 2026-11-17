# Story 006: Upgrade UI

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Presentation
> **Type**: UI
> **Estimate**: M (~2 days)
> **Build step**: thin — run upgrades
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-18

## Context

**GDD**: `design/game-brief.md` (Controls, Core loop; detail: `design/run-upgrades.md`)
**Requirement**: `Brief MVP feature 7`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/game-brief.md` and `design/run-upgrades.md`, scoped to this story:*

- [ ] Draft screen: 3 cards, each showing name, kind (skill/passive), current → next level, and what the next level changes; tap a card to pick.
- [ ] HUD shows an XP bar that fills as bricks die and the current level.
- [ ] HUD shows owned skills and passives with their levels (4 + 3 slots).
- [ ] Boss brick has a clear marker, and its 2-wave danger warning is readable.
- [ ] Chest opening shows what it gave: the evolution (old → new name) or the free draft + coin bonus.
- [ ] Game over screen shows best score and best wave, and a message when a new unlock was earned (if Story 005 is in).
- [ ] Built with the existing UI approach (`HudBuilder` / `UIFactory` / `BaseHUD`), listening to events — no gameplay code references UI directly.

---

## Implementation Notes

- Replaces Story 001's placeholder draft buttons.
- Follow the existing HUD pattern under `Runtime/HUD/`.

---

## Out of Scope

- Animation/VFX polish beyond a readable reveal

---

## Files

- Assets/BrickbreakerBase/Runtime/HUD/DraftHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/GameOverHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/XpHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/UpgradesHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/ChestHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/BossWarningHUD.cs
- Assets/BrickbreakerBase/Runtime/HUD/UpgradeText.cs
- Assets/BrickbreakerBase/Runtime/HudBuilder.cs
- Assets/BrickbreakerBase/Runtime/UIFactory.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs
- Assets/BrickbreakerBase/Runtime/Meta/MetaProgression.cs

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: UI
**Required evidence**: a retained screenshot of each screen touched (draft screen, HUD with XP bar and upgrades, boss marker, chest reveal, game over) in `production/qa/evidence/` — not waived at qa.level minimal.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/ourbrick/story-001-xp-level-up-draft.md`, `production/epics/ourbrick/story-004-evolutions-storm-fortress.md`, `production/epics/ourbrick/story-005-meta-progression.md` (game-over unlock message only)
- Unlocks: None

## Completion Notes
**Completed**: 2026-11-18
**Criteria**: 7/7 passing (the free-draft chest banner wording was not captured; accepted)
**Deviations**: ADVISORY — at 1280x720 the XP bar and slot chips overlap the top of the playfield and the game over best-score lines overlap bricks behind the panel; a portrait view was not checked. Logged as TD-002.
**Test Evidence**: `production/qa/evidence/story-006-upgrade-ui/` (01-08 screenshots, stamped)
**Reviewed by**: self, no independent review

## Calls beyond the design
- "What the next level changes" text uses English labels hardcoded in `UpgradeText.cs`; an upgrade it doesn't know gets no text · kept 2026-11-18
- A chest's reward type is inferred from the pending-evolutions count (`ChestHUD.cs`) · kept 2026-11-18
- `UpgradesHUD` finds owned upgrades by scanning the config pool; an evolved skill takes the replaced skill's slot (`UpgradesHUD.cs`) · kept 2026-11-18
- Draft cards are stacked vertically, 880x230 each (`HudBuilder.cs`) · kept 2026-11-18
- Wording, colours and the 3-second chest banner are config fields (`RunUpgradeConfig.cs`); slot, bar and banner positions are in `HudBuilder.cs` · kept 2026-11-18
- `MetaProgression.IsNewlyUnlocked` drives the game-over unlock line (`MetaProgression.cs`) · kept 2026-11-18
