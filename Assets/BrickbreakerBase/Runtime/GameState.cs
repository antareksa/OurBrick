namespace BrickbreakerBase
{
    public enum GameState
    {
        MainMenu,
        Aiming,
        Shooting,
        CheckCoin,
        AdvanceWave,
        SpawnWave,
        GameOver,
        // Level-up draft open (after the shot, before the wave advances); input is blocked.
        LevelUp,
    }
}
