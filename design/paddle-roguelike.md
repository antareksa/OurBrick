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

## Skills and skill deck
Skills work like balls: you have a skill deck, and more copies of a skill make it trigger more often.
A Skill drop triggers one skill picked at random from that deck. You start with none, and Skill drops
do not appear until you have one. The skill deck also holds at most 5 *(placeholder)*.

| Skill | Type | Effect | Chest upgrade makes stronger |
|---|---|---|---|
| Laser | One shot | Paddle fires upward | Damage, number of beams |
| Meteor | One shot | Hits random bricks | Damage, number of meteors |
| Wide paddle | Timed | Wider paddle | Width, duration |
| Freeze | Timed | Bricks stop moving | Duration |
| Safety floor | Timed | Balls cannot be missed | Duration |

- Catching a one-shot skill again just fires it again.
- Catching a timed skill while it is running adds time.

## Drops
A destroyed brick may drop one item *(placeholder: 26%)*. It falls straight down; catch it with the
paddle or lose it.

| Drop | Effect | Share of drops *(placeholder)* |
|---|---|---|
| Ball | Adds a random deck ball to play | 53% |
| Skill | Triggers a random owned skill | 41% |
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
- Each brick rolls its HP from a range: base to base+1. The base starts at 1 (so a row is a mix of 1s and 2s) and gains 1 every 10 s, so later rows are 2-3, then 3-4 and so on *(placeholder)*.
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
| Split | A paddle bounce can split a ball into two short-lived copies | Higher chance, longer life |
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
