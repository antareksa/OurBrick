using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// Chain Lightning skill (design/run-upgrades.md, "Skills"): a ball hit arcs to the nearest
    /// bricks for partial damage. Added to every ball by LaunchManager.AddBall, and reads the
    /// owned level on each hit, so a skill picked mid-run applies to all balls, including ones
    /// bought later. Does nothing while the skill is not owned. Area (passive) adds jumps and reach.
    /// </summary>
    public class ChainLightningHitEffect : BaseBallHitEffect
    {
        // The ball's normal hit; its AttackDamage is the base the arc percentage applies to, read
        // on every hit so later damage changes carry through.
        private BasicBallHitEffect _basicHit;

        // Reused per hit to avoid allocating on every ball contact.
        private readonly List<BrickController> _candidates = new List<BrickController>();
        private readonly HashSet<BrickController> _visited = new HashSet<BrickController>();

        // Pooled arc lines (children of the ball, so they are destroyed with it). A line is free when
        // its remaining time is <= 0.
        private readonly List<LineRenderer> _lines = new List<LineRenderer>();
        private readonly List<float> _remaining = new List<float>();
        private Material _lineMaterial;
        private float _fadeDuration = 0.25f;
        private Color _lineColor = Color.white;
        private int _activeLines;

        // Set when neither sprite shader is found; arcs are then skipped for this effect's lifetime.
        private bool _shaderMissing;

        private void Awake()
        {
            _basicHit = GetComponent<BasicBallHitEffect>();
        }

        private void OnDisable()
        {
            // BallController.Stop() deactivates the ball, which pauses Update. Clear every arc so none
            // reappear at their old positions on the next shot.
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i] != null) _lines[i].enabled = false;
                _remaining[i] = 0f;
            }

            _activeLines = 0;
        }

        private void OnDestroy()
        {
            // Line objects are children and go with the ball; the runtime material does not.
            if (_lineMaterial != null) Destroy(_lineMaterial);
        }

        private void Update()
        {
            if (_activeLines == 0) return;

            for (int i = 0; i < _lines.Count; i++)
            {
                if (_remaining[i] <= 0f) continue;

                _remaining[i] -= Time.deltaTime;
                if (_remaining[i] <= 0f)
                {
                    _lines[i].enabled = false;
                    _activeLines--;
                    continue;
                }

                Color c = _lineColor;
                c.a *= _remaining[i] / _fadeDuration;
                _lines[i].startColor = c;
                _lines[i].endColor = c;
            }
        }

        /// <summary>Shows a pooled line from one point to another, reusing a finished line when one exists.</summary>
        private void ShowArc(Vector3 from, Vector3 to, RunUpgradeConfig config)
        {
            if (!EnsureLineMaterial()) return;

            _fadeDuration = Mathf.Max(0.01f, config.LightningLineDuration);
            _lineColor = config.LightningLineColor;

            int index = -1;
            for (int i = 0; i < _remaining.Count; i++)
            {
                if (_remaining[i] <= 0f)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                index = _lines.Count;
                _lines.Add(CreateLine());
                _remaining.Add(0f);
            }

            LineRenderer line = _lines[index];
            from.z = 0f;
            to.z = 0f;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = config.LightningLineWidth;
            line.endWidth = config.LightningLineWidth;
            line.sortingOrder = config.LightningLineSortingOrder;
            line.startColor = _lineColor;
            line.endColor = _lineColor;
            line.enabled = true;

            _remaining[index] = _fadeDuration;
            _activeLines++;
        }

        /// <summary>
        /// Creates the arc material on first use. Returns false, warning once, when neither sprite
        /// shader exists; no Material is constructed in that case.
        /// </summary>
        private bool EnsureLineMaterial()
        {
            if (_lineMaterial != null) return true;
            if (_shaderMissing) return false;

            // Same shader choice as WorldFactory.CreateSpriteMaterial.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            if (shader == null)
            {
                _shaderMissing = true;
                Debug.LogWarning("[ChainLightning] No sprite shader found (Sprites/Default or URP Sprite-Unlit-Default); arc lines are disabled. Damage is unaffected.", this);
                return false;
            }

            _lineMaterial = new Material(shader);
            return true;
        }

        private LineRenderer CreateLine()
        {
            GameObject go = new GameObject("ChainLightningArc");
            go.transform.SetParent(transform, false);

            LineRenderer line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = _lineMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.numCapVertices = 2;
            line.alignment = LineAlignment.View;
            line.enabled = false;
            return line;
        }

        protected override void ResolveHit(BrickController brickController)
        {
            if (brickController == null) return;

            // GameManager disables itself (leaving RunUpgrades null) when a reference is missing.
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            RunUpgradeState upgrades = gm.RunUpgrades;
            RunUpgradeConfig config = upgrades.Config;

            int level = upgrades.GetLevel(config.ChainLightning);
            if (level == 0) return;

            UpgradeLevelValues chain = config.ChainLightning.GetValues(level);
            UpgradeLevelValues area = config.Area != null
                ? config.Area.GetValues(upgrades.GetLevel(config.Area))
                : default;

            int jumps = chain.Jumps + area.Jumps;
            float radius = chain.Radius + area.Radius;
            int baseDamage = _basicHit != null ? _basicHit.AttackDamage : AttackDamage;
            int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * chain.DamagePercent));

            // One snapshot per chain; visited stops an arc from bouncing back to a brick it already hit.
            gm.BrickManager.GetAllBricks(_candidates);
            _visited.Clear();
            _visited.Add(brickController);
            Vector3 origin = brickController.transform.position;
            int landed = 0;

            for (int jump = 0; jump < jumps; jump++)
            {
                BrickController next = null;
                float bestSqr = radius * radius;

                foreach (BrickController candidate in _candidates)
                {
                    if (candidate == null || candidate.IsDead || _visited.Contains(candidate)) continue;

                    float sqr = (candidate.transform.position - origin).sqrMagnitude;
                    if (sqr > bestSqr) continue;

                    bestSqr = sqr;
                    next = candidate;
                }

                if (next == null) break;

                _visited.Add(next);
                // Position read before damage, in case the hit destroys the brick. Damage is applied
                // before the visual so a visuals failure can never skip it.
                Vector3 target = next.transform.position;
                next.DamageBrick(damage);
                landed++;
                ShowArc(origin, target, config);
                origin = target;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Editor and development builds only: never logs or allocates in a release build.
            if (config.LogChainLightning)
            {
                int areaLevel = config.Area != null ? upgrades.GetLevel(config.Area) : 0;
                Debug.Log("[ChainLightning] lvl " + level + " (+Area lvl " + areaLevel + "): jumps " +
                    jumps + " (" + chain.Jumps + "+" + area.Jumps + "), radius " +
                    radius.ToString("0.##") + " (" + chain.Radius.ToString("0.##") + "+" +
                    area.Radius.ToString("0.##") + "), arcs landed " + landed);
            }
#endif
        }
    }
}
