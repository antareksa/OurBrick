using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    // Owns the brick grid: spawning each wave, descending one row per wave, and bricks reaching
    // the player. Also drives the post-shot sequence: drafts -> advance wave -> descend ->
    // spawn -> back to aiming.
    public class BrickManager : MonoBehaviour
    {
        public LauncherController Launcher;

        // Spawned once per brick each wave.
        public BrickController BrickPrefab;

        // World position of grid cell (0,0), and world distance between adjacent cells. Columns
        // 1-6 at x = -2.5..2.5, rows 0 (bottom) to SpawnRow (top). Story 008: 9 rows (0..8); row 0
        // is the breach row (centre y = -4.5, the danger line sits under it at y = -5).
        [Header("Grid")]
        [Tooltip("World position of cell (0,0). Y is the centre of the breach row (BottomRow).")]
        public Vector2 GridOrigin = new Vector2(-3.5f, -4.5f);
        public Vector2 CellSize = new Vector2(1f, 1f);
        [Tooltip("Row new bricks spawn on; with BottomRow it sets the row count (SpawnRow - BottomRow + 1).")]
        public int SpawnRow = 8;
        public Vector2Int SpawnColumnRange = new Vector2Int(1, 6);
        [Tooltip("Lowest grid row: bricks that reach it breach.")]
        public int BottomRow = 0;

        [Header("Descend")]
        // Pause between bricks landing on the bottom and the bottom rows being resolved -- without
        // it they vanish the same frame, with no chance to read what hit you.
        public float BottomRowClearDelay = 0.5f;
        public float DescendMoveDuration = 0.25f;

        public UnityEvent OnGameOver = new UnityEvent();

        private bool _isGameOver;

        private readonly Dictionary<Vector2Int, BrickController> _bricks = new Dictionary<Vector2Int, BrickController>();

        // Balloon Balls: balloons share the grid cells with bricks but are tracked separately.
        private readonly Dictionary<Vector2Int, Balloon> _balloons = new Dictionary<Vector2Int, Balloon>();
        private float _balloonChance;
        private float _healthBalloonChance;

        // Health from popped Health balloons, paid out when the wave ends.
        public int PendingHeal { get; private set; }
        public void AddPendingHeal(int amount) => PendingHeal += amount;

        public int GetBrickCount() => _bricks.Count;

        public void RemoveBalloon(Balloon balloon)
        {
            if (_balloons.TryGetValue(balloon.GridPosition, out Balloon held) && held == balloon) _balloons.Remove(balloon.GridPosition);
        }

        // Snapshot copy -- callers that destroy bricks while iterating would break on the live dictionary.
        public List<BrickController> GetAllBricks() => new List<BrickController>(_bricks.Values);

        // Non-allocating snapshot: clears into, then fills it with every brick.
        public void GetAllBricks(List<BrickController> into)
        {
            into.Clear();
            into.AddRange(_bricks.Values);
        }

        public void Initialize(LauncherController launcher)
        {
            Launcher = launcher;
            Launcher.OnShotFinished.AddListener(HandleShotFinished);
        }

        // Clears every brick, resets the run state, and spawns wave 0 -- the whole game back to
        // its just-started state.
        public void RestartGame()
        {
            StopAllCoroutines();

            foreach (BrickController brick in _bricks.Values)
            {
                if (brick != null) Destroy(brick.gameObject);
            }
            _bricks.Clear();

            foreach (Balloon balloon in _balloons.Values)
            {
                if (balloon != null) Destroy(balloon.gameObject);
            }
            _balloons.Clear();
            _balloonChance = 0f;
            _healthBalloonChance = 0f;
            PendingHeal = 0;

            GameManager gm = GameManager.Instance;
            gm.ResetWave();
            gm.ResetScore();
            gm.ResetPlayDuration();
            gm.ResetBricksDestroyed();
            gm.Powers.Reset();
            gm.PowerEffects.Reset();
            gm.SetHp(gm.GetMaxHp());
            _isGameOver = false;

            Launcher.ResetLauncher();
            gm.LaunchManager.ResetRoster();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            foreach (PowerId id in gm.Config.DebugStartPowers)
            {
                // The lowest rarity the power exists at.
                foreach (float value in gm.Config.Get(id).Values)
                {
                    if (value <= 0f) continue;
                    gm.Powers.Apply(id, value);
                    break;
                }
            }
#endif

            SpawnWaveBricks();
            RefreshDangerState();
            gm.StateMachine.ChangeState(GameState.Aiming);
        }

        private void HandleShotFinished()
        {
            if (_isGameOver) return;

            StartCoroutine(HandleShotFinishedRoutine());
        }

        // Each state change is what blocks player input -- the launcher only accepts aim/shoot
        // input while the state is Aiming, so nothing can be fired until this routine ends.
        private IEnumerator HandleShotFinishedRoutine()
        {
            GameManager gm = GameManager.Instance;

            // Health System design: balloon healing lands at wave end, before any brick damage.
            if (PendingHeal > 0)
            {
                gm.Heal(PendingHeal);
                PendingHeal = 0;
            }

            yield return RunDraftsRoutine();

            gm.StateMachine.ChangeState(GameState.AdvanceWave);
            gm.AdvanceWave();
            gm.SoundManager.Play(SoundType.WaveClear);
            yield return DescendBricksRoutine();

            if (_isGameOver) yield break;

            gm.StateMachine.ChangeState(GameState.SpawnWave);
            SpawnWaveBricks();
            RefreshDangerState();

            // Bricks that hit the player give XP, which can earn a level after the shot's drafts.
            yield return RunDraftsRoutine();

            gm.StateMachine.ChangeState(GameState.Aiming);
        }

        // One draft per pending level-up, back to back, each waiting for its pick. Input stays
        // blocked: the state is never Aiming here.
        private IEnumerator RunDraftsRoutine()
        {
            GameManager gm = GameManager.Instance;
            while (gm.Powers.TryOpenDraft())
            {
                gm.StateMachine.ChangeState(GameState.LevelUp);
                yield return new WaitWhile(() => gm.Powers.IsDraftOpen);
            }
        }

        // Every brick moves one row closer to the player; a boss already on the bottom row stays
        // there. Rebuilds the lookup since the keys (grid positions) are changing.
        private IEnumerator DescendBricksRoutine()
        {
            List<BrickController> ordered = new List<BrickController>(_bricks.Values);
            ordered.RemoveAll(b => b == null);
            // Lowest first, so a brick knows whether the cell below is held by a boss.
            ordered.Sort((a, b) => a.GridPosition.y.CompareTo(b.GridPosition.y));

            _bricks.Clear();
            List<BrickController> arriving = new List<BrickController>();

            foreach (BrickController brick in ordered)
            {
                Vector2Int current = brick.GridPosition;
                Vector2Int next = new Vector2Int(current.x, current.y - 1);

                if (brick.IsBoss && next.y < BottomRow) next = current;

                // A normal brick reaching the bottom is destroyed on arrival, so it is left out
                // of the grid (it may share the boss's cell for that moment).
                if (!brick.IsBoss && next.y <= BottomRow)
                {
                    arriving.Add(brick);
                }
                else
                {
                    if (_bricks.ContainsKey(next)) next = current;
                    _bricks[next] = brick;
                }

                brick.SetGridPosition(next);
                brick.MoveTo(GridToWorld(next), DescendMoveDuration);
            }

            // Balloons drift down with the bricks; one that passes the bottom row just disappears.
            List<Balloon> drifting = new List<Balloon>(_balloons.Values);
            _balloons.Clear();
            foreach (Balloon balloon in drifting)
            {
                if (balloon == null) continue;
                Vector2Int next = new Vector2Int(balloon.GridPosition.x, balloon.GridPosition.y - 1);
                balloon.SetGridPosition(next);
                balloon.MoveTo(GridToWorld(next), DescendMoveDuration);
                if (next.y < BottomRow) Destroy(balloon.gameObject, DescendMoveDuration);
                else _balloons[next] = balloon;
            }

            // Let the ease finish before anything reacts to bricks being at the bottom.
            yield return new WaitForSeconds(DescendMoveDuration);

            // Damage = remaining HP of every brick that reached the player. Normal bricks are then
            // destroyed (they give XP but are not a kill); a boss stays and hits again every wave.
            int damage = 0;
            foreach (BrickController brick in arriving) damage += brick.HitPoint;
            foreach (BrickController brick in _bricks.Values)
            {
                if (brick.IsBoss && brick.GridPosition.y <= BottomRow) damage += brick.HitPoint;
            }

            if (damage <= 0) yield break;

            yield return new WaitForSeconds(BottomRowClearDelay);

            foreach (BrickController brick in arriving) Destroy(brick.gameObject);

            if (!GameManager.Instance.TakeDamage(damage))
            {
                GameOver();
                yield break;
            }

            // XP only: no on-kill power triggers for these.
            if (arriving.Count > 0) GameManager.Instance.Powers.AddXp(GameManager.Instance.Config.XpPerBrick * arriving.Count);
        }

        // Flags every brick that will breach on the NEXT descend, so the warning is up while the
        // player aims -- hence the predictive y - 1.
        private void RefreshDangerState()
        {
            PowerConfig config = GameManager.Instance.Config;

            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                BrickController brick = entry.Value;
                if (brick == null) continue;

                // Story 003: a boss gets a longer warning (BossDangerLeadWaves descends).
                int lead = brick.IsBoss ? config.BossDangerLeadWaves : 1;
                bool danger = entry.Key.y - lead <= BottomRow;

                brick.SetDanger(danger);
            }
        }

        private void SpawnWaveBricks()
        {
            int wave = GameManager.Instance.GetWave();
            int spawnCount = BrickConfig.GetBricksSpawned(wave);
            int baseHp = BrickConfig.GetBaseHP(wave);
            int tankCount = BrickConfig.GetTankCount(wave);
            int tankHp = BrickConfig.GetTankHP(wave);

            // HUD wave = wave + 1. The boss takes the place of one normal brick and is placed
            // first so it always gets a free cell.
            PowerConfig config = GameManager.Instance.Config;
            int hudWave = wave + 1;
            bool isBossWave = config.BossWaveInterval > 0 && hudWave % config.BossWaveInterval == 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (config.DebugForceBossWave > 0 && hudWave == config.DebugForceBossWave) isBossWave = true;
#endif
            if (isBossWave && TryPickFreeSpawnPosition(out Vector2Int bossPosition))
            {
                BrickController boss = Instantiate(BrickPrefab, transform);
                boss.transform.position = GridToWorld(bossPosition);
                boss.SetBoss(config);
                boss.Spawn(Mathf.Max(1, Mathf.RoundToInt(baseHp * config.BossHpMultiplier)), bossPosition);
                boss.OnDestroyed.AddListener(HandleBrickDestroyed);
                _bricks[bossPosition] = boss;

                spawnCount = Mathf.Max(0, spawnCount - 1);
            }

            // Ball balloons: waves 1-2 never, wave 3 always, then the growing chance.
            if (hudWave >= config.BalloonGuaranteedWave)
            {
                TrySpawnBalloon(BalloonKind.Ball, hudWave == config.BalloonGuaranteedWave,
                    config.BalloonBaseChance, config.BalloonChanceIncrement, ref _balloonChance, config);
            }
            TrySpawnBalloon(BalloonKind.Health, false,
                config.HealthBalloonBaseChance, config.HealthBalloonChanceIncrement, ref _healthBalloonChance, config);

            for (int i = 0; i < spawnCount; i++)
            {
                if (!TryPickFreeSpawnPosition(out Vector2Int gridPosition)) continue;

                // The first tankCount bricks spawned this wave are tanks (2x HP).
                int hp = i < tankCount ? tankHp : baseHp;

                BrickController brick = Instantiate(BrickPrefab, transform);
                brick.transform.position = GridToWorld(gridPosition);
                brick.Spawn(hp, gridPosition);
                brick.OnDestroyed.AddListener(HandleBrickDestroyed);
                _bricks[gridPosition] = brick;
            }
        }

        // Balloon chance: starts at the base, grows each wave without a balloon of that kind, and
        // goes back to the base when one spawns. `bonus` is the growth so far.
        private void TrySpawnBalloon(BalloonKind kind, bool guaranteed, float baseChance, float increment,
            ref float bonus, PowerConfig config)
        {
            bool spawn = guaranteed || Random.value * 100f < baseChance + bonus;
            if (!spawn)
            {
                bonus += increment;
                return;
            }

            if (!TryPickFreeSpawnPosition(out Vector2Int cell)) return;

            _balloons[cell] = Balloon.Create(kind, transform, GridToWorld(cell), cell, config);
            bonus = 0f;
        }

        private bool TryPickFreeSpawnPosition(out Vector2Int gridPosition)
        {
            const int maxAttempts = 20;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int column = Random.Range(SpawnColumnRange.x, SpawnColumnRange.y + 1);
                Vector2Int candidate = new Vector2Int(column, SpawnRow);

                if (!_bricks.ContainsKey(candidate) && !_balloons.ContainsKey(candidate))
                {
                    gridPosition = candidate;
                    return true;
                }
            }

            gridPosition = default;
            return false;
        }

        private void HandleBrickDestroyed(BrickController brick)
        {
            _bricks.Remove(brick.GridPosition);

            GameManager gm = GameManager.Instance;
            gm.AddBrickDestroyed();
            gm.Powers.AddXp(gm.Config.XpPerBrick);
            gm.PowerEffects.BrickKilled(brick.transform.position);

            // Boss Rules: a boss also gives enough XP for a level and drops a Power chest.
            if (brick.IsBoss)
            {
                gm.Powers.AddXpGuaranteeLevel();
                DropBossChest(brick.GridPosition);
            }
        }

        private void DropBossChest(Vector2Int cell)
        {
            if (_balloons.TryGetValue(cell, out Balloon held) && held != null) Destroy(held.gameObject);
            _balloons[cell] = Balloon.Create(BalloonKind.Chest, transform, GridToWorld(cell), cell, GameManager.Instance.Config);
        }

        /// <summary>A ball hit a boss chest: upgrade one owned power and show what it was.</summary>
        public void OpenBossChest(Vector3 position)
        {
            GameManager gm = GameManager.Instance;
            if (!gm.Powers.TryOpenChest(out PowerOffer offer)) return;

            GameObject go = new GameObject("ChestText");
            go.transform.position = position + Vector3.up * 0.5f;
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            text.text = string.Format(gm.Config.BossChestText, offer.Definition.Name, offer.Rarity);
            text.fontSize = 2.2f;
            text.rectTransform.sizeDelta = new Vector2(4.5f, 2f);
            text.enableWordWrapping = true;
            text.alignment = TextAlignmentOptions.Center;
            text.color = gm.Config.BossChestColor;
            text.sortingOrder = 20;
            StartCoroutine(FloatAndFade(text));
        }

        private System.Collections.IEnumerator FloatAndFade(TextMeshPro text)
        {
            const float duration = 2.2f;
            for (float t = 0f; t < duration && text != null; t += Time.deltaTime)
            {
                text.transform.position += Vector3.up * (0.6f * Time.deltaTime);
                Color c = text.color;
                c.a = Mathf.Clamp01((duration - t) / 0.8f);
                text.color = c;
                yield return null;
            }
            if (text != null) Destroy(text.gameObject);
        }

        private void GameOver()
        {
            _isGameOver = true;
            GameManager.Instance.RecordBests();
            GameManager.Instance.StateMachine.ChangeState(GameState.GameOver);
            OnGameOver?.Invoke();
        }

        public Vector3 GridToWorld(Vector2Int gridPosition)
        {
            return new Vector3(
                GridOrigin.x + gridPosition.x * CellSize.x,
                GridOrigin.y + gridPosition.y * CellSize.y,
                0f);
        }

        // ---- Grid queries (extension points for ball effects / skills) ----

        // Bricks in straight lines up, down, left and right of a cell, up to `range` cells each.
        public List<BrickController> GetCross(Vector2Int cell, int range)
        {
            Vector2Int[] directions = { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0) };

            List<BrickController> found = new List<BrickController>();
            foreach (Vector2Int direction in directions)
            {
                for (int step = 1; step <= range; step++)
                {
                    if (_bricks.TryGetValue(cell + direction * step, out BrickController brick)) found.Add(brick);
                }
            }
            return found;
        }
    }
}
