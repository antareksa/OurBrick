using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BrickbreakerBase
{
    // One pip per max-HP point, each shown filled or empty depending on current HP. Pips are
    // created (or removed) to match GetMaxHp() on every refresh, so changing MaxHp mid-session
    // just works.
    public class HealthHUD : BaseHUD
    {
        public Transform PipContainer;
        // One instance per max-HP point. Falls back to a plain square if left empty.
        public Image PipPrefab;
        public Vector2 PipSize = new Vector2(40f, 40f);
        public Color FilledColor = new Color(0.9f, 0.25f, 0.3f, 1f);
        public Color EmptyColor = new Color(0.25f, 0.25f, 0.3f, 0.6f);

        private readonly List<Image> _pips = new List<Image>();

        // Vitality feedback (Story 002, placeholder): pips added by max-HP growth mid-run pop in
        // and flash green. Values from RunUpgradeConfig. _popFrom = first new pip index.
        private int _popFrom;
        private float _popRemaining;
        private int _currentHp;

        protected override void Start()
        {
            base.Start();

            GameManager.Instance.OnHpChanged.AddListener(RefreshPips);

            RefreshPips(GameManager.Instance.GetHp());
        }

        private void RefreshPips(int currentHp)
        {
            int maxHp = GameManager.Instance.GetMaxHp();
            int pipsBefore = _pips.Count;
            _currentHp = currentHp;

            while (_pips.Count < maxHp)
            {
                Image pip = PipPrefab != null
                    ? Instantiate(PipPrefab, PipContainer)
                    : UIFactory.CreateImage(PipContainer, "Pip", FilledColor);
                pip.rectTransform.sizeDelta = PipSize;
                _pips.Add(pip);
            }

            while (_pips.Count > maxHp)
            {
                Image last = _pips[_pips.Count - 1];
                _pips.RemoveAt(_pips.Count - 1);
                Destroy(last.gameObject);
            }

            for (int i = 0; i < _pips.Count; i++)
            {
                _pips[i].color = i < currentHp ? FilledColor : EmptyColor;
            }

            // Growth after the first build is Vitality: pop the new pips. The first build (and
            // a restart, which only shrinks) does not animate.
            if (pipsBefore > 0 && _pips.Count > pipsBefore)
            {
                EndPop();
                _popFrom = pipsBefore;
                _popRemaining = GameManager.Instance.UpgradeConfig.VitalityPipPopDuration;
            }
            else if (_pips.Count < pipsBefore)
            {
                EndPop();
            }
        }

        private void Update()
        {
            if (_popRemaining <= 0f) return;

            RunUpgradeConfig config = GameManager.Instance.UpgradeConfig;
            _popRemaining -= Time.deltaTime;
            if (_popRemaining <= 0f)
            {
                EndPop();
                return;
            }

            float t = _popRemaining / config.VitalityPipPopDuration;
            for (int i = _popFrom; i < _pips.Count; i++)
            {
                _pips[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, config.VitalityPipPopScale, t);
                _pips[i].color = Color.Lerp(i < _currentHp ? FilledColor : EmptyColor, config.VitalityPipFlashColor, t);
            }
        }

        // Settles any popping pips at normal scale and colour.
        private void EndPop()
        {
            _popRemaining = 0f;
            for (int i = _popFrom; i < _pips.Count; i++)
            {
                _pips[i].rectTransform.localScale = Vector3.one;
                _pips[i].color = i < _currentHp ? FilledColor : EmptyColor;
            }
        }
    }
}
