using System.Collections.Generic;
using BrickbreakerBase;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PaddleGame
{
    public enum RunState { Start, Playing, ChoosingBoon, Removing, GameOver, ChoosingPassive, Paused, Chest }

    /// <summary>
    /// The whole real-time run: paddle input, ball and drop simulation, descending bricks, drops,
    /// skills, EXP and game over. All movement happens in Step(dt), so it can be driven frame by
    /// frame; no Unity physics is used.
    /// </summary>
    public class PaddleGameController : MonoBehaviour
    {
        public PaddleConfig Config;
        public PaddleHud Hud;
        public Camera Camera;

        [Header("Scene objects")]
        public Transform Paddle;
        public SpriteRenderer SafetyFloor;
        public Transform PieceRoot;

        [Header("Prefabs and sprites")]
        public Brick BrickPrefab;
        public SpriteRenderer BallPrefab;
        public GameObject[] DropPrefabs;   // indexed by DropType
        public Sprite Square;
        public Sprite Circle;
        public Sprite Ring;

        public static readonly Color[] BallColors =
        {
            Color.white, new Color(1f, 0.55f, 0.15f), new Color(0.35f, 0.85f, 1f),
            new Color(1f, 0.25f, 0.2f), new Color(0.75f, 0.45f, 1f), new Color(0.3f, 0.9f, 0.45f),
            new Color(1f, 0.4f, 0.8f), new Color(1f, 0.85f, 0.3f),
            new Color(0.75f, 0.05f, 0.3f), new Color(0.3f, 1f, 0.85f), new Color(1f, 0.7f, 0.75f), new Color(0.7f, 1f, 0.15f),
        };

        public RunState State { get; private set; } = RunState.Start;

        // ---- For the balance bot (Editor tool): it steps the game itself and reads what is on the field ----
        /// <summary>When true the game does not run its own steps; the balance bot does.</summary>
        public bool Automated;
        public IReadOnlyList<BallState> Balls => _balls;
        public IReadOnlyList<DropState> Drops => _drops;
        public string GameOverReason { get; private set; } = "";
        /// <summary>Real balls lost this run (outside the special stage) and bricks that reached the line.</summary>
        public int BallsLost { get; private set; }
        public int BrickBreaches { get; private set; }
        public Brick CurrentBoss => _boss;
        public BossAbility CurrentBossAbility => _bossAbility;
        public Loadout Loadout { get; private set; }
        public float Hp { get; private set; }
        public float Elapsed { get; private set; }
        public int BricksDestroyed { get; private set; }
        public int BossesDestroyed { get; private set; }
        public float WideTime { get; private set; }
        public float FreezeTime { get; private set; }
        public float FloorTime { get; private set; }
        public float BlastTime { get; private set; }
        /// <summary>Skill meter: bricks broken towards the next skill; a full meter waits to be fired.</summary>
        public int SkillCharge { get; private set; }
        public bool SkillReady { get; private set; }
        /// <summary>The skill at the front of the skill deck: what fires when the meter is full.</summary>
        public SkillType NextSkill { get { Loadout.PeekSkill(out SkillType skill); return skill; } }
        public IReadOnlyList<Boon> Offers => _offers;
        /// <summary>True during the special stage: the run is paused and a picture of bricks is on the field.</summary>
        public bool InSpecial { get; private set; }
        public float SpecialTime { get; private set; }
        public StageDef SpecialStage => _stage;
        public bool RemovingSkill { get; private set; }
        /// <summary>Coins picked up this run; spent on rerolls and deck slots at the choice screens.</summary>
        public int Coins { get; private set; }
        public CharacterDef Character { get; private set; } = Characters.All[0];
        public int CharacterIndex { get; private set; }
        /// <summary>Max HP of this run (a character may add to it).</summary>
        public float MaxHp => Config.MaxHp + (Character.Trait == CharacterTrait.Vitality ? 20f : 0f) + SkillTree.Sum(Perk.MaxHp);
        private float DropMultiplier => Character.Trait == CharacterTrait.Vitality ? 0.8f : 1f;
        private float CoinMultiplier => (Character.Trait == CharacterTrait.Fortune ? 1.5f : 1f) * (1f + SkillTree.Sum(Perk.Coins));
        /// <summary>Rerolls bought on the choice screen that is open; each one costs more.</summary>
        public int RerollsThisScreen { get; private set; }
        public int RerollCost => Mathf.Max(0, Config.RerollBaseCost + Config.RerollCostStep * RerollsThisScreen - Mathf.RoundToInt(SkillTree.Sum(Perk.RerollDiscount)));
        public IReadOnlyList<PassiveType> PassiveOffers => _passiveOffers;
        /// <summary>One big brick killed ends one phase.</summary>
        public int Phase => BossesDestroyed + 1;

        private readonly List<Brick> _bricks = new List<Brick>();
        private readonly List<BallState> _balls = new List<BallState>();
        private readonly List<DropState> _drops = new List<DropState>();
        private List<Boon> _offers = new List<Boon>();
        private List<PassiveType> _passiveOffers = new List<PassiveType>();
        private readonly bool[] _startRerolled = new bool[8];
        private bool _specialPending;
        private int _bossSkips;
        private float _specialEnd;
        private bool _specialWon;
        private StageDef _stage;
        private SpriteRenderer _specialImage;
        private readonly List<Brick> _stashBricks = new List<Brick>();
        private readonly List<BallState> _stashBalls = new List<BallState>();
        private readonly List<DropState> _stashDrops = new List<DropState>();
        /// <summary>True while the first passive of a run is being picked (free single reroll per card).</summary>
        public bool StartingPick { get; private set; }
        private SpriteRenderer _sweetMark;

        private float _paddleX;
        private float _serveTimer;
        private float _rowDistance;
        private float _nextBossTime;
        private int _bossCount;
        private int _bricksSinceBallDrop;
        private int _pendingChests;
        private Brick _boss;
        private BossAbility _bossAbility;
        private float _bossTimer;
        private int _bossMax;
        /// <summary>Seconds left of the slow-motion beat when a big brick appears.</summary>
        public float IntroTime { get; private set; }
        private float _xpPart;
        private bool _phoenixUsed;
        private Sparks _fx;
        private float _shake;
        private float _paddleFlash;
        private SpriteRenderer _paddleBody;
        private Transform _paddleGlow;

        private static readonly Color PaddleColor = new Color32(240, 240, 240, 255);
        private static readonly Color PaddleHitColor = new Color32(255, 212, 41, 255);
        private static readonly Color Gold = new Color32(255, 212, 41, 255);
        private static readonly Color Red = new Color32(255, 71, 87, 255);
        private static readonly Color[] DropColors =
        {
            new Color32(77, 168, 218, 255), new Color32(255, 212, 41, 255),
            new Color32(46, 213, 115, 255), new Color32(255, 165, 2, 255),
            new Color32(255, 212, 41, 255),
        };
        private bool _dragging;
        private float _lastPointerX;
        private Vector2 _lastMouse = new Vector2(float.NaN, float.NaN);

        public IReadOnlyList<Brick> Bricks => _bricks;
        public int BallCount => _balls.Count;
        public int DropCount => _drops.Count;
        public float PaddleX => _paddleX;

        private float PaddleWidth => (WideTime > 0f
            ? Config.PaddleWidth * (Config.WideMultiplier + Config.WideMultiplierPerLevel * (Loadout.SkillLevel(SkillType.Wide) - 1))
            : Config.PaddleWidth) * (1f + SkillTree.Sum(Perk.PaddleWidth));

        // Skill tree bonuses that change a config number.
        private int SplitCap => Config.MaxSplitCopies + Mathf.RoundToInt(SkillTree.Sum(Perk.SplitCap));
        private float FireSecs => Config.FireSeconds + SkillTree.Sum(Perk.FireSeconds);
        private float ReachDamage => Mathf.Max(1f, Config.BrickReachDamage - SkillTree.Sum(Perk.ReachDamage));

        private void Awake()
        {
            Loadout = new Loadout(Config);
            CharacterIndex = PaddleSave.Character;
            Character = Characters.All[CharacterIndex];
            Hp = MaxHp;
            Application.targetFrameRate = 60;
            ApplyPaddle();
            SafetyFloor.enabled = false;
        }

        private void Start()
        {
            _fx = new GameObject("Sparks").AddComponent<Sparks>();
            _fx.Init(Square, Ring);
            Hud.Bind(this);
            _pixel = new GameObject("PixelField").AddComponent<PixelField>();
            _pixel.Init(Camera, Hud.transform);
        }

        /// <summary>Shakes the camera for a moment; bigger numbers shake harder (world units).</summary>
        public void Shake(float amount)
        {
            _shake = Mathf.Max(_shake, amount);
        }

        // The camera shake and the paddle's flash when it hits a ball.
        private void LateUpdate()
        {
            Vector3 cameraAt = new Vector3(0f, 0f, -10f) + (Vector3)(Random.insideUnitCircle * _shake);
            Camera.transform.position = _pixel != null ? _pixel.Snap(cameraAt, Camera.orthographicSize) : cameraAt;
            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 0.9f);

            if (_paddleBody == null) _paddleBody = Paddle.GetComponent<SpriteRenderer>();
            _paddleFlash = Mathf.Max(0f, _paddleFlash - Time.deltaTime * 6f);
            _paddleBody.color = Color.Lerp(PaddleColor, PaddleHitColor, _paddleFlash);
        }

        private void Update()
        {
            // The balance bot drives the simulation itself.
            if (Automated) return;
            FitCamera();
            if (_pixel != null) _pixel.Apply(Config.PixelField, Config.FieldPixelsPerUnit, Camera.orthographicSize);
            ReadKeys();
            if (State == RunState.Playing)
            {
                float real = Mathf.Min(Time.deltaTime, 0.05f);
                ReadPaddleInput(real);
                float dt = real;
                if (IntroTime > 0f)
                {
                    IntroTime = Mathf.Max(0f, IntroTime - real);
                    dt *= Config.BossIntroSlow;
                }
                Step(dt);
            }
            else
            {
                _dragging = false;
                Hud.Hud.Left.Release();
                Hud.Hud.Right.Release();
            }
            Hud.Refresh();
        }

        // The whole field width always fits, on any phone aspect.
        private void FitCamera()
        {
            // While the field is drawn into a small texture, the camera's own aspect is the texture's: go by the screen's.
            float aspect = _pixel != null && _pixel.Active ? Screen.width / (float)Screen.height : Camera.aspect;
            Camera.orthographicSize = Mathf.Max(Config.MinCameraSize, (Config.HalfWidth + 0.15f) / aspect);
        }

        private PixelField _pixel;

        // A screen position as a world position; the field camera measures in texture pixels while it is pixelated.
        private Vector3 ScreenToWorld(Vector2 screen)
        {
            return Camera.ScreenToWorldPoint(_pixel != null ? _pixel.ToFieldPixels(screen) : screen);
        }

        // A phone drags; a PC follows the mouse, and A / D or the arrow keys also steer.
        private void ReadPaddleInput(float dt)
        {
            // The on-screen arrows win over everything else while one is held.
            float hold = (Hud.Hud.Right.Pressed ? 1f : 0f) - (Hud.Hud.Left.Pressed ? 1f : 0f);
            if (hold != 0f)
            {
                MovePaddle(_paddleX + hold * Config.KeyboardSpeed * dt);
                _dragging = false;
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current != null) _lastMouse = Mouse.current.position.ReadValue();
#endif
                return;
            }

            if (Application.isMobilePlatform)
            {
                ReadDrag();
                return;
            }
            _dragging = false;

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 position = mouse.position.ReadValue();
                bool inside = position.x >= 0f && position.x <= Screen.width && position.y >= 0f && position.y <= Screen.height;
                if (inside && position != _lastMouse) MovePaddle(ScreenToWorld(position).x);
                _lastMouse = position;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float axis = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f) -
                    (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f);
                if (axis != 0f) MovePaddle(_paddleX + axis * Config.KeyboardSpeed * dt);
            }
#endif
        }

        // Keys for the menus: Enter starts, Esc / P pauses, 1-9 picks a card, F11 toggles fullscreen.
        private void ReadKeys()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f11Key.wasPressedThisFrame) ToggleFullscreen();
            bool confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame;
            bool back = keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame;

            switch (State)
            {
                case RunState.Start:
                    if (Hud.GalleryOpen)
                    {
                        if (back) Hud.CloseGallery();
                        break;
                    }
                    if (Hud.TreeOpen)
                    {
                        if (back) Hud.CloseTree();
                        break;
                    }
                    if (!Hud.DeckOpen)
                    {
                        // Main menu: Enter or Space is PLAY.
                        if (confirm) Hud.OpenDecks();
                        break;
                    }
                    if (back)
                    {
                        Hud.CloseDecks();
                        break;
                    }
                    if (confirm) Begin();
                    for (int i = 0; i < Characters.All.Length; i++) if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SelectCharacter(i);
                    if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) SelectCharacter(NextDeck(1));
                    if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) SelectCharacter(NextDeck(-1));
                    break;
                case RunState.GameOver:
                    if (confirm || keyboard.rKey.wasPressedThisFrame) Begin();
                    break;
                case RunState.Playing:
                    if (back) SetPaused(true);
                    else if (keyboard.spaceKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame) UseReadySkill();
                    // Test key: a chest falls onto the paddle from just above it.
                    if (Config.CheatKeys && keyboard.cKey.wasPressedThisFrame)
                    {
                        SpawnDrop(DropType.Chest, new Vector2(_paddleX, Config.PaddleY + 3f));
                        Hud.Log("SYS", "Cheat: chest dropped", Tone.Warn);
                    }
                    break;
                case RunState.Paused:
                    if (back || confirm) SetPaused(false);
                    if (keyboard.rKey.wasPressedThisFrame) Begin();
                    break;
                case RunState.Chest:
                    if (confirm) Hud.Chest.Confirm();
                    break;
                case RunState.ChoosingBoon:
                    for (int i = 0; i < 9; i++) if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) PickBoon(i);
                    break;
                case RunState.ChoosingPassive:
                    for (int i = 0; i < 9; i++) if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) PickPassive(i);
                    break;
                case RunState.Removing:
                    for (int i = 0; i < 9; i++) if (keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) RemoveCopy(i);
                    break;
            }
#endif
        }

        public void SetPaused(bool paused)
        {
            if (paused && State == RunState.Playing) State = RunState.Paused;
            else if (!paused && State == RunState.Paused) State = RunState.Playing;
            else return;
            Hud.ShowState();
        }

        public void ToggleFullscreen()
        {
            Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        }

#if !UNITY_EDITOR
        // Leaving the app (a call, the home button, another window) pauses the run.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) SetPaused(true);
        }
#endif

        // Drag anywhere: the paddle moves by however far the finger moves.
        private void ReadDrag()
        {
            if (!PointerInput.IsPressed)
            {
                _dragging = false;
                return;
            }

            float x = ScreenToWorld(PointerInput.Position).x;
            if (_dragging) MovePaddle(_paddleX + x - _lastPointerX);
            _dragging = true;
            _lastPointerX = x;
        }

        public void MovePaddle(float x)
        {
            float limit = Config.HalfWidth - PaddleWidth * 0.5f;
            _paddleX = Mathf.Clamp(x, -limit, limit);
            ApplyPaddle();
        }

        private void ApplyPaddle()
        {
            Paddle.position = new Vector3(_paddleX, Config.PaddleY, 0f);
            float width = Loadout != null ? PaddleWidth : Config.PaddleWidth;
            Paddle.localScale = Vector3.one;
            if (_paddleBody == null) _paddleBody = Paddle.GetComponent<SpriteRenderer>();
            _paddleBody.size = new Vector2(width, Config.PaddleHeight);
            if (_paddleGlow == null) _paddleGlow = Paddle.Find("Glow");
            if (_paddleGlow != null) _paddleGlow.localScale = new Vector3(width * 1.9f, 1.1f, 1f);
            ShowSweetZone();
        }

        // A gold stripe on the paddle showing where the Sweet Spot is.
        private void ShowSweetZone()
        {
            int level = Loadout != null ? Loadout.PassiveLevel(PassiveType.SweetSpot) : 0;
            if (level == 0)
            {
                if (_sweetMark != null) _sweetMark.enabled = false;
                return;
            }

            if (_sweetMark == null)
            {
                _sweetMark = new GameObject("SweetSpot").AddComponent<SpriteRenderer>();
                _sweetMark.transform.SetParent(Paddle, false);
                _sweetMark.sprite = Square;
                _sweetMark.color = Gold;
                _sweetMark.sortingOrder = 4;
            }
            _sweetMark.enabled = true;
            _sweetMark.transform.localScale = new Vector3(SweetZone(level) * PaddleWidth, Config.PaddleHeight * 0.5f, 1f);
        }

        private float SweetZone(int level) => Config.SweetZone + Config.SweetZonePerLevel * (level - 1);

        // ---- Run flow ----

        /// <summary>Picks the starter deck for the next run (main menu).</summary>
        // The next deck in that direction that is unlocked (the arrow keys skip locked ones).
        private int NextDeck(int step)
        {
            int count = Characters.All.Length;
            int index = CharacterIndex;
            for (int i = 0; i < count; i++)
            {
                index = (index + step + count) % count;
                if (SkillTree.DeckUnlocked(index)) return index;
            }
            return CharacterIndex;
        }

        public void SelectCharacter(int index)
        {
            if (State != RunState.Start) return;
            index = Mathf.Clamp(index, 0, Characters.All.Length - 1);
            if (!SkillTree.DeckUnlocked(index))
            {
                Hud.OpenTree(SkillTree.DeckNode(index)?.Id);
                return;
            }
            CharacterIndex = index;
            Character = Characters.All[CharacterIndex];
            PaddleSave.Character = CharacterIndex;
            Hud.ShowState(false);
        }

        /// <summary>The balance bot's way back to the menu from any state.</summary>
        public void ForceMenu()
        {
            ClearField();
            InSpecial = false;
            State = RunState.Start;
            Hud.ShowState(false);
        }

        public void ToMenu()
        {
            if (State != RunState.GameOver && State != RunState.Paused) return;
            ClearField();
            State = RunState.Start;
            Hud.ShowState();
        }

        private void ClearField()
        {
            foreach (Brick brick in _bricks) Destroy(brick.gameObject);
            foreach (BallState ball in _balls) Destroy(ball.View.gameObject);
            foreach (DropState drop in _drops) Destroy(drop.View.gameObject);
            _bricks.Clear();
            _balls.Clear();
            _drops.Clear();
            System.Array.Clear(_rowsAhead, 0, _rowsAhead.Length);
            _boss = null;
            IntroTime = 0f;
            foreach (Brick brick in _stashBricks) Destroy(brick.gameObject);
            foreach (BallState ball in _stashBalls) Destroy(ball.View.gameObject);
            foreach (DropState drop in _stashDrops) Destroy(drop.View.gameObject);
            _stashBricks.Clear();
            _stashBalls.Clear();
            _stashDrops.Clear();
            InSpecial = false;
            _specialPending = false;
            _specialEnd = 0f;
            _bossSkips = 0;
            if (_specialImage != null) _specialImage.gameObject.SetActive(false);
        }

        /// <summary>Starts a run with the chosen character, opening with the starting passive pick.</summary>
        public void Begin() => BeginRun(Config.StartWithPassivePick);

        public void BeginRun(bool passivePick)
        {
            ClearField();
            if (!SkillTree.DeckUnlocked(CharacterIndex)) CharacterIndex = 0;
            Character = Characters.All[CharacterIndex];
            Loadout.Reset(Character);
            Coins = Mathf.RoundToInt(SkillTree.Sum(Perk.StartCoins));
            BallsLost = BrickBreaches = 0;
            _xpPart = 0f;
            _phoenixUsed = false;
            RerollsThisScreen = 0;
            _pendingChests = 0;
            Hp = MaxHp;
            Elapsed = 0f;
            BricksDestroyed = BossesDestroyed = 0;
            WideTime = FreezeTime = FloorTime = BlastTime = 0f;
            SkillCharge = 0;
            SkillReady = false;
            _rowDistance = 0f;
            _nextBossTime = Config.BossInterval;
            _bossCount = 0;
            _bricksSinceBallDrop = 0;
            _serveTimer = Config.ServeDelay;
            SafetyFloor.enabled = false;
            MovePaddle(0f);

            // Bottom row first: a joined brick grows upwards from the row it starts in.
            for (int row = Config.StartingRows - 1; row >= 0; row--)
            {
                SpawnRow(Config.TopY - Config.RowHeight * (row + 0.5f), row);
            }

            State = RunState.Playing;
            StartingPick = passivePick;
            System.Array.Clear(_startRerolled, 0, _startRerolled.Length);
            if (passivePick)
            {
                Loadout.AddPendingPassive();
                Resume();
            }
            Hud.ResetRun();
            Hud.ShowState();
            Hud.Log("SYS", "Run started - " + Character.Name, Tone.Brand);
        }

        public void PickBoon(int index)
        {
            if (State != RunState.ChoosingBoon || index < 0 || index >= _offers.Count) return;

            Boon boon = _offers[index];
            Hud.Log("DAT", "Added " + (boon.IsSkill ? Loadout.SkillNames[boon.Type] : Loadout.BallNames[boon.Type] + " ball"), Tone.Info);
            if (Loadout.Take(boon))
            {
                RemovingSkill = boon.IsSkill;
                State = RunState.Removing;
            }
            else
            {
                Resume();
            }
            Hud.ShowState();
        }

        // ---- The shop on the choice screens: coins buy a new card in place of one, or a bigger deck ----

        public bool Spend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            return true;
        }

        /// <summary>Replaces one level-up card with a new one for coins. Only that card changes.</summary>
        public bool RerollBoon(int index)
        {
            if (State != RunState.ChoosingBoon || index < 0 || index >= _offers.Count) return false;
            if (!Loadout.RollBoonExcept(_offers, out Boon fresh)) return false;
            if (!Spend(RerollCost)) return false;

            RerollsThisScreen++;
            _offers[index] = fresh;
            Hud.ShowState(false);
            return true;
        }

        /// <summary>Replaces one passive card. The starting pick is free, but each card can be rerolled once only.</summary>
        public bool RerollPassive(int index)
        {
            if (State != RunState.ChoosingPassive || index < 0 || index >= _passiveOffers.Count) return false;
            if (!Loadout.RollPassiveExcept(_passiveOffers, out PassiveType fresh)) return false;

            if (StartingPick)
            {
                if (_startRerolled[index]) return false;
                _startRerolled[index] = true;
            }
            else
            {
                if (!Spend(RerollCost)) return false;
                RerollsThisScreen++;
            }
            _passiveOffers[index] = fresh;
            Hud.ShowState(false);
            return true;
        }

        public bool StartRerolled(int index) => index >= 0 && index < _startRerolled.Length && _startRerolled[index];

        /// <summary>Buys one more slot for the ball or skill deck.</summary>
        public bool BuySlot(bool skills)
        {
            if (State != RunState.ChoosingBoon && State != RunState.Removing) return false;
            int cost = Loadout.SlotCost(skills);
            if (cost < 0 || !Spend(cost)) return false;

            Loadout.AddSlot(skills);
            Hud.Log("DAT", (skills ? "Skill" : "Ball") + " deck slot bought", Tone.Brand);
            // Bought while a card has to be dropped: the new slot makes room for it.
            if (State == RunState.Removing && RemovingSkill == skills &&
                (skills ? Loadout.Skills.Count : Loadout.Balls.Count) <= Loadout.Limit(skills))
            {
                Resume();
            }
            Hud.ShowState();
            return true;
        }

        public void RemoveCopy(int index)
        {
            if (State != RunState.Removing) return;

            Loadout.Remove(RemovingSkill, index);
            Resume();
            Hud.ShowState();
        }

        public void PickPassive(int index)
        {
            if (State != RunState.ChoosingPassive || index < 0 || index >= _passiveOffers.Count) return;

            StartingPick = false;
            Hud.Log("DAT", "Passive: " + Loadout.PassiveNames[(int)_passiveOffers[index]], Tone.Brand);
            Loadout.TakePassive(_passiveOffers[index]);
            ShowSweetZone();
            Resume();
            Hud.ShowState();
        }

        private void Resume()
        {
            if (!TryOpenChoice()) State = RunState.Playing;
        }

        // The chest window's OPEN button: rolls the upgrades and applies them. The window plays them out.
        public List<ChestResult> OpenChest() => State == RunState.Chest ? Loadout.OpenChest() : new List<ChestResult>();

        // The chest window's DONE button.
        public void CloseChest()
        {
            if (State != RunState.Chest) return;
            Resume();
            Hud.ShowState();
        }

        // Opens the next waiting reward screen: chests first, then passives, then level-up boons.
        private bool TryOpenChoice()
        {
            if (_pendingChests > 0)
            {
                _pendingChests--;
                State = RunState.Chest;
                return true;
            }

            while (Loadout.PendingPassives > 0)
            {
                _passiveOffers = Loadout.RollPassives();
                if (_passiveOffers.Count > 0)
                {
                    RerollsThisScreen = 0;
                    State = RunState.ChoosingPassive;
                    return true;
                }

                // Every passive slot is maxed: a full heal instead.
                Loadout.SkipPassive();
                Hp = MaxHp;
                Hud.Message("Passives maxed", "HP restored", Tone.Good);
            }

            if (Loadout.PendingBoons <= 0) return false;

            OpenBoons();
            return true;
        }

        private void OpenBoons()
        {
            RerollsThisScreen = 0;
            _offers = Loadout.RollBoons();
            State = RunState.ChoosingBoon;
        }

        // Skill tree: Phoenix revives the run once; Regeneration heals at the start of each phase.
        private bool TryPhoenix()
        {
            if (_phoenixUsed || SkillTree.Sum(Perk.Phoenix) <= 0f) return false;
            _phoenixUsed = true;
            Hp = MaxHp * 0.3f;
            Hud.Message("Phoenix", "Revived at 30% HP", Tone.Good);
            return true;
        }

        private void PhaseCleared()
        {
            float regen = SkillTree.Sum(Perk.Regen);
            if (regen > 0f) Hp = Mathf.Min(MaxHp, Hp + regen);
        }

        private void GameOver(string reason)
        {
            State = RunState.GameOver;
            GameOverReason = reason;
            Hud.ShowGameOver(reason);
        }

        // ---- One simulation step ----

        public void Step(float dt)
        {
            if (State != RunState.Playing) return;
            if (InSpecial)
            {
                StepSpecial(dt);
                return;
            }

            Elapsed += dt;
            StepTimers(dt);
            if (FreezeTime <= 0f) StepDescent(dt);
            StepBoss();
            StepBossActs(dt);
            StepBurn(dt);
            if (!StepBricksReachingPaddle()) return;
            StepServe(dt);
            StepBalls(dt);
            StepDrops(dt);
            RemoveDeadBricks();

            if (Hp <= 0f)
            {
                if (TryPhoenix()) return;
                GameOver("HP depleted");
                return;
            }

            if (TryOpenChoice()) Hud.ShowState();
            else if (_specialPending) StartSpecial();
        }

        private void StepTimers(float dt)
        {
            bool wasWide = WideTime > 0f;
            WideTime = Mathf.Max(0f, WideTime - dt);
            FreezeTime = Mathf.Max(0f, FreezeTime - dt);
            FloorTime = Mathf.Max(0f, FloorTime - dt);
            BlastTime = Mathf.Max(0f, BlastTime - dt);
            SafetyFloor.enabled = FloorTime > 0f;
            if (wasWide && WideTime <= 0f) MovePaddle(_paddleX);
        }

        // ---- Special stage ----

        // Pauses the run, sets its bricks, balls and drops aside, and puts a picture of bricks on the field.
        private void StartSpecial()
        {
            _specialPending = false;
            StageDef stage = SpecialStages.Next();
            if (stage == null) return;

            int columns = Config.Columns, rows = Config.SpecialRows;
            bool[,] mask = stage.BuildMask(columns, rows);
            int count = 0;
            foreach (bool filled in mask) if (filled) count++;
            if (count == 0) return;

            _stashBricks.AddRange(_bricks);
            _stashBalls.AddRange(_balls);
            _stashDrops.AddRange(_drops);
            foreach (Brick brick in _bricks) brick.gameObject.SetActive(false);
            foreach (BallState ball in _balls) ball.View.gameObject.SetActive(false);
            foreach (DropState drop in _drops) drop.View.gameObject.SetActive(false);
            _bricks.Clear();
            _balls.Clear();
            _drops.Clear();

            _stage = stage;
            InSpecial = true;
            _specialEnd = 0f;
            _specialWon = false;
            SpecialTime = Config.SpecialBaseSeconds + Config.SpecialSecondsPerBrick * count;
            SafetyFloor.enabled = false;

            ShowSpecialImage(stage, rows);
            Vector2 size = new Vector2(ColumnWidth, Config.RowHeight);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    if (!mask[column, row]) continue;
                    Vector2 position = new Vector2(-Config.HalfWidth + (column + 0.5f) * size.x, Config.TopY - (row + 0.5f) * size.y);
                    CreateBrick(position, BrickShape.Get(BrickShape.SingleCell, size, Config.SpecialChamfer, 0f), 1, false);
                }
            }

            for (int i = 0; i < Config.SpecialStartBalls; i++) AddBall(BallType.Normal);
            _serveTimer = Config.ServeDelay;
            Hud.Message("Special stage", "Clear every brick in " + Mathf.CeilToInt(SpecialTime) + "s", Tone.Brand);
        }

        private void ShowSpecialImage(StageDef stage, int rows)
        {
            if (_specialImage == null)
            {
                _specialImage = new GameObject("SpecialImage").AddComponent<SpriteRenderer>();
                _specialImage.sortingOrder = 0;
            }
            float width = Config.HalfWidth * 2f;
            float height = rows * Config.RowHeight;
            Sprite sprite = stage.FieldSprite(width);
            _specialImage.sprite = sprite;
            _specialImage.transform.position = new Vector3(0f, Config.TopY - height * 0.5f, 0f);
            _specialImage.transform.localScale = new Vector3(1f, height / sprite.bounds.size.y, 1f);
            _specialImage.gameObject.SetActive(true);
        }

        private void StepSpecial(float dt)
        {
            if (_specialEnd > 0f)
            {
                _specialEnd -= dt;
                if (_specialEnd <= 0f) EndSpecial();
                return;
            }

            SpecialTime = Mathf.Max(0f, SpecialTime - dt);
            StepServe(dt);
            StepBalls(dt);
            StepDrops(dt);
            RemoveDeadBricks();

            if (_bricks.Count == 0)
            {
                _specialWon = true;
                _specialEnd = Config.SpecialWinHold;
                bool isNew = PaddleSave.Unlock(_stage.Id);
                _bossSkips++;
                Hud.Message("Stage cleared", isNew ? "New image: " + _stage.Title : "The next big brick is deleted", Tone.Good);
                Hud.Log("SEC", "Reward: the next big brick is deleted", Tone.Good);
                _fx.Ring(new Vector2(0f, Config.TopY - Config.SpecialRows * Config.RowHeight * 0.5f), Gold, 1f, 9f, 0.8f);
            }
            else if (SpecialTime <= 0f)
            {
                _specialEnd = 0.8f;
                Hud.Message("Time up", "Back to the run", Tone.Warn);
            }
        }

        // Puts the run back as it was.
        private void EndSpecial()
        {
            foreach (Brick brick in _bricks) Destroy(brick.gameObject);
            foreach (BallState ball in _balls) Destroy(ball.View.gameObject);
            foreach (DropState drop in _drops) Destroy(drop.View.gameObject);
            _bricks.Clear();
            _balls.Clear();
            _drops.Clear();

            _bricks.AddRange(_stashBricks);
            _balls.AddRange(_stashBalls);
            _drops.AddRange(_stashDrops);
            foreach (Brick brick in _bricks) brick.gameObject.SetActive(true);
            foreach (BallState ball in _balls) ball.View.gameObject.SetActive(true);
            foreach (DropState drop in _drops) drop.View.gameObject.SetActive(true);
            _stashBricks.Clear();
            _stashBalls.Clear();
            _stashDrops.Clear();

            InSpecial = false;
            _specialImage.gameObject.SetActive(false);
            _serveTimer = Config.ServeDelay;
            if (!_specialWon) Hud.Log("SYS", "Special stage failed", Tone.Warn);
        }

        // ---- Bricks ----

        // The session's difficulty: 0 at the start, 1 at DifficultyMinutes, and it keeps rising after that.
        private float DifficultyX => Elapsed / Mathf.Max(1f, Config.DifficultyMinutes * 60f);

        /// <summary>Base hp of a new brick at this moment (before the random spread and joined-piece bonus).</summary>
        public int BaseBrickHp()
        {
            float x = DifficultyX;
            float curve = Config.CurveLinearShare * x + (1f - Config.CurveLinearShare) * Mathf.Pow(x, Config.CurvePower);
            return Config.StartingBrickHp + Mathf.FloorToInt((Config.BrickHpAtEnd - Config.StartingBrickHp) * curve * Overtime());
        }

        // 1 until the session length is over, then doubling.
        private float Overtime()
        {
            float over = Elapsed - Config.DifficultyMinutes * 60f;
            return over <= 0f || Config.OvertimeDoubleSeconds <= 0f ? 1f : Mathf.Pow(2f, over / Config.OvertimeDoubleSeconds);
        }

        private float SpeedMultiple() => (1f + (Config.SpeedAtEnd - 1f) * Mathf.Pow(DifficultyX, Config.SpeedCurvePower)) * Mathf.Sqrt(Overtime());

        private void StepDescent(float dt)
        {
            float speed = Config.DescendSpeed * SpeedMultiple() * CatchUpFactor();
            float moved = speed * dt;
            foreach (Brick brick in _bricks) brick.transform.position += Vector3.down * moved;

            _rowDistance += moved;
            while (_rowDistance >= Config.RowHeight)
            {
                _rowDistance -= Config.RowHeight;
                SpawnRow(Config.TopY - Config.RowHeight * 0.5f - _rowDistance);
            }
        }

        // A strong early game can clear the field and then wait for the next row. When the lowest
        // brick is high (or there is none) the bricks come down faster, easing off as they near the line.
        private float CatchUpFactor()
        {
            float lowest = float.MaxValue;
            foreach (Brick brick in _bricks)
            {
                if (!brick.IsDead) lowest = Mathf.Min(lowest, brick.transform.position.y - brick.Size.y * 0.5f);
            }
            float above = Mathf.Clamp01((lowest - Config.CatchUpY) / 2f);
            return Mathf.Lerp(1f, Config.CatchUpSpeed, above);
        }

        private float ColumnWidth => Config.HalfWidth * 2f / Config.Columns;

        // Cells in the rows above the next row to spawn that a joined brick already took (one bit per column).
        private readonly ulong[] _rowsAhead = new ulong[BrickShape.MaxRows];

        // `maxUp`: how many rows above this one a joined brick may reach (the first rows of a run stop at the top wall).
        private void SpawnRow(float y, int maxUp = int.MaxValue)
        {
            int baseHp = BaseBrickHp();
            Vector2 cell = new Vector2(ColumnWidth, Config.RowHeight);

            // Fewer bricks early on, so the top does not clog before the deck has grown.
            float ramp = Config.FillRampSeconds > 0f ? Mathf.Clamp01(Elapsed / Config.FillRampSeconds) : 1f;
            float fill = Mathf.Lerp(Config.EarlyCellFillChance, Config.CellFillChance, ramp);
            float joined = Config.JoinedBricks ? Mathf.Lerp(Config.EarlyJoinedChance, Config.JoinedChance, ramp) : 0f;

            for (int column = 0; column < Config.Columns; column++)
            {
                if ((_rowsAhead[0] & (1UL << column)) != 0) continue;
                if (Random.value > fill) continue;

                Vector2Int[] cells = BrickShape.SingleCell;
                if (Random.value < joined)
                {
                    Vector2Int[] pick = PickJoinedCells(column, y, cell, maxUp);
                    if (pick != null) cells = pick;
                }

                BrickShape shape = BrickShape.Get(cells, cell, Config.BrickChamfer);
                foreach (Vector2Int c in cells) _rowsAhead[c.y] |= 1UL << (column + c.x);

                // The piece's box is centred on its middle; its lowest row is this one.
                Vector2 position = new Vector2(-Config.HalfWidth + (column + shape.Columns * 0.5f) * cell.x, y + (shape.Rows - 1) * 0.5f * cell.y);
                int hp = baseHp + Random.Range(0, Config.BrickHpSpread + 1);
                hp = Mathf.Max(1, Mathf.RoundToInt(hp * (1f + Config.JoinedHpPerExtraCell * (cells.Length - 1))));
                CreateBrick(position, shape, hp, false);
            }

            // The next row to spawn is the one above this: what was one row ahead is now level.
            for (int k = 0; k < _rowsAhead.Length - 1; k++) _rowsAhead[k] = _rowsAhead[k + 1];
            _rowsAhead[_rowsAhead.Length - 1] = 0UL;
        }

        // A random joined piece that fits with its lower-left cell's column at `column`, or null.
        private Vector2Int[] PickJoinedCells(int column, float y, Vector2 cell, int maxUp)
        {
            float total = 0f;
            foreach (float weight in BrickShape.Weights) total += weight;

            for (int attempt = 0; attempt < 4; attempt++)
            {
                float roll = Random.value * total;
                int index = 0;
                while (index < BrickShape.Weights.Length - 1 && (roll -= BrickShape.Weights[index]) > 0f) index++;

                Vector2Int[] cells = BrickShape.ParsePattern(BrickShape.Patterns[index]);
                bool fits = true;
                foreach (Vector2Int c in cells)
                {
                    int col = column + c.x;
                    Vector2 centre = new Vector2(-Config.HalfWidth + (col + 0.5f) * cell.x, y + c.y * cell.y);
                    if (col >= Config.Columns || c.y > maxUp || c.y >= BrickShape.MaxRows ||
                        (_rowsAhead[c.y] & (1UL << col)) != 0 || OverlapsBoss(centre, cell))
                    {
                        fits = false;
                        break;
                    }
                }
                if (fits) return cells;
            }
            return null;
        }

        private bool OverlapsBoss(Vector2 position, Vector2 size)
        {
            foreach (Brick brick in _bricks)
            {
                if (!brick.IsBoss || brick.IsDead) continue;
                Vector2 other = brick.transform.position;
                if (Mathf.Abs(other.x - position.x) < (brick.Size.x + size.x) * 0.5f - 0.01f &&
                    Mathf.Abs(other.y - position.y) < (brick.Size.y + size.y) * 0.5f - 0.01f) return true;
            }
            return false;
        }

        public Brick CreateBrick(Vector2 position, Vector2 size, int hp, bool isBoss)
        {
            return CreateBrick(position, BrickShape.Get(BrickShape.SingleCell, size, Config.BrickChamfer), hp, isBoss);
        }

        public Brick CreateBrick(Vector2 position, BrickShape shape, int hp, bool isBoss)
        {
            Brick brick = Instantiate(BrickPrefab, position, Quaternion.identity, PieceRoot);
            brick.Setup(shape, hp, isBoss);
            _bricks.Add(brick);
            return brick;
        }

        // What the big brick does while it is alive.
        private void StepBossActs(float dt)
        {
            if (_boss == null) return;
            if (_boss.IsDead) { _boss = null; return; }

            _bossTimer -= dt;
            if (_bossTimer > 0f) return;

            Vector2 at = _boss.transform.position;
            switch (_bossAbility)
            {
                case BossAbility.Summon:
                    _bossTimer = Config.SummonEvery;
                    SummonBricks();
                    break;
                case BossAbility.Shield:
                    _boss.Shielded = !_boss.Shielded;
                    _boss.Refresh();
                    _bossTimer = _boss.Shielded ? Config.ShieldFor : Config.ShieldEvery;
                    _fx.Ring(at, new Color32(190, 225, 255, 255), 0.5f, _boss.Shielded ? 4f : 2f, 0.4f);
                    break;
                default:
                    _bossTimer = Config.RegenEvery;
                    if (_boss.Hp < _bossMax)
                    {
                        _boss.Heal(Mathf.Max(1, Mathf.RoundToInt(_bossMax * Config.RegenShare)), _bossMax);
                        _fx.Ring(at, new Color32(46, 213, 115, 255), 0.4f, 3.5f, 0.4f);
                    }
                    break;
            }
        }

        // Summon: single bricks in free spots of the row right under the big brick.
        private void SummonBricks()
        {
            Vector2 cell = new Vector2(ColumnWidth, Config.RowHeight);
            float y = _boss.transform.position.y - _boss.Size.y * 0.5f - cell.y * 0.5f;
            if (y < Config.PaddleY + 2f) return;

            List<int> columns = new List<int>();
            for (int c = 0; c < Config.Columns; c++) columns.Add(c);
            int baseHp = BaseBrickHp();
            int made = 0;
            while (columns.Count > 0 && made < Config.SummonCount)
            {
                int pick = Random.Range(0, columns.Count);
                int column = columns[pick];
                columns.RemoveAt(pick);
                Vector2 position = new Vector2(-Config.HalfWidth + (column + 0.5f) * cell.x, y);
                if (OverlapsAnyBrick(position, cell)) continue;

                CreateBrick(position, cell, baseHp + Random.Range(0, Config.BrickHpSpread + 1), false);
                _fx.Ring(position, new Color32(255, 71, 87, 255), 0.15f, 1.1f, 0.3f);
                made++;
            }
            if (made > 0)
            {
                Shake(0.12f);
                Hud.Log("WRN", "Big brick summons " + made + " bricks", Tone.Warn);
            }
        }

        private bool OverlapsAnyBrick(Vector2 position, Vector2 size)
        {
            foreach (Brick brick in _bricks)
            {
                if (brick.IsDead) continue;
                Vector2 other = brick.transform.position;
                if (Mathf.Abs(other.x - position.x) < (brick.Size.x + size.x) * 0.5f - 0.01f &&
                    Mathf.Abs(other.y - position.y) < (brick.Size.y + size.y) * 0.5f - 0.01f) return true;
            }
            return false;
        }

        private void StepBoss()
        {
            if (Elapsed < _nextBossTime) return;
            if (_bossSkips > 0)
            {
                // A deleted big brick: the phase is won without a fight, and the passive is still earned.
                _bossSkips--;
                BossesDestroyed++;
                PhaseCleared();
                _nextBossTime = Elapsed + Config.BossInterval;
                Loadout.AddPendingPassive();
                Hud.Message("Big brick deleted", "Phase " + Phase, Tone.Good);
                return;
            }
            SpawnBoss();
        }

        public void SpawnBoss()
        {
            Vector2 size = new Vector2(ColumnWidth * Config.BossColumns, Config.RowHeight * Config.BossRows);
            // Any spot across the field that fits, not just the middle.
            int firstColumn = Random.Range(0, Mathf.Max(1, Config.Columns - Config.BossColumns + 1));
            // On the row grid: the rows scroll, so the top is a fraction of a row below the wall, and the next row spawns right above it.
            Vector2 position = new Vector2(-Config.HalfWidth + (firstColumn + Config.BossColumns * 0.5f) * ColumnWidth, Config.TopY - size.y * 0.5f - _rowDistance);
            int index = _bossCount;
            _bossCount++;
            int hp = Mathf.Max(Config.BossHp, Mathf.RoundToInt(Config.BossHpMultiple * BaseBrickHp()));

            // The big brick takes the place of whatever it lands on.
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                Brick brick = _bricks[i];
                Vector2 other = brick.transform.position;
                if (brick.IsBoss) continue;
                if (Mathf.Abs(other.x - position.x) < (brick.Size.x + size.x) * 0.5f - 0.01f &&
                    Mathf.Abs(other.y - position.y) < (brick.Size.y + size.y) * 0.5f - 0.01f)
                {
                    Destroy(brick.gameObject);
                    _bricks.RemoveAt(i);
                }
            }

            BrickShape bossShape = BrickShape.Get(BrickShape.Block(Config.BossColumns, Config.BossRows),
                new Vector2(ColumnWidth, Config.RowHeight), Config.BossChamfer);
            _boss = CreateBrick(position, bossShape, hp, true);
            _bossMax = hp;
            _bossAbility = Bosses.AbilityFor(index);
            _bossTimer = _bossAbility == BossAbility.Summon ? Config.SummonEvery : _bossAbility == BossAbility.Shield ? Config.ShieldEvery : Config.RegenEvery;
            // The next one is timed from this one's death.
            _nextBossTime = float.MaxValue;
            IntroTime = Config.BossIntroSeconds;
            Shake(0.5f);
            Hud.ShowBossIntro(Bosses.Name(index), Bosses.Text(_bossAbility));
            Hud.Log("ERR", "Big brick: " + Bosses.Name(index) + " - " + Bosses.Text(_bossAbility), Tone.Alert);
        }

        private void StepBurn(float dt)
        {
            for (int i = 0; i < _bricks.Count; i++)
            {
                Brick brick = _bricks[i];
                if (!brick.IsDead && brick.Infected)
                {
                    brick.InfectTick -= dt;
                    if (brick.InfectTick <= 0f)
                    {
                        brick.InfectTick += 1f;
                        DamageBrick(brick, brick.InfectDamage);
                    }
                }
                if (brick.IsDead || brick.BurnTime <= 0f) continue;

                brick.BurnTime -= dt;
                brick.BurnTick -= dt;
                if (brick.BurnTick <= 0f)
                {
                    brick.BurnTick += 1f;
                    DamageBrick(brick, brick.BurnDamage);
                }
                if (brick.BurnTime <= 0f && !brick.IsDead) brick.Refresh();
            }
        }

        // False when a big brick reached the paddle line and ended the run.
        private bool StepBricksReachingPaddle()
        {
            float line = Config.PaddleY + Config.PaddleHeight;
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                Brick brick = _bricks[i];
                if (brick.IsDead || brick.transform.position.y - brick.Size.y * 0.5f > line) continue;

                if (brick.IsBoss)
                {
                    GameOver("Big brick breached the line");
                    return false;
                }

                Hp = Mathf.Max(0f, Hp - ReachDamage);
                BrickBreaches++;
                Hud.Log("ERR", "Brick breached -" + ReachDamage.ToString("0") + " HP", Tone.Alert);
                _fx.Burst(brick.transform.position, Red, 18, 6f, 0.12f, 0.5f, 8f);
                Shake(0.2f);
                Destroy(brick.gameObject);
                _bricks.RemoveAt(i);
            }
            return true;
        }

        public void DamageBrick(Brick brick, int amount)
        {
            if (brick.IsDead || amount <= 0) return;
            if (brick.Shielded)
            {
                // The shield soaks it: a ring and a flash, no damage.
                _fx.Ring(brick.transform.position + (Vector3)(Random.insideUnitCircle * (brick.Size * 0.25f)), new Color32(190, 225, 255, 255), 0.2f, 1.2f, 0.2f);
                brick.Hit();
                return;
            }

            brick.Damage(amount);
            Vector2 at = brick.transform.position;
            if (!brick.IsDead)
            {
                brick.Hit();
                _fx.Burst(at + Random.insideUnitCircle * (brick.Size * 0.3f), brick.Tint, brick.IsBoss ? 6 : 4, 4f, 0.07f, 0.3f, 6f);
                return;
            }

            // Destroyed: a spray of shards, a ring and a little shake. It leaves the list in
            // RemoveDeadBricks, after the loops that may hold it.
            _fx.Burst(at, brick.Tint, brick.IsBoss ? 70 : 14, brick.IsBoss ? 9f : 5.5f, brick.IsBoss ? 0.16f : 0.1f, 0.6f, 8f);
            _fx.Ring(at, brick.Tint, 0.4f, brick.IsBoss ? 5f : 1.8f, 0.35f);
            Shake(brick.IsBoss ? 0.4f : 0.04f);
            brick.gameObject.SetActive(false);
            if (InSpecial)
            {
                // The special stage gives nothing but a chance at another ball.
                if (Random.value < Config.SpecialBallDropChance) SpawnDrop(DropType.Ball, at);
                return;
            }
            BricksDestroyed++;
            OnBrickBroken(brick);
            if (brick.IsBoss)
            {
                BossesDestroyed++;
                PhaseCleared();
                _nextBossTime = Elapsed + Config.BossInterval;
                Loadout.AddPendingPassive();
                _specialPending = Config.SpecialStageEnabled && SpecialStages.All.Count > 0;
                Hud.Message("Phase " + Phase, "", Tone.Brand);
                for (int i = 0; i < Config.BossCoinCount; i++)
                {
                    SpawnDrop(DropType.Coin, at + new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.3f, 0.5f)), Mathf.RoundToInt(Random.Range(Config.BossCoinMin, Config.BossCoinMax + 1) * CoinMultiplier));
                }
            }
            _xpPart += Config.XpPerBrick * (1f + SkillTree.Sum(Perk.Xp));
            int xp = Mathf.FloorToInt(_xpPart);
            _xpPart -= xp;
            if (xp > 0) Loadout.AddXp(xp);
            RollDrop(brick.transform.position);
            RollChainReaction(brick);
        }

        // Chain Reaction: a broken brick may blow up its neighbours, which can chain on.
        private void RollChainReaction(Brick source)
        {
            int level = Loadout.PassiveLevel(PassiveType.ChainReaction);
            if (level == 0 || Random.value >= Config.ChainReactionChance + Config.ChainReactionChancePerLevel * (level - 1)) return;

            Vector2 at = source.transform.position;
            float radius = Mathf.Max(source.Size.x, source.Size.y) * 0.5f + 0.1f;
            int damage = Config.ChainReactionDamage + Config.ChainReactionDamagePerLevel * (level - 1);
            Fx.Box(Circle, at, Vector2.one * radius * 2.4f, 0f, new Color(1f, 0.35f, 0.15f, 0.7f), PieceRoot);

            for (int i = 0; i < _bricks.Count; i++)
            {
                if (!_bricks[i].IsDead && _bricks[i].DistanceTo(at) <= radius) DamageBrick(_bricks[i], damage);
            }
        }

        private void RemoveDeadBricks()
        {
            for (int i = _bricks.Count - 1; i >= 0; i--)
            {
                if (!_bricks[i].IsDead) continue;
                Destroy(_bricks[i].gameObject);
                _bricks.RemoveAt(i);
            }
        }

        // ---- Balls ----

        private void StepServe(float dt)
        {
            // Split copies do not count: a real ball is served once the real ones are gone.
            if (RealBallCount > 0)
            {
                _serveTimer = Config.ServeDelay;
                return;
            }

            _serveTimer -= dt;
            if (_serveTimer <= 0f)
            {
                SpawnFromDeck();
                _serveTimer = Config.ServeDelay;
            }
        }

        /// <summary>Launches the ball at the front of the deck, which then goes to the back. Normal balls only in the special stage.</summary>
        public BallState SpawnFromDeck()
        {
            if (InSpecial) return AddBall(BallType.Normal);
            BallState ball = AddBall(Loadout.PeekBall());
            if (ball != null) Loadout.RotateBall();
            return ball;
        }

        /// <summary>Shuffles the ball and skill decks for coins.</summary>
        public bool Shuffle()
        {
            if (State != RunState.Playing || InSpecial || !Spend(Config.ShuffleCost)) return false;
            Loadout.Shuffle();
            Hud.Log("DAT", "Decks shuffled", Tone.Info);
            return true;
        }

        /// <summary>Launches a ball from the paddle, unless the screen is already full.</summary>
        public BallState AddBall(BallType type)
        {
            if (RealBallCount >= Config.MaxBallsInPlay) return null;

            float angle = Random.Range(-30f, 30f) * Mathf.Deg2Rad;
            BallState ball = new BallState
            {
                Type = type,
                Effect = type,
                Position = new Vector2(_paddleX, Config.PaddleY + Config.PaddleHeight * 0.5f + Config.BallRadius),
                Direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)),
            };
            if (type == BallType.Gambler) ball.Effect = RollGamblerEffect();
            ball.PierceLeft = PierceCount(ball.Effect);
            SpriteRenderer view = Instantiate(BallPrefab, ball.Position, Quaternion.identity, PieceRoot);
            view.color = BallColors[(int)ball.Effect];
            ball.View = view.transform;
            RefreshBallView(ball);
            _balls.Add(ball);
            return ball;
        }

        private int RealBallCount
        {
            get
            {
                int count = 0;
                foreach (BallState ball in _balls) if (!ball.IsCopy) count++;
                return count;
            }
        }

        // Sweet balls glow gold and look bigger; Split copies are see-through.
        private void RefreshBallView(BallState ball)
        {
            SpriteRenderer view = ball.View.GetComponent<SpriteRenderer>();
            Color color = BallColors[(int)ball.Effect];
            if (ball.Sweet) color = Color.Lerp(color, new Color(1f, 0.8f, 0.1f), 0.8f);
            if (ball.IsCopy) color.a = 0.55f;
            view.color = color;
            // A charged ball swells and brightens with every wall bounce.
            float charge = ball.Effect == BallType.Charge ? Mathf.Min(ball.Bounces, ChargeCap) / (float)Mathf.Max(1, ChargeCap) : 0f;
            if (charge > 0f) view.color = Color.Lerp(color, Color.white, charge * 0.7f);
            if (ball.Effect == BallType.Rubber && ball.Speed > 1f)
            {
                view.color = Color.Lerp(color, new Color(1f, 0.25f, 0.25f), Mathf.Clamp01((ball.Speed - 1f) / 0.8f));
            }
            float size = Config.BallRadius * 2f * (ball.Sweet ? 1.35f : 1f) * (1f + 0.7f * charge);
            ball.View.localScale = Vector3.one * (size / view.sprite.bounds.size.x);

            // The glow behind the ball and the trail line follow its colour.
            SpriteRenderer glow = ball.View.childCount > 0 ? ball.View.GetChild(0).GetComponent<SpriteRenderer>() : null;
            if (glow != null) glow.color = new Color(color.r, color.g, color.b, color.a * 0.35f);
            TrailRenderer trail = ball.View.GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.startColor = new Color(color.r, color.g, color.b, color.a * 0.85f);
                trail.endColor = new Color(color.r, color.g, color.b, 0f);
                trail.widthMultiplier = size * 0.8f;
            }
        }

        private int PierceCount(BallType type) => type == BallType.Pierce
            ? Config.PierceBricks + Config.PierceBricksPerLevel * (Loadout.BallLevel(type) - 1)
            : 0;

        private void StepBalls(float dt)
        {
            // Small sub-steps so a ball never tunnels through a brick or the paddle.
            for (int i = _balls.Count - 1; i >= 0; i--)
            {
                BallState ball = _balls[i];
                float travel = Config.BallSpeed * ball.Speed * dt;
                int steps = Mathf.Max(1, Mathf.CeilToInt(travel / 0.08f));
                bool missed = false;
                if (ball.IsCopy)
                {
                    ball.Life -= dt;
                    if (ball.Life <= 0f)
                    {
                        Destroy(ball.View.gameObject);
                        _balls.RemoveAt(i);
                        continue;
                    }
                }
                for (int s = 0; s < steps && !missed; s++)
                {
                    ball.Position += ball.Direction * (travel / steps);
                    BounceOffWalls(ball);
                    BounceOffPaddle(ball);
                    HitBricks(ball);
                    missed = ball.Position.y < Config.MissY;
                }

                if (!missed) UpdateSatellites(ball, dt);
                if (missed)
                {
                    if (!ball.IsCopy && InSpecial)
                    {
                        SpecialTime = Mathf.Max(0f, SpecialTime - Config.SpecialMissPenalty);
                        Hud.Log("WRN", "Ball lost -" + Config.SpecialMissPenalty.ToString("0.#") + "s", Tone.Warn);
                    }
                    else if (!ball.IsCopy)
                    {
                        Hp = Mathf.Max(0f, Hp - Config.MissDamage);
                        BallsLost++;
                        Hud.Log("WRN", "Ball lost -" + Config.MissDamage.ToString("0") + " HP", Tone.Warn);
                    }
                    _fx.Burst(new Vector2(ball.Position.x, Config.MissY + 0.3f), Red, ball.IsCopy ? 4 : 14, 5f, 0.1f, 0.5f, 8f, 90f, 70f);
                    if (!ball.IsCopy) Shake(0.12f);
                    Destroy(ball.View.gameObject);
                    _balls.RemoveAt(i);
                }
                else
                {
                    ball.View.position = ball.Position;
                }
            }
        }

        private void BounceOffWalls(BallState ball)
        {
            float r = Config.BallRadius;
            float side = Config.HalfWidth - r;

            if (ball.Position.x < -side) { ball.Position.x = -side; ball.Direction.x = Mathf.Abs(ball.Direction.x); WallBounce(ball); }
            if (ball.Position.x > side) { ball.Position.x = side; ball.Direction.x = -Mathf.Abs(ball.Direction.x); WallBounce(ball); }
            if (ball.Position.y > Config.TopY - r) { ball.Position.y = Config.TopY - r; ball.Direction.y = -Mathf.Abs(ball.Direction.y); WallBounce(ball); }

            float floor = Config.PaddleY - 0.5f;
            if (FloorTime > 0f && ball.Direction.y < 0f && ball.Position.y < floor + r)
            {
                ball.Position.y = floor + r;
                ball.Direction.y = Mathf.Abs(ball.Direction.y);
            }
        }

        private int ChargeCap => Config.ChargeCap + Config.ChargeCapPerLevel * (Loadout.BallLevel(BallType.Charge) - 1);

        private void WallBounce(BallState ball)
        {
            if (ball.Effect == BallType.Charge && ball.Bounces < ChargeCap)
            {
                ball.Bounces++;
                RefreshBallView(ball);
            }
            _fx.Burst(ball.Position, new Color(1f, 1f, 1f, 0.8f), 3, 3f, 0.06f, 0.22f);
            ChargeFromWall(ball);
        }

        private void ChargeFromWall(BallState ball)
        {
            if (Loadout.PassiveLevel(PassiveType.WallCharge) > 0) ball.Charge = Mathf.Min(Config.WallChargeMax, ball.Charge + 1);
        }

        // Where the ball lands on the paddle sets its angle.
        private void BounceOffPaddle(BallState ball)
        {
            if (ball.Direction.y >= 0f) return;

            float r = Config.BallRadius;
            float halfWidth = PaddleWidth * 0.5f;
            float top = Config.PaddleY + Config.PaddleHeight * 0.5f;
            float offset = ball.Position.x - _paddleX;
            if (Mathf.Abs(offset) > halfWidth + r) return;
            if (ball.Position.y > top + r || ball.Position.y < Config.PaddleY - Config.PaddleHeight * 0.5f) return;

            float angle = Mathf.Clamp(offset / halfWidth, -1f, 1f) * Config.MaxBounceAngle * Mathf.Deg2Rad;
            ball.Direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            ball.Position.y = top + r;
            if (ball.Type == BallType.Gambler) RerollGambler(ball);
            ball.PierceLeft = PierceCount(ball.Effect);
            ball.Bounces = 0;
            if (ball.Speed != 1f) { ball.Speed = 1f; }

            ball.Combo = 0;
            ball.Charge = 0;
            int sweet = Loadout.PassiveLevel(PassiveType.SweetSpot);
            ball.Sweet = sweet > 0 && Mathf.Abs(offset / halfWidth) <= SweetZone(sweet);
            _paddleFlash = 1f;
            Vector2 contact = new Vector2(ball.Position.x, top);
            _fx.Burst(contact, ball.Sweet ? Gold : BallColors[(int)ball.Effect], ball.Sweet ? 10 : 5, 4.5f, 0.08f, 0.3f, 6f, 90f, 55f);
            if (ball.Sweet) _fx.Ring(contact, Gold, 0.2f, 1.3f, 0.3f);
            RefreshBallView(ball);
            TrySplit(ball);
            TrySplitBall(ball);
            PaddleBlast(ball);
        }

        // Split: a paddle bounce may add two short-lived copies fanned out beside the ball.
        private void TrySplit(BallState source)
        {
            int level = Loadout.PassiveLevel(PassiveType.Split);
            if (level == 0 || source.IsCopy) return;
            if (Random.value >= Config.SplitChance + Config.SplitChancePerLevel * (level - 1)) return;
            if (_balls.Count - RealBallCount + 2 > SplitCap) return;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 direction = Quaternion.Euler(0f, 0f, side * Config.SplitAngle) * source.Direction;
                direction.y = Mathf.Max(direction.y, Config.MinVertical);
                BallState copy = new BallState
                {
                    Type = source.Type,
                    Effect = source.Effect,
                    Position = source.Position,
                    Direction = direction.normalized,
                    PierceLeft = source.PierceLeft,
                    Sweet = source.Sweet,
                    IsCopy = true,
                    Life = Config.SplitSeconds + Config.SplitSecondsPerLevel * (level - 1),
                };
                copy.View = Instantiate(BallPrefab, copy.Position, Quaternion.identity, PieceRoot).transform;
                RefreshBallView(copy);
                _balls.Add(copy);
            }
        }

        private void HitBricks(BallState ball)
        {
            float r = Config.BallRadius;
            for (int i = ball.Passing.Count - 1; i >= 0; i--)
            {
                Brick passed = ball.Passing[i];
                if (passed == null || passed.IsDead || passed.DistanceTo(ball.Position) >= r) ball.Passing.RemoveAt(i);
            }

            // The closest overlapping brick.
            Brick hit = null;
            float best = r;
            foreach (Brick brick in _bricks)
            {
                if (brick.IsDead || ball.Passing.Contains(brick)) continue;
                float distance = brick.DistanceTo(ball.Position, best);
                if (distance < best)
                {
                    best = distance;
                    hit = brick;
                }
            }
            if (hit == null) return;
            if (ball.IsCopy && ball.HitsLeft > 0 && ball.Life <= 0f) return;

            if (ball.PierceLeft > 0)
            {
                ball.PierceLeft--;
                ball.Passing.Add(hit);
            }
            else
            {
                Reflect(ball, hit);
            }
            ApplyBallHit(ball.Type, hit, ball);

            // Split ball copies are used up after their hits.
            if (ball.IsCopy && ball.HitsLeft > 0 && --ball.HitsLeft <= 0) ball.Life = 0f;
        }

        // Bounce off the outline at its nearest point (a flat side or a cut corner) and push the ball back outside.
        private void Reflect(BallState ball, Brick brick)
        {
            brick.Nearest(ball.Position, out Vector2 closest, out Vector2 normal);
            ball.Position = closest + normal * Config.BallRadius;
            if (Vector2.Dot(ball.Direction, normal) < 0f) ball.Direction = Vector2.Reflect(ball.Direction, normal);

            if (Mathf.Abs(ball.Direction.y) < Config.MinVertical)
            {
                ball.Direction.y = ball.Direction.y >= 0f ? Config.MinVertical : -Config.MinVertical;
                ball.Direction.Normalize();
            }
        }

        /// <summary>One ball hit. Pass the ball so its passive bonuses count.</summary>
        public void ApplyBallHit(BallType type, Brick brick, BallState ball = null)
        {
            // A Gambler acts as whatever it last rolled; a Charge ball adds a point per wall bounce.
            int bonus = 0;
            if (ball != null && ball.Type == BallType.Gambler)
            {
                type = ball.Effect;
                bonus += Loadout.BallLevel(BallType.Gambler) - 1;
            }
            if (ball != null && type == BallType.Charge) bonus += Mathf.Min(ball.Bounces, ChargeCap);
            if (ball != null && type == BallType.Rubber) bonus += Mathf.RoundToInt((ball.Speed - 1f) * Config.RubberDamagePerSpeed);
            int level = Loadout.BallLevel(type);
            int damage = Config.BallDamagePerLevel * level + bonus;
            // Wall Charge only boosts the brick that is struck; Combo Heat and Sweet Spot boost the whole hit.
            int charged = 0;
            if (ball != null)
            {
                int combo = Loadout.PassiveLevel(PassiveType.ComboHeat);
                if (combo > 0) damage += Mathf.Min(ball.Combo, Config.ComboCap + Config.ComboCapPerLevel * (combo - 1));
                charged = ball.Charge * Loadout.PassiveLevel(PassiveType.WallCharge);
                ball.Charge = 0;
                int sweet = Loadout.PassiveLevel(PassiveType.SweetSpot);
                if (ball.Sweet && sweet > 0)
                {
                    float multiplier = Config.SweetMultiplier + Config.SweetMultiplierPerLevel * (sweet - 1);
                    damage = Mathf.RoundToInt(damage * multiplier);
                    charged = Mathf.RoundToInt(charged * multiplier);
                }
            }
            int brokenBefore = BricksDestroyed;
            Vector2 at = brick.transform.position;
            Color color = BallColors[(int)type];
            DamageBrick(brick, damage + charged);

            if (type == BallType.Bomb)
            {
                float radius = (Config.BombRadius + Config.BombRadiusPerLevel * (level - 1)) * (1f + SkillTree.Sum(Perk.BombRadius));
                Color flash = color;
                flash.a = 0.55f;
                Fx.Box(Circle, at, Vector2.one * radius * 2f, 0f, flash, PieceRoot);
                bool napalm = Loadout.ComboActive(ComboType.Napalm);
                for (int i = 0; i < _bricks.Count; i++)
                {
                    if (_bricks[i] == brick || _bricks[i].IsDead || _bricks[i].DistanceTo(at) > radius) continue;
                    DamageBrick(_bricks[i], damage);
                    if (napalm) Ignite(_bricks[i], damage, FireSecs);
                }
                if (napalm) Ignite(brick, damage, FireSecs);
            }
            else if (type == BallType.Lightning)
            {
                int chains = Config.LightningChains + Config.LightningChainsPerLevel * (level - 1);
                ChainStrike(brick, at, chains, damage, color, Loadout.ComboActive(ComboType.Thunderclap));
            }
            else if (type == BallType.Pierce)
            {
                if (Loadout.ComboActive(ComboType.Conduction))
                    ChainStrike(brick, at, Config.ConductionChains, damage, BallColors[(int)BallType.Lightning], false);
                if (Loadout.ComboActive(ComboType.EmberTrail)) Ignite(brick, damage, Config.EmberSeconds);
            }
            else if (type == BallType.Fire && !brick.IsDead)
            {
                if (brick.BurnTime <= 0f) brick.BurnTick = 1f;
                brick.BurnTime = FireSecs + Config.FireSecondsPerLevel * (level - 1);
                brick.BurnDamage = damage;
                brick.Refresh();
            }

            if (type == BallType.Vampire)
            {
                int broken = BricksDestroyed - brokenBefore;
                if (broken > 0)
                {
                    float heal = (Config.VampireHeal + Config.VampireHealPerLevel * (level - 1) + SkillTree.Sum(Perk.VampireHeal)) * broken;
                    Hp = Mathf.Min(MaxHp, Hp + heal);
                    _fx.Ring(new Vector2(_paddleX, Config.PaddleY), color, 0.3f, 1.2f, 0.3f);
                }
            }
            else if (type == BallType.Rubber && ball != null)
            {
                ball.Speed = Mathf.Min(Config.RubberMaxSpeed + Config.RubberMaxSpeedPerLevel * (level - 1), ball.Speed + Config.RubberGain);
                RefreshBallView(ball);
            }
            else if (type == BallType.Virus && !brick.IsDead)
            {
                Infect(brick, Config.VirusDamage + (level - 1) / 2 + Mathf.RoundToInt(SkillTree.Sum(Perk.VirusDamage)), Config.VirusSpread + (level - 1) / 2 + Mathf.RoundToInt(SkillTree.Sum(Perk.VirusSpread)));
            }

            if (ball != null) ball.Combo += BricksDestroyed - brokenBefore;
        }

        // Lightning: hits the nearest bricks one after another; Thunderclap makes each strike explode.
        private void ChainStrike(Brick source, Vector2 at, int chains, int damage, Color color, bool explode)
        {
            List<Brick> others = _bricks.FindAll(b => b != source && !b.IsDead);
            others.Sort((a, b) => a.DistanceTo(at).CompareTo(b.DistanceTo(at)));
            Vector2 from = at;
            for (int i = 0; i < chains && i < others.Count; i++)
            {
                Vector2 to = others[i].transform.position;
                Fx.Line(Square, from, to, color, PieceRoot);
                from = to;
                DamageBrick(others[i], damage);
                if (explode) Splash(to, Config.ComboBlastRadius, damage, others[i], color);
            }
        }

        // A round blast that hurts every other brick in reach.
        private void Splash(Vector2 at, float radius, int damage, Brick except, Color color)
        {
            color.a = 0.5f;
            Fx.Box(Circle, at, Vector2.one * radius * 2f, 0f, color, PieceRoot);
            for (int i = 0; i < _bricks.Count; i++)
            {
                Brick other = _bricks[i];
                if (other != except && !other.IsDead && other.DistanceTo(at) <= radius) DamageBrick(other, damage);
            }
        }

        private void Ignite(Brick brick, int damage, float seconds)
        {
            if (brick.IsDead) return;
            if (Character.Trait == CharacterTrait.Plague) Infect(brick, 1, 2);
            if (brick.BurnTime <= 0f) brick.BurnTick = 1f;
            brick.BurnTime = Mathf.Max(brick.BurnTime, seconds);
            brick.BurnDamage = Mathf.Max(brick.BurnDamage, damage);
            brick.Refresh();
        }

        // Virus: the brick hurts every second and passes the infection on to its neighbours when it breaks.
        private void Infect(Brick brick, int damage, int spread)
        {
            if (brick.IsDead) return;
            if (!brick.Infected) brick.InfectTick = 1f;
            brick.Infected = true;
            brick.InfectDamage = Mathf.Max(brick.InfectDamage, damage);
            brick.InfectSpread = Mathf.Max(brick.InfectSpread, spread);
            brick.Repaint();
        }

        // Satellite: two (or more) tiny balls circle the ball and hit any brick they touch.
        private void UpdateSatellites(BallState ball, float dt)
        {
            bool active = ball.Effect == BallType.Satellite && !ball.IsCopy;
            if (!active)
            {
                foreach (Transform satellite in ball.Satellites) if (satellite != null) satellite.gameObject.SetActive(false);
                return;
            }

            int level = Loadout.BallLevel(BallType.Satellite);
            int count = Config.SatelliteCount + (level - 1) / 2 + Mathf.RoundToInt(SkillTree.Sum(Perk.Satellite));
            while (ball.Satellites.Count < count)
            {
                GameObject go = new GameObject("Satellite");
                go.transform.SetParent(ball.View, false);
                SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = Circle;
                sprite.color = BallColors[(int)BallType.Satellite];
                sprite.sortingOrder = 6;
                ball.Satellites.Add(go.transform);
            }

            ball.SatelliteAngle += Config.SatelliteSpeed * dt;
            float scale = Mathf.Max(0.01f, ball.View.localScale.x);
            float diameter = Config.BallRadius * 1.2f;
            int damage = Config.BallDamagePerLevel * level;

            List<Brick> cooled = new List<Brick>(ball.SatelliteCooldown.Keys);
            foreach (Brick brick in cooled)
            {
                float left = ball.SatelliteCooldown[brick] - dt;
                if (left <= 0f || brick == null) ball.SatelliteCooldown.Remove(brick);
                else ball.SatelliteCooldown[brick] = left;
            }

            for (int i = 0; i < ball.Satellites.Count; i++)
            {
                Transform satellite = ball.Satellites[i];
                satellite.gameObject.SetActive(i < count);
                if (i >= count) continue;

                float angle = ball.SatelliteAngle + i * Mathf.PI * 2f / count;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Config.SatelliteRadius;
                satellite.localPosition = offset / scale;
                satellite.localScale = Vector3.one * (diameter / scale / Mathf.Max(0.01f, satellite.GetComponent<SpriteRenderer>().sprite.bounds.size.x));

                Vector2 world = ball.Position + offset;
                for (int b = 0; b < _bricks.Count; b++)
                {
                    Brick brick = _bricks[b];
                    if (brick.IsDead || ball.SatelliteCooldown.ContainsKey(brick) || brick.DistanceTo(world) > diameter * 0.5f) continue;
                    ball.SatelliteCooldown[brick] = Config.SatelliteHitDelay;
                    DamageBrick(brick, damage);
                }
            }
        }

        // Gambler: a random effect from the balls in the deck (never another Gambler).
        private BallType RollGamblerEffect()
        {
            List<BallType> pool = new List<BallType>();
            foreach (BallType type in Loadout.Balls) if (type != BallType.Gambler && !pool.Contains(type)) pool.Add(type);
            return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : BallType.Normal;
        }

        private void RerollGambler(BallState ball)
        {
            ball.Effect = RollGamblerEffect();
            _fx.Ring(ball.Position, BallColors[(int)ball.Effect], 0.2f, 0.9f, 0.25f);
            RefreshBallView(ball);
        }

        // Split ball: every paddle touch throws copies that vanish after a few brick hits.
        private void TrySplitBall(BallState source)
        {
            if (source.Effect != BallType.Split || source.IsCopy) return;

            int level = Loadout.BallLevel(BallType.Split);
            int copies = Config.SplitBallCopies + (level - 1) / 2 + Mathf.RoundToInt(SkillTree.Sum(Perk.SplitBallCopies));
            int hits = Config.SplitBallHits + Config.SplitBallHitsPerLevel * (level - 1);
            for (int i = 0; i < copies; i++)
            {
                if (_balls.Count - RealBallCount >= SplitCap) break;

                float spread = copies == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (copies - 1f));
                Vector2 direction = Quaternion.Euler(0f, 0f, spread * Config.SplitAngle * 1.6f) * source.Direction;
                direction.y = Mathf.Max(direction.y, Config.MinVertical);
                BallState copy = new BallState
                {
                    Type = BallType.Split,
                    Effect = BallType.Split,
                    Position = source.Position,
                    Direction = direction.normalized,
                    Sweet = source.Sweet,
                    IsCopy = true,
                    Life = 999f,
                    HitsLeft = hits,
                };
                copy.View = Instantiate(BallPrefab, copy.Position, Quaternion.identity, PieceRoot).transform;
                RefreshBallView(copy);
                _balls.Add(copy);
            }
            _fx.Ring(source.Position, BallColors[(int)BallType.Split], 0.2f, 1.1f, 0.25f);
        }

        // Paddle Blast: while it runs, every ball touching the paddle fires a shockwave up its column.
        private void PaddleBlast(BallState ball)
        {
            if (BlastTime <= 0f) return;

            int damage = Config.BlastDamage + Config.BlastDamagePerLevel * (Loadout.SkillLevel(SkillType.PaddleBlast) - 1);
            float x = ball.Position.x;
            float height = Config.TopY - Config.PaddleY;
            Fx.Box(Square, new Vector2(x, Config.PaddleY + height * 0.5f), new Vector2(0.3f, height), 0f, new Color(0.35f, 0.9f, 1f, 0.6f), PieceRoot);
            for (int i = 0; i < _bricks.Count; i++)
            {
                Brick brick = _bricks[i];
                if (!brick.IsDead && brick.CoversX(x, 0.1f)) DamageBrick(brick, damage);
            }
        }

        // ---- Drops ----

        private void RollDrop(Vector2 position)
        {
            _bricksSinceBallDrop++;
            if (Random.value < Config.CoinDropChance)
            {
                SpawnDrop(DropType.Coin, position + new Vector2(Random.Range(-0.2f, 0.2f), 0f), Mathf.RoundToInt(Random.Range(Config.CoinMin, Config.CoinMax + 1) * CoinMultiplier));
            }
            if (Random.value >= Config.DropChance * DropMultiplier) return;

            DropType type = _bricksSinceBallDrop > Config.BallPityBricks - SkillTree.Sum(Perk.BallPity) ? DropType.Ball : RandomDropType();
            if (type == DropType.Ball) _bricksSinceBallDrop = 0;
            SpawnDrop(type, position);
        }

        private DropType RandomDropType()
        {
            // No skill drops until the skill deck holds something.
            // Skills come from the skill meter now, not from drops.
            const float skillWeight = 0f;
            float health = Config.HealthDropWeight * (1f + SkillTree.Sum(Perk.HealDrop));
            float chest = Config.ChestDropWeight * (1f + SkillTree.Sum(Perk.ChestDrop));
            float roll = Random.value * (Config.BallDropWeight + skillWeight + health + chest);

            if ((roll -= Config.BallDropWeight) < 0f) return DropType.Ball;
            if ((roll -= skillWeight) < 0f) return DropType.Skill;
            if ((roll -= health) < 0f) return DropType.Health;
            return DropType.Chest;
        }

        public void SpawnDrop(DropType type, Vector2 position, int value = 0)
        {
            GameObject view = Instantiate(DropPrefabs[(int)type], position, DropPrefabs[(int)type].transform.rotation, PieceRoot);
            _drops.Add(new DropState { Type = type, View = view.transform, Value = value });
        }

        private void StepDrops(float dt)
        {
            const float half = 0.2f;
            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                DropState drop = _drops[i];
                drop.View.position += Vector3.down * (Config.DropFallSpeed * dt);
                Vector2 p = drop.View.position;

                bool caught = Mathf.Abs(p.x - _paddleX) <= PaddleWidth * 0.5f + half &&
                    Mathf.Abs(p.y - Config.PaddleY) <= Config.PaddleHeight * 0.5f + half;
                if (!caught && p.y >= Config.MissY) continue;

                _drops.RemoveAt(i);
                Destroy(drop.View.gameObject);
                if (caught) Collect(drop.Type, drop.Value);
            }
        }

        public void Collect(DropType type, int value = 0)
        {
            Vector2 caughtAt = new Vector2(_paddleX, Config.PaddleY + 0.3f);
            _fx.Burst(caughtAt, DropColors[(int)type], 12, 5f, 0.09f, 0.5f, 6f, 90f, 70f);
            _fx.Ring(caughtAt, DropColors[(int)type], 0.3f, 1.4f, 0.3f);
            _paddleFlash = 1f;

            switch (type)
            {
                case DropType.Ball:
                    BallState added = SpawnFromDeck();
                    if (added != null) Hud.Message("Ball added", Loadout.BallNames[(int)added.Type], Tone.Info);
                    break;
                case DropType.Skill:
                    if (Loadout.PeekSkill(out SkillType skill))
                    {
                        Loadout.RotateSkill();
                        UseSkillWithEcho(skill);
                    }
                    break;
                case DropType.Health:
                    Hp = Mathf.Min(MaxHp, Hp + Config.HealAmount);
                    Hud.Message("Repair", "+" + Config.HealAmount.ToString("0") + " HP", Tone.Good);
                    break;
                case DropType.Coin:
                    Coins += Mathf.Max(1, value);
                    break;
                case DropType.Chest:
                    // The game pauses on the treasure window at the end of this step.
                    _pendingChests++;
                    Hud.Log("SEC", "Treasure chest collected", Tone.Good);
                    break;
            }
        }

        // ---- Skills ----

        // Fires the skill the meter picked. Does nothing until the meter is full.
        public void UseReadySkill()
        {
            if (State != RunState.Playing || InSpecial || !SkillReady) return;
            if (!Loadout.PeekSkill(out SkillType skill))
            {
                SkillReady = false;
                SkillCharge = 0;
                return;
            }

            Loadout.RotateSkill();
            SkillReady = false;
            SkillCharge = 0;
            UseSkillWithEcho(skill);
        }

        private void UseSkillWithEcho(SkillType skill)
        {
            UseSkill(skill);
            int echo = Loadout.PassiveLevel(PassiveType.Echo);
            if (echo > 0 && Random.value < Config.EchoChance + Config.EchoChancePerLevel * (echo - 1))
            {
                UseSkill(skill);
                Hud.Message("Echo", Loadout.SkillNames[(int)skill] + " fired twice", Tone.Brand);
            }
        }

        // One broken brick charges the meter; a full one picks the next skill and waits.
        private void ChargeSkill()
        {
            if (SkillReady || Loadout.Skills.Count == 0) return;
            if (++SkillCharge < Mathf.Max(4, Config.SkillMeterBricks - Mathf.RoundToInt(SkillTree.Sum(Perk.SkillMeter)))) return;

            SkillReady = true;
            SkillType next = NextSkill;
            Hud.Message("Skill ready", Loadout.SkillNames[(int)next] + "  -  press SPACE", Tone.Brand);
            Hud.Log("SYS", "Skill ready: " + Loadout.SkillNames[(int)next], Tone.Brand);
        }

        // Marks and mines pay off when their brick breaks.
        private void OnBrickBroken(Brick brick)
        {
            ChargeSkill();
            Vector2 at = brick.transform.position;

            if (brick.Infected)
            {
                brick.Infected = false;
                List<Brick> near = _bricks.FindAll(b => b != brick && !b.IsDead && !b.Infected && b.DistanceTo(at) <= Config.VirusSpreadRadius);
                near.Sort((a, b) => a.DistanceTo(at).CompareTo(b.DistanceTo(at)));
                for (int i = 0; i < brick.InfectSpread && i < near.Count; i++)
                {
                    Fx.Line(Square, at, near[i].transform.position, BallColors[(int)BallType.Virus], PieceRoot);
                    Infect(near[i], brick.InfectDamage, brick.InfectSpread);
                }
            }

            if (brick.Mined)
            {
                brick.Mined = false;
                int level = Loadout.SkillLevel(SkillType.Minefield);
                float radius = Config.MineRadius * (Loadout.ComboActive(ComboType.Demolition) ? Config.DemolitionRadiusMultiplier : 1f);
                Splash(at, radius, Config.MineDamage + Config.MineDamagePerLevel * (level - 1), brick, new Color(1f, 0.65f, 0.1f));
                Shake(0.1f);
            }

            if (brick.Marked)
            {
                brick.Marked = false;
                int damage = Config.MarkDamage + Config.MarkDamagePerLevel * (Loadout.SkillLevel(SkillType.ChainMark) - 1);
                List<Brick> marked = _bricks.FindAll(b => b != brick && b.Marked && !b.IsDead);
                foreach (Brick other in marked)
                {
                    Fx.Line(Square, at, other.transform.position, new Color(0.75f, 0.45f, 1f, 0.9f), PieceRoot);
                    DamageBrick(other, damage);
                }
            }
        }

        // Picks `count` different bricks without the given flag.
        private List<Brick> PickBricks(int count, System.Predicate<Brick> allowed)
        {
            List<Brick> pool = _bricks.FindAll(b => !b.IsDead && allowed(b));
            List<Brick> picked = new List<Brick>();
            while (picked.Count < count && pool.Count > 0)
            {
                int index = Random.Range(0, pool.Count);
                picked.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return picked;
        }

        private void LaunchMultiball(int extra)
        {
            int count = Config.MultiballCount + Config.MultiballCountPerLevel * extra + Mathf.RoundToInt(SkillTree.Sum(Perk.Multiball));
            int made = 0;
            for (int i = 0; i < count; i++)
            {
                if (SpawnFromDeck() == null) break;
                made++;
            }
            Hud.Log("SYS", made + " extra balls launched", Tone.Info);
        }

        // Rewind: every brick is pushed back up, as far as the top wall allows.
        private void RewindBricks(int extra)
        {
            float shift = (Config.RewindRows + Config.RewindRowsPerLevel * extra) * Config.RowHeight;
            float room = float.MaxValue;
            foreach (Brick brick in _bricks)
            {
                if (!brick.IsDead) room = Mathf.Min(room, Config.TopY - (brick.transform.position.y + brick.Size.y * 0.5f));
            }
            if (room == float.MaxValue) return;

            shift = Mathf.Min(shift, Mathf.Max(0f, room));
            if (shift < 0.01f)
            {
                Hud.Log("WRN", "Rewind: no room above the bricks", Tone.Warn);
                return;
            }

            foreach (Brick brick in _bricks) brick.transform.position += Vector3.up * shift;
            _rowDistance -= shift;
            Fx.Box(Square, new Vector2(0f, (Config.TopY + Config.PaddleY) * 0.5f), new Vector2(Config.HalfWidth * 2f, Config.TopY - Config.PaddleY), 0f,
                new Color(0.3f, 0.8f, 1f, 0.12f), PieceRoot);
            Hud.Log("SYS", "Bricks rewound " + (shift / Config.RowHeight).ToString("0.0") + " rows", Tone.Info);
        }

        // Sweep: a beam across the row of bricks nearest the paddle (more rows with upgrades).
        private void SweepRows(int extra)
        {
            float lowest = float.MaxValue;
            foreach (Brick brick in _bricks) if (!brick.IsDead) lowest = Mathf.Min(lowest, brick.transform.position.y);
            if (lowest == float.MaxValue) return;

            int rows = 1 + extra / Mathf.Max(1, Config.SweepLevelsPerRow);
            int damage = Config.SweepDamage + Config.SweepDamagePerLevel * extra;
            for (int r = 0; r < rows; r++)
            {
                float y = lowest + r * Config.RowHeight;
                Fx.Box(Square, new Vector2(0f, y), new Vector2(Config.HalfWidth * 2f, 0.35f), 0f, new Color(1f, 0.85f, 0.3f, 0.9f), PieceRoot);
                for (int i = 0; i < _bricks.Count; i++)
                {
                    Brick brick = _bricks[i];
                    if (!brick.IsDead && brick.CoversY(y)) DamageBrick(brick, damage);
                }
            }
        }

        private void MarkBricks(int extra)
        {
            foreach (Brick brick in PickBricks(Config.MarkCount + Config.MarkCountPerLevel * extra, b => !b.Marked))
            {
                brick.Marked = true;
                brick.Repaint();
                _fx.Ring(brick.transform.position, new Color(0.75f, 0.45f, 1f), 0.3f, 1.2f, 0.3f);
            }
        }

        private void PlantMines(int extra)
        {
            foreach (Brick brick in PickBricks(Config.MineCount + Config.MineCountPerLevel * extra, b => !b.Mined))
            {
                brick.Mined = true;
                brick.Repaint();
                _fx.Ring(brick.transform.position, new Color(1f, 0.65f, 0.1f), 0.3f, 1.2f, 0.3f);
            }
        }

        public void UseSkill(SkillType skill)
        {
            int extra = Loadout.SkillLevel(skill) - 1;
            Hud.Message("Skill", Loadout.SkillNames[(int)skill], Tone.Brand);

            switch (skill)
            {
                case SkillType.Laser: FireLasers(extra); break;
                case SkillType.Meteor: DropMeteors(extra); break;
                case SkillType.Multiball: LaunchMultiball(extra); break;
                case SkillType.Rewind: RewindBricks(extra); break;
                case SkillType.Sweep: SweepRows(extra); break;
                case SkillType.ChainMark: MarkBricks(extra); break;
                case SkillType.Minefield: PlantMines(extra); break;
                case SkillType.PaddleBlast: BlastTime += Config.BlastSeconds + Config.TimedSecondsPerLevel * extra; break;
                // Timed skills add their duration to whatever is left.
                case SkillType.Wide:
                    WideTime += Config.WideSeconds + Config.TimedSecondsPerLevel * extra;
                    MovePaddle(_paddleX);
                    break;
                case SkillType.Freeze: FreezeTime += Config.FreezeSeconds + Config.TimedSecondsPerLevel * extra; break;
                case SkillType.SafetyFloor:
                    FloorTime += Config.FloorSeconds + Config.TimedSecondsPerLevel * extra;
                    SafetyFloor.enabled = true;
                    break;
            }
        }

        // One beam per level, side by side above the paddle; each hits everything in its path.
        private void FireLasers(int extra)
        {
            int beams = 1 + extra;
            int damage = Config.LaserDamage + Config.LaserDamagePerLevel * extra;
            float height = Config.TopY - Config.PaddleY;

            for (int b = 0; b < beams; b++)
            {
                float x = _paddleX + (b - (beams - 1) * 0.5f) * 0.7f;
                Fx.Box(Square, new Vector2(x, Config.PaddleY + height * 0.5f), new Vector2(0.18f, height), 0f,
                    new Color(1f, 0.3f, 0.4f, 0.9f), PieceRoot);
                for (int i = 0; i < _bricks.Count; i++)
                {
                    Brick brick = _bricks[i];
                    if (!brick.IsDead && brick.CoversX(x, 0f)) DamageBrick(brick, damage);
                }
            }
        }

        private void DropMeteors(int extra)
        {
            int count = Config.MeteorCount + Config.MeteorCountPerLevel * extra;
            int damage = Config.MeteorDamage + Config.MeteorDamagePerLevel * extra;

            for (int i = 0; i < count; i++)
            {
                List<Brick> alive = _bricks.FindAll(b => !b.IsDead);
                if (alive.Count == 0) return;

                Brick target = alive[Random.Range(0, alive.Count)];
                Fx.Box(Circle, target.transform.position, Vector2.one * 0.9f, 0f, new Color(1f, 0.6f, 0.2f, 0.85f), PieceRoot);
                DamageBrick(target, damage);
                if (Loadout.ComboActive(ComboType.Firestorm))
                {
                    Vector2 at = target.transform.position;
                    foreach (Brick near in _bricks.FindAll(b => !b.IsDead && b.DistanceTo(at) <= Config.ComboBlastRadius)) Ignite(near, damage, FireSecs);
                }
            }
        }
    }
}
