using System.Collections.Generic;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>
    /// PLACEHOLDER feedback for the Story 002 skills (design/run-upgrades.md, "Skills"): Explode
    /// flashes, Row Blast bars and the Barrier line. Presentation only: it listens to
    /// RunUpgradeState events and never touches gameplay state. Created at runtime by
    /// GameManager.Awake on its own GameObject, so existing scenes need no rebuild. Flashes are
    /// pooled SpriteRenderers (no allocation per trigger after warm-up), all cleared on restart,
    /// game over, main menu and when the level-up draft opens. Values come from RunUpgradeConfig.
    /// </summary>
    public class UpgradeVfx : MonoBehaviour
    {
        private class Flash
        {
            public SpriteRenderer Renderer;
            public float Remaining;
            public float Duration;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Color Color;
        }

        private RunUpgradeState _upgrades;
        private RunUpgradeConfig _config;
        private BrickManager _bricks;
        private GameStateMachine _stateMachine;

        private readonly List<Flash> _flashes = new List<Flash>();
        private int _activeFlashes;
        // One line per ready Barrier / Fortress charge (pooled, never destroyed until this object is).
        private readonly List<SpriteRenderer> _barrierLines = new List<SpriteRenderer>();
        private Material _material;

        // Set when neither sprite shader is found; visuals are then skipped for this lifetime.
        private bool _shaderMissing;

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.RunUpgrades == null) return;

            _upgrades = gm.RunUpgrades;
            _config = _upgrades.Config;
            _bricks = gm.BrickManager;
            _stateMachine = gm.StateMachine;

            _upgrades.OnExploded.AddListener(HandleExploded);
            _upgrades.OnExplodeHit.AddListener(HandleExplodeHit);
            _upgrades.OnRowBlasted.AddListener(HandleRowBlasted);
            _upgrades.OnBarrierChanged.AddListener(HandleBarrierChanged);
            _upgrades.OnBarrierAbsorbed.AddListener(HandleBarrierAbsorbed);
            _upgrades.OnRunReset.AddListener(ClearFlashes);
            _upgrades.OnBossRegenerated.AddListener(HandleBossRegenerated);
            _upgrades.OnChestOpened.AddListener(HandleChestOpened);
            _upgrades.OnEvolved.AddListener(HandleEvolved);
            _upgrades.OnBossSaved.AddListener(HandleBossSaved);
            _stateMachine.OnStateChanged.AddListener(HandleStateChanged);

            HandleBarrierChanged(_upgrades.BarrierCharged);
        }

        private void OnDestroy()
        {
            if (_upgrades != null)
            {
                _upgrades.OnExploded.RemoveListener(HandleExploded);
                _upgrades.OnExplodeHit.RemoveListener(HandleExplodeHit);
                _upgrades.OnRowBlasted.RemoveListener(HandleRowBlasted);
                _upgrades.OnBarrierChanged.RemoveListener(HandleBarrierChanged);
                _upgrades.OnBarrierAbsorbed.RemoveListener(HandleBarrierAbsorbed);
                _upgrades.OnRunReset.RemoveListener(ClearFlashes);
                _upgrades.OnBossRegenerated.RemoveListener(HandleBossRegenerated);
                _upgrades.OnChestOpened.RemoveListener(HandleChestOpened);
                _upgrades.OnEvolved.RemoveListener(HandleEvolved);
                _upgrades.OnBossSaved.RemoveListener(HandleBossSaved);
            }

            if (_stateMachine != null) _stateMachine.OnStateChanged.RemoveListener(HandleStateChanged);

            // Renderers are children and go with this object; the runtime material does not.
            if (_material != null) Destroy(_material);
        }

        private void Update()
        {
            if (_activeFlashes == 0) return;

            foreach (Flash flash in _flashes)
            {
                if (flash.Remaining <= 0f) continue;

                flash.Remaining -= Time.deltaTime;
                if (flash.Remaining <= 0f)
                {
                    flash.Renderer.enabled = false;
                    _activeFlashes--;
                    continue;
                }

                float left = flash.Remaining / flash.Duration;
                flash.Renderer.transform.localScale = Vector3.Lerp(flash.EndScale, flash.StartScale, left);
                Color c = flash.Color;
                c.a *= left;
                flash.Renderer.color = c;
            }
        }

        private void HandleExploded(Vector3 position)
        {
            Vector2 cell = _bricks.CellSize;
            ShowFlash(position, cell * _config.ExplodeFlashStartScale, cell * _config.ExplodeFlashEndScale,
                _config.ExplodeFlashColor, _config.ExplodeFlashDuration);
        }

        private void HandleExplodeHit(Vector3 position)
        {
            Vector2 size = _bricks.CellSize * _config.ExplodeHitFlashScale;
            ShowFlash(position, size, size, _config.ExplodeHitFlashColor, _config.ExplodeHitFlashDuration);
        }

        private void HandleRowBlasted(int row)
        {
            Vector3 center = RowCenter(row);
            Vector2 size = new Vector2(GridWidth(), _bricks.CellSize.y * _config.RowBlastBarHeight);
            ShowFlash(center, size, size, _config.RowBlastBarColor, _config.RowBlastBarDuration);
        }

        // One line per ready charge: a Barrier shows one thin blue line; a Fortress shows a thicker
        // gold line per charge, stacked downward from the breach line. Reads the charge count from
        // the state, so the bool is only the trigger.
        private void HandleBarrierChanged(bool charged)
        {
            int charges = _upgrades.BarrierCharges;
            bool fortress = _upgrades.GetLevel(_config.Fortress) > 0;

            for (int i = 0; i < _barrierLines.Count; i++)
            {
                if (i >= charges) _barrierLines[i].enabled = false;
            }

            if (charges <= 0 || !EnsureMaterial()) return;

            float thickness = fortress ? _config.FortressLineThickness : _config.BarrierLineThickness;
            Color color = fortress ? _config.FortressLineColor : _config.BarrierLineColor;

            while (_barrierLines.Count < charges) _barrierLines.Add(CreateRenderer("BarrierLine"));

            for (int i = 0; i < charges; i++)
            {
                SpriteRenderer line = _barrierLines[i];
                Vector3 position = BreachLineCenter();
                position.y -= i * _bricks.CellSize.y * _config.FortressLineSpacing;
                line.transform.position = position;
                line.transform.localScale = new Vector3(GridWidth(), _bricks.CellSize.y * thickness, 1f);
                line.color = color;
                line.sortingOrder = _config.UpgradeVfxSortingOrder;
                line.enabled = true;
            }
        }

        // Placeholder evolution reveal (real UI is Story 006): a bright flash over the whole grid.
        private void HandleEvolved(UpgradeDefinition from, UpgradeDefinition to)
        {
            float width = GridWidth();
            float height = (_bricks.SpawnRow - _bricks.BottomRow + 1) * _bricks.CellSize.y;
            Vector3 center = (RowCenter(_bricks.BottomRow) + RowCenter(_bricks.SpawnRow)) * 0.5f;
            ShowFlash(center, new Vector2(width, height), new Vector2(width, height), _config.EvolveFlashColor, _config.EvolveFlashDuration);
        }

        // Fortress boss save: a big pulse where the boss landed plus a thick burst on the breach line.
        private void HandleBossSaved(Vector3 position)
        {
            Vector2 cell = _bricks.CellSize;
            ShowFlash(position, cell * _config.FortressSaveFlashStartScale, cell * _config.FortressSaveFlashEndScale,
                _config.FortressSaveFlashColor, _config.FortressSaveFlashDuration);

            Vector2 size = new Vector2(GridWidth(), cell.y * _config.BarrierFlashThickness);
            ShowFlash(BreachLineCenter(), size, size, _config.FortressSaveFlashColor, _config.FortressSaveFlashDuration);
        }

        private void HandleBarrierAbsorbed()
        {
            // The line itself is already hidden (OnBarrierChanged(false) comes first); a thicker
            // pooled flash in its place fades out to read as the barrier breaking.
            Vector2 size = new Vector2(GridWidth(), _bricks.CellSize.y * _config.BarrierFlashThickness);
            ShowFlash(BreachLineCenter(), size, size, _config.BarrierFlashColor, _config.BarrierFlashDuration);
        }

        // Story 003 placeholders: green flash over a healing boss, gold burst where the chest opens.
        private void HandleBossRegenerated(Vector3 position, int healed)
        {
            Vector2 size = _bricks.CellSize * _config.BossScale * _config.BossOutlineScale;
            ShowFlash(position, size, size, _config.BossHealFlashColor, _config.BossHealFlashDuration);
        }

        private void HandleChestOpened(Vector3 position, int coins)
        {
            Vector2 cell = _bricks.CellSize;
            ShowFlash(position, cell * _config.ChestFlashStartScale, cell * _config.ChestFlashEndScale,
                _config.ChestFlashColor, _config.ChestFlashDuration);
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.LevelUp || state == GameState.GameOver || state == GameState.MainMenu) ClearFlashes();

            // The Barrier line is a status, so it stays up during the draft, but not on the menus.
            if (state == GameState.GameOver || state == GameState.MainMenu)
            {
                foreach (SpriteRenderer line in _barrierLines) line.enabled = false;
            }
        }

        /// <summary>Hides every running flash at once.</summary>
        private void ClearFlashes()
        {
            foreach (Flash flash in _flashes)
            {
                flash.Remaining = 0f;
                flash.Renderer.enabled = false;
            }

            _activeFlashes = 0;
        }

        // Shows a pooled square that scales from startSize to endSize (world units) and fades
        // its alpha to 0 over duration, reusing a finished one when it can.
        private void ShowFlash(Vector3 position, Vector2 startSize, Vector2 endSize, Color color, float duration)
        {
            if (duration <= 0f || !EnsureMaterial()) return;

            Flash flash = null;
            foreach (Flash candidate in _flashes)
            {
                if (candidate.Remaining <= 0f)
                {
                    flash = candidate;
                    break;
                }
            }

            if (flash == null)
            {
                flash = new Flash { Renderer = CreateRenderer("UpgradeFlash") };
                _flashes.Add(flash);
            }

            position.z = 0f;
            flash.StartScale = new Vector3(startSize.x, startSize.y, 1f);
            flash.EndScale = new Vector3(endSize.x, endSize.y, 1f);
            flash.Color = color;
            flash.Duration = duration;
            flash.Remaining = duration;

            flash.Renderer.transform.position = position;
            flash.Renderer.transform.localScale = flash.StartScale;
            flash.Renderer.color = color;
            flash.Renderer.sortingOrder = _config.UpgradeVfxSortingOrder;
            flash.Renderer.enabled = true;
            _activeFlashes++;
        }

        private SpriteRenderer CreateRenderer(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);

            SpriteRenderer spriteRenderer = go.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = WorldFactory.Square;
            spriteRenderer.sharedMaterial = _material;
            spriteRenderer.enabled = false;
            return spriteRenderer;
        }

        /// <summary>
        /// Creates the flash material on first use. Returns false, warning once, when neither sprite
        /// shader exists (same choice as ChainLightningHitEffect and WorldFactory).
        /// </summary>
        private bool EnsureMaterial()
        {
            if (_material != null) return true;
            if (_shaderMissing) return false;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");

            if (shader == null)
            {
                _shaderMissing = true;
                Debug.LogWarning("[UpgradeVfx] No sprite shader found (Sprites/Default or URP Sprite-Unlit-Default); upgrade flashes are disabled. Damage is unaffected.", this);
                return false;
            }

            _material = new Material(shader);
            return true;
        }

        // ---- Grid geometry, from BrickManager's own grid settings ----

        private float GridWidth()
        {
            Vector2Int columns = _bricks.SpawnColumnRange;
            return (columns.y - columns.x + 1) * _bricks.CellSize.x;
        }

        // Centre of the playable columns, at the given row's height.
        private Vector3 RowCenter(int row)
        {
            Vector2Int columns = _bricks.SpawnColumnRange;
            Vector3 left = _bricks.GridToWorld(new Vector2Int(columns.x, row));
            Vector3 right = _bricks.GridToWorld(new Vector2Int(columns.y, row));
            return (left + right) * 0.5f;
        }

        // The breach line is the bottom edge of the bottom row (where the danger line sits).
        private Vector3 BreachLineCenter()
        {
            Vector3 center = RowCenter(_bricks.BottomRow);
            center.y -= _bricks.CellSize.y * 0.5f;
            return center;
        }
    }
}
