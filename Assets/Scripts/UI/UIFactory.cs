using FSangou11.Art;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>用代码构建 UI 的工厂，统一视觉风格。</summary>
    public static class UIFactory
    {
        static Font cachedFont;

        public static readonly Color PanelColor = new Color(0.086f, 0.098f, 0.122f, 0.94f);
        public static readonly Color PanelBorder = new Color(0.549f, 0.463f, 0.275f, 1f);
        public static readonly Color AccentColor = new Color(0.855f, 0.722f, 0.384f, 1f);
        public static readonly Color TextColor = new Color(0.933f, 0.910f, 0.859f, 1f);
        public static readonly Color MutedText = new Color(0.702f, 0.686f, 0.639f, 1f);
        public static readonly Color ButtonColor = new Color(0.180f, 0.200f, 0.239f, 1f);
        public static readonly Color DimColor = new Color(0.03f, 0.035f, 0.05f, 1f);

        /// <summary>动态字体：优先使用系统中文字体，保证中文正常显示。</summary>
        public static Font DefaultFont
        {
            get
            {
                if (cachedFont == null)
                {
                    string[] candidates =
                    {
                        "Microsoft YaHei", "微软雅黑", "SimHei", "黑体", "SimSun", "宋体",
                        "Noto Sans CJK SC", "Source Han Sans CN", "Arial Unicode MS", "Arial"
                    };
                    cachedFont = Font.CreateDynamicFontFromOSFont(candidates, 32);
                    if (cachedFont == null)
                    {
                        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                }
                return cachedFont;
            }
        }

        public static Canvas CreateCanvas(string name)
        {
            GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(Image));
            Image img = go.GetComponent<Image>();
            img.sprite = ProceduralArt.RoundedRectSprite(64, 16, color, PanelBorder, 2);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.rectTransform.SetParent(parent, false);
            return img;
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(Image));
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.rectTransform.SetParent(parent, false);
            return img;
        }

        public static Text CreateText(Transform parent, string name, string content, int size, TextAnchor anchor, Color color)
        {
            GameObject go = new GameObject(name, typeof(Text));
            Text text = go.GetComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.rectTransform.SetParent(parent, false);
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, Vector2 size, UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(Image), typeof(Button));
            Image img = go.GetComponent<Image>();
            img.sprite = ProceduralArt.RoundedRectSprite(64, 16, ButtonColor, PanelBorder, 2);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = img;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.10f, 0.95f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);

            RectTransform rt = img.rectTransform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size;

            Text text = CreateText(rt, "Label", label, 30, TextAnchor.MiddleCenter, TextColor);
            Stretch(text.rectTransform, 0f);

            return button;
        }

        public static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        public static void Anchor(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }
    }
}
