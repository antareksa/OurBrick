using UnityEngine;

namespace PaddleGame
{
    /// <summary>
    /// Every tunable number of the paddle design (design/paddle-roguelike.md), loaded from the
    /// PaddleConfig asset. Almost all of them are placeholders to tune by playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Paddle Game/Config", fileName = "PaddleConfig")]
    public class PaddleConfig : ScriptableObject
    {
        [Header("Field (world units)")]
        public float HalfWidth = 3.5f;
        public float TopY = 6.2f;
        public float PaddleY = -5f;
        public float MissY = -5.9f;
        [Tooltip("Camera never zooms in past this orthographic size.")]
        public float MinCameraSize = 6.5f;

        [Header("Paddle")]
        [Tooltip("Paddle speed with the A / D or arrow keys (world units per second).")]
        public float KeyboardSpeed = 14f;
        public float PaddleWidth = 1.5f;
        public float PaddleHeight = 0.25f;
        public float MaxBounceAngle = 65f;

        [Header("HP")]
        public float MaxHp = 100f;
        public float MissDamage = 1f;
        public float BrickReachDamage = 5f;

        [Header("Balls")]
        public float BallSpeed = 7f;
        public float BallRadius = 0.15f;
        public int MaxBallsInPlay = 30;
        public float ServeDelay = 1f;
        [Tooltip("Smallest vertical share of a ball's direction, so it never flies near-flat.")]
        public float MinVertical = 0.25f;

        [Header("Deck")]
        public int StartingNormalBalls = 3;
        public int DeckLimit = 5;
        public int MaxUpgradeLevel = 5;

        [Header("EXP")]
        public int XpPerBrick = 1;
        public int XpFirstLevel = 8;
        public int XpAddedPerLevel = 4;
        public int BoonChoices = 3;

        [Header("Cheats")]
        [Tooltip("Keyboard test keys while playing: C drops a treasure chest onto the paddle. Turn off for a release.")]
        public bool CheatKeys = true;

        [Header("Drops")]
        [Range(0f, 1f)] public float DropChance = 0.26f;
        public float DropFallSpeed = 2.5f;
        public float BallDropWeight = 18f;
        public float SkillDropWeight = 14f;
        public float HealthDropWeight = 3f;
        public float ChestDropWeight = 0.8f;
        [Tooltip("After this many destroyed bricks with no Ball drop, the next drop is a Ball.")]
        public int BallPityBricks = 20;
        [Tooltip("Chance of a chest upgrading 1, 2 or 3 things.")]
        public float[] ChestUpgradeWeights = { 70f, 25f, 5f };

        [Header("Bricks")]
        public int Columns = 7;
        [Tooltip("Bricks are square: this should equal the field width divided by Columns.")]
        public float RowHeight = 1f;
        public int StartingRows = 4;
        [Tooltip("Chance a cell of a new row holds a brick, at the start of a run...")]
        [Range(0f, 1f)] public float EarlyCellFillChance = 0.65f;
        [Tooltip("...rising to this after FillRampSeconds.")]
        [Range(0f, 1f)] public float CellFillChance = 0.85f;
        public float FillRampSeconds = 180f;
        public float DescendSpeed = 0.14f;
        public int StartingBrickHp = 1;
        [Tooltip("Each brick gets the current base hp plus a random 0 to this much, so the rows are mixed (1 or 2 at the start, then 2 or 3, ...).")]
        public int BrickHpSpread = 1;

        [Header("Difficulty curve (one curve for brick hp, big brick hp and scroll speed)")]
        [Tooltip("The target length of a session. The curve reaches its end values here and keeps climbing after it, so a run cannot go on for ever.")]
        public float DifficultyMinutes = 15f;
        [Tooltip("How much of the curve is a straight line; the rest is x^CurvePower (x = time / DifficultyMinutes). 0.2 = slow start, steep end.")]
        [Range(0f, 1f)] public float CurveLinearShare = 0.2f;
        public float CurvePower = 4f;
        [Tooltip("Base brick hp when the curve is at its end (at the start it is StartingBrickHp).")]
        public float BrickHpAtEnd = 60f;
        [Tooltip("Scroll speed at the end of the curve, as a multiple of DescendSpeed. Uses SpeedCurvePower, not the hp curve.")]
        public float SpeedAtEnd = 3f;
        public float SpeedCurvePower = 2f;
        [Tooltip("After DifficultyMinutes, brick hp doubles every this many seconds (and the scroll speed every twice as long), so a run cannot go on.")]
        public float OvertimeDoubleSeconds = 25f;

        [Header("Brick shapes")]
        [Tooltip("How much each outer corner of a brick is cut, in world units (a brick is about 1 wide). 0 = square corners.")]
        public float BrickChamfer = 0.12f;
        [Tooltip("The same for the bricks of a special stage (which also touch each other), so the picture behind is not shown through gaps and corners.")]
        public float SpecialChamfer = 0.03f;
        [Tooltip("The same for the big brick.")]
        public float BossChamfer = 0.4f;
        [Tooltip("Some bricks are 2 or 3 cells joined into one long, L or square piece with a single hp.")]
        public bool JoinedBricks = true;
        [Tooltip("Chance a brick is a joined piece, at the start of a run...")]
        [Range(0f, 1f)] public float EarlyJoinedChance = 0.1f;
        [Tooltip("...rising to this after FillRampSeconds.")]
        [Range(0f, 1f)] public float JoinedChance = 0.35f;
        [Tooltip("A joined piece has the normal hp times (1 + this per extra cell).")]
        public float JoinedHpPerExtraCell = 0.6f;

        [Header("Big brick")]
        public float BossInterval = 120f;
        public int BossColumns = 3;
        public int BossRows = 3;
        [Tooltip("A big brick has this many times the base brick hp of that moment, but never less than BossHp.")]
        public float BossHpMultiple = 7f;
        public int BossHp = 25;
        [Header("Big brick acts and intro")]
        [Tooltip("The sim runs at a fraction of its speed for this long when a big brick appears.")]
        public float BossIntroSeconds = 1.8f;
        public float BossIntroSlow = 0.15f;
        [Tooltip("Summon: every this many seconds it puts bricks in the row under it.")]
        public float SummonEvery = 7f;
        public int SummonCount = 4;
        [Tooltip("Shield: takes no damage for ShieldFor seconds, every ShieldEvery seconds.")]
        public float ShieldEvery = 10f;
        public float ShieldFor = 3f;
        [Tooltip("Regen: every this many seconds it heals this share of its HP.")]
        public float RegenEvery = 4f;
        public float RegenShare = 0.1f;

        [Header("Balls: effect at level 1 and growth per chest upgrade")]
        public int BallDamagePerLevel = 1;
        public float BombRadius = 0.9f;
        public float BombRadiusPerLevel = 0.2f;
        public int LightningChains = 2;
        public int LightningChainsPerLevel = 1;
        public float FireSeconds = 3f;
        public float FireSecondsPerLevel = 1f;
        public int PierceBricks = 3;
        public int PierceBricksPerLevel = 2;

        [Header("Skills: effect at level 1 and growth per chest upgrade")]
        public int LaserDamage = 3;
        public int LaserDamagePerLevel = 2;
        public int MeteorCount = 3;
        public int MeteorCountPerLevel = 2;
        public int MeteorDamage = 3;
        public int MeteorDamagePerLevel = 2;
        public float WideMultiplier = 1.5f;
        public float WideMultiplierPerLevel = 0.2f;
        public float WideSeconds = 8f;
        public float FreezeSeconds = 5f;
        public float FloorSeconds = 6f;
        public float TimedSecondsPerLevel = 2f;

        [Header("Split ball")]
        [Tooltip("Copies a Split ball makes each time it touches the paddle (level 1; +1 every 2 levels).")]
        public int SplitBallCopies = 2;
        [Tooltip("A Split copy disappears after this many brick hits (level 1) ...")]
        public int SplitBallHits = 3;
        public int SplitBallHitsPerLevel = 1;

        [Header("Heal drop")]
        [Tooltip("HP a health drop restores.")]
        public float HealAmount = 5f;

        [Header("Catch-up (empty field)")]
        [Tooltip("When the lowest brick is above this height, the bricks come down faster so the player never waits.")]
        public float CatchUpY = 1f;
        [Tooltip("Descent speed multiplier at its fastest (an empty field, or the lowest brick more than 2 units above the line).")]
        public float CatchUpSpeed = 8f;

        [Header("Pixel look")]
        [Tooltip("Draws the playfield (bricks, balls, paddle, sparks) as chunky pixels. The HUD stays sharp. Off = the smooth look.")]
        public bool PixelField = true;
        [Tooltip("How many pixels one world unit is across (a brick is about one unit). Lower = bigger pixels. It snaps to a whole number of screen pixels per pixel.")]
        public float FieldPixelsPerUnit = 32f;

        [Header("Run start")]
        [Tooltip("Pick one of three passives (with a free reroll per card) before the run starts.")]
        public bool StartWithPassivePick = true;

        [Header("Deck order")]
        [Tooltip("Coins to shuffle the ball and skill decks into a new order.")]
        public int ShuffleCost = 10;

        [Header("Special stage")]
        [Tooltip("After every big brick, a timed bonus round on a picture.")]
        public bool SpecialStageEnabled = true;
        [Tooltip("Rows of the picture grid (columns come from Columns). The picture covers this many rows from the top wall.")]
        public int SpecialRows = 11;
        public float SpecialBaseSeconds = 20f;
        public float SpecialSecondsPerBrick = 0.6f;
        public int SpecialStartBalls = 2;
        [Tooltip("Seconds taken off the clock when a ball is lost (no HP is lost in the special stage).")]
        public float SpecialMissPenalty = 1f;
        [Range(0f, 1f)] public float SpecialBallDropChance = 0.25f;
        [Tooltip("How long the finished picture stays up before the run goes on.")]
        public float SpecialWinHold = 2f;

        [Header("Coins")]
        [Tooltip("Chance a broken brick also drops a coin.")]
        [Range(0f, 1f)] public float CoinDropChance = 0.12f;
        public int CoinMin = 1;
        public int CoinMax = 5;
        [Tooltip("A big brick drops this many coins when it breaks.")]
        public int BossCoinCount = 4;
        public int BossCoinMin = 5;
        public int BossCoinMax = 10;

        [Header("Shop (level-up screens)")]
        public int RerollBaseCost = 5;
        [Tooltip("Each reroll on the same screen costs this much more.")]
        public int RerollCostStep = 5;
        [Tooltip("Most cards a deck can ever hold after buying slots.")]
        public int MaxDeckLimit = 7;
        public int SlotCostBase = 40;
        [Tooltip("Each slot already bought makes the next one cost this much more.")]
        public int SlotCostStep = 30;

        [Header("Charge ball")]
        [Tooltip("Each wall bounce since the last paddle touch adds 1 damage, up to this (level 1).")]
        public int ChargeCap = 4;
        public int ChargeCapPerLevel = 1;

        [Header("Vampire ball")]
        public float VampireHeal = 1f;
        public float VampireHealPerLevel = 0.5f;

        [Header("Satellite ball")]
        [Tooltip("Orbiting balls (level 1; +1 every 2 levels).")]
        public int SatelliteCount = 2;
        public float SatelliteRadius = 0.5f;
        public float SatelliteSpeed = 7f;
        public float SatelliteHitDelay = 0.5f;

        [Header("Rubber ball")]
        public float RubberGain = 0.12f;
        public float RubberMaxSpeed = 1.6f;
        public float RubberMaxSpeedPerLevel = 0.2f;
        [Tooltip("Extra damage per 1.0 of extra speed.")]
        public float RubberDamagePerSpeed = 5f;

        [Header("Virus ball")]
        [Tooltip("Damage per second to an infected brick (level 1; +1 every 2 levels).")]
        public int VirusDamage = 1;
        [Tooltip("Neighbours infected when an infected brick breaks (level 1; +1 every 2 levels).")]
        public int VirusSpread = 2;
        public float VirusSpreadRadius = 1.5f;

        [Header("Skill meter")]
        [Tooltip("Bricks to break to charge the skill meter. A full meter waits until you fire it.")]
        public int SkillMeterBricks = 12;

        [Header("New skills: effect at level 1 and growth per chest upgrade")]
        public int MultiballCount = 3;
        public int MultiballCountPerLevel = 1;
        [Tooltip("Rows the bricks are pushed back up (stops at the top wall).")]
        public float RewindRows = 1.5f;
        public float RewindRowsPerLevel = 0.5f;
        public int SweepDamage = 3;
        public int SweepDamagePerLevel = 2;
        [Tooltip("Sweep hits one more row every this many levels.")]
        public int SweepLevelsPerRow = 2;
        public int MarkCount = 5;
        public int MarkCountPerLevel = 1;
        public int MarkDamage = 2;
        public int MarkDamagePerLevel = 1;
        public int MineCount = 4;
        public int MineCountPerLevel = 1;
        public float MineRadius = 1.1f;
        public int MineDamage = 3;
        public int MineDamagePerLevel = 1;
        public float BlastSeconds = 8f;
        public int BlastDamage = 2;
        public int BlastDamagePerLevel = 1;

        [Header("Combos (a ball or skill pair in the decks)")]
        public float ComboBlastRadius = 0.9f;
        public int ConductionChains = 2;
        public float EmberSeconds = 2f;
        public float DemolitionRadiusMultiplier = 1.5f;

        [Header("Passives (earned from big bricks)")]
        public int MaxPassives = 4;
        public int MaxPassiveLevel = 5;
        public int PassiveChoices = 3;
        [Tooltip("Sweet Spot: share of the paddle, measured from its centre, that counts.")]
        public float SweetZone = 0.2f;
        public float SweetZonePerLevel = 0.05f;
        public float SweetMultiplier = 3f;
        public float SweetMultiplierPerLevel = 0.5f;
        [Tooltip("Combo Heat: +1 damage per brick broken since the last paddle touch, up to this.")]
        public int ComboCap = 3;
        public int ComboCapPerLevel = 2;
        public float SplitChance = 0.10f;
        public float SplitChancePerLevel = 0.05f;
        public float SplitSeconds = 5f;
        public float SplitSecondsPerLevel = 1f;
        public float SplitAngle = 25f;
        public int MaxSplitCopies = 20;
        [Tooltip("Wall Charge: wall bounces that can stack. Each adds (passive level) damage.")]
        public int WallChargeMax = 3;
        public float EchoChance = 0.2f;
        public float EchoChancePerLevel = 0.1f;
        public float ChainReactionChance = 0.12f;
        public float ChainReactionChancePerLevel = 0.06f;
        public int ChainReactionDamage = 2;
        public int ChainReactionDamagePerLevel = 2;

        public int XpNeeded(int level) => Mathf.Max(1, XpFirstLevel + XpAddedPerLevel * (level - 1));
    }
}
