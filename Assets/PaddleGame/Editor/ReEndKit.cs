using BrickbreakerBase;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PaddleGame.EditorTools
{
    public enum ButtonStyle { Primary, Secondary, Card }

    /// <summary>The pieces of a panel built by ReEndKit.MakePanel.</summary>
    public class PanelParts
    {
        public RectTransform Root;
        public RectTransform Content;
        public RectTransform HeaderRight;
        public Image Light;
        public TMP_Text Status;
        public TMP_Text Title;
    }

    /// <summary>
    /// Builds uGUI pieces in the look of the ReEnd Components library (Arknights: Endfield style):
    /// near black surfaces, yellow accent, cut corners, corner brackets, segmented bars. Sizes are
    /// canvas units. Editor only: the pieces end up in the scene, the runtime scripts just drive them.
    /// </summary>
    public static class ReEndKit
    {
        public static readonly Color Canvas = new Color32(10, 10, 10, 255);
        public static readonly Color Surface0 = new Color32(15, 15, 15, 255);
        public static readonly Color Surface1 = new Color32(20, 20, 20, 255);
        public static readonly Color Surface2 = new Color32(26, 26, 26, 255);
        public static readonly Color Surface3 = new Color32(34, 34, 34, 255);
        public static readonly Color Yellow = new Color32(255, 212, 41, 255);
        public static readonly Color YellowBright = new Color32(255, 230, 110, 255);
        public static readonly Color YellowDark = new Color32(194, 140, 0, 255);
        public static readonly Color Green = new Color32(46, 213, 115, 255);
        public static readonly Color Red = new Color32(255, 71, 87, 255);
        public static readonly Color Orange = new Color32(255, 165, 2, 255);
        public static readonly Color Cyan = new Color32(0, 229, 255, 255);
        public static readonly Color Blue = new Color32(77, 168, 218, 255);
        public static readonly Color Purple = new Color32(165, 94, 234, 255);
        public static readonly Color Text = new Color32(240, 240, 240, 255);
        public static readonly Color Muted = new Color32(153, 153, 153, 255);
        public static readonly Color Border = new Color(1f, 1f, 1f, 0.10f);
        public static readonly Color BorderStrong = new Color(1f, 1f, 1f, 0.22f);
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        public static TMP_FontAsset Display;
        public static TMP_FontAsset Mono;
        public static Sprite CutFill;
        public static Sprite CutRing;
        public static Sprite Beam;
        public static Sprite Glow;
        public static Sprite RingRound;
        public static Sprite Topo;
        public static Sprite Scanline;
        public static Sprite Vignette;
        public static Sprite Fade;

        /// <summary>Makes the sprites and fonts if needed, then loads them.</summary>
        public static void Load()
        {
            ReEndAssets.Build();
            Display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ReEndAssets.DisplayFont);
            Mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ReEndAssets.MonoFont);
            CutFill = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.FillPath);
            CutRing = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.RingPath);
            Beam = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.BeamPath);
            Glow = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.GlowPath);
            RingRound = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.RingRoundPath);
            Topo = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.TopoPath);
            Scanline = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.ScanlinePath);
            Vignette = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.VignettePath);
            Fade = AssetDatabase.LoadAssetAtPath<Sprite>(ReEndAssets.FadePath);
        }

        // ---- Basics ----

        public static TMP_Text Label(Transform parent, string name, string text, float size, Color color,
            TextAlignmentOptions align, bool mono = false, float spacing = 0f, bool bold = false)
        {
            TMP_Text label = UIFactory.CreateText(parent, name, text, size, align, color);
            label.font = mono ? Mono : Display;
            label.characterSpacing = spacing;
            label.richText = true;
            if (bold) label.fontStyle = FontStyles.Bold;
            return label;
        }

        public static Image Box(Transform parent, string name, Color color) => UIFactory.CreateImage(parent, name, color);

        private static Image Cut(Transform parent, string name, Color color, Sprite sprite)
        {
            Image image = UIFactory.CreateImage(parent, name, color);
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>A small diamond, the library's status light.</summary>
        public static Image Diamond(Transform parent, string name, float size, Color color)
        {
            Image image = UIFactory.CreateImage(parent, name, color);
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return image;
        }

        /// <summary>Yellow L-shaped brackets in the four inside corners.</summary>
        public static void Brackets(RectTransform parent, float size, float thickness, Color color, bool diagonalPair = false)
        {
            for (int corner = 0; corner < 4; corner++)
            {
                // The card variant: only the top left and bottom right.
                if (diagonalPair && corner != 1 && corner != 2) continue;
                bool right = corner % 2 == 1;
                bool top = corner >= 2;
                Vector2 anchor = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
                float xSign = right ? -1f : 1f;
                float ySign = top ? -1f : 1f;

                Image horizontal = Box(parent, "Bracket", color);
                UIFactory.Anchor(horizontal.rectTransform, anchor, anchor, Vector2.zero, new Vector2(size, thickness));
                horizontal.rectTransform.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);

                Image vertical = Box(parent, "Bracket", color);
                UIFactory.Anchor(vertical.rectTransform, anchor, anchor, Vector2.zero, new Vector2(thickness, size));
                vertical.rectTransform.pivot = new Vector2(right ? 1f : 0f, top ? 1f : 0f);
                _ = xSign; _ = ySign;
            }
        }

        // ---- Buttons ----

        public static Button MakeButton(Transform parent, string name, string label, Vector2 size, ButtonStyle style,
            out TMP_Text text, float fontSize = 40f)
        {
            RectTransform rect = UIFactory.CreateRect(name, parent);
            rect.sizeDelta = size;

            Image fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = CutFill;
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = true;

            Image ring = Cut(rect, "Ring", Clear, CutRing);
            UIFactory.Stretch(ring.rectTransform);

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;

            Color labelColor = style == ButtonStyle.Primary ? Canvas : Text;
            text = Label(rect, "Label", label, fontSize, labelColor, TextAlignmentOptions.Center, false, 6f, true);
            UIFactory.Stretch(text.rectTransform);

            UiButtonFx fx = rect.gameObject.AddComponent<UiButtonFx>();
            fx.Fill = fill;
            fx.Ring = ring;
            fx.Label = text;
            switch (style)
            {
                case ButtonStyle.Primary:
                    fx.FillNormal = Yellow; fx.FillHover = YellowBright; fx.FillPressed = YellowDark;
                    fx.RingNormal = Clear; fx.RingHover = Clear;
                    fx.LabelNormal = Canvas; fx.LabelHover = Canvas;
                    break;
                case ButtonStyle.Card:
                    fx.FillNormal = Surface1; fx.FillHover = Surface3; fx.FillPressed = Surface2;
                    fx.RingNormal = Border; fx.RingHover = new Color(Yellow.r, Yellow.g, Yellow.b, 0.8f);
                    fx.LabelNormal = Text; fx.LabelHover = Yellow;
                    break;
                default:
                    fx.FillNormal = Clear; fx.FillHover = new Color(Yellow.r, Yellow.g, Yellow.b, 0.10f);
                    fx.FillPressed = new Color(Yellow.r, Yellow.g, Yellow.b, 0.2f);
                    fx.RingNormal = BorderStrong; fx.RingHover = new Color(Yellow.r, Yellow.g, Yellow.b, 0.8f);
                    fx.LabelNormal = Text; fx.LabelHover = Yellow;
                    break;
            }
            return button;
        }

        /// <summary>
        /// A choice card like the library's Card: a picture block with the key hint, a yellow
        /// overline, the name, a description, and brackets in two corners. Meant for a row of two to six.
        /// </summary>
        public static HudCard MakeCard(Transform parent, string name, Vector2 size, bool compact = false)
        {
            Button button = MakeButton(parent, name, "", size, ButtonStyle.Card, out TMP_Text unused);
            Object.DestroyImmediate(unused.gameObject);
            Transform card = button.transform;

            float pad = compact ? 16f : 26f;
            float artHeight = compact ? 100f : 200f;

            Image art = Box(card, "Art", Surface2);
            UIFactory.SetAnchors(art.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(2f, -2f - artHeight), new Vector2(-2f, -2f));
            Image accent = Diamond(art.transform, "Icon", compact ? 40f : 68f, Yellow);
            UIFactory.Anchor(accent.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (compact ? 40f : 68f));
            Image ring = Diamond(art.transform, "IconRing", compact ? 64f : 104f, new Color(1f, 1f, 1f, 0.10f));
            UIFactory.Anchor(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (compact ? 64f : 104f));
            ring.transform.SetAsFirstSibling();

            TMP_Text key = Label(art.transform, "Key", "", compact ? 24f : 30f, Yellow, TextAlignmentOptions.TopRight, true, 0f, true);
            UIFactory.SetAnchors(key.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 8f), new Vector2(-16f, -8f));

            float y = 2f + artHeight + (compact ? 14f : 22f);
            float tagHeight = compact ? 24f : 30f;
            TMP_Text tag = Label(card, "Tag", "", compact ? 15f : 19f, Yellow, TextAlignmentOptions.MidlineLeft, true, 3f, true);
            UIFactory.SetAnchors(tag.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(pad, -y - tagHeight), new Vector2(-pad, -y));
            y += tagHeight + 6f;

            float titleHeight = compact ? 44f : 58f;
            TMP_Text title = Label(card, "Title", "", compact ? 24f : 34f, Text, TextAlignmentOptions.MidlineLeft, false, 2f, true);
            title.enableAutoSizing = true;
            title.fontSizeMin = 16f;
            title.fontSizeMax = compact ? 24f : 34f;
            UIFactory.SetAnchors(title.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(pad, -y - titleHeight), new Vector2(-pad, -y));
            y += titleHeight + 6f;

            TMP_Text sub = Label(card, "Sub", "", compact ? 17f : 23f, Muted, TextAlignmentOptions.TopLeft, true);
            UIFactory.SetAnchors(sub.rectTransform, Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -y));

            Brackets((RectTransform)card, compact ? 16f : 22f, 3f, new Color(Yellow.r, Yellow.g, Yellow.b, 0.75f), true);
            return new HudCard { Button = button, Title = title, Sub = sub, Tag = tag, Key = key, Accent = accent };
        }

        // ---- Panels ----

        /// <summary>
        /// A tactical panel: dark box, a header with a title and a status diamond, and yellow
        /// corner brackets. Content is the area under the header.
        /// </summary>
        public static PanelParts MakePanel(Transform parent, string name, string title, Vector2 size,
            string status = "ONLINE", float headerHeight = 72f, float titleSize = 28f)
        {
            PanelParts parts = new PanelParts();

            Image border = Box(parent, name, Border);
            border.raycastTarget = true;
            parts.Root = border.rectTransform;
            parts.Root.sizeDelta = size;

            Image fill = Box(parts.Root, "Fill", new Color(Surface1.r, Surface1.g, Surface1.b, 0.97f));
            UIFactory.SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));

            Image header = Box(parts.Root, "Header", Surface0);
            UIFactory.SetAnchors(header.rectTransform, new Vector2(0f, 1f), Vector2.one, new Vector2(2f, -headerHeight), new Vector2(-2f, -2f));

            Image rule = Box(header.transform, "Rule", Border);
            UIFactory.SetAnchors(rule.rectTransform, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 2f));

            TMP_Text titleText = Label(header.transform, "Title", title, titleSize, Text, TextAlignmentOptions.MidlineLeft, false, 8f, true);
            parts.Title = titleText;
            UIFactory.SetAnchors(titleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(28f, 0f), new Vector2(size.x < 500f ? -190f : -280f, 0f));

            RectTransform right = UIFactory.CreateRect("HeaderRight", header.transform);
            UIFactory.SetAnchors(right, new Vector2(1f, 0f), Vector2.one, new Vector2(-270f, 0f), new Vector2(-18f, 0f));
            parts.HeaderRight = right;

            parts.Light = Diamond(right, "Light", 14f, Green);
            UIFactory.Anchor(parts.Light.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-12f, 0f), Vector2.one * 14f);
            parts.Status = Label(right, "Status", status, 20f, Muted, TextAlignmentOptions.MidlineRight, true, 4f);
            UIFactory.SetAnchors(parts.Status.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-34f, 0f));

            parts.Content = UIFactory.CreateRect("Content", parts.Root);
            UIFactory.SetAnchors(parts.Content, Vector2.zero, Vector2.one, new Vector2(28f, 28f), new Vector2(-28f, -headerHeight - 28f));

            Brackets(parts.Root, 34f, 4f, new Color(Yellow.r, Yellow.g, Yellow.b, 0.5f));
            return parts;
        }

        // ---- Bars ----

        /// <summary>A thin bar on a dark track, like the library's progress bar; the caller places the rect.</summary>
        public static SlimBar MakeBar(Transform parent, string name, Color fill, bool health)
        {
            Image track = Box(parent, name, Surface3);
            track.raycastTarget = false;
            SlimBar bar = track.gameObject.AddComponent<SlimBar>();
            bar.Fill = fill;
            bar.WarnWhenLow = health;
            Image value = Box(track.transform, "Fill", fill);
            value.raycastTarget = false;
            UIFactory.Stretch(value.rectTransform);
            bar.FillImage = value;
            return bar;
        }

        // ---- Dividers ----

        /// <summary>A plain hairline.</summary>
        public static Image Divider(Transform parent, string name)
        {
            Image line = Box(parent, name, Border);
            line.raycastTarget = false;
            return line;
        }

        /// <summary>A yellow line that fades out at both ends (the "tech glow" divider).</summary>
        public static Image TechDivider(Transform parent, string name)
        {
            Image line = Box(parent, name, new Color(Yellow.r, Yellow.g, Yellow.b, 0.7f));
            line.sprite = Fade;
            line.raycastTarget = false;
            return line;
        }

        /// <summary>A hairline with a small yellow diamond in the middle.</summary>
        public static RectTransform DiamondDivider(Transform parent, string name)
        {
            RectTransform root = UIFactory.CreateRect(name, parent);
            Image line = Divider(root, "Line");
            UIFactory.SetAnchors(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -1f), new Vector2(0f, 1f));
            Image diamond = Diamond(root, "Diamond", 12f, Yellow);
            diamond.raycastTarget = false;
            UIFactory.Anchor(diamond.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 12f);
            return root;
        }
    }
}
