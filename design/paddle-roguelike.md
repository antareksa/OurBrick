# Paddle Roguelike: Design (4th variant, draft for review)

Status: built (first playable) on `experiment/paddle-roguelike-design`. Numbers live in `Assets/PaddleGame/PaddleConfig.asset`. Numbers marked *(placeholder)* are guesses to tune by playing.

## Core loop
Move the paddle → bounce balls → break bricks → gain EXP and catch drops → pick a boon →
survive as the bricks keep coming. The run is endless; it ends when HP reaches 0 or a big brick reaches the paddle.

## Screen and controls
- Portrait.
- Drag anywhere; the paddle follows the finger left and right.
- Where a ball hits the paddle sets its bounce angle.
- A new ball serves from the paddle after a short pause *(placeholder: 1 s)*.

## HP
- HP is a gauge, not a number of lives. Max 100 *(placeholder)*.
- Every missed ball: -5 HP.
- A brick reaching the paddle line: -5 HP, same as a missed ball. The brick disappears.
- A big brick reaching the paddle line is an immediate game over.

## Balls and deck
- The deck is the set of balls you own. You start with 3 Normal balls in the deck and 1 ball in play.
- Every copy counts, so more copies of a ball make it drop more often.
- The ball deck holds at most 5 balls *(placeholder)*.
- Balls can only be removed when the deck is full (see EXP and boons). Normal balls can be removed too.
- The served ball is Normal even if no Normal ball is left in the deck.
- Catching a Ball drop adds one ball in play, picked fully at random from the deck.
- A miss does not spawn a ball. Only when none are left, a Normal ball is served.
- At most 30 balls in play *(placeholder)*.

| Ball | Effect | Chest upgrade makes stronger |
|---|---|---|
| Normal | 1 damage *(placeholder)* | Damage |
| Bomb | Also damages neighbouring bricks | Damage, radius |
| Lightning | Chains to nearby bricks | Damage, number of chains |
| Fire | Burns bricks over time | Burn damage, burn time |
| Pierce | Passes through bricks | Damage, bricks pierced |
| Split | Every time it touches the paddle it throws 2 copies (+1 every 2 levels). A copy vanishes after 3 brick hits and costs no HP if lost | Damage, copy hits (+1 each level) |
| Charge | Each wall bounce since its last paddle touch adds 1 damage (up to 4); it swells and brightens as it charges, and resets on the paddle | Damage, charge cap (+1 each level) |
| Gambler | Becomes a random ball type from the deck (never another Gambler) on launch and every time it touches the paddle, and acts as that ball until the next touch. Each Gambler level adds +1 damage | Damage |
| Vampire | Heals 1 HP for every brick it breaks (+0.5 per level) | Heal per brick |
| Satellite | 2 tiny balls orbit it and damage any brick they touch (one more every 2 levels). A brick can be hit by the same satellite every 0.5s | Damage, satellites |
| Rubber | Gains 12% speed with every brick hit (up to 1.6x, +0.2 per level) and +5 damage per 1.0 of extra speed. Resets on the paddle | Speed cap |
| Virus | Infects the brick it hits: 1 damage per second. When an infected brick breaks, 2 nearby bricks (within 1.5) get infected too. +1 damage and +1 spread every 2 levels | Damage, spread |

## Skills and skill deck
Skills work like balls: you have a skill deck, and more copies of a skill make it more likely to be picked.
You start with none. The skill deck also holds at most 5 *(placeholder)*.

**Skill meter.** Skills are no longer dropped. Every brick you break charges a skill meter *(12 bricks,
placeholder)*. When it is full, the next skill is picked at random from the deck, shown in the HUD
("NEXT ..."), and waits: you fire it when you want with SPACE / E or the SKILL button. The meter does
not charge again until it is fired. Echo still can fire a skill twice.

| Skill | Type | Effect | Chest upgrade makes stronger |
|---|---|---|---|
| Laser | One shot | Paddle fires upward | Damage, number of beams |
| Meteor | One shot | Hits random bricks | Damage, number of meteors |
| Wide paddle | Timed | Wider paddle | Width, duration |
| Freeze | Timed | Bricks stop moving | Duration |
| Safety floor | Timed | Balls cannot be missed | Duration |
| Multiball | One shot | Launches 3 extra balls (from the deck) at once | Number of balls |
| Rewind | One shot | Pushes all bricks back up 1.5 rows (stops at the top wall) | Rows |
| Sweep | One shot | A beam hits the row of bricks nearest the paddle | Damage, rows (one more every 2 levels) |
| Chain Mark | One shot | Marks 5 random bricks (purple ring); when one breaks the other marked bricks take 2 damage | Marks, damage |
| Minefield | One shot | Plants 4 mines on random bricks (orange ring); a mined brick explodes when it breaks | Mines, damage |
| Paddle blast | Timed | Every ball that touches the paddle fires a shockwave up its column | Damage, duration |

- Catching a one-shot skill again just fires it again.
- Catching a timed skill while it is running adds time.

## Combos
A combo switches on while both of its parts are in the decks (any copies). It shows in the HUD and the log.

| Combo | Parts | Effect |
|---|---|---|
| Napalm | Bomb + Fire | Bomb blasts also set the bricks they hit on fire |
| Thunderclap | Lightning + Bomb | Every lightning strike explodes |
| Conduction | Lightning + Pierce | Pierce hits also chain lightning to 2 bricks |
| Ember Trail | Fire + Pierce | Pierce ignites every brick it passes through |
| Firestorm | Fire + Meteor | Meteors set the bricks around the target on fire |
| Demolition | Bomb + Minefield | Mines explode 50% wider |

## Drops
A destroyed brick may drop one item *(placeholder: 26%)*. It falls straight down; catch it with the
paddle or lose it.

| Drop | Effect | Share of drops *(placeholder)* |
|---|---|---|
| Ball | Adds a random deck ball to play | 94% |
| Skill | *(removed: skills come from the skill meter)* | 0% |
| HP | Heals to full (rare) | 2% |
| Chest | Upgrades 1 to 3 owned balls or skills (rare) | 4% |

- Each drop has its own shape and colour.
- Drop pity: if no Ball drop has appeared for 20 bricks *(placeholder)*, the next drop is a Ball.

## EXP and boons
- Destroying a brick gives 1 EXP *(placeholder)*; it is added at once, nothing to catch.
- A full EXP bar pauses the game and offers 3 random boons: a ball or a skill to add to its deck.
- Boons never upgrade. Upgrades come only from chests.
- Balls and skills you already have can be offered again; each pick adds another copy.
- There is no other way to remove: while a deck is not full, nothing can be taken out of it.
- If you pick a boon for a deck that is already full, you must remove one from that deck before
  play resumes. The one you just picked can be the one removed.
- EXP needed: 8, then 4 more each level *(placeholder)*.

## Chests
- Upgrades 1, 2 or 3 random owned ball or skill types *(placeholder odds: 70% / 25% / 5%)*.
- Catching a chest pauses the game on a treasure window: "Treasure found!", press OPEN (or Enter / Space).
  The chest shakes, flashes open with light beams and a coin burst, and each upgrade spins in like a
  slot reel and lands with a pop. DONE (or Enter / Space) resumes. Pressing again while it plays skips ahead.
- With nothing left to upgrade the window says ALL MAXED OUT and gives nothing.
- An upgrade applies to every copy of that type, including balls in play.
- Max level 5 each *(placeholder)*.

## Bricks
- Bricks are square, 7 across.
- Each brick rolls its HP from a range: base to base+1. The base starts at 1 (so a row is a mix of 1s and 2s) and gains 1 every 15 s, so later rows are 2-3, then 3-4 and so on *(placeholder)*.
- Early rows are sparse: 4 starting rows, and each cell's chance of a brick rises from 65% to 85% over the first 3 minutes *(placeholder)*.
- Bricks move down slowly and continuously; new rows appear at the top automatically.
- Over time bricks get tougher and move faster: they start at 0.14 rows-speed and speed up by 30% of that per minute played *(placeholder)*.
- Big brick (boss): the first at 2 minutes, then 2 minutes after each one dies, much larger and with far more HP, each tougher than the last.
- A big brick reaching the paddle line is game over: destroying it in time is the target.
- The game pauses while you pick a boon.

## Passives
- Earned by killing a big brick: the game pauses, offers 3 random passives and you pick one.
- At most 4 passives, max level 5 each *(placeholder)*. Picking an owned one upgrades it.
- With all 4 slots taken only owned passives are offered; if all are maxed you get a full heal instead.
- The first version has these:

| Passive | What it does | Leveling up |
|---|---|---|
| Sweet Spot | Hitting with the paddle's center makes the ball glow and deal triple damage until it returns | Bigger center zone, more damage |
| Combo Heat | Each brick a ball breaks without touching the paddle adds damage | Higher damage limit |
| Split | A paddle bounce can split a ball into two short-lived copies: 10% chance, +5% per level | Higher chance, longer life |
| Wall Charge | Each wall bounce powers up the ball's next hit | More power per bounce |
| Echo | A skill sometimes triggers twice | Higher chance |
| Chain Reaction | Broken bricks sometimes explode into their neighbors | Higher chance, more damage |

- Split copies last 5 s *(placeholder)*, cannot split again and cost no HP when lost.
- Combo Heat resets when the ball touches the paddle.
- Wall Charge counts side and top walls, stacks up to 3 *(placeholder)* and is used up by the next brick hit.
- A brick broken by Chain Reaction can explode too.
- Other ideas are saved in `paddle-passive-ideas.md`.

## Phases
- One big brick killed ends one phase. The next big brick comes 2 minutes after the last one dies.
- Each big brick is tougher than the one before.

## Open for later
- Meta-progression, sound and art.

## In your words
> its basicly like basic brickbreaker now we will use paddle so user control that paddle to bounce.
> now for powerup, we can different ball with different powerup
> for each brick there is chance to drop something (it fall to bottom user need catch it)
> what that drop we will follow like Vampire survivor Chest, HP, spawn ball, skill activated
> now for each destroy brick will add exp. Exp got max, get random 3 boon (ball powerup, skill)
> now ball, player will have "deck" ball. [...] Make sure have normal ball too on deck
> for skill basicly same as ball, but if catch skill item. It will activate the skill
> now for chest. Same as Vampire survivor, it will upgrade random skill or ball. Have chance to upgrade 1 - 3 skill or ball
> Now for wave. [...] brick will now go slowly to bottom, and automatic spawn brick on top

## Curses (idea, not built)
A boon with a downside, taken for a stronger upside. Notes only for now:
- Bigger decks: +2 deck slots for balls and skills, but bricks fall 20% faster.
- Glass cannon: all balls deal +1 damage, but a missed ball costs double HP.
- Slow charge: skills do double damage, but the skill meter needs twice the bricks.
- Heavy paddle: the paddle is 25% wider, but moves slower.
- Hungry bricks: bricks have +1 HP, but give double EXP.

## Coins and the shop
- Bricks drop coins (12% chance, 1 to 5 each); a big brick drops 4 coins worth 5 to 10. Collect them with the paddle like any drop. The count shows beside the clock.
- **Reroll:** every card on a level-up or passive screen has its own REROLL button. It replaces only that card. The price starts at 5 and rises by 5 with each reroll on the same screen, and resets on the next screen.
- **Deck slots:** the level-up screen and the Deck Full screen have +1 BALL SLOT / +1 SKILL SLOT buttons. The first slot costs 40, each later one 30 more, up to 7 cards per deck. Buying a slot on the Deck Full screen means nothing has to be removed.

## Main menu, characters and the starting passive
The run starts at a main menu. Pick a character (all open for now; unlocking comes later), then START. The choice is remembered. Game over and the pause screen both have a way back to the menu.

| Character | Starter deck | Trait |
|---|---|---|
| Classic | 3 Normal | None |
| Pyro | Normal, Bomb, Fire | Napalm combo from the start |
| Medic | Normal, Normal, Vampire | +20 max HP, 20% fewer drops |
| Gambler | Gambler, Gambler, Normal | Coins worth 50% more |
| Swarm | Satellite, Split, Normal + Multiball skill | Starts with a skill |
| Plague | Virus, Fire, Normal | Burning bricks are also infected |

After START, before the first brick, the player picks 1 of 3 passives. Each of the three cards can be rerolled once, free (no coins needed yet). Later passive picks (big bricks) cost coins to reroll.

## Special stage
After every big brick (the end of a phase, once its passive is picked) the run pauses and a **special stage** starts.
- A picture fills the playing field. Bricks stand wherever the picture is not transparent. Every brick has 1 HP.
- The player has a time limit (20 s + 0.6 s per brick). Only Normal balls are used (2 at the start); no skills, no XP, no coins. Each broken brick has a 25% chance to drop an extra Normal ball.
- Losing a ball costs 1 second, not HP.
- **Clear it:** the picture is unlocked in the gallery, and the next big brick is deleted (that phase is won without a fight and still gives its passive). Unlocked pictures are kept between runs.
- **Fail:** nothing happens. The run goes on as it was.
- Pictures not yet unlocked come first; after that the stage is random.

### Making a picture
Drop a PNG into `Assets/PaddleGame/Resources/PaddleSpecial/`. It is picked up on its own (the importer makes it readable). The file name is the picture's id and title: `special_04_dragon.png` shows as DRAGON.
- Size: **1400 x 2200 px** (7 columns x 11 rows of 200 px; any size with the same 7:11 ratio works).
- Transparent pixels get no brick. A cell gets a brick when the picture is more than about 8% opaque in it, so the bricks cover the shape. A picture with no transparency fills the whole field (77 bricks).
- Three placeholder pictures (heart, star, gem) are there now; `Paddle Game > Make placeholder special images` redraws them.

### Gallery
The main menu has a GALLERY button: a grid of every picture, dark until unlocked, and a click shows one full size.

## Decks as card stacks
The ball deck and the skill deck are **queues**, shown in the loadout panel as stacks of small cards.
- The card at the front-left (raised, marked NEXT) is what comes next. Every ball that spawns (a served ball, a ball drop, Multiball) is taken from the front, and then goes to the back. A fired skill works the same way, and the skill meter fires the front skill.
- With 5 cards they sit side by side with a little overlap; with more they stack tighter, and each card behind shows its name down its right edge. A card that moves to the back slides across.
- **SHUFFLE** (10 coins, Playing only) puts both decks in a new random order. Use it to bring a wanted ball to the front.
- The special stage ignores the decks (Normal balls only).

## Balance changes
- A lost ball costs **1 HP** (was 5). A brick reaching the paddle still costs 5.
- The HP drop heals **5 HP** and is much more common (about 13% of drops, was a rare full heal).
- **Catch-up:** if the lowest brick is high up, or the field is empty, the bricks come down up to 8x faster, easing back to normal speed as the lowest brick nears the middle of the field. A strong early game never waits for rows.

## Brick shapes
- Every brick is an **octagon** (each outer corner cut; `BrickChamfer` in the config, 0 = square). The ball bounces off the real outline, so a cut corner sends it off at an angle.
- **Joined bricks:** some bricks are several cells joined into one piece with one hp and one number: a bar of 2 or 3 (across or standing), an L of 3, or a 2x2 square. Not the Tetris set: no 4-cell pieces except the square, and nothing falls, turns or clears lines.
- A joined brick is stronger: normal hp x (1 + 0.6 per extra cell). It appears rarely early (10% of bricks) and more later (35% after 3 minutes). Turn it off with `JoinedBricks`.
- A joined brick spawns with its lowest row in the new row and grows upwards into the space above the top wall, so no row ever has to wait for the next one.
- Lasers, the sweep and the other line skills hit a joined brick when the line crosses any of its cells.
- Code: `BrickShape` (cells, outline, meshes, collision), `Brick`, and `SpawnRow` in the controller.

## Treasure chest effects (PixelFx)
The chest window plays pixel effects from [pixelfx](https://github.com/patch-gg/pixelfx) on top of its own sparks and coins. The player is in `Assets/PixelFx` (standalone, README there).
- **Waiting:** gold rays (`sunburst`) turn behind the chest.
- **Shaking:** the rays swell, brighten and speed up.
- **Opening:** a gold burst (`boom`) fills the window; the rays calm down.
- **Each upgrade:** a pop (`collect-burst`, tinted with the upgrade's colour) as it lands in its slot.
- **Finished:** confetti from both bottom corners before the title and DONE appear.
- Pressing OPEN or DONE to skip also speeds the effects up.

## Test keys
`CheatKeys` in the config (on by default; turn off for a release). While playing, **C** drops a treasure chest onto the paddle. Chests are otherwise rare: about one per 94 bricks.

## Brick polish
- Octagon corners are smaller (`BrickChamfer` 0.12, was 0.22). Special-stage bricks use `SpecialChamfer` (0.03) and touch each other with no gap, so the picture behind only shows where bricks are cleared.
- **Status layers:** a burning brick shows scrolling flames over its panel, an infected one drifting toxic bubbles (shader `PaddleGame/ScrollingFx`, patterns made at run time in `Brick`). Chain Mark and Minefield still only recolour the border; the same layer can be used for them.

## Skill tree

A permanent tree between runs (SKILL TREE button on the main menu), laid out like a web: one origin on the left, a spine of general upgrades, and five deck lanes. Code: `SkillTree.cs` (nodes, save, bonuses), `SkillTreeScreen.cs` (the screen).

- Take a node only if you own a node next to it. Free reset. Every node costs 0 for now (`SkillTree.CostOf`), and nothing earns points yet.
- **Spine:** max HP, paddle width, skill meter, deck slots, Rubber and Charge balls, Wall Charge and Echo passives, level cap +1.
- **Lanes** (each: 3 nodes, the deck node in the middle, 2 nodes, then a pair of capstones where you take one):
  Pyro (fire, bombs, Chain Reaction passive), Plague (virus spread and damage, Virus ball), Medic (HP, heal drops, Vampire ball, Phoenix or Regeneration), Gambler (coins, reroll cost, Gambler ball, Jackpot or House Edge), Swarm (Split copies, Split passive and ball, Satellite ball, Multiball, Hive or Constellation).
- **Bridges:** Toxic Smoke (Pyro-Plague), Lucky Heal (Medic-Gambler), Lucky Draw (Gambler-Swarm) can be reached from either lane.
- **Unlocks:** the decks Pyro, Medic, Gambler, Swarm and Plague start locked (Classic is free). Balls Split, Charge, Gambler, Vampire, Satellite, Rubber and Virus, and passives Split, Wall Charge, Echo and Chain Reaction, stay out of level-up cards until their node is taken. A deck's starter balls still work.
- Every upgrade applies to every deck.
- Screen: drag to pan, mouse wheel or two fingers to zoom, tap a node, BUY. Gold = owned, white = can take, grey = out of reach. NAMES toggles the labels.

## Menus

- **Main menu:** PLAY, SKILL TREE, GALLERY. Enter or Space is PLAY.
- **Deck screen (after PLAY):** the six deck cards (locked ones open the skill tree on their node, and BACK there returns here), START, BACK. Esc goes back one screen.
- Menu screens (main, deck, skill tree, gallery) have an opaque background (dark, faint contour lines, vignette) that hides the game and its HUD behind them.

## Big brick (boss) acts

- Appears in a random spot across the field (3 columns wide, so one of 5 positions), not only the middle.
- **Intro:** the sim runs at 15% speed for 1.8 s while a WARNING banner with its name and what it does slides in, with a screen shake.
- **One ability each** (`Bosses.cs`, numbers in `PaddleConfig`): Summon (4 bricks in the row under it every 7 s), Shield (takes no damage for 3 s every 10 s; pale blue while up), Regen (heals 10% of its HP every 4 s). The first three bosses use them in that order, later ones pick at random.
- Names in order: Warden, Monolith, Hive, Sentinel, Breaker, Titan.
- Not doing: weak points, a fight timer, hovering. More boss types are still open.

## Difficulty curve (balance pass, 2026-12-16)

Target: a session is at most 15 minutes; weak builds die around 10 to 12, strong builds reach about 15, and nothing lasts past about 17.

- One curve `c(x) = 0.2·x + 0.8·x^4`, where `x = time / 15 min` (config `DifficultyMinutes`, `CurveLinearShare`, `CurvePower`).
- Base brick hp = `1 + (BrickHpAtEnd - 1) · c(x)`; `BrickHpAtEnd` = 60. Joined pieces and the random spread come on top as before.
- Big brick hp = `BossHpMultiple` (7) x the base brick hp at that moment, never below `BossHp` (25). It no longer adds a fixed 30 per big brick.
- Scroll speed = `DescendSpeed · (1 + (SpeedAtEnd - 1) · x^2)`; `SpeedAtEnd` = 3.
- Overtime: after 15:00 brick hp doubles every `OvertimeDoubleSeconds` (25) and scroll speed every twice as long. This is the wall for strong builds.
- Replaced `SecondsPerBrickHp` (was a straight line, 1 hp per 15 s) and `SpeedGrowthPerMinute`.

Measured with the balance bot (skill 0.8, 8 to 20 runs per variant, see `design/balance-plans/` and `BalanceReports/`):

| build | median | reach 15:00 |
|---|---|---|
| Classic, no tree | 9.8 min | 25% |
| Plague, no tree | 11.9 min | 38% |
| Classic, whole tree | 16.6 min (p90 16.9) | 88% |

Open: Swarm (median 5.5 min). Its Multiball and Satellite launch real balls and every lost real ball costs 1 hp, so it bleeds out whatever the bot's skill (0.5, 0.8, 1.0 give 7.3, 5.5, 6.2). This is a rule question (do skill balls cost hp?), not a number.
