using System.Collections;
using UnityEngine;

namespace BrickbreakerBase
{
    // A balloon holding a ball (design: "Balloon Balls"). A ball touching it pops it and the player
    // gains one ball for good. It drifts down with the bricks and is harmless if it reaches the bottom.
    // Built at runtime from the Circle sprite, so no prefab is needed.
    public class Balloon : MonoBehaviour
    {
        public Vector2Int GridPosition { get; private set; }
        public bool IsPopped { get; private set; }

        private Coroutine _move;

        public static Balloon Create(Transform parent, Vector3 position, Vector2Int gridPosition, PowerConfig config)
        {
            GameObject go = new GameObject("Balloon");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * config.BalloonScale;

            SpriteRenderer sprite = go.AddComponent<SpriteRenderer>();
            sprite.sprite = WorldFactory.Circle;
            sprite.color = config.BalloonColor;
            sprite.sortingOrder = 2;

            // The ball inside.
            GameObject inner = new GameObject("BalloonBall");
            inner.transform.SetParent(go.transform, false);
            inner.transform.localScale = Vector3.one * 0.4f;
            SpriteRenderer innerSprite = inner.AddComponent<SpriteRenderer>();
            innerSprite.sprite = WorldFactory.Circle;
            innerSprite.color = Color.white;
            innerSprite.sortingOrder = 3;

            CircleCollider2D collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.5f;
            collider.isTrigger = true;

            Balloon balloon = go.AddComponent<Balloon>();
            balloon.GridPosition = gridPosition;
            return balloon;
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

        // Returns true when this call popped it (and so granted the ball).
        public bool Pop()
        {
            if (IsPopped) return false;
            IsPopped = true;
            GetComponent<Collider2D>().enabled = false;
            GameManager.Instance.LaunchManager.AddBall();
            GameManager.Instance.BrickManager.RemoveBalloon(this);
            Destroy(gameObject);
            return true;
        }
    }
}
