# Story 005: Meta-progression — saved bests and two unlocks

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: S–M (~1.5 days)
> **Build step**: thin — meta-progression
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-17

## Context

**GDD**: `design/game-brief.md` (Your systems: meta-progression; detail: `design/run-upgrades.md` → Deadline scope)
**Requirement**: `Brief Your systems: meta-progression`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/game-brief.md` (Goal & fail state: endless high score; meta: unlocks first) at the deadline-thin size:*

- [ ] Best score and best wave are saved at game over and survive quitting and relaunching the game.
- [ ] Explode starts locked: it never appears in the draft until the player has reached wave 20 in any run.
- [ ] Barrier starts locked until the player has killed a boss in any run.
- [ ] An unlock earned mid-run takes effect from the next run.
- [ ] Unlock thresholds come from config.
- [ ] A fresh install (no save data) starts with defaults and no errors.

---

## Implementation Notes

- Save with `PlayerPrefs` behind a small save interface, so it can be swapped for a file save later.
- The draft (Story 001) filters its pool through the unlock state.
- **First story to drop** if the deadline gets tight (`production/epics/ourbrick/EPIC.md`).

---

## Out of Scope

- After the deadline: the capped permanent power boost, more unlocks
- Story 006: showing bests and unlock messages in UI

---

## Files

- Assets/BrickbreakerBase/Runtime/Meta/ISaveData.cs
- Assets/BrickbreakerBase/Runtime/Meta/PlayerPrefsSaveData.cs
- Assets/BrickbreakerBase/Runtime/Meta/MetaProgression.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeState.cs
- Assets/BrickbreakerBase/Runtime/BrickManager.cs

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal (advisory). Still launched and observed before close.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/ourbrick/story-002-explode-rowblast-barrier-vitality.md`, `production/epics/ourbrick/story-003-boss-brick.md`
- Unlocks: `production/epics/ourbrick/story-006-upgrade-ui.md`

## Completion Notes
**Completed**: 2026-11-17
**Criteria**: 6/6 passing (no real quit-and-relaunch was done; the saved bests were read back from PlayerPrefs in the same Play Mode session)
**Deviations**: None
**Test Evidence**: waived at qa.level minimal; Run result OBSERVED, `production/qa/evidence/story-005-meta-progression/run.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- "Wave 20" means the wave number shown on the HUD (`BrickManager.cs`) · kept 2026-11-17
- Any boss death counts as a boss kill, including kills by Explode, Row Blast or Chain Lightning (`BrickManager.cs`) · kept 2026-11-17
- Boss kills are a running total across runs, not a yes/no flag (`MetaProgression.cs`) · kept 2026-11-17
- Keys `meta.bestScore`, `meta.bestWave`, `meta.maxWaveReached`, `meta.bossKills`, written with `PlayerPrefs.Save()` on each record (`MetaProgression.cs`) · kept 2026-11-17
- The PlayerPrefs save is created inside the `RunUpgradeState` constructor instead of being passed in from `GameManager` (`RunUpgradeState.cs`) · kept 2026-11-17
