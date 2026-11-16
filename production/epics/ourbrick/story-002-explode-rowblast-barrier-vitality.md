# Story 002: Explode, Row Blast, Barrier, Vitality

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: M (~2–3 days)
> **Build step**: thin — run upgrades
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-16

## Context

**GDD**: `design/game-brief.md` (detail: `design/run-upgrades.md` → Skills, Passives, Deadline scope)
**Requirement**: `Brief Your systems: run upgrades`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/run-upgrades.md`, scoped to this story:*

- [ ] **Explode**: a brick killed by any source damages its 4 neighbours; a neighbour it kills also explodes (cascade). Damage per level from config.
- [ ] Explode cascades terminate: each brick explodes at most once per kill chain.
- [ ] **Row Blast**: every Nth ball hit damages every brick in that row; N and damage per level from config.
- [ ] **Barrier**: absorbs one normal-brick breach with no HP loss (bricks in the bottom rows still clear as today), then recharges after X waves (config). It does **not** stop a boss breach.
- [ ] **Vitality**: each level gives +1 max HP and heals 1.
- [ ] **Area** widens Explode (diagonals at higher levels) and Row Blast (adjacent row at higher levels); values from config.
- [ ] All four appear in the draft pool and obey Story 001's slot and level rules.
- [ ] Skill damage awards score, coins and XP the same way ball damage does.

---

## Implementation Notes

- Each skill as a `BaseBallHitEffect` subclass or an on-kill listener on `BrickManager`; values in the Story 001 ScriptableObjects.
- Explode: guard against re-entrancy (a destroyed-this-chain set) — `BrickManager.GetAllBricks()` already returns a snapshot for safe iteration.
- Barrier hooks the breach branch in `BrickManager.DescendBricksRoutine` before `TakeHit()`.

---

## Out of Scope

- Story 003: boss bricks (Barrier only needs to know it must not save from a boss)
- Story 004: Fortress evolution
- After the deadline: Splash, Column Laser, Shrapnel, Clone Ball, Meteor, +Damage, Crit

---

## Files

- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeDefinition.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeState.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RowBlastHitEffect.cs (new)
- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeVfx.cs (new)
- Assets/BrickbreakerBase/Runtime/BrickManager.cs
- Assets/BrickbreakerBase/Runtime/GameManager.cs
- Assets/BrickbreakerBase/Runtime/LaunchManager.cs
- Assets/BrickbreakerBase/Runtime/HUD/HealthHUD.cs
- Assets/BrickbreakerBase/Editor/UpgradeAssetBuilder.cs
- Assets/BrickbreakerBase/Upgrades/Explode.asset, RowBlast.asset, Barrier.asset, Vitality.asset (generated)
- (no test file — waived at qa.level minimal)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Logic
**Required evidence**: Test: waived at qa.level minimal (advisory).

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/ourbrick/story-001-xp-level-up-draft.md`
- Unlocks: `production/epics/ourbrick/story-004-evolutions-storm-fortress.md`, `production/epics/ourbrick/story-005-meta-progression.md`

## Completion Notes
**Completed**: 2026-11-16
**Criteria**: 8/8 reported passing by the person from play in Unity; none retained as an image
**Deviations**: BLOCKING evidence gap accepted by the person at close — no screenshot under `production/qa/evidence/story-002-explode-rowblast-barrier-vitality/`, so the criteria are asserted, not observed. Run result stayed NOT VERIFIED. Known, unfixed (engine check): an Explode cascade can create a few hundred flash objects because the pool has no cap; a comment in `RunUpgradeState.cs` overstates how safe damage-before-visuals is in a cascade.
**Test Evidence**: waived at qa.level minimal; none retained
**Reviewed by**: self, no independent review

## Calls beyond the design
- Area's Jumps drives Explode diagonals (Jumps >= 1) and Row Blast extra rows each side (`BrickManager.cs`, `RowBlastHitEffect.cs`) · kept 2026-11-16
- Explode and Row Blast do flat damage 2/3/4/5/6 (`UpgradeAssetBuilder.cs`) · kept 2026-11-16
- Row Blast fires every 10/9/8/7/6 hits, one counter per run shared by all balls, hitting the struck brick's row (`RunUpgradeState.cs`, `RowBlastHitEffect.cs`) · kept 2026-11-16
- Barrier starts charged, recharges after 6/5/4/3/2 waves, levelling up doesn't shorten a running countdown (`RunUpgradeState.cs`) · kept 2026-11-16
- Vitality gives +1 max HP and heals 1 per level (`GameManager.cs`, `UpgradeAssetBuilder.cs`) · kept 2026-11-16
- Logs on by default in the Editor and development builds via `LogUpgradeEffects` (`RunUpgradeConfig.cs`) · kept 2026-11-16
- Explode: orange flash 0.25 s growing 1.0 to 1.5 cells plus 0.15 s neighbour flashes; Row Blast: yellow bar 0.2 s, drawn on empty rows too (`UpgradeVfx.cs`, `RunUpgradeConfig.cs`) · kept 2026-11-16
- Barrier: solid blue strip while charged, visible during the draft, white flash 0.4 s on absorb; Vitality pip pops 1.5x in green for 0.35 s (`UpgradeVfx.cs`, `HealthHUD.cs`) · kept 2026-11-16
