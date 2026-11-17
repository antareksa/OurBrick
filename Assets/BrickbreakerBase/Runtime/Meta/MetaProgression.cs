namespace BrickbreakerBase
{
    /// <summary>
    /// Saved bests and the two unlocks (Story 005; design/game-brief.md meta-progression,
    /// design/run-upgrades.md Deadline scope). Explode unlocks after reaching a wave in any run,
    /// Barrier after killing a boss in any run; thresholds live in RunUpgradeConfig.
    /// Progress is saved as it happens, but the draft reads a snapshot taken at run start
    /// (BeginRun), so an unlock earned mid-run only applies from the next run.
    /// </summary>
    public class MetaProgression
    {
        private const string BestScoreKey = "meta.bestScore";
        private const string BestWaveKey = "meta.bestWave";
        private const string MaxWaveReachedKey = "meta.maxWaveReached";
        private const string BossKillsKey = "meta.bossKills";

        private readonly ISaveData _save;
        private readonly RunUpgradeConfig _config;

        private bool _explodeUnlocked;
        private bool _barrierUnlocked;

        public MetaProgression(ISaveData save, RunUpgradeConfig config)
        {
            _save = save;
            _config = config;
            BeginRun();
        }

        /// <summary>Highest score at any game over; 0 when none saved.</summary>
        public int BestScore => _save.GetInt(BestScoreKey, 0);

        /// <summary>Highest HUD wave at any game over; 0 when none saved.</summary>
        public int BestWave => _save.GetInt(BestWaveKey, 0);

        /// <summary>Snapshots the unlock state the draft uses for this run. Call at run start.</summary>
        public void BeginRun()
        {
            _explodeUnlocked = _save.GetInt(MaxWaveReachedKey, 0) >= _config.ExplodeUnlockWave;
            _barrierUnlocked = _save.GetInt(BossKillsKey, 0) >= _config.BarrierUnlockBossKills;
        }

        /// <summary>True when the upgrade may appear in this run's draft (snapshot from run start).</summary>
        public bool IsUnlocked(UpgradeDefinition definition)
        {
            if (definition == _config.Explode) return _explodeUnlocked;
            if (definition == _config.Barrier) return _barrierUnlocked;
            return true;
        }

        /// <summary>
        /// True when the upgrade's unlock is met by the saved progress but was not at run start,
        /// i.e. it was earned during the current run (the game over screen announces it).
        /// </summary>
        public bool IsNewlyUnlocked(UpgradeDefinition definition)
        {
            if (definition == _config.Explode)
            {
                return !_explodeUnlocked && _save.GetInt(MaxWaveReachedKey, 0) >= _config.ExplodeUnlockWave;
            }
            if (definition == _config.Barrier)
            {
                return !_barrierUnlocked && _save.GetInt(BossKillsKey, 0) >= _config.BarrierUnlockBossKills;
            }
            return false;
        }

        /// <summary>Records the HUD wave the run has reached; saved at once, effective next run.</summary>
        public void RecordWaveReached(int hudWave)
        {
            if (hudWave <= _save.GetInt(MaxWaveReachedKey, 0)) return;

            _save.SetInt(MaxWaveReachedKey, hudWave);
            _save.Save();
        }

        /// <summary>Records a boss kill; saved at once, effective next run.</summary>
        public void RecordBossKill()
        {
            _save.SetInt(BossKillsKey, _save.GetInt(BossKillsKey, 0) + 1);
            _save.Save();
        }

        /// <summary>Saves the run's score and HUD wave if they beat the stored bests. Call at game over.</summary>
        public void RecordGameOver(int score, int hudWave)
        {
            if (score > BestScore) _save.SetInt(BestScoreKey, score);
            if (hudWave > BestWave) _save.SetInt(BestWaveKey, hudWave);
            _save.Save();
        }
    }
}
