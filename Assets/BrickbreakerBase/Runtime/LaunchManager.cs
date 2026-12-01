using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BrickbreakerBase
{
    // Owns the balls -- the permanent roster plus a pool of temporary phantom balls -- separate
    // from LauncherController, which owns aiming/input/firing.
    public class LaunchManager : MonoBehaviour
    {
        public LauncherController LauncherController;

        // Spawned once per ball.
        public BallController BallPrefab;

        public float BallSpeed = 7f;

        public UnityEvent<BallController> OnBallAdded = new UnityEvent<BallController>();

        private readonly List<BallController> _balls = new List<BallController>();
        private readonly List<BallController> _phantoms = new List<BallController>();

        public IReadOnlyList<BallController> Balls => _balls;
        public IReadOnlyList<BallController> Phantoms => _phantoms;

        // Destroys every owned ball and rebuilds the starting roster -- used at game start and on
        // restart, so balls gained before losing don't carry into the next run.
        public void ResetRoster()
        {
            foreach (BallController ball in _balls)
            {
                if (ball != null) Destroy(ball.gameObject);
            }
            _balls.Clear();

            int count = GameManager.Instance.Config.StartingBalls;
            for (int i = 0; i < count; i++) AddBall();
        }

        public BallController AddBall()
        {
            BallController ball = Create($"Ball_{_balls.Count}");
            _balls.Add(ball);
            OnBallAdded?.Invoke(ball);
            return ball;
        }

        // An idle phantom ball, creating one when needed. Null when the safety cap is reached.
        public BallController GetPhantom()
        {
            foreach (BallController phantom in _phantoms)
            {
                if (!phantom.gameObject.activeSelf) return phantom;
            }

            if (_phantoms.Count >= GameManager.Instance.Config.MaxPhantomsAlive) return null;

            BallController ball = Create($"Phantom_{_phantoms.Count}");
            _phantoms.Add(ball);
            OnBallAdded?.Invoke(ball);
            return ball;
        }

        private BallController Create(string ballName)
        {
            BallController ball = Instantiate(BallPrefab, transform);
            ball.Configure(BallSpeed);
            ball.Stop();
            ball.name = ballName;
            return ball;
        }
    }
}
