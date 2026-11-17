# Story 004: Evolutions — Storm and Fortress

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Feature
> **Type**: Logic
> **Estimate**: S–M (~1.5 days)
> **Build step**: thin — boss bricks and evolutions
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-17

## Context

**GDD**: `design/game-brief.md` (detail: `design/run-upgrades.md` → Evolutions, Deadline scope)
**Requirement**: `Brief MVP feature 8`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/run-upgrades.md`, scoped to this story:*

- [ ] A skill is eligible to evolve when it is level 5 and its paired passive is owned (any level): Chain Lightning + Area → Storm; Barrier + Vitality → Fortress.
- [ ] Opening a boss chest with an eligible skill evolves it instead of giving the free draft (the coin bonus still applies). With two eligible, the player picks one.
- [ ] The evolved skill replaces the original in its slot for the rest of the run; the passive stays.
- [ ] **Storm**: a hit arcs to every brick within a wide radius (config).
- [ ] **Fortress**: 2 charges, faster recharge (config), and a charge **saves the player from a boss breach** — the boss is knocked back up (rows from config) instead of game over.
- [ ] Restart clears evolutions.

---

## Implementation Notes

- Evolution recipes as data (skill id + passive id → evolved definition), so the 6 later evolutions are data, not code paths.
- Fortress boss save hooks the boss-breach branch added in Story 003.

---

## Out of Scope

- After the deadline: Shockwave, Chain Reaction, Razor Burst, Meteor Shower, Cross Blast, Twin Volley
- Story 006: the evolution reveal UI

---

## Files

- Assets/BrickbreakerBase/Runtime/Upgrades/EvolutionRecipe.cs (new)
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeConfig.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeDefinition.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/RunUpgradeState.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/ChainLightningHitEffect.cs
- Assets/BrickbreakerBase/Runtime/Upgrades/UpgradeVfx.cs
- Assets/BrickbreakerBase/Runtime/BrickManager.cs
- Assets/BrickbreakerBase/Runtime/HUD/DraftHUD.cs
- Assets/BrickbreakerBase/Runtime/SoundManager.cs
- Assets/BrickbreakerBase/Editor/UpgradeAssetBuilder.cs
- Assets/BrickbreakerBase/Upgrades/Storm.asset, Fortress.asset (generated)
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

- Depends on: `production/epics/ourbrick/story-002-explode-rowblast-barrier-vitality.md`, `production/epics/ourbrick/story-003-boss-brick.md`
- Unlocks: `production/epics/ourbrick/story-006-upgrade-ui.md`

## Completion Notes
**Completed**: 2026-11-17
**Criteria**: 6/6 passing — observed in retained screenshots: eligibility and the two-card EVOLVE draft, Storm arcs, Fortress 2 charges, the Fortress boss save with knockback, and a plain Barrier not saving from a boss; asserted by the person without an image: coin bonus with the evolution chest, evolved skill replacing the original and not being re-offered, Fortress recharge, restart clearing evolutions
**Deviations**: BLOCKING evidence gap accepted by the person at close — four behaviours have no retained image. OUT OF SCOPE: `Resources/RunUpgradeConfig.asset` modified by Unity (links and recipes), not on the Files list. Known, unfixed: other sounds (brick destroyed, coin collect, wall bounce) can still stack in one frame; with two bosses breaching and one charge the save flash plays and then the run ends.
**Test Evidence**: waived at qa.level minimal; screenshots `production/qa/evidence/story-004-evolutions-storm-fortress/evolve-draft.png`, `storm-arcs.png`, `fortress-two-charges.png`, `fortress-boss-save.png`, `boss-breach-game-over.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Storm: radius 3 plus Area's radius, 50% damage, one level, at most 12 arcs drawn per ball (`UpgradeAssetBuilder.cs`, `RunUpgradeConfig.cs`) · kept 2026-11-17
- Fortress: 2 charges, one charge back per 3 waves, 3-row knockback to the nearest free cell, starts full (`UpgradeAssetBuilder.cs`, `BrickManager.cs`) · kept 2026-11-17
- One Fortress charge covers the whole breach that wave, including normal bricks breaching with the boss (decided by the person during the engine check) (`BrickManager.cs`) · kept 2026-11-17
- Chest rules: evolution drafts open before level-ups, two eligible skills show both in one draft, an empty evolution draft falls back to the free draft (`RunUpgradeState.cs`) · kept 2026-11-17
- Evolution visuals: white flash over the grid 0.8 s, purple Storm arcs, thick gold Fortress lines, gold pulse on a boss save, draft label "EVOLVE / From > To" (`UpgradeVfx.cs`, `DraftHUD.cs`) · kept 2026-11-17
- Logs: [Evolve] and [Fortress] on, per-hit [Storm] off by default (`RunUpgradeConfig.cs`) · kept 2026-11-17
- Hit sound plays at most once per frame (`SoundManager.cs`) · kept 2026-11-17
- Debug start loadout, editor and development builds only, off by default (`RunUpgradeConfig.cs`, `RunUpgradeState.cs`) · kept 2026-11-17
