using StarQuest.Localization;
using StarQuest.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StarQuest.EditorTools
{
    public enum ButtonStyle { Yellow, Purple }

    /// <summary>Builds uGUI + TextMeshPro elements in the Star Quest style.</summary>
    public static class UIFactory
    {
        public static TMP_FontAsset BodyFont;
        public static TMP_FontAsset TitleFont;
        public static Material TitleMaterial;
        public static Material OutlineMaterial;
        public static Material DarkTextMaterial;
        public static Material TitleOutlineMaterial;
        public static Material TitleSoftMaterial;

        public static readonly Color TextLight = new Color(1f, 0.98f, 0.93f);
        public static readonly Color TextBrown = new Color(0.36f, 0.18f, 0.05f);
        public static readonly Color Gold = new Color(1f, 0.84f, 0.32f);

        public static void LoadStyle()
        {
            BodyFont = EU.Load<TMP_FontAsset>(AssetFactory.BodyFontPath);
            TitleFont = EU.Load<TMP_FontAsset>(AssetFactory.TitleFontPath);
            TitleMaterial = EU.Load<Material>(AssetFactory.FontsFolder + "/StarQuest-Title SDF Title.mat");
            TitleOutlineMaterial = EU.Load<Material>(AssetFactory.FontsFolder + "/StarQuest-Title SDF Outline.mat");
            TitleSoftMaterial = EU.Load<Material>(AssetFactory.FontsFolder + "/StarQuest-Title SDF Soft.mat");
            OutlineMaterial = EU.Load<Material>(AssetFactory.FontsFolder + "/StarQuest-Body SDF Outline.mat");
            DarkTextMaterial = EU.Load<Material>(AssetFactory.FontsFolder + "/StarQuest-Body SDF Soft.mat");
        }

        /// <summary>Returns the preset that matches the chosen font's atlas.</summary>
        public static Material MaterialFor(Material requested, bool title)
        {
            if (requested == null) return null;
            if (title)
            {
                if (requested == OutlineMaterial) return TitleOutlineMaterial;
                if (requested == DarkTextMaterial) return TitleSoftMaterial;
                return requested;
            }
            if (requested == TitleMaterial) return OutlineMaterial;
            if (requested == TitleOutlineMaterial) return OutlineMaterial;
            if (requested == TitleSoftMaterial) return DarkTextMaterial;
            return requested;
        }

        // ------------------------------------------------------------------ basics

        public static Canvas NewCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static EventSystem NewEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return go.GetComponent<EventSystem>();
        }

        /// <summary>Creates a RectTransform child anchored at (ax, ay) of its parent.</summary>
        public static RectTransform NewRect(string name, Transform parent, float ax, float ay, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform NewStretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, float ax, float ay, Vector2 pos, Vector2 size,
            Color? color = null, bool sliced = false, bool raycast = false)
        {
            var rt = NewRect(name, parent, ax, ay, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color ?? Color.white;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = !sliced && sprite != null;
            img.raycastTarget = raycast;
            return img;
        }

        public static Image NewFullImage(string name, Transform parent, Sprite sprite, Color color, bool raycast = true)
        {
            var rt = NewStretch(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>TextMeshPro UI text. When <paramref name="key"/> is a localization key a LocalizedText is attached.</summary>
        public static TextMeshProUGUI NewText(string name, Transform parent, string key, float fontSize, Color color,
            TextAlignmentOptions align, float ax, float ay, Vector2 pos, Vector2 size, Material material = null,
            bool title = false, bool localized = true, bool autoSize = true)
        {
            var rt = NewRect(name, parent, ax, ay, pos, size);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = title ? TitleFont : BodyFont;
            material = MaterialFor(material, title);
            if (material != null) tmp.fontSharedMaterial = material;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = autoSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Max(12f, fontSize * 0.45f);
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.text = localized ? key : key;
            if (localized && !string.IsNullOrEmpty(key))
            {
                var lt = rt.gameObject.AddComponent<LocalizedText>();
                EU.Set(lt, "key", key);
            }
            return tmp;
        }

        // ------------------------------------------------------------------ controls

        public static Button NewButton(string name, Transform parent, string key, ButtonStyle style, float ax, float ay,
            Vector2 pos, Vector2 size, Sprite icon = null, float fontSize = 44f)
        {
            var img = NewImage(name, parent, EU.Sprite(style == ButtonStyle.Yellow ? "UI/button_yellow.png" : "UI/button_purple.png"),
                ax, ay, pos, size, Color.white, true, true);
            var go = img.gameObject;
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(0.93f, 0.93f, 0.93f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colors.disabledColor = new Color(0.55f, 0.55f, 0.6f, 0.7f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.targetGraphic = img;

            // focus glow (keyboard / hover highlight)
            var glowRt = NewStretch("FocusGlow", go.transform, -16f);
            var glow = glowRt.gameObject.AddComponent<Image>();
            glow.sprite = EU.Sprite("UI/button_glow.png");
            glow.type = UnityEngine.UI.Image.Type.Sliced;
            glow.color = style == ButtonStyle.Yellow ? new Color(1f, 0.95f, 0.6f, 0.9f) : new Color(0.85f, 0.75f, 1f, 0.9f);
            glow.raycastTarget = false;

            var content = NewStretch("Content", go.transform, 0f);
            content.offsetMin = new Vector2(24, 8);
            content.offsetMax = new Vector2(-24, -6);
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var label = NewText("Label", content, key, fontSize, style == ButtonStyle.Yellow ? TextBrown : TextLight,
                TextAlignmentOptions.Center, 0.5f, 0.5f, Vector2.zero, new Vector2(size.x - 80, size.y - 20),
                style == ButtonStyle.Yellow ? DarkTextMaterial : OutlineMaterial, autoSize: false);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 0f;

            if (icon != null)
            {
                var iconImg = NewImage("Icon", content, icon, 0.5f, 0.5f, Vector2.zero, new Vector2(44, 44),
                    style == ButtonStyle.Yellow ? new Color(0.36f, 0.18f, 0.05f) : Color.white);
                var ile = iconImg.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = 44;
                ile.preferredHeight = 44;
                content.gameObject.AddComponent<RtlLayoutMirror>();
            }

            var feedback = go.AddComponent<UIButtonFeedback>();
            EU.Set(feedback, "focusGlow", glow);
            return button;
        }

        public static Slider NewSlider(string name, Transform parent, float ax, float ay, Vector2 pos, Vector2 size)
        {
            var root = NewRect(name, parent, ax, ay, pos, size);
            var slider = root.gameObject.AddComponent<Slider>();
            var bg = NewImage("Background", root, EU.Sprite("UI/slider_track.png"), 0.5f, 0.5f, Vector2.zero, Vector2.zero, Color.white, true, true);
            bg.rectTransform.anchorMin = new Vector2(0, 0.2f);
            bg.rectTransform.anchorMax = new Vector2(1, 0.8f);
            bg.rectTransform.sizeDelta = Vector2.zero;

            var fillArea = NewStretch("Fill Area", root);
            fillArea.offsetMin = new Vector2(6, size.y * 0.2f + 4);
            fillArea.offsetMax = new Vector2(-6, -size.y * 0.2f - 4);
            var fill = NewImage("Fill", fillArea, EU.Sprite("UI/slider_fill.png"), 0f, 0.5f, Vector2.zero, Vector2.zero, Color.white, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = NewStretch("Handle Slide Area", root);
            handleArea.offsetMin = new Vector2(size.y * 0.5f, 0);
            handleArea.offsetMax = new Vector2(-size.y * 0.5f, 0);
            var handle = NewImage("Handle", handleArea, EU.Sprite("UI/slider_handle.png"), 0f, 0.5f, Vector2.zero, new Vector2(size.y * 1.3f, size.y * 1.3f), Color.white, false, true);
            handle.rectTransform.anchorMin = new Vector2(0, 0.5f);
            handle.rectTransform.anchorMax = new Vector2(0, 0.5f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.7f;
            var colors = slider.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            slider.colors = colors;

            var feedback = root.gameObject.AddComponent<UIButtonFeedback>();
            EU.Set(feedback, "hoverScale", 1.03f);
            EU.Set(feedback, "pressScale", 1f);
            EU.Set(feedback, "playClickSound", false);
            return slider;
        }

        public static Toggle NewToggle(string name, Transform parent, float ax, float ay, Vector2 pos, float size)
        {
            var root = NewRect(name, parent, ax, ay, pos, new Vector2(size, size));
            var toggle = root.gameObject.AddComponent<Toggle>();
            var bg = NewImage("Background", root, EU.Sprite("UI/toggle_bg.png"), 0.5f, 0.5f, Vector2.zero, new Vector2(size, size), Color.white, true, true);
            var check = NewImage("Checkmark", bg.transform, EU.Sprite("UI/toggle_check.png"), 0.5f, 0.5f, Vector2.zero, new Vector2(size * 0.9f, size * 0.9f));
            toggle.targetGraphic = bg;
            toggle.graphic = check;
            toggle.isOn = true;
            root.gameObject.AddComponent<UIButtonFeedback>();
            return toggle;
        }

        /// <summary>Full-screen panel root with CanvasGroup, optional dim background and a centered content box.</summary>
        public static (RectTransform root, RectTransform box) NewPanel(string name, Transform parent, Vector2 boxSize, float dim = 0.6f, bool boxSprite = true)
        {
            var root = NewStretch(name, parent);
            root.gameObject.AddComponent<CanvasGroup>();
            if (dim > 0f) NewFullImage("Dim", root, null, new Color(0.04f, 0.02f, 0.1f, dim));
            RectTransform box;
            if (boxSprite)
            {
                var img = NewImage("Box", root, EU.Sprite("UI/panel.png"), 0.5f, 0.5f, Vector2.zero, boxSize, Color.white, true, true);
                box = img.rectTransform;
            }
            else
            {
                box = NewRect("Box", root, 0.5f, 0.5f, Vector2.zero, boxSize);
            }
            return (root, box);
        }

        /// <summary>A horizontal "label | control" row that mirrors for Arabic.</summary>
        public static RectTransform NewRow(string name, Transform parent, string labelKey, Vector2 pos, Vector2 size, Sprite icon)
        {
            var row = NewRect(name, parent, 0.5f, 1f, pos, size);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 22f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<RtlLayoutMirror>();
            if (icon != null) NewImage("Icon", row, icon, 0.5f, 0.5f, Vector2.zero, new Vector2(52, 52), Gold);
            var label = NewText("Label", row, labelKey, 38, TextLight, TextAlignmentOptions.Left, 0.5f, 0.5f, Vector2.zero, new Vector2(300, 64), OutlineMaterial);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return row;
        }
    }
}
