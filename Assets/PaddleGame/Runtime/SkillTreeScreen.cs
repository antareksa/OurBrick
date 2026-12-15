using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PaddleGame
{
    /// <summary>
    /// The skill tree screen. Nodes and lines are made in code from <see cref="SkillTree.Nodes"/>.
    /// Drag to pan, mouse wheel or two fingers to zoom, tap a node to see it, BUY to take it.
    /// </summary>
    public class SkillTreeScreen : MonoBehaviour, IDragHandler, IScrollHandler
    {
        public RectTransform Viewport;
        public RectTransform World;
        public TMP_FontAsset Font;
        public TMP_Text DetailTitle;
        public TMP_Text DetailText;
        public TMP_Text PointsText;
        public TMP_Text BuyText;
        public TMP_Text NamesText;
        public Button Buy;
        public Button Reset;
        public Button Back;
        public Button Names;
        /// <summary>Called when BACK is pressed.</summary>
        public Action OnClose;

        private const float SpacingX = 190f;
        private const float SpacingY = 150f;
        private const float MinZoom = 0.3f;
        private const float MaxZoom = 1.6f;

        private static readonly Color Gold = new Color32(255, 212, 41, 255);
        private static readonly Color Dark = new Color32(18, 21, 27, 255);
        private static readonly Color Dim = new Color32(78, 84, 96, 255);

        private class NodeView
        {
            public TreeNode Node;
            public RectTransform Rect;
            public Image Disc;
            public Image Ring;
            public Image Glow;
            public TMP_Text Inside;
            public TMP_Text Label;
            public float Size;
        }

        private class LineView
        {
            public TreeNode From, To;
            public Image Image;
        }

        private static Sprite _disc, _ring, _glow;

        private readonly List<NodeView> _views = new List<NodeView>();
        private readonly List<LineView> _lines = new List<LineView>();
        private bool _built;
        private bool _showNames = true;
        private string _selected;
        private float _zoom = 0.5f;
        private float _pinchDistance;
        private bool _pinching;

        private RectTransform LinesRoot;
        private RectTransform NodesRoot;

        public bool Pinching => _pinching;

        // ---- Opening ----

        public void Open(string focusId)
        {
            if (!_built) Build();
            _selected = focusId;
            Refresh();
            TreeNode focus = focusId != null ? SkillTree.Get(focusId) : null;
            _zoom = 0.5f;
            World.localScale = Vector3.one * _zoom;
            if (focus != null) CenterOn(Position(focus), 0f);
            else CenterOn(Position(SkillTree.Get(SkillTree.OriginId)), -Viewport.rect.width * 0.4f);
        }

        private static Vector2 Position(TreeNode node) => new Vector2(node.Position.x * SpacingX, node.Position.y * SpacingY);

        private void CenterOn(Vector2 treePoint, float shiftX)
        {
            World.anchoredPosition = -treePoint * _zoom + new Vector2(shiftX, 0f);
            ClampPan();
        }

        // ---- Building ----

        private void Build()
        {
            _built = true;
            if (_disc == null) MakeSprites();

            LinesRoot = NewRect("Lines", World);
            NodesRoot = NewRect("Nodes", World);
            LinesRoot.anchorMin = LinesRoot.anchorMax = NodesRoot.anchorMin = NodesRoot.anchorMax = new Vector2(0.5f, 0.5f);

            foreach (TreeNode node in SkillTree.Nodes)
            {
                foreach (string parentId in node.Parents)
                {
                    LineView line = new LineView { From = SkillTree.Get(parentId), To = node };
                    line.Image = NewImage("Line", LinesRoot, null, Dim);
                    line.Image.raycastTarget = false;
                    PlaceLine(line);
                    _lines.Add(line);
                }
            }
            foreach (TreeNode node in SkillTree.Nodes) _views.Add(MakeNode(node));

            Buy.onClick.AddListener(BuySelected);
            Reset.onClick.AddListener(() => { SkillTree.Reset(); Refresh(); });
            Back.onClick.AddListener(() => OnClose?.Invoke());
            Names.onClick.AddListener(() => { _showNames = !_showNames; Refresh(); });
        }

        private static float SizeOf(NodeKind kind)
        {
            switch (kind)
            {
                case NodeKind.Origin: return 130f;
                case NodeKind.Deck: return 150f;
                case NodeKind.Capstone: return 118f;
                case NodeKind.Notable: return 96f;
                default: return 76f;
            }
        }

        private NodeView MakeNode(TreeNode node)
        {
            NodeView view = new NodeView { Node = node, Size = SizeOf(node.Kind) };
            RectTransform rect = NewRect(node.Id, NodesRoot);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * view.Size;
            rect.anchoredPosition = Position(node);
            view.Rect = rect;

            view.Glow = NewImage("Glow", rect, _glow, Gold);
            view.Glow.rectTransform.sizeDelta = Vector2.one * view.Size * 1.9f;
            view.Glow.raycastTarget = false;

            view.Disc = rect.gameObject.AddComponent<Image>();
            view.Disc.sprite = _disc;
            view.Disc.color = Dark;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = view.Disc;
            button.transition = Selectable.Transition.None;
            string id = node.Id;
            button.onClick.AddListener(() => { _selected = id; Refresh(); });

            view.Ring = NewImage("Ring", rect, _ring, Dim);
            view.Ring.rectTransform.sizeDelta = Vector2.one * view.Size;
            view.Ring.raycastTarget = false;

            bool big = node.Kind == NodeKind.Deck || node.Kind == NodeKind.Origin;
            view.Inside = NewText("Inside", rect, big ? node.Name : node.Short, node.Kind == NodeKind.Deck ? 24f : big ? 22f : 22f, Color.white, TextAlignmentOptions.Center);
            UIStretch(view.Inside.rectTransform, 4f);
            view.Inside.textWrappingMode = TextWrappingModes.NoWrap;
            view.Inside.raycastTarget = false;
            if (node.Kind == NodeKind.Origin) view.Inside.text = "START";

            view.Label = NewText("Name", rect, node.Name, 22f, Color.white, TextAlignmentOptions.Top);
            view.Label.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            view.Label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            view.Label.rectTransform.pivot = new Vector2(0.5f, 1f);
            view.Label.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            view.Label.rectTransform.sizeDelta = new Vector2(230f, 34f);
            view.Label.textWrappingMode = TextWrappingModes.NoWrap;
            view.Label.raycastTarget = false;
            view.Label.gameObject.SetActive(node.Kind != NodeKind.Origin && node.Kind != NodeKind.Deck);
            return view;
        }

        private void PlaceLine(LineView line)
        {
            Vector2 a = Position(line.From);
            Vector2 b = Position(line.To);
            RectTransform rect = line.Image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = a;
            rect.sizeDelta = new Vector2((b - a).magnitude, 6f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        }

        // ---- State ----

        private void Refresh()
        {
            foreach (NodeView view in _views)
            {
                TreeNode node = view.Node;
                bool owned = SkillTree.IsOwned(node.Id);
                string blocked = SkillTree.BlockedReason(node);
                bool available = !owned && blocked == null;
                bool taken = !owned && node.Exclusive != null && SkillTree.IsOwned(node.Exclusive);
                Color lane = SkillTree.LaneColors[(int)node.Lane];
                bool selected = node.Id == _selected;

                view.Glow.gameObject.SetActive(owned);
                view.Glow.color = new Color(Gold.r, Gold.g, Gold.b, 0.5f);
                view.Ring.color = owned ? Gold : available ? Color.white : Dim;
                view.Disc.color = owned ? Color.Lerp(Dark, lane, 0.35f) : available ? Color.Lerp(Dark, lane, 0.12f) : Dark;
                view.Inside.color = owned ? Color.white : available ? new Color32(225, 230, 240, 255) : new Color32(105, 112, 125, 255);
                view.Label.color = owned ? Gold : available ? new Color32(210, 215, 225, 255) : new Color32(100, 106, 118, 255);
                view.Label.gameObject.SetActive(_showNames && node.Kind != NodeKind.Origin && node.Kind != NodeKind.Deck);
                view.Rect.localScale = Vector3.one * (selected ? 1.15f : taken ? 0.9f : 1f);
                if (selected) view.Rect.SetAsLastSibling();
            }
            foreach (LineView line in _lines)
            {
                bool lit = SkillTree.IsOwned(line.From.Id) && SkillTree.IsOwned(line.To.Id);
                bool open = SkillTree.IsOwned(line.From.Id) && !lit && SkillTree.BlockedReason(line.To) == null;
                line.Image.color = lit ? Gold : open ? new Color32(200, 205, 215, 255) : Dim;
                line.Image.rectTransform.sizeDelta = new Vector2(line.Image.rectTransform.sizeDelta.x, lit ? 8f : 5f);
            }

            NamesText.text = _showNames ? "NAMES: ON" : "NAMES: OFF";
            PointsText.text = "POINTS " + SkillTree.Points + "     NODES " + SkillTree.OwnedCount + " / " + (SkillTree.Nodes.Count - 1) + "     every node is free for now";
            ShowDetail();
        }

        private void ShowDetail()
        {
            TreeNode node = _selected != null ? SkillTree.Get(_selected) : null;
            if (node == null)
            {
                DetailTitle.text = "SKILL TREE";
                DetailText.text = "Drag to move, scroll or pinch to zoom. Tap a node to read it. You can only take a node next to one you own, and at the end of each lane you pick one of two.";
                BuyText.text = "SELECT A NODE";
                SetBuy(false);
                return;
            }

            string kind = node.Kind == NodeKind.Deck ? "DECK" : node.Kind == NodeKind.Capstone ? "CAPSTONE" : node.Kind == NodeKind.Notable ? "NOTABLE" : node.Kind == NodeKind.Origin ? "" : "NODE";
            Color lane = SkillTree.LaneColors[(int)node.Lane];
            DetailTitle.text = "<color=#" + ColorUtility.ToHtmlStringRGB(lane) + ">" + node.Name.ToUpperInvariant() + "</color>" + (kind.Length > 0 ? "   <size=60%>" + kind + "</size>" : "");
            DetailText.text = node.Text;
            string blocked = SkillTree.BlockedReason(node);
            bool owned = SkillTree.IsOwned(node.Id);
            SetBuy(!owned && blocked == null);
            BuyText.text = owned ? "OWNED" : blocked == null ? "BUY    COST " + node.Cost : "LOCKED";
            if (!owned && blocked != null) DetailText.text += "\n<color=#8892A6>" + blocked + "</color>";
        }

        // The theme buttons do not grey out, so fade the BUY button when it cannot be used.
        private void SetBuy(bool on)
        {
            Buy.interactable = on;
            CanvasGroup group = Buy.GetComponent<CanvasGroup>();
            if (group == null) group = Buy.gameObject.AddComponent<CanvasGroup>();
            group.alpha = on ? 1f : 0.35f;
        }

        private void BuySelected()
        {
            if (_selected == null) return;
            SkillTree.Buy(_selected);
            Refresh();
        }

        // ---- Pan and zoom ----

        public void OnDrag(PointerEventData eventData)
        {
            if (_pinching) return;
            World.anchoredPosition += eventData.delta / ParentScale();
            ClampPan();
        }

        public void OnScroll(PointerEventData eventData)
        {
            ZoomAt(eventData.position, Mathf.Pow(1.0015f, eventData.scrollDelta.y * 12f));
        }

        private void Update()
        {
            if (!_built) return;
            Touchscreen screen = Touchscreen.current;
            if (screen != null && screen.touches.Count >= 2 && screen.touches[0].isInProgress && screen.touches[1].isInProgress)
            {
                Vector2 a = screen.touches[0].position.ReadValue();
                Vector2 b = screen.touches[1].position.ReadValue();
                float distance = Vector2.Distance(a, b);
                if (_pinching && _pinchDistance > 1f) ZoomAt((a + b) * 0.5f, distance / _pinchDistance);
                _pinchDistance = distance;
                _pinching = true;
            }
            else
            {
                _pinching = false;
                _pinchDistance = 0f;
            }
        }

        // Screen pixels per canvas unit.
        private float ParentScale()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            return canvas != null ? canvas.scaleFactor : 1f;
        }

        private void ZoomAt(Vector2 screenPoint, float factor)
        {
            float next = Mathf.Clamp(_zoom * factor, MinZoom, MaxZoom);
            if (Mathf.Approximately(next, _zoom)) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(World, screenPoint, null, out Vector2 before);
            _zoom = next;
            World.localScale = Vector3.one * _zoom;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(World, screenPoint, null, out Vector2 after);
            World.anchoredPosition += (after - before) * _zoom;
            ClampPan();
        }

        // Keep the middle of the view inside the tree.
        private void ClampPan()
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (TreeNode node in SkillTree.Nodes)
            {
                Vector2 p = Position(node);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            Vector2 centre = -World.anchoredPosition / _zoom;
            centre = Vector2.Max(min - Vector2.one * 150f, Vector2.Min(max + Vector2.one * 150f, centre));
            World.anchoredPosition = -centre * _zoom;
        }

        // ---- Small helpers ----

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            return image;
        }

        private TMP_Text NewText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions alignment)
        {
            RectTransform rect = NewRect(name, parent);
            TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            return label;
        }

        private static void UIStretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        // Round sprites made in code, so the screen needs no art.
        private static void MakeSprites()
        {
            _disc = MakeSprite(128, (d, r) => Mathf.Clamp01((r - d) * 128f / 2f));
            _ring = MakeSprite(128, (d, r) =>
            {
                float outer = Mathf.Clamp01((r - d) * 128f / 2f);
                float inner = Mathf.Clamp01((d - r * 0.88f) * 128f / 2f);
                return outer * inner;
            });
            _glow = MakeSprite(128, (d, r) => Mathf.Pow(Mathf.Clamp01(1f - d / r), 2f) * 0.9f);
        }

        // Alpha function gets the distance from the centre and the radius, both as a share of the texture size.
        private static Sprite MakeSprite(int size, Func<float, float, float> alpha)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float a = alpha(Mathf.Sqrt(dx * dx + dy * dy), 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
