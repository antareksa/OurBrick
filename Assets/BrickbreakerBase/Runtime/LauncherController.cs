using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace BrickbreakerBase
{
    // Aiming, input and firing. Press on the bottom row strip and pull sideways like a slingshot to
    // aim (a dotted preview line shows where the ball will hit), release to fire every ball one after another from the launch point.
    public class LauncherController : MonoBehaviour
    {
        public Transform LaunchPosition;
        public Camera Camera;
        public TMP_Text BallCountText;
        public float LaunchDelay = 0.08f;

        // Large ball counts fire in groups instead of one full LaunchDelay per ball -- balls in
        // the same group only wait GroupedLaunchDelay between each other. Group size starts at 1
        // and grows by 1 for every GroupSizeStep balls owned.
        [Header("Launch Grouping (large ball counts)")]
        public float GroupedLaunchDelay = 0.05f;
        public int GroupSizeStep = 50;

        [Header("Aim Line")]
        public LineRenderer AimLineRenderer;
        public SpriteRenderer AimEndMarker;
        public float AimLineMaxDistance = 20f;

        // Slingshot aiming (Story 008): a press must START on the bottom-most row strip -- the strip
        // under the breach line that holds the launcher -- and the horizontal pull away from the
        // press point sets the angle, opposite to the drag direction.
        [Header("Slingshot aiming")]
        [Tooltip("Half the height (world units) of the start strip, centred on the launcher's Y.")]
        public float StripHalfHeight = 0.5f;
        [Tooltip("Half the width (world units) of the start strip, centred on x = 0 (the playfield is 6 wide).")]
        public float StripHalfWidth = 3f;
        [Tooltip("Degrees of aim tilt per world unit of horizontal pull.")]
        public float AimDegreesPerUnit = 20f;
        [Tooltip("Pulls shorter than this (world units) are not a valid aim, so a tap does not fire.")]
        public float MinPullDistance = 0.2f;
        [Tooltip("Largest aim tilt from straight up, in degrees; longer pulls are clamped to it.")]
        public float MaxAimAngle = 75f;

        public UnityEvent OnShotFinished = new UnityEvent();
        public UnityEvent OnShotStarted = new UnityEvent();

        private Vector2 _direction;
        private bool _isPickingTarget;
        private bool _isAimValid;
        private float _pressX;

        private int _activeBallCount;
        private bool _allLaunchedThisShot;
        private bool _hasFirstReturnX;
        private float _firstReturnX;
        private Vector3 _initialLaunchPosition;

        private LaunchManager _launchManager;

        // Initialized explicitly (not in Start) because the launcher starts disabled until the
        // first RestartGame, and Unity doesn't run Start on a disabled component.
        public void InitializeLauncher(LaunchManager launchManager)
        {
            _launchManager = launchManager;
            if (Camera == null) Camera = Camera.main;
            if (LaunchPosition == null) LaunchPosition = transform;
            _launchManager.OnBallAdded.AddListener(HandleBallAdded);

            _initialLaunchPosition = LaunchPosition.position;
            HideAimLine();
            if (BallCountText != null) BallCountText.gameObject.SetActive(false);

            GameManager.Instance.BrickManager.OnGameOver.AddListener(HandleGameOver);

            enabled = false;
        }

        // Stops accepting input once the game is over -- ResetLauncher (called on restart)
        // re-enables this.
        private void HandleGameOver()
        {
            enabled = false;
        }

        private void HandleBallAdded(BallController ball)
        {
            ball.ReturnY = LaunchPosition.position.y;
            ball.OnReturned.AddListener(HandleBallReturned);
        }

        private void Update()
        {
            if (PointerInput.PressedThisFrame)
            {
                bool overUI = IsPointerOverUI();
                bool onStrip = IsOnStartStrip();
                bool isAiming = GameManager.Instance.StateMachine.CurrentState == GameState.Aiming;
                _isPickingTarget = !overUI && onStrip && isAiming;
                if (_isPickingTarget) _pressX = Camera.ScreenToWorldPoint(PointerInput.Position).x;
                _isAimValid = false;
            }

            if (_isPickingTarget && PointerInput.IsPressed)
            {
                // Slingshot: pulling left (negative pull) tilts the shot right (negative angle),
                // pulling right tilts it left. Angle is measured CCW from straight up.
                float pull = Camera.ScreenToWorldPoint(PointerInput.Position).x - _pressX;
                _isAimValid = Mathf.Abs(pull) >= MinPullDistance;

                // Too short a pull is not a valid aim: no line, and releasing does not fire.
                if (_isAimValid)
                {
                    float angle = Mathf.Clamp(pull * AimDegreesPerUnit, -MaxAimAngle, MaxAimAngle);
                    _direction = Quaternion.Euler(0f, 0f, angle) * Vector2.up;
                    UpdateAimLine();
                }
                else
                {
                    HideAimLine();
                }
            }

            if (PointerInput.ReleasedThisFrame && _isPickingTarget)
            {
                if (_isAimValid)
                {
                    Launch();
                }

                _isPickingTarget = false;
                HideAimLine();
            }
        }

        private static bool IsPointerOverUI()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        // The start strip: the bottom-most row, centred on the launcher's Y (below the breach line).
        private bool IsOnStartStrip()
        {
            Vector3 worldPos = Camera.ScreenToWorldPoint(PointerInput.Position);

            return Mathf.Abs(worldPos.x) <= StripHalfWidth
                && Mathf.Abs(worldPos.y - LaunchPosition.position.y) <= StripHalfHeight;
        }

        // Shows where the ball will actually hit -- not just a straight line to wherever the
        // finger is. Sweeps the same radius the real ball uses, otherwise the preview can show a
        // near-miss on a brick that the ball's actual width still clips.
        private static readonly RaycastHit2D[] _aimLineHitBuffer = new RaycastHit2D[8];

        private void UpdateAimLine()
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.useTriggers = true;
            filter.useLayerMask = false;

            float ballRadius = _launchManager.Balls.Count > 0 ? _launchManager.Balls[0].WorldRadius : 0f;

            int count = Physics2D.CircleCast(LaunchPosition.position, ballRadius, _direction, filter, _aimLineHitBuffer, AimLineMaxDistance);

            Vector3 endPointWorld = (Vector3)((Vector2)LaunchPosition.position + _direction * AimLineMaxDistance);
            float closestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                if (_aimLineHitBuffer[i].distance < closestDistance)
                {
                    closestDistance = _aimLineHitBuffer[i].distance;
                    endPointWorld = _aimLineHitBuffer[i].point;
                }
            }

            // AimLineRenderer is a child of LaunchPosition with useWorldSpace off, so point 0 is
            // local zero and the world-space hit point needs converting into that local space.
            AimLineRenderer.positionCount = 2;
            AimLineRenderer.SetPosition(0, Vector3.zero);
            AimLineRenderer.SetPosition(1, AimLineRenderer.transform.InverseTransformPoint(endPointWorld));

            AimEndMarker.enabled = true;
            AimEndMarker.transform.position = endPointWorld;
        }

        private void HideAimLine()
        {
            AimLineRenderer.positionCount = 0;
            AimEndMarker.enabled = false;
        }

        public void Launch()
        {
            GameManager.Instance.StateMachine.ChangeState(GameState.Shooting);
            OnShotStarted?.Invoke();
            if (BallCountText != null) BallCountText.gameObject.SetActive(true);
            GameManager.Instance.SoundManager.Play(SoundType.Shoot);
            StartCoroutine(LaunchCoroutine());
        }

        // Stops any balls still in flight and puts shot-tracking / the launch position back to how
        // they were before the first shot -- used when restarting the game.
        public void ResetLauncher()
        {
            enabled = true;

            StopAllCoroutines();

            StopAllBalls();

            _activeBallCount = 0;
            _allLaunchedThisShot = false;
            _hasFirstReturnX = false;
            _isPickingTarget = false;
            LaunchPosition.position = _initialLaunchPosition;
            HideAimLine();
            if (BallCountText != null) BallCountText.gameObject.SetActive(false);
        }

        // Every ball shoots from the same start position in the same direction, offset in time by
        // LaunchDelay. No leader/follower bookkeeping needed: each ball's bounce is a
        // deterministic function of (direction, geometry), so it retraces the same path on its own.
        private IEnumerator LaunchCoroutine()
        {
            _activeBallCount = 0;
            _allLaunchedThisShot = false;
            _hasFirstReturnX = false;

            PowerState powers = GameManager.Instance.Powers;
            // On shot: once per shot, whatever the ball count.
            GameManager.Instance.PowerEffects.ShotStarted(LaunchPosition.position, _direction);

            int totalBalls = _launchManager.Balls.Count;
            int groupSize = 1 + (totalBalls / GroupSizeStep);

            for (int i = 0; i < totalBalls; i++)
            {
                BallController ball = _launchManager.Balls[i];
                ball.Shoot(LaunchPosition.position, _direction);

                // Lancer: the first X balls pierce. Executor: the last X balls hit harder.
                bool lancer = i < powers.LancerBalls;
                bool executor = i >= totalBalls - powers.ExecutorBalls;
                PowerConfig config = powers.Config;
                ball.SetRole(false, lancer ? powers.LancerPierce : 0, executor ? powers.ExecutorBonus : 0,
                    executor ? config.ExecutorBallColor : lancer ? config.LancerBallColor : ball.NormalColor);
                _activeBallCount++;

                if (BallCountText != null) BallCountText.text = "x" + (totalBalls - i - 1);

                bool completedGroup = (i + 1) % groupSize == 0;
                yield return new WaitForSeconds(completedGroup ? LaunchDelay : GroupedLaunchDelay);
            }

            if (BallCountText != null) BallCountText.gameObject.SetActive(false);
            _allLaunchedThisShot = true;
            CheckShotFinished();
        }

        // Lets the player skip waiting for every ball to bounce back down. The next launch position
        // is normally the X of whichever ball touches bottom first, so it is approximated here
        // with whichever still-flying ball is currently lowest -- then everything is force-stopped
        // and the shot finishes immediately.
        public void SkipShot()
        {
            StopAllCoroutines();

            if (!_hasFirstReturnX)
            {
                BallController lowestBall = FindLowestActiveBall();
                if (lowestBall != null)
                {
                    _hasFirstReturnX = true;
                    _firstReturnX = lowestBall.transform.position.x;
                }
            }

            StopAllBalls();

            if (BallCountText != null) BallCountText.gameObject.SetActive(false);
            _activeBallCount = 0;
            _allLaunchedThisShot = true;
            CheckShotFinished();
        }

        // Skips the wave BEFORE any shot happens -- only valid while still picking a target (no
        // balls in flight). Fires the same "shot finished" trigger a completed shot would, without
        // touching the launch position.
        public void SkipWave()
        {
            if (_activeBallCount > 0) return;

            OnShotFinished?.Invoke();
        }

        private BallController FindLowestActiveBall()
        {
            BallController lowest = null;
            float lowestY = float.MaxValue;

            foreach (BallController ball in _launchManager.Balls)
            {
                if (!ball.gameObject.activeSelf) continue;

                if (ball.transform.position.y < lowestY)
                {
                    lowestY = ball.transform.position.y;
                    lowest = ball;
                }
            }

            return lowest;
        }

        // A temporary ball that flies, deals damage and disappears at the bottom. It keeps the
        // shot in progress until it returns, but never sets the next launch position.
        public void SpawnPhantom(Vector3 position, Vector2 direction)
        {
            if (GameManager.Instance.StateMachine.CurrentState != GameState.Shooting) return;

            BallController phantom = _launchManager.GetPhantom();
            if (phantom == null) return;

            phantom.Shoot(position, direction);
            // Phantom balls always pierce bricks (they still cannot trigger any on-hit power).
            phantom.SetRole(true, int.MaxValue, 0, GameManager.Instance.Config.PhantomBallColor);
            _activeBallCount++;
        }

        private void StopAllBalls()
        {
            foreach (BallController ball in _launchManager.Balls) ball.Stop();
            foreach (BallController phantom in _launchManager.Phantoms) phantom.Stop();
        }

        private void HandleBallReturned(BallController ball)
        {
            if (!ball.IsPhantom && !_hasFirstReturnX)
            {
                _hasFirstReturnX = true;
                _firstReturnX = ball.transform.position.x;
            }

            _activeBallCount--;
            CheckShotFinished();
        }

        private void CheckShotFinished()
        {
            if (_allLaunchedThisShot && _activeBallCount <= 0)
            {
                if (_hasFirstReturnX)
                {
                    Vector3 launchPos = LaunchPosition.position;
                    launchPos.x = _firstReturnX;
                    LaunchPosition.position = launchPos;
                }

                OnShotFinished?.Invoke();
            }
        }
    }
}
