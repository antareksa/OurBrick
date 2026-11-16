# Story 001: XP and level-up draft (Chain Lightning, Area)

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: M (~3 days)
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-16

## Context

**GDD**: `design/game-brief.md` (detail: `design/run-upgrades.md` → "How upgrades are earned")
**Requirement**: `Brief MVP feature 7`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/game-brief.md` (Core loop, Features 7) and `design/run-upgrades.md`, scoped to this story:*

- [ ] Destroying a brick adds XP; XP per brick and the XP needed for each level come from a config asset (placeholder values, marked for playtest).
- [ ] When the XP bar fills during a volley, nothing interrupts the volley; the draft opens after the shot finishes, before the wave advances.
- [ ] The draft offers 3 distinct options from the available pool; the player picks 1, which adds the upgrade at level 1 or levels up an owned one.
- [ ] Aiming and firing are blocked while the draft is open (a new game state, consistent with the existing state machine).
- [ ] Several level-ups from one shot open one draft after another before play resumes.
- [ ] Slot rules: at most 4 skills and 3 passives owned; each upgrade caps at level 5; full slot types and maxed upgrades are excluded from offers; if fewer than 3 valid options exist, show what's left (zero → skip the draft).
- [ ] **Chain Lightning** (skill): a ball hit arcs to nearby bricks for partial damage; jump count and damage % scale over levels 1–5 from config. Built on the existing `BaseBallHitEffect` hook.
- [ ] **Area** (passive): increases Chain Lightning's reach (arc radius / jump count) per level, from config.
- [ ] Restart resets XP, level and all owned upgrades.
- [ ] A minimal placeholder draft UI (3 buttons with name + level) is enough here; the real screen is Story 006.

---

## Implementation Notes

- Upgrade definitions as ScriptableObjects (id, kind skill/passive, per-level values) — project rule: gameplay values from config, not hardcoded.
- Hook the draft into `BrickManager.HandleShotFinishedRoutine` between coin collection and wave advance.
- Upgrades apply to every ball, including balls bought later ("ball doesn't matter").
- Chain Lightning targets via `BrickManager` grid queries; damage through `BrickController.DamageBrick` so score/coins/XP stay consistent.

---

## Out of Scope

- Story 002: Explode, Row Blast, Barrier, Vitality
- Story 006: the real draft screen, HUD XP bar, owned-upgrades panel

---

## Files

- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeDefinition.cs (new)
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs (new)
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeState.cs (new)
- Assets/BrickbreakerBase/Runtime/Upgrades/ChainLightningHitEffect.cs (new)
- Assets/BrickbreakerBase/Runtime/HUD/DraftHUD.cs (new)
- Assets/BrickbreakerBase/Editor/UpgradeAssetBuilder.cs (new)
- Assets/BrickbreakerBase/Runtime/GameState.cs
- Assets/BrickbreakerBase/Runtime/GameManager.cs
- Assets/BrickbreakerBase/Runtime/BrickManager.cs
- Assets/BrickbreakerBase/Runtime/BrickController.cs
- Assets/BrickbreakerBase/Runtime/LaunchManager.cs
- Assets/BrickbreakerBase/Runtime/HudBuilder.cs
- Assets/BrickbreakerBase/Editor/BrickbreakerBaseSetup.cs
- Assets/BrickbreakerBase/Editor/BrickbreakerPrefabBuilder.cs
- (no test file — waived at qa.level minimal)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal (advisory). Still launched and observed before close (`.claude/docs/run-and-observe.md`).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None
- Unlocks: `production/epics/ourbrick/story-002-explode-rowblast-barrier-vitality.md`, `production/epics/ourbrick/story-003-boss-brick.md`, `production/epics/ourbrick/story-006-upgrade-ui.md`

## Completion Notes
**Completed**: 2026-11-16
**Criteria**: 10/10 passing (none deferred)
**Deviations**: ADVISORY — minimum arc damage of 1 is a literal in `ChainLightningHitEffect.cs` (logged as TD-001). Known, unfixed: changing the line duration while the game runs makes a line already fading jump in brightness.
**Test Evidence**: waived at qa.level minimal; screenshots `production/qa/evidence/story-001-xp-level-up-draft/draft-open.png` and `arc-indicator-area-log.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- XP 1 per brick, thresholds 8/12/16/20/24 (`RunUpgradeConfig`, `UpgradeAssetBuilder.cs`); first draft came at wave 7, retune in Story 007 · kept 2026-11-16
- Chain Lightning jumps 1/1/2/2/3, damage 50/60/60/70/80%, reach 1.5u; Area +0/0/1/1/1 jumps, +0.4 to +2.0u reach (`UpgradeAssetBuilder.cs`) · kept 2026-11-16
- Arcs jump from the last brick hit (`ChainLightningHitEffect.cs`) · kept 2026-11-16
- Minimum arc damage of 1, a literal (`ChainLightningHitEffect.cs`) · kept 2026-11-16
- Bricks cleared by a breach give no XP (`BrickManager.cs`) · kept 2026-11-16
- Draft text hardcoded in English, "LEVEL UP - PICK ONE" (`HudBuilder.cs`, `DraftHUD.cs`) · kept 2026-11-16
- A missing draft UI logs an error and auto-picks the first offer (`RunUpgradeState.cs`) · kept 2026-11-16
- Arc look: cyan, 0.12 wide, 0.25 s fade, sorting order 6, config fields (`RunUpgradeConfig.cs`) · kept 2026-11-16
- Arc lines vanish when their ball stops (`ChainLightningHitEffect.cs`) · kept 2026-11-16
- Chain Lightning log on by default, Editor and development builds only (`RunUpgradeConfig.cs`) · kept 2026-11-16
