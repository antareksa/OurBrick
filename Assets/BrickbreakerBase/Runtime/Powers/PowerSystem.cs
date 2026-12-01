using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// The power effects, grouped by the design's triggers: on hit (a real ball hits a brick),
    /// on kill (a brick is destroyed by any damage) and on shot. No power in the design uses wall
    /// bounce or retrieve.
    /// </summary>
    public class PowerSystem
    {
        private readonly PowerState _state;
        private int _hitCounter;

        public PowerSystem(PowerState state)
        {
            _state = state;
        }

        public void Reset() => _hitCounter = 0;

        // ---- On hit ----

        public void BallHit(BallController ball, BrickController brick)
        {
            if (brick.IsDead) return;

            Vector2Int cell = brick.GridPosition;
            Vector3 position = brick.transform.position;
            brick.DamageBrick(_state.Config.BallDamage + ball.BonusDamage);

            // Phantom balls deal damage but cannot trigger any on-hit power.
            if (ball.IsPhantom) return;

            TickChainLightning(position);
            RollExplosion(cell, position);
        }

        private void TickChainLightning(Vector3 from)
        {
            if (!_state.Owns(PowerId.ChainLightning)) return;
            if (++_hitCounter < _state.ChainHitsRequired) return;
            _hitCounter = 0;

            List<BrickController> pool = GameManager.Instance.BrickManager.GetAllBricks();
            pool.RemoveAll(b => b == null || b.IsDead);

            // Distinct random bricks: pick and remove.
            List<BrickController> struck = new List<BrickController>();
            for (int i = 0; i < _state.ChainStrikes && pool.Count > 0; i++)
            {
                int index = Random.Range(0, pool.Count);
                struck.Add(pool[index]);
                pool.RemoveAt(index);
            }

            foreach (BrickController target in struck)
            {
                PowerVfx.Line(from, target.transform.position, _state.Config.LightningColor);
                target.DamageBrick(_state.ChainDamage);
            }
        }

        // Bomberman style: straight lines up, down, left and right, ExplosionRange cells each.
        private void RollExplosion(Vector2Int cell, Vector3 position)
        {
            if (!_state.Owns(PowerId.Explosion) || Random.value * 100f >= _state.ExplosionChance) return;

            BrickManager grid = GameManager.Instance.BrickManager;
            List<BrickController> targets = grid.GetCross(cell, _state.ExplosionRange);

            PowerVfx.Cross(position, grid.CellSize, _state.ExplosionRange, _state.Config.ExplosionColor);

            foreach (BrickController target in targets)
            {
                if (target != null && !target.IsDead) target.DamageBrick(_state.ExplosionDamage);
            }
        }

        // ---- On kill ----

        public void BrickKilled(Vector3 position)
        {
            GameManager gm = GameManager.Instance;

            if (_state.VampirismHeal > 0) gm.Heal(_state.VampirismHeal);

            for (int i = 0; i < _state.AftershockBalls; i++)
            {
                gm.LaunchManager.LauncherController.SpawnPhantom(position, RandomDirection());
            }
        }

        private Vector2 RandomDirection()
        {
            float min = _state.Config.PhantomMinAngle;
            float angle = Random.Range(min, 180f - min) * Mathf.Deg2Rad;
            float vertical = Random.value < 0.5f ? 1f : -1f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * vertical);
        }

        // ---- On shot ----

        public void ShotStarted(Vector3 position, Vector2 direction)
        {
            Vector2 mirrored = new Vector2(-direction.x, direction.y);
            for (int i = 0; i < _state.ReflectionBalls; i++)
            {
                // Spread by a couple of degrees so the phantoms do not sit on top of one another.
                float offset = (i - (_state.ReflectionBalls - 1) * 0.5f) * 2f;
                GameManager.Instance.LaunchManager.LauncherController.SpawnPhantom(position,
                    Quaternion.Euler(0f, 0f, offset) * mirrored);
            }
        }
    }
}
