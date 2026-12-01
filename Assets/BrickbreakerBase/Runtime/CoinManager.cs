using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    // Coins are spawned (visual only, no value yet) when a brick is destroyed, and only actually
    // collected -- animated to GameManager.CollectPoint, then their value added -- once
    // CollectAllCoins() is called, which BrickManager does after a full shot finishes.
    public class CoinManager : MonoBehaviour
    {
        public int SilverCoinValue = 15;
        public int GoldCoinValue = 100;
        public float CoinMoveSpeed = 10f;

        public CoinPickup SilverCoinPrefab;
        public CoinPickup GoldCoinPrefab;

        private readonly List<CoinPickup> _activeCoins = new List<CoinPickup>();

        public void SpawnCoin(Vector3 position, bool isGold)
        {
            CoinPickup coin = Instantiate(isGold ? GoldCoinPrefab : SilverCoinPrefab);
            coin.transform.position = position;
            coin.Initialize(isGold ? GoldCoinValue : SilverCoinValue);

            _activeCoins.Add(coin);
        }

        // Moves every coin spawned since the last collection toward CollectPoint. Each coin is
        // destroyed the moment IT individually arrives, since coins spawned from different brick
        // positions naturally arrive at different times. Callers should yield on this -- it takes
        // real time (the movement), not just one frame.
        public IEnumerator CollectAllCoins()
        {
            if (_activeCoins.Count == 0) yield break;

            Transform target = GameManager.Instance.CollectPoint;
            List<CoinPickup> stillMoving = new List<CoinPickup>(_activeCoins);
            _activeCoins.Clear();

            int totalValue = 0;

            while (stillMoving.Count > 0)
            {
                for (int i = stillMoving.Count - 1; i >= 0; i--)
                {
                    CoinPickup coin = stillMoving[i];
                    if (coin == null)
                    {
                        stillMoving.RemoveAt(i);
                        continue;
                    }

                    coin.transform.position = Vector3.MoveTowards(coin.transform.position, target.position, CoinMoveSpeed * Time.deltaTime);

                    if (Vector3.Distance(coin.transform.position, target.position) <= 0.01f)
                    {
                        totalValue += coin.Value;
                        GameManager.Instance.SoundManager.Play(SoundType.CollectCoin);
                        Destroy(coin.gameObject);
                        stillMoving.RemoveAt(i);
                    }
                }

                yield return null;
            }

            GameManager.Instance.AddCoin(totalValue);
        }

        // Destroys any coins spawned but not yet collected -- without this, coins still mid-flight
        // at restart would linger and get wrongly counted on the next collection.
        public void ResetCoins()
        {
            foreach (CoinPickup coin in _activeCoins)
            {
                if (coin != null) Destroy(coin.gameObject);
            }
            _activeCoins.Clear();
        }
    }
}
