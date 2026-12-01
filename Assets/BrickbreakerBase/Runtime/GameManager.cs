using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    // Run-wide state (wave, score, health) and the references every other system looks each
    // other up through. Lives on the Managers prefab; the scene instance also points at the
    // Launcher. Runs first so every other script can use Instance.
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public LaunchManager LaunchManager;
        public BrickManager BrickManager;
        public SoundManager SoundManager;
        public GameStateMachine StateMachine;

        // If left empty, Resources/PowerConfig is used.
        public PowerConfig Config;

        // XP, level and power stats for the current run; reset on restart.
        public PowerState Powers { get; private set; }
        public PowerSystem PowerEffects { get; private set; }

        public float BaseScoreHit = 1f;
        public float BaseScoreDestroy = 5f;

        public UnityEvent<int> OnScoreChanged = new UnityEvent<int>();
        public UnityEvent<int> OnWaveChanged = new UnityEvent<int>();
        public UnityEvent<int> OnHpChanged = new UnityEvent<int>();

        private const string BestScoreKey = "meta.bestScore";
        private const string BestWaveKey = "meta.bestWave";

        private readonly ISaveData _save = new PlayerPrefsSaveData();

        private int _wave;
        private int _score;
        private int _hp;
        private int _totalBricksDestroyed;
        private float _runStartTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (Config == null) Config = Resources.Load<PowerConfig>("PowerConfig");

            if (!HasAllReferences())
            {
                enabled = false;
                return;
            }

            Powers = new PowerState(Config);
            PowerEffects = new PowerSystem(Powers);
            Powers.OnBallsGained.AddListener(count =>
            {
                for (int i = 0; i < count; i++) LaunchManager.AddBall();
            });
            // A bigger max health also heals by the amount gained.
            Powers.OnMaxHealthGained.AddListener(amount => SetHp(_hp + amount));

            // Order matters: the launcher subscribes to the roster and to BrickManager.OnGameOver,
            // so both must exist before it initializes, and the roster is built last so the launcher
            // is already listening for the first ball.
            LauncherController launcher = LaunchManager.LauncherController;
            BrickManager.Initialize(launcher);
            launcher.InitializeLauncher(LaunchManager);
            LaunchManager.ResetRoster();
        }

        private bool HasAllReferences()
        {
            bool ok = true;

            void Check(Object value, string field)
            {
                if (value != null) return;
                Debug.LogError("[Brickbreaker Base] Missing reference: " + field + ". Recreate the game via " +
                    "GameObject > Brickbreaker Base > Game, or assign it in the Inspector.", this);
                ok = false;
            }

            Check(StateMachine, "GameManager.StateMachine");
            Check(SoundManager, "GameManager.SoundManager");
            Check(BrickManager, "GameManager.BrickManager");
            Check(LaunchManager, "GameManager.LaunchManager");
            Check(Config, "GameManager.Config (or Resources/PowerConfig; Tools > Brickbreaker Base > Run Setup creates it)");

            if (LaunchManager != null)
            {
                Check(LaunchManager.LauncherController, "LaunchManager.LauncherController");
                Check(LaunchManager.BallPrefab, "LaunchManager.BallPrefab");
            }

            if (BrickManager != null) Check(BrickManager.BrickPrefab, "BrickManager.BrickPrefab");

            return ok;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- Wave ----

        public int GetWave() => _wave;

        public void AdvanceWave()
        {
            _wave++;
            OnWaveChanged?.Invoke(_wave);
        }

        public void ResetWave()
        {
            _wave = 0;
            OnWaveChanged?.Invoke(_wave);
        }

        // ---- Score ----

        public int GetScore() => _score;

        public void AddHitScore(int damage)
        {
            // _wave + 1: _wave is 0 during the first wave, which would otherwise zero out all score
            // from it entirely.
            _score += Mathf.RoundToInt(damage * (_wave + 1) * BaseScoreHit);
            OnScoreChanged?.Invoke(_score);
        }

        public void AddDestroyScore(int damage)
        {
            _score += Mathf.RoundToInt(damage * (_wave + 1) * BaseScoreDestroy);
            OnScoreChanged?.Invoke(_score);
        }

        public void ResetScore()
        {
            _score = 0;
            OnScoreChanged?.Invoke(_score);
        }

        // ---- Run stats and saved bests ----

        public int GetTotalBricksDestroyed() => _totalBricksDestroyed;
        public void AddBrickDestroyed() => _totalBricksDestroyed++;
        public void ResetBricksDestroyed() => _totalBricksDestroyed = 0;

        public void ResetPlayDuration() => _runStartTime = Time.time;
        public float GetPlayDuration() => Time.time - _runStartTime;

        public int BestScore => _save.GetInt(BestScoreKey, 0);
        public int BestWave => _save.GetInt(BestWaveKey, 0);

        public void RecordBests()
        {
            if (_score > BestScore) _save.SetInt(BestScoreKey, _score);
            if (_wave + 1 > BestWave) _save.SetInt(BestWaveKey, _wave + 1);
            _save.Save();
        }

        // ---- Health ----

        public int GetHp() => _hp;

        public int GetMaxHp() => Config.StartingHealth + (Powers != null ? Powers.MaxHealthBonus : 0);

        public void SetHp(int hp)
        {
            _hp = Mathf.Clamp(hp, 0, GetMaxHp());
            OnHpChanged?.Invoke(_hp);
        }

        public void Heal(int amount)
        {
            if (_hp > 0 && _hp < GetMaxHp()) SetHp(_hp + amount);
        }

        // Returns whether the player is still alive after the damage.
        public bool TakeDamage(int amount)
        {
            SetHp(_hp - amount);
            return _hp > 0;
        }
    }
}
