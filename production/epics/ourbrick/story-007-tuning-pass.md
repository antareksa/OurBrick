# Story 007: Tuning pass

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Feature
> **Type**: Config/Data
> **Estimate**: M (~1.5–2 days)
> **Build step**: deepen — run upgrades, boss bricks and evolutions, meta-progression
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-18

## Context

**GDD**: `design/game-brief.md` (First minute, Challenge; detail: `design/run-upgrades.md` → Tuning knobs)
**Requirement**: `Brief Your systems: run upgrades` · `Brief Your systems: boss bricks and evolutions` · `Brief Your systems: meta-progression`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

Added at the person's request (2026-11-16): build every system first with placeholder values, tune them together at the end.

---

## Acceptance Criteria

*From `design/game-brief.md` (First minute, Challenge) and `design/run-upgrades.md` (Tuning knobs):*

- [ ] XP curve: the first draft appears within the first few waves (~wave 3), as the brief's First minute describes. (Story 001 playtest: first draft at wave 7 with XP 1/brick, thresholds 8/12/16/20/24.)
- [ ] Skill and passive values (Chain Lightning, Area, Explode, Row Blast, Barrier, Vitality) reviewed in play: each feels worth picking, none is an automatic pick.
- [ ] Boss HP multiplier and Regenerating heal %: a boss is killable in ~5 volleys with a reasonable build.
- [ ] Barrier recharge waves, chest coin bonus, and meta unlock thresholds (wave 20, first boss kill) checked in play.
- [ ] Final values recorded in `design/run-upgrades.md` → Tuning knobs, each with a one-line reason.
- [ ] Values changed only in config assets (ScriptableObjects), never in code.

---

## Implementation Notes

- Config/Data story: no programmer agent. Each change is shown as from → to and written after an ask.
- Placeholder values to revisit are listed in each story's "Own calls" (stories 001–005) and in `production/session-state/active.md`.

---

## Out of Scope

- New mechanics or code changes. A value that can't be tuned without code goes back to its story.

---

## Files

- Assets/BrickbreakerBase/Resources/RunUpgradeConfig.asset
- Assets/BrickbreakerBase/Upgrades/ChainLightning.asset
- Assets/BrickbreakerBase/Upgrades/Explode.asset
- Assets/BrickbreakerBase/Upgrades/RowBlast.asset
- design/run-upgrades.md

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Config/Data
**Required evidence**: smoke check pass (`production/qa/smoke-*.md`) plus a short playtest note.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/ourbrick/story-002-explode-rowblast-barrier-vitality.md`, `production/epics/ourbrick/story-003-boss-brick.md`, `production/epics/ourbrick/story-004-evolutions-storm-fortress.md`, `production/epics/ourbrick/story-005-meta-progression.md`
- Unlocks: None

## Completion Notes
**Completed**: 2026-11-18
**Criteria**: 3/6 passing; DEFERRED to the person's playtest: skill and passive values worth picking, boss killable in ~5 volleys, Barrier recharge / chest coin bonus / unlock thresholds checked in play
**Deviations**: None. `RunUpgradeConfig.asset` also carries story 006's re-saved UI fields and the person's debug settings (`DebugGrantStartLoadout`, `DebugForceBossWave`); `UpgradeAssetBuilder.cs`, if re-run, would write the old defaults back.
**Test Evidence**: waived at qa.level minimal (smoke report); screenshot `production/qa/evidence/story-007-tuning-pass/01-xp-bar-new-threshold.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- XP per brick 2 and thresholds 7/10/14/18/22, from the story-001 playtest (`RunUpgradeConfig.asset`) · kept 2026-11-18
- Chain Lightning jumps 1/2/3/3/4 and reach 1.5/1.5/1.5/2/2; damage % left alone since arc damage rounds to 1 (`ChainLightning.asset`) · kept 2026-11-18
- Explode damage 8/11/14/17/20 (`Explode.asset`) · kept 2026-11-18
- Row Blast damage 2/4/6/8/10 (`RowBlast.asset`) · kept 2026-11-18
- Boss x4 with 10% regen, chest 150 coins, Barrier 6/5/4/3/2, Vitality, Area and the two unlocks kept as they were, with reasons in `design/run-upgrades.md` · kept 2026-11-18
