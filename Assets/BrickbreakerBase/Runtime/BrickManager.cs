using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    // Owns the brick grid: spawning each wave, descending one row per wave, and the
    // bottom-row breach (lose HP, clear the bottom rows, or game over). Also drives the post-shot
    // sequence: collect coins -> advance wave -> descend -> spawn -> back to aiming.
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
        public int BottomRowsClearedOnBreach = 3;

        public UnityEvent OnGameOver = new UnityEvent();

        private bool _isGameOver;

        // World positions where bosses died this shot; each is a chest not yet opened (Story 003).
        // Opened in HandleShotFinishedRoutine after the coins are collected. Cleared on restart.
        private readonly List<Vector3> _pendingChests = new List<Vector3>();

        // Bosses at the bottom row during a breach check (Story 004); reused to avoid allocating.
        private readonly List<BrickController> _breachBosses = new List<BrickController>();

        private readonly Dictionary<Vector2Int, BrickController> _bricks = new Dictionary<Vector2Int, BrickController>();

        public int GetBrickCount() => _bricks.Count;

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
            _pendingChests.Clear();

            GameManager gm = GameManager.Instance;
            gm.ResetWave();
            gm.ResetCoin();
            gm.ResetScore();
            gm.ResetPlayDuration();
            gm.ResetBricksDestroyed();
            gm.RunUpgrades.Reset();
            gm.RunUpgrades.GrantDebugStartLoadout(); // DEBUG only: no-op unless the config option is on
            gm.CoinManager.ResetCoins();
            gm.SetHp(gm.GetMaxHp());
            _isGameOver = false;

            Launcher.ResetLauncher();
            gm.LaunchManager.ResetRoster();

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

            gm.StateMachine.ChangeState(GameState.CheckCoin);
            yield return gm.CoinManager.CollectAllCoins();

            // Story 003: boss chests open after the coins land and before the drafts, so the free
            // draft queued here is picked up by the loop below. The wait lets the reveal flash be
            // seen (the draft opening clears flashes).
            if (_pendingChests.Count > 0)
            {
                foreach (Vector3 chestPosition in _pendingChests) ResolveChestReward(chestPosition);
                _pendingChests.Clear();
                yield return new WaitForSeconds(gm.UpgradeConfig.ChestRevealDuration);
            }

            // One draft per level-up earned this shot, back to back, each waiting for its pick.
            // Input stays blocked: the state is never Aiming here.
            while (gm.RunUpgrades.TryOpenDraft())
            {
                gm.StateMachine.ChangeState(GameState.LevelUp);
                yield return new WaitWhile(() => gm.RunUpgrades.IsDraftOpen);
            }

            gm.StateMachine.ChangeState(GameState.AdvanceWave);
            gm.AdvanceWave();
            gm.RunUpgrades.Meta.RecordWaveReached(gm.GetWave() + 1); // HUD wave = wave + 1
            gm.RunUpgrades.AdvanceBarrierRecharge();
            gm.SoundManager.Play(SoundType.WaveClear);
            yield return DescendBricksRoutine();

            if (_isGameOver) yield break;

            // Once per wave advance, after the descend so the heal flash sits on the boss's new
            // cell, and before SpawnWaveBricks so a boss spawned this wave doesn't heal.
            RegenerateBosses();

            gm.StateMachine.ChangeState(GameState.SpawnWave);
            SpawnWaveBricks();
            RefreshDangerState();

            gm.StateMachine.ChangeState(GameState.Aiming);
        }

        // Every alive brick moves one row closer to the player. Rebuilds the lookup since the keys
        // (grid positions) are changing -- iterating and mutating the same dictionary isn't safe.
        private IEnumerator DescendBricksRoutine()
        {
            Dictionary<Vector2Int, BrickController> shifted = new Dictionary<Vector2Int, BrickController>();

            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                BrickController brick = entry.Value;
                if (brick == null) continue;

                Vector2Int newPosition = new Vector2Int(entry.Key.x, entry.Key.y - 1);
                brick.SetGridPosition(newPosition);
                brick.MoveTo(GridToWorld(newPosition), DescendMoveDuration);
                shifted[newPosition] = brick;
            }

            _bricks.Clear();
            foreach (KeyValuePair<Vector2Int, BrickController> entry in shifted)
            {
                _bricks[entry.Key] = entry.Value;
            }

            // Let the ease finish before anything reacts to bricks being at the bottom.
            yield return new WaitForSeconds(DescendMoveDuration);

            if (!AnyBrickAtBottom()) yield break;

            yield return new WaitForSeconds(BottomRowClearDelay);

            // Story 003: a boss at or below the bottom row ends the run, regardless of its HP and
            // the Barrier. Checked from the actual grid after the descend. The Barrier is neither
            // consumed nor applied, and there is no TakeHit and no ClearBottomRows.
            // Story 004: an evolved Fortress CAN save from a boss (a charge per boss, the boss is
            // knocked back up); the plain Barrier still cannot.
            _breachBosses.Clear();
            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                if (entry.Value != null && entry.Value.IsBoss && entry.Key.y <= BottomRow) _breachBosses.Add(entry.Value);
            }
            bool isBossBreach = _breachBosses.Count > 0;

            if (isBossBreach)
            {
                if (!TrySaveFromBossBreach())
                {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (GameManager.Instance.UpgradeConfig.LogBossEvents)
                    {
                        Debug.Log("[Boss] breached the bottom row: instant game over (Barrier ignored, no Fortress charge)");
                    }
#endif
                    GameOver();
                    yield break;
                }

                // Let the knockback ease finish. DELIBERATE DESIGN DECISION (Story 004): one Fortress
                // charge covers the whole breach that wave, so normal bricks breaching alongside the
                // boss are cleared with no HP loss and no extra charge.
                yield return new WaitForSeconds(DescendMoveDuration);
                if (AnyNonBossAtBottom()) ClearBottomRows(BottomRowsClearedOnBreach);
                yield break;
            }

            // Barrier (Story 002) absorbs a normal breach: no HP loss, bottom rows still clear.
            bool absorbed = !isBossBreach && GameManager.Instance.RunUpgrades.TryAbsorbBreach();

            bool survived = absorbed || GameManager.Instance.TakeHit();

            if (survived)
            {
                ClearBottomRows(BottomRowsClearedOnBreach);

                // Feedback after the save is fully resolved.
                if (absorbed)
                {
                    // Fortress may still hold a charge, so report the real state, not "empty".
                    GameManager.Instance.RunUpgrades.OnBarrierChanged?.Invoke(GameManager.Instance.RunUpgrades.BarrierCharged);
                    GameManager.Instance.RunUpgrades.OnBarrierAbsorbed?.Invoke();
                }
            }
            else
            {
                GameOver();
            }
        }

        // Fortress boss save (Story 004). Every boss in _breachBosses needs one charge and a free
        // cell to be knocked into; returns false (game over) if any boss can't be saved. A boss with
        // no free cell is not saved and no charge is spent for it.
        private bool TrySaveFromBossBreach()
        {
            RunUpgradeState upgrades = GameManager.Instance.RunUpgrades;
            RunUpgradeConfig config = upgrades.Config;
            int fortressLevel = upgrades.GetLevel(config.Fortress);
            if (fortressLevel == 0) return false;

            int rows = config.Fortress.GetValues(fortressLevel).Jumps;
            bool anySaved = false;
            bool allSaved = true;

            foreach (BrickController boss in _breachBosses)
            {
                Vector2Int from = boss.GridPosition;
                if (!TryFindKnockbackCell(from, rows, out Vector2Int cell) || !upgrades.TryAbsorbBossBreach())
                {
                    allSaved = false;
                    break;
                }

                _bricks.Remove(from);
                boss.SetGridPosition(cell);
                boss.MoveTo(GridToWorld(cell), DescendMoveDuration);
                _bricks[cell] = boss;
                anySaved = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (config.LogEvolutions)
                {
                    Debug.Log("[Fortress] boss knocked back from (" + from.x + "," + from.y + ") to (" + cell.x + "," +
                        cell.y + "), " + (cell.y - from.y) + " rows up (wanted " + Mathf.Max(1, rows) + ")");
                }
#endif
            }

            // Feedback only after the saves are fully applied.
            if (anySaved)
            {
                upgrades.OnBarrierChanged?.Invoke(upgrades.BarrierCharged);
                foreach (BrickController boss in _breachBosses)
                {
                    if (boss != null && boss.GridPosition.y > BottomRow) upgrades.OnBossSaved?.Invoke(GridToWorld(boss.GridPosition));
                }
            }

            return allSaved;
        }

        // Where a saved boss goes: `rows` (config) above its cell, capped at SpawnRow. If that cell
        // is taken: the nearest free cell above it in the same column, then the nearest free cell
        // below it that is still above the boss's old row, then the nearest free column on the
        // target row. Returns false when none of those is free.
        private bool TryFindKnockbackCell(Vector2Int from, int rows, out Vector2Int cell)
        {
            int target = Mathf.Min(SpawnRow, from.y + Mathf.Max(1, rows));

            for (int y = target; y <= SpawnRow; y++)
            {
                cell = new Vector2Int(from.x, y);
                if (!_bricks.ContainsKey(cell)) return true;
            }

            for (int y = target - 1; y > from.y; y--)
            {
                cell = new Vector2Int(from.x, y);
                if (!_bricks.ContainsKey(cell)) return true;
            }

            int width = SpawnColumnRange.y - SpawnColumnRange.x + 1;
            for (int distance = 1; distance <= width; distance++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int x = from.x + side * distance;
                    if (x < SpawnColumnRange.x || x > SpawnColumnRange.y) continue;

                    cell = new Vector2Int(x, target);
                    if (!_bricks.ContainsKey(cell)) return true;
                }
            }

            cell = default;
            return false;
        }

        private bool AnyNonBossAtBottom()
        {
            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                if (entry.Value != null && !entry.Value.IsBoss && entry.Key.y <= BottomRow) return true;
            }
            return false;
        }

        // Flags every brick that will breach on the NEXT descend, so the warning is up while the
        // player aims -- hence the predictive y - 1.
        private void RefreshDangerState()
        {
            RunUpgradeConfig config = GameManager.Instance.UpgradeConfig;

            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                BrickController brick = entry.Value;
                if (brick == null) continue;

                // Story 003: a boss gets a longer warning (BossDangerLeadWaves descends).
                int lead = brick.IsBoss ? config.BossDangerLeadWaves : 1;
                bool danger = entry.Key.y - lead <= BottomRow;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (brick.IsBoss && danger && !brick.IsInDanger && config.LogBossEvents)
                {
                    Debug.Log("[Boss] danger warning: at row " + entry.Key.y + ", breaches in " +
                        (entry.Key.y - BottomRow) + " descends or fewer");
                }
#endif
                brick.SetDanger(danger);
            }
        }

        // Regenerating (Story 003): each wave advance, every boss heals BossRegenPercent of its
        // max HP (at least 1), capped at max. Called from HandleShotFinishedRoutine after the
        // descend (run still going) and before the new wave spawns.
        private void RegenerateBosses()
        {
            RunUpgradeState upgrades = GameManager.Instance.RunUpgrades;
            RunUpgradeConfig config = upgrades.Config;

            foreach (BrickController brick in _bricks.Values)
            {
                if (brick == null || !brick.IsBoss || brick.IsDead) continue;

                int amount = Mathf.Max(1, Mathf.RoundToInt(brick.MaxHitPoint * config.BossRegenPercent));
                int healed = brick.Heal(amount);
                if (healed <= 0) continue;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (config.LogBossEvents) Debug.Log("[Boss] regenerated +" + healed + " HP (max " + brick.MaxHitPoint + ")");
#endif
                upgrades.OnBossRegenerated?.Invoke(brick.transform.position, healed);
            }
        }

        // Boss chest (Story 003/004): the coin bonus always applies. If a skill is eligible to
        // evolve the chest queues an evolution draft INSTEAD of the free draft (the player picks
        // when two are eligible); otherwise the free draft. Queuing only: the draft loop in
        // HandleShotFinishedRoutine opens it, and skips a free draft when the pool has no valid options.
        private void ResolveChestReward(Vector3 position)
        {
            GameManager gm = GameManager.Instance;
            int coins = gm.UpgradeConfig.ChestCoinBonus;

            gm.AddCoin(coins);
            bool evolution = gm.RunUpgrades.QueueChestReward();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (gm.UpgradeConfig.LogBossEvents)
            {
                Debug.Log("[Boss] chest opened: +" + coins + " coins, " + (evolution ? "evolution draft queued" : "free draft queued"));
            }
#endif
            gm.RunUpgrades.OnChestOpened?.Invoke(position, coins);
        }

        // Post-shift check -- bricks have already moved, so this tests where they ARE.
        private bool AnyBrickAtBottom()
        {
            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                if (entry.Key.y <= BottomRow) return true;
            }
            return false;
        }

        // Directly destroys every brick in the bottom rowCount rows -- no coin/score reward, since
        // this is an emergency save, not a normal kill.
        private void ClearBottomRows(int rowCount)
        {
            for (int i = 0; i < rowCount; i++)
            {
                foreach (BrickController brick in GetBricksInRow(BottomRow + i))
                {
                    // Story 003: the boss is a must-kill gate, so a breach never clears it; it
                    // stays and keeps descending.
                    if (brick.IsBoss) continue;

                    _bricks.Remove(brick.GridPosition);
                    if (brick != null) Destroy(brick.gameObject);
                }
            }
        }

        private void SpawnWaveBricks()
        {
            int wave = GameManager.Instance.GetWave();
            int spawnCount = BrickConfig.GetBricksSpawned(wave);
            int baseHp = BrickConfig.GetBaseHP(wave);
            int tankCount = BrickConfig.GetTankCount(wave);
            int tankHp = BrickConfig.GetTankHP(wave);
            bool isGoldWave = BrickConfig.IsGoldWave(wave);

            // Story 003: HUD wave = wave + 1, so HUD wave 10 is wave 9. The boss takes the place of
            // one normal brick (spawnCount stays the same), and is placed first so it always gets
            // a free cell. It never takes slot 0, so the gold brick still spawns on HUD wave 10.
            RunUpgradeConfig config = GameManager.Instance.UpgradeConfig;
            int hudWave = wave + 1;
            bool isBossWave = config.BossWaveInterval > 0 && hudWave % config.BossWaveInterval == 0;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (config.DebugForceBossWave > 0 && hudWave == config.DebugForceBossWave) isBossWave = true;
#endif
            if (isBossWave && TryPickFreeSpawnPosition(out Vector2Int bossPosition))
            {
                int bossHp = Mathf.Max(1, Mathf.RoundToInt(baseHp * config.BossHpMultiplier));

                BrickController boss = Instantiate(BrickPrefab, transform);
                boss.transform.position = GridToWorld(bossPosition);
                boss.SetBoss(config);
                boss.Spawn(bossHp, bossPosition);
                boss.OnDestroyed.AddListener(HandleBrickDestroyed);
                _bricks[bossPosition] = boss;

                spawnCount = Mathf.Max(0, spawnCount - 1);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (config.LogBossEvents)
                {
                    Debug.Log("[Boss] spawned at HUD wave " + hudWave + ": HP " + bossHp + " (base " + baseHp +
                        " x " + config.BossHpMultiplier + "), cell (" + bossPosition.x + "," + bossPosition.y + ")");
                }
#endif
            }

            for (int i = 0; i < spawnCount; i++)
            {
                if (!TryPickFreeSpawnPosition(out Vector2Int gridPosition)) continue;

                // The first tankCount bricks spawned this wave are tanks (2x HP).
                int hp = i < tankCount ? tankHp : baseHp;

                BrickController brick = Instantiate(BrickPrefab, transform);
                brick.transform.position = GridToWorld(gridPosition);
                brick.Spawn(hp, gridPosition);
                brick.OnDestroyed.AddListener(HandleBrickDestroyed);

                // Just one gold brick per gold wave -- the first one spawned.
                brick.SetGold(isGoldWave && i == 0);

                _bricks[gridPosition] = brick;
            }
        }

        private bool TryPickFreeSpawnPosition(out Vector2Int gridPosition)
        {
            const int maxAttempts = 20;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                int column = Random.Range(SpawnColumnRange.x, SpawnColumnRange.y + 1);
                Vector2Int candidate = new Vector2Int(column, SpawnRow);

                if (!_bricks.ContainsKey(candidate))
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

            GameManager.Instance.AddBrickDestroyed();
            GameManager.Instance.RunUpgrades.AddXp(GameManager.Instance.UpgradeConfig.XpPerBrick);
            GameManager.Instance.CoinManager.SpawnCoin(brick.transform.position, brick.IsGold);

            // Boss: normal kill rewards above, plus a chest opened after the shot (Story 003).
            if (brick.IsBoss)
            {
                _pendingChests.Add(brick.transform.position);
                GameManager.Instance.RunUpgrades.Meta.RecordBossKill();
            }

            Explode(brick);
        }

        // Explode skill (design/run-upgrades.md, "Skills"): a killed brick damages its neighbours,
        // and a neighbour it kills explodes in turn (this method recurses through OnDestroyed).
        // Terminates because a brick fires OnDestroyed once (DamageBrick ignores dead bricks) and
        // is already out of the grid, so each brick explodes at most once per chain. Damage goes
        // through DamageBrick, so score, coins and XP are awarded as for ball damage. Area at
        // Jumps >= 1 adds the diagonal neighbours.
        private void Explode(BrickController brick)
        {
            RunUpgradeState upgrades = GameManager.Instance.RunUpgrades;
            RunUpgradeConfig config = upgrades.Config;

            int level = upgrades.GetLevel(config.Explode);
            if (level == 0) return;

            int damage = config.Explode.GetValues(level).Damage;
            bool diagonals = config.Area != null && config.Area.GetValues(upgrades.GetLevel(config.Area)).Jumps >= 1;

            // The dead brick's GridPosition is still valid for the lookup although it left the grid.
            List<BrickController> targets = GetNeighbors(brick, false);
            if (diagonals) targets.AddRange(GetNeighbors(brick, true));

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Logged before the damage so a cascade reads in order: this brick, then the ones it kills.
            if (config.LogUpgradeEffects)
            {
                int hitCount = 0;
                foreach (BrickController target in targets)
                {
                    if (target != null && !target.IsDead) hitCount++;
                }

                int areaLevel = config.Area != null ? upgrades.GetLevel(config.Area) : 0;
                Debug.Log("[Explode] lvl " + level + " (+Area lvl " + areaLevel + "): brick at (" +
                    brick.GridPosition.x + "," + brick.GridPosition.y + ") exploded, diagonals " +
                    (diagonals ? "yes" : "no") + ", hit " + hitCount + " neighbours, damage " + damage);
            }
#endif

            foreach (BrickController target in targets)
            {
                if (target != null && !target.IsDead) target.DamageBrick(damage);
            }

            // Feedback only after all damage is applied. Destroy is deferred to end of frame, so
            // killed bricks' transforms are still readable here. Every target was alive when
            // GetNeighbors ran (dead bricks are out of the grid), so each one was hit this chain.
            foreach (BrickController target in targets)
            {
                if (target != null) upgrades.OnExplodeHit?.Invoke(target.transform.position);
            }
            upgrades.OnExploded?.Invoke(brick.transform.position);
        }

        private void GameOver()
        {
            _isGameOver = true;
            GameManager.Instance.RunUpgrades.Meta.RecordGameOver(
                GameManager.Instance.GetScore(), GameManager.Instance.GetWave() + 1);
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

        public List<BrickController> GetBricksInRow(int row)
        {
            List<BrickController> bricksInRow = new List<BrickController>();
            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                if (entry.Key.y == row) bricksInRow.Add(entry.Value);
            }
            return bricksInRow;
        }

        public List<BrickController> GetBricksInColumn(int column)
        {
            List<BrickController> bricksInColumn = new List<BrickController>();
            foreach (KeyValuePair<Vector2Int, BrickController> entry in _bricks)
            {
                if (entry.Key.x == column) bricksInColumn.Add(entry.Value);
            }
            return bricksInColumn;
        }

        // reach = how many steps to walk along each direction (1 = immediate neighbors only).
        public List<BrickController> GetNeighbors(BrickController brick, bool diagonal, int reach = 1)
        {
            Vector2Int[] directions = diagonal
                ? new[] { new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) }
                : new[] { new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(-1, 0), new Vector2Int(1, 0) };

            List<BrickController> neighbors = new List<BrickController>();
            foreach (Vector2Int direction in directions)
            {
                for (int step = 1; step <= reach; step++)
                {
                    if (_bricks.TryGetValue(brick.GridPosition + direction * step, out BrickController neighbor))
                    {
                        neighbors.Add(neighbor);
                    }
                }
            }
            return neighbors;
        }
    }
}
