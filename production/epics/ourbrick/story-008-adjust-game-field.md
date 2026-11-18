# Story 008: Adjust the game field

> **Epic**: OurBrick
> **Status**: Complete
> **Layer**: Core
> **Type**: Integration
> **Estimate**: M (~2 days)
> **Build step**: core
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-11-18

## Context

**GDD**: `design/game-brief.md` (Core loop: aim and fire; Goal & fail state: breach)
**Requirement**: `Brief MVP feature 9`

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Unity 6000.0.58f2 | **Risk**: NOT ASSESSED (no VERSION.md risk rating)
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

*From `design/game-brief.md` (Core loop, Goal & fail state) and the change asked for, at the deadline-thin size:*

- [ ] The grid has one more row at the bottom. Bricks breach (and damage the player) when they reach the new lowest row, one row lower than before; the danger line sits under it.
- [ ] The first brick row spawns one row higher, and the top wall sits one row higher.
- [ ] The camera and field show everything: top wall, spawn row, breach line and launcher fully visible, in landscape and in portrait.
- [ ] The HUD top stack still ends above the first brick row after the shift (no overlap with bricks).
- [ ] Aiming starts only by pressing on the bottom-most row (the strip with the launcher, below the breach line). A press anywhere else does not aim.
- [ ] Slingshot feel: dragging left along that row aims the shot to the right, dragging right aims it left; a longer pull tilts the angle further, up to the max aim angle.
- [ ] The aim preview line shows while dragging; releasing fires; an invalid angle does not fire, as today.
- [ ] Existing rules work on the new rows: lose 1 HP and clear the bottom 3 rows on a breach, a boss breach ends the run, and Barrier, Fortress and the boss danger warning follow the new lowest row.
- [ ] Row count and pull sensitivity are config fields, not literals. Mouse and touch both work.

---

## Implementation Notes

- Today: rows 0 (bottom, y = -3.5) to `SpawnRow` 6, `CellSize` 1, `GridOrigin` (-3.5, -3.5) in `BrickManager`; `WallTop` at y = 4.5 and `DangerLine` at y = -4 in `BrickbreakerPrefabBuilder.BuildField`; camera size 5.8 at y = -0.25.
- Moving the breach line down one row and the spawn row up one row grows the field by two rows: raise the camera size/position to fit, move the launcher below the new line, and rebuild the prefabs (Tools > Brickbreaker Base > Build Prefabs overwrites every prefab).
- `HudBuilder` / `HudColumn` lay the top stack out as fractions of the screen height and assume the first brick row is about 22% down: recheck it (see TD-002 evidence in `production/qa/evidence/td-002-hud-layout/`).
- Aiming today: drag anywhere inside `InputZoneMin`/`InputZoneMax` in `LauncherController`. Replace the start zone with the bottom-most row strip and derive the angle from the horizontal pull offset, opposite to the drag direction; keep `MaxAimAngle` and the preview line.
- Do not change ball speed, skills or the breach rules themselves, only the rows they work on.

---

## Out of Scope

- Art polish of the new rows and walls
- Tuning the pull sensitivity beyond a sensible default
- A second aiming mode, or keeping the old drag-in-field aiming
- Ball, skill and boss changes

---

## Files

- Assets/BrickbreakerBase/Runtime/BrickManager.cs
- Assets/BrickbreakerBase/Runtime/LauncherController.cs
- Assets/BrickbreakerBase/Runtime/HudBuilder.cs
- Assets/BrickbreakerBase/Runtime/HUD/HudColumn.cs
- Assets/BrickbreakerBase/Editor/BrickbreakerPrefabBuilder.cs
- Assets/BrickbreakerBase/Prefabs/ (rebuilt)
- Assets/Scenes/SampleScene.unity (Main Camera size 6.2 at y 0; Launcher y -5.5)

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above*

---

## Test Evidence

**Story Type**: Integration
**Required evidence**: Test: waived at qa.level minimal (advisory). Still launched and observed before close: a retained screenshot of the new field (top wall, spawn row, breach line, launcher) and of a pull-aim in progress.

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: None (stories 001–007 are Complete)
- Unlocks: None

## Completion Notes
**Completed**: 2026-11-18
**Criteria**: 9/9 passing (the new aiming, portrait view and breach rules rest on the person's "Yes — passes"; no retained image of them)
**Deviations**: ADVISORY, accepted by the person — no retained screenshot of a pull-aim in progress (the Editor ignores simulated mouse input unless focused, and the person could not capture the cursor); the field, breach line, spawn row and HUD are covered by `02-field-play.png`. Also: `HudColumn.cs` and two scene edits (Main Camera size 6.2, Launcher y -5.5) went beyond the original Files list.
**Test Evidence**: waived at qa.level minimal; field screenshot `production/qa/evidence/story-008-adjust-game-field/02-field-play.png`
**Reviewed by**: self, no independent review

## Calls beyond the design
- Grid: row 0 at y -4.5, spawn row 8, top wall y 5.5, danger line y -5, launcher y -5.5 (`BrickManager.cs`, `BrickbreakerPrefabBuilder.cs`) · kept 2026-11-18
- Camera size 6.2 centred at y 0, set in `SampleScene.unity` · kept 2026-11-18
- Pull mapping 20 degrees per unit capped at 75, a pull under 0.2 units does not fire, a long pull clamps (`LauncherController.cs`) · kept 2026-11-18
- Aim strip about 1 unit tall by 6 wide around the launcher (`LauncherController.cs`) · kept 2026-11-18
- Collect point moved to y -6.4, now outside the camera view (`BrickbreakerPrefabBuilder.cs`) · kept 2026-11-18
- HUD column bottom at 19.5%, aspect ratio 0.51, ball-count label raised to 130 px (`HudColumn.cs`, `HudBuilder.cs`) · kept 2026-11-18
- The old drag-anywhere aiming and its input-zone fields were removed (`LauncherController.cs`) · kept 2026-11-18
