using System.Collections;
using UnityEngine;

namespace BrickbreakerBase
{
    public enum BalloonKind { Ball, Health, Chest }

    // A balloon a ball can pop. A Ball balloon gives one ball for good; a Health balloon heals when
    // the wave ends. Balloons drift down with the bricks and are harmless if they reach the bottom.
    // Built at runtime from the Circle and Square sprites, so no prefab is needed.
    public class Balloon : MonoBehaviour
    {
        public BalloonKind Kind { get; private set; }
        public Vector2Int GridPosition { get; private set; }
        public bool IsPopped { get; private set; }

        private Coroutine _move;

        public static Balloon Create(BalloonKind kind, Transform parent, Vector3 position, Vector2Int gridPosition, PowerConfig config)
        {
            GameObject go = new GameObject(kind + "Balloon");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * config.BalloonScale;

            SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = kind == BalloonKind.Chest ? WorldFactory.Square : WorldFactory.Circle;
            sprite.color = kind == BalloonKind.Health ? config.HealthBalloonColor
                : kind == BalloonKind.Chest ? config.BossChestColor : config.BalloonColor;
            sprite.sortingOrder = 2;
            if (kind == BalloonKind.Chest) go.transform.localScale = Vector3.one * config.BossChestScale;

            // What is inside: a ball, or a plus sign for health.
            if (kind == BalloonKind.Chest)
            {
                // A lid band and a lock.
                AddInner(go.transform, WorldFactory.Square, new Vector3(1f, 0.12f, 1f), new Color(0.35f, 0.22f, 0f, 1f));
                AddInner(go.transform, WorldFactory.Square, new Vector3(0.18f, 0.28f, 1f), new Color(0.35f, 0.22f, 0f, 1f));
            }
            else if (kind == BalloonKind.Health)
            {
                AddInner(go.transform, WorldFactory.Square, new Vector3(0.6f, 0.2f, 1f));
                AddInner(go.transform, WorldFactory.Square, new Vector3(0.2f, 0.6f, 1f));
            }
            else
            {
                AddInner(go.transform, WorldFactory.Circle, Vector3.one * 0.4f);
            }

            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            collider.isTrigger = true;

            Balloon balloon = go.AddComponent<Balloon>();
            balloon.Kind = kind;
            balloon.GridPosition = gridPosition;
            return balloon;
        }

        private static void AddInner(Transform parent, Sprite shape, Vector3 scale, Color? color = null)
        {
            GameObject inner = new GameObject("BalloonContent");
            inner.transform.SetParent(parent, false);
            inner.transform.localScale = scale;
            SpriteRenderer sprite = inner.AddComponent<SpriteRenderer>();
            sprite.sprite = shape;
            sprite.color = color ?? Color.white;
            sprite.sortingOrder = 3;
        }

        public void SetGridPosition(Vector2Int gridPosition) => GridPosition = gridPosition;

        public void MoveTo(Vector3 target, float duration)
        {
            if (_move != null) StopCoroutine(_move);
            _move = StartCoroutine(MoveRoutine(target, duration));
        }

        private IEnumerator MoveRoutine(Vector3 target, float duration)
        {
            Vector3 start = transform.position;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, target, t / duration);
                yield return null;
            }
            transform.position = target;
        }

        // Returns true when this call popped it (and so granted what it holds).
        public bool Pop()
        {
            if (IsPopped) return false;
            IsPopped = true;
            GetComponent<Collider2D>().enabled = false;
            GameManager gm = GameManager.Instance;
            if (Kind == BalloonKind.Health) gm.BrickManager.AddPendingHeal(gm.Config.HealthBalloonHeal);
            else if (Kind == BalloonKind.Chest) gm.BrickManager.OpenBossChest(transform.position);
            else gm.LaunchManager.AddBall();
            gm.BrickManager.RemoveBalloon(this);
            Destroy(gameObject);
            return true;
        }
    }
}
