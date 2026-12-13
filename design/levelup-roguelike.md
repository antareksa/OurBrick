Brick-Breaker Roguelike

# Brick-Breaker Roguelike

## Target Audience
Casual-Midcore

## Aesthetics (MDA)

- Chaos (Spectacle)
Seeing dozens of balls bouncing around the field, breaking bricks here and there, creating satisfying chaos.

- Strategic (Challenge & Expressions)
The chaos is planned to some extend through smart choice of upgrades/powerups.

## Design Pillars

- Simple choices but still have strategic value.
Since the targeted players are casual-midcore, offering complex choices that took them more than 30 seconds to decide is not encouraged. However, the choice itself need to be interesting and clear enough that players can visualize how each choices can benefit their current playstyle, thus adding the strategic value.

- The rest can refer to the Aesthetics.

## Core Loop
Aim → Shoot balls → Ball hits brick → Brick counter decreased → Brick destroyed on 0 counter → gain XP → Level up → Pick upgrades

## Mechanics

### Base Brick-Breaker

- The base brick-breaker mechanics used in this game is not one that use paddle.

- Instead, player aims toward certain direction, then shoot every ball they have to where they are aiming.

- The balls will travel in-line.

- The bricks have counter/HP. If hit by a ball, decrease the HP. If HP reaches 0, the brick is destroyed.

- The bricks come in waves. The bricks will move forward towards the player every wave. When all the balls have been retrieved, start next wave.

- After 15 waves, spawn a boss brick (value is still subject to balancing).

#### Boss Rules (updated 2026-12-06: make defeating a boss more rewarding)

- Defeating a boss gives the player 2 rewards:
  - A **Power chest** appears where the boss died. Hit it with a ball to claim it. It upgrades one of the powers the player already has, picked at random, and the card is at least **Uncommon**. (If the player owns nothing that can be upgraded, it grants a General power instead.) A floating text shows what was upgraded. *(Implementation note: like balloons, an unclaimed chest drifts down with the bricks and disappears past the bottom row.)*
  - **A lot of XP**: XP(L) x 1.5, where XP(L) is the XP needed for the player's next level, so it always gives at least one level-up.
- Boss HP = the wave's brick HP x 7.

- Game over after player’s health reaches 0.

### Progression (updated 2026-12-12)

- Player level starts from 0. XP received per brick = 1.
- XP needed to go from level L-1 to L: `XP(L) = round(3 + L^1.3)` (L = 1..: 4, 5, 7, 9, 11, 13, 16, 18, 20, 23...).
- Brick HP on wave n (HUD wave number): `HP(n) = round(1 + 0.25 x (n - 1)^1.75)` (waves 1,2,3,5,10,15,20,30: 1, 1, 2, 4, 13, 26, 44, 92).
- Boss HP = brick HP x 7. XP for defeating a boss = `XP(L) x 1.5`.
- Phantom balls now always pierce bricks; Phantom - Aftershock is 3/4/5/6.

### New Mechanics

#### 'Balloon' Balls

- There is a chance that the field will also spawn a balloon-like object that contains a ball.

- If player's ball hits that balloon, player will get one ball permanently.

- The chance the balloon will appear increases as the waves go on without spawning one. After that, the spawn chance of the balloon will reset. Base calculation (for now. It will be balanced later as more data acquired):
  - Base spawn chance → 30%
  - Spawn chance increment per wave → 5%

- Exclusive calculation for early game:
  - Wave 1 & 2 has 0% spawn chance and no increment spawn chance.
  - Wave 3 has 100% spawn chance.
  - After that, use Base Calculation.

- The purpose of this mechanic is to help players get more balls in early game. The effect will diminish as player progress through the run.

### Health System

- If a brick reaches the player, player receives damage. The damage received is equal to the remaining counter of the bricks. The bricks will be destroyed after hitting the player, except for boss bricks. The bricks destroyed this way will still give XP to player, but it will not trigger any of the player's on kill ability.

- There is a chance a Health Balloon will appear like Ball Balloon. When hit with a ball, it will heal player on wave ends (after all balls have been retrieved). The heal should trigger before the damage the player will receive from bricks. Base calculation (For now. It will be balanced later as more data acquired):
  - Base spawn chance → 15%
  - Spawn chance increment per wave → 5%
  - Heal amount → 15

### Power System

#### Base rules
Inspiration: Vampire Survivor, Megabonk

- Players gain power/upgrades from leveling up (other sources of power are still TBD).

- Level up → show three choices of upgrade/power → pick one.

- The power affects globally. It is not tied to individual balls.

- Each power starts off weak. Once player acquire a certain power, there is a chance that an upgrade to that power will be given in the choice when leveling up.

- The upgrade of a power is not strictly linear. Some upgrades can simply increase the damage of the power, increase the quantity, or increase the chance to make it more reliable.

- Upgrades have different rarity. Higher rarity has better value.

- A power can only be upgraded up to 10 level (except for general upgrades). Picking any up upgrades of any rarity will increase the power’s level by 1.

#### Power type based on the Trigger:

- On hit → when a ball is hitting brick

- On wall bounce → when a ball is hitting walls

- On kill → when a brick is destroyed via any sources

- On shot → when shooting (ball amount is irrelevant)

- On retrieve → when all balls have been retrieved (ball amount is irrelevant)

#### List of Powers

| Archetype | Name | Effect | Value (Rarity: Normal/Uncommon/Rare/Epic) | Availability | 
| General | More Balls | +<X> balls | 2/3/4/5 | Available by default | 
| General | Max Health | Max health +<X> | 10/20/30/40 | Available by default | 
| General | XP Gain | Increase XP gain by <X>% | 2.5/5/7.5/10 | Available by default | 
| General | Luck | Increase Luck by <X>.
(Luck increases the chance of finding rare upgrades).
Default → 0, Max → 100. 
At max level, the chance for each rarity tier is: 20/35/28/17 | 5/7.5/10/12.5 | Available by default | 
| Vampirism | Vampirism | Destroying a brick heals you for <X> (multiple Vampirism increase <X>). | 3/4/5/6 | Available by default | 
| Phantom Balls | Phantom - Reflection | On shot, spawn <X> Phantom Balls in a mirroring direction. Phantom Balls always pierce bricks and can’t trigger any on hit ability (multiple Phantom - Reflections increase <X>). | 2/3/4/5 | Available by default | 
| Phantom Balls | Phantom - Aftershock | Destroying a brick spawns <X> Phantom Balls in a random direction (multiple Phantom - Aftershocks increase <X>). | 3/4/5/6 | Available by default | 
| Lightning | Chain Lightning | Hit bricks <X> times to unleash lightning that strikes <Y> random bricks for <Z> damage. | Normal only
X → 12
Y → 3
Z → 5 | Available by default.
Offered once only. | 
| Lightning | Chain Lightning - Surge | Reduce the hit required to unleash the lightning by <X>. Can’t go lower than 3 (this upgrade won’t be offered anymore if X=3). | 1/2/3 | After picking
Chain Lightning | 
| Lightning | Chain Lightning - Propagation | Increase the number of lightning by <Y>. | 1/2/3 | After picking
Chain Lightning | 
| Lightning | Chain Lightning - Overcharge | Increase the lightning damage by <Z>. | 2/3/4/5 | After picking
Chain Lightning | 
| Explosion | Explosion | Hitting bricks has <X>% chance to also damage adjacent bricks for <Y> damage (Bomberman style). | Normal only
X → 33%
Y → 5 | Available by default.
Offered once only.
 | 
| Explosion | Explosion - Reach | Increase the range of the explosion by <Z>. Can’t go higher than 3 (this upgrade won’t be offered anymore if Z=3). | Rare/Epic only
1/2 | After picking
Explosion. | 
| Explosion | Explosion - Volatility | Increase the explosion chance by <X>%. Can’t go higher than 100% | 3/5/7/9 | After picking
Explosion. | 
| Explosion | Explosion - Potency | Increase the explosion damage by <Y>. | 2/3/4/5 | After picking
Explosion . | 
| Piercing | Lancer | Your first <X> balls pierce up to <Y> bricks before bouncing off. | Normal only
X → 2
Y → 2 | Available by default.
Offered once only. | 
| Piercing | Lancer - Reinforcements | Increase the number of Lancer balls by <X>. | Uncommon/Rare
1/2 | After picking
Lancer. | 
| Piercing | Lancer - Momentum | Increase the number of bricks that can by pierced by <Y>. | Uncommon/Rare/Epic
1/2/3 | After picking
Lancer. | 
| Execution | Executor | Your last <X> balls deal <Y> bonus damage on direct hits. (It is possible for Lancer and Executor to overlap, causing some balls to have both Lancer and Executor effect.) | Normal only
X → 1
Y → 3 | Available by default.
Offered once only. | 
| Execution | Executor - March | Increase the number of Executor balls by <X>. | 1/2/3/4 | After picking
Executor. | 
| Execution | Executor - Lethality | Increase the bonus damage of Executor balls by <Y>. | 2/4/6/8 | After picking
Executor. |

#### Power Spawn Rule

- Power that falls into General Archetype can only appear at most one per level up.

- The upgrade for a power must have the highest probability to show up. Example: After picking Chain Lightning, the next level ups should have higher chance to show Chain Lightning - Surge, Chain Lightning - Propagation, or Chain Lightning - Overcharge.

- Use this probability for a start: General : Upgrade : New Power = 25% : 45% : 30%
