# Run Upgrades

> Companion to `design/game-brief.md` — the detail behind its Hooks and Features,
> kept here so the brief stays one page. Designed in a brainstorm on 2026-11-16.
> Unmarked = the person decided it. *(provisional)* = Claude proposed it and the
> person accepted the overall shape, not each line. All numbers are tuning
> values for playtest, not decisions.

## How upgrades are earned
- Breaking bricks fills an **XP bar**. When it fills, after the shot ends (never mid-volley), the player **picks 1 of 3** upgrades.
- A pick either adds a new upgrade or levels up one already owned.
- **Slots:** 4 skills and 3 passives per run. Each upgrade levels up to **5**.
- Coins are unchanged: they still buy balls. No upgrade adds balls.

## Skills (trigger on hit, apply to every ball)
| Skill | What it does |
|---|---|
| Chain Lightning | A hit arcs to 1–3 nearby bricks for partial damage |
| Splash | A hit damages the 4 adjacent bricks (diagonals at higher levels) |
| Row Blast | Every Nth hit damages the whole row |
| Column Laser | Every Nth hit damages the whole column |
| Explode | A killed brick damages its neighbours, so kills can cascade |
| Shrapnel | A killed brick fires small shards in random directions |
| Clone Ball | A kill spawns a temporary extra ball for the rest of the volley |
| Meteor | At each wave start, random bricks are hit automatically |
| Barrier | Absorbs one normal-brick breach without HP loss, then recharges after X waves. **Does not stop a boss.** |

Built on the existing `BaseBallHitEffect` hook and `BrickManager` grid queries; this is the rework of the old ball hit effects.

## Passives
| Passive | What it does |
|---|---|
| +Damage | More damage per ball hit |
| Crit | Chance to deal double damage; crit damage scales at higher levels |
| Area | Larger skill reach: more chain jumps, bigger splash, wider blasts |
| Vitality | +1 max HP, and heals 1 when taken |

With 3 passive slots and 4 passives, one is always left out. That is the build decision.

## Evolutions (combos) — build step 3
A level-5 skill plus its paired passive evolves when the player opens a **boss chest**. The evolved skill replaces the original for the rest of the run.

| Skill (level 5) | + Passive | → Evolution *(provisional)* |
|---|---|---|
| Chain Lightning | Area | **Storm**: a hit arcs to every brick within a wide radius |
| Splash | +Damage | **Shockwave**: splash hits a 3×3 area at full damage |
| Explode | Area | **Chain Reaction**: explosions trigger further explosions with no falloff |
| Shrapnel | Crit | **Razor Burst**: more shards, and every shard crits |
| Meteor | Area | **Meteor Shower**: each meteor hits a 3×3 area |
| Barrier | Vitality | **Fortress**: 2 charges, faster recharge, and **can save the player from a boss breach** |
| Row Blast + Column Laser | (two skills) | **Cross Blast**: each trigger hits the whole row and column |
| Clone Ball | Crit | **Twin Volley**: clones last into the next volley too |

## Boss bricks — build step 3
- **When:** every 10 waves (10, 20, 30…).
- **Size:** 2×2, taking 4 grid cells. Needs grid changes: today every brick is 1 cell.
- **HP:** a multiple of that wave's base HP, tuned so it is killable in ~5 volleys (it spawns with its bottom edge at row 5 and descends one row per wave).
- **Rule:** one at random per boss:
  - *Armored*: skills deal half damage to it.
  - *Regenerating*: heals 10% of max HP every wave.
  - *Shielded*: blocks the first hit of every volley.
- **Breach:** a boss reaching the bottom row is **instant game over**. Only the Fortress evolution can save the player. The danger warning should flag the boss about 2 waves before its breach. *(provisional)*
- **Reward:** a chest. It evolves an eligible skill if the player has one, otherwise it gives a free level-up and a coin bonus. *(provisional)*

## Later, only if needed
- **Active ultimate:** one meter filled by kills, used between shots while aiming (e.g. Overcharge, Earthquake, Strike). Add only if playtests show players feel helpless at boss breaches. *(provisional)*
- **Ball gacha:** dropped, replaced by the level-up draft. Can be revisited later.

## Deadline scope (by 2026-12-16)
Personal goal, solo part-time: a thin version of every system ships first; the full design above stays the target for after. Stories: `production/epics/ourbrick/`.

| System | Thin, by the deadline | After the deadline |
|---|---|---|
| Skills | Chain Lightning, Explode, Row Blast, Barrier | Splash, Column Laser, Shrapnel, Clone Ball, Meteor |
| Passives | Area, Vitality | +Damage, Crit |
| Boss bricks | 1×1, Regenerating, instant game over on breach, chest | 2×2, Armored, Shielded |
| Evolutions | Storm, Fortress | the other 6 |
| Meta | saved best score/wave; Explode unlocks at wave 20, Barrier on first boss kill (PlayerPrefs) | capped power boost, more unlocks |

## Tuning knobs (set in playtest)
XP per brick and the level-up curve · each skill's values per level (jumps, N, damage %) · Barrier recharge waves · boss HP multiplier · Regenerating heal % · chest coin bonus.

### Values as of the tuning pass (2026-11-18, Story 007)
Config lives in `Assets/BrickbreakerBase/Resources/RunUpgradeConfig.asset` and `Assets/BrickbreakerBase/Upgrades/*.asset`. **Changed** = set in this pass. **Unchanged** = kept on purpose, with the numbers that justify it. These are estimates worked out from the code (brick HP curve, coin income, how arc damage rounds), not yet confirmed in play. The least certain input is how many hits a ball lands per volley; start the next playtest by checking the boss against it.

| Knob | Value | Status | Reason |
|---|---|---|---|
| XP per brick | 2 (was 1) | Changed | Story 001's playtest gave the first draft at wave 7 (~1.1 bricks killed per wave); 2 XP per brick puts it near wave 3, as the brief's First minute asks. |
| Level-up thresholds | 7 / 10 / 14 / 18 / 22 (was 8 / 12 / 16 / 20 / 24) | Changed | Same shape, scaled to the doubled XP: drafts at roughly waves 3, 7, 14, 22, 31 on the playtest's kill rate. Re-check once builds kill faster. |
| Chain Lightning jumps | 1/2/3/3/4 (was 1/1/2/2/3) | Changed | Arc damage is max(1, round(ball damage x %)) and ball damage is 1, so the 50-80% values always round to 1 and level 2 (1 jump, same as level 1) did nothing. Now each level adds a jump or reach. |
| Chain Lightning reach | 1.5/1.5/1.5/2.0/2.0 (was 1.5 at every level) | Changed | Level 4 adds reach so no level is dead. The damage % (50/60/60/70/80%) is left as is: it cannot matter at ball damage 1, and matters again once a damage passive exists. |
| Explode damage | 8/11/14/17/20 (was 2/3/4/5/6) | Changed | It unlocks at wave 20, where a normal brick has about 53 HP, so 2-6 was under 12% of it and could never cascade. Level 1 is now about 15% and level 5 about 38% of a wave-20 brick. |
| Row Blast damage | 2/4/6/8/10 (was 2/3/4/5/6) | Changed | Level 1 stays 2, right for waves 3-7 (bricks have 1-14 HP). Higher levels keep pace with HP growth: about 19 at wave 10, 53 at wave 20, 100 at wave 30. Trigger interval 10/9/8/7/6 hits is kept. |
| Area | reach +0.4/0.8/1.2/1.6/2.0, extra jump from level 3 | Unchanged | Reach 1.5 already covers diagonals; +0.4 to +2.0 widens it step by step, and it is the pair for Storm. Nothing dead. |
| Barrier | recharge 6/5/4/3/2 waves | Unchanged | A breach costs 1 of 3 HP. A 6-wave recharge at level 1 is a real but modest save; level 5 at 2 waves is strong but costs a skill slot, and it is the pair for Fortress. |
| Vitality | +1 max HP per level, up to +5 | Unchanged | The thin build has only 2 passives and 3 passive slots, so Area and Vitality are always both picked; there is no pick decision to tune with values. |
| Boss HP multiplier | x4 (76 HP at wave 10) | Unchanged | Needs about 108 damage over 5 volleys (76 plus ~8 regen per wave), about 22 per volley. Coin income buys roughly 7-9 balls by wave 10, which gets there at about 3 boss hits per ball. Killable, not free. |
| Regenerating heal | 10% of max HP per wave | Unchanged | 8 HP per wave on a 76 HP boss is well under the ~22 per volley a reasonable build deals, so it slows a weak build without stopping a decent one. |
| Chest coin bonus | 150 coins | Unchanged | About 3-4 balls (40 each), roughly a quarter of the coin income over the first 10 waves: noticeable without outweighing the evolution or free draft that comes with it. |
| Meta unlocks | Explode at wave 20, Barrier on first boss kill | Unchanged | Reaching wave 20 needs beating the wave-10 boss, so Barrier always unlocks before Explode: defensive first, then the damage skill. |

The evolutions (Storm, Fortress) keep their first-build values and have no tuning criterion in this story. If `UpgradeAssetBuilder.cs` is ever re-run it rewrites the assets with its own defaults, so tuned values must be re-applied.
