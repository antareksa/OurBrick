# Story 003: Boss brick (1×1, Regenerating, chest)

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M (~2 days)
> **Build step**: thin — boss bricks
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-17

## Context

**GDD**: `design/game-brief.md` (detail: `design/run-upgrades.md` → Boss bricks, Deadline scope)
**Requirement**: `Brief MVP feature 8`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/game-brief.md` (Goal & fail state, Challenge) and `design/run-upgrades.md`, at the deadline-thin size:*

- [ ] Every 10th wave (HUD wave 10, 20, 30…) spawns one boss brick, 1×1, visibly distinct from normal, tank and gold bricks.
- [ ] Boss HP = that wave's base HP × a multiplier from config (placeholder, tuned so it's killable in ~5 volleys).
- [ ] **Regenerating**: at each wave advance the boss heals a config % of its max HP, capped at max.
- [ ] The danger warning flags the boss 2 waves before it would breach (normal bricks keep their 1-wave warning).
- [ ] A boss reaching the bottom row ends the run instantly (game over), regardless of HP and Barrier.
- [ ] Killing the boss drops a chest; after the shot the chest gives one free level-up draft (Story 001 flow) plus a coin bonus from config.
- [ ] Score for hitting/destroying a boss follows the existing score formula.
- [ ] Restart clears any boss on the field.

---

## Implementation Notes

- Spawn hook in `BrickManager.SpawnWaveBricks`; boss rule as a component or flag on `BrickController` so Armored/Shielded can be added after the deadline.
- Chest reward resolves in `HandleShotFinishedRoutine` alongside the draft. Story 004 adds the evolution branch.
- Boss breach check in `DescendBricksRoutine` before the normal HP/Barrier path; Story 004 adds the Fortress save.

---

## Out of Scope

- Story 004: evolutions from the chest; Fortress saving from a boss
- Story 006: boss marker and chest reveal UI polish
- After the deadline: 2×2 size, Armored, Shielded

---

## Files

- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeState.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeVfx.cs
- Assets/BrickbreakerBase/Runtime/BrickController.cs
- Assets/BrickbreakerBase/Runtime/BrickManager.cs
- (no test file — waived at qa.level minimal)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal (advisory). Still launched and observed before close.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/ourbrick/story-001-xp-level-up-draft.md`
- Unlocks: `production/epics/ourbrick/story-004-evolutions-storm-fortress.md`, `production/epics/ourbrick/story-005-meta-progression.md`

## Completion Notes
**Completed**: 2026-11-17
**Criteria**: 8/8 passing — 4 observed in retained screenshots/logs (look and cadence, HP, regeneration, chest), 4 asserted by the person without an image (2-wave danger warning, boss breach game over, boss score, restart clears boss); the boss surviving a normal-breach clear is also asserted
**Deviations**: BLOCKING evidence gap accepted by the person at close — four on-screen behaviours have no retained image. ADVISORY: the boss label's layout numbers are literals in `BrickController.cs`. Known: the `!isBossBreach` guard on the Barrier line is redundant and kept for the Story 004 Fortress hook.
**Test Evidence**: waived at qa.level minimal; screenshots `production/qa/evidence/story-003-boss-brick/boss-wave12.png`, `boss-regen-wave13.png`, `chest-free-draft.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Boss on HUD waves 10/20/30 (GetWave()+1), replacing one normal brick so the wave total is unchanged (`BrickManager.cs`) · kept 2026-11-17
- Boss HP x4 (76 at wave 10) and Regenerating 10% of max HP (min 1) after the descend (`RunUpgradeConfig.cs`, `BrickManager.cs`) · kept 2026-11-17
- Chest gives 150 coins and one free draft, 0.6 s reveal; several bosses dying in one shot each open a chest (`RunUpgradeConfig.cs`, `BrickManager.cs`) · kept 2026-11-17
- Danger warning 2 waves before the boss breaches (`RunUpgradeConfig.cs`, `BrickManager.cs`) · kept 2026-11-17
- Boss look: 1.1x, deep purple, gold frame, gold BOSS label (`BrickController.cs`, `RunUpgradeConfig.cs`) · kept 2026-11-17
- Boss breach waits the normal 0.5 s, then game over; HP squares untouched (`BrickManager.cs`) · kept 2026-11-17
- Boss is immune to the bottom-row clear (decided by the person during the engine check) (`BrickManager.cs`) · kept 2026-11-17
- `[Boss]` logs on by default, and the `DebugForceBossWave` test aid, both editor and development builds only (`RunUpgradeConfig.cs`) · kept 2026-11-17
