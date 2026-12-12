using System.Collections;
using FSangou11.Art;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>启动画面（标题画面）。</summary>
    public class TitleScreen : UIScreen
    {
        public event System.Action StartRequested;

        Text pressText;
        Coroutine blink;
        bool armed;

        protected override void OnBuild(RectTransform root)
        {
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.039f, 0.047f, 0.071f, 1f);
            bg.raycastTarget = false;

            Image topBar = UIFactory.CreateImage(root, "TopBar",
                ProceduralArt.SolidSprite(new Color(0.60f, 0.48f, 0.24f, 0.9f)), Color.white);
            UIFactory.Anchor(topBar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(900f, 4f));

            Image bottomBar = UIFactory.CreateImage(root, "BottomBar",
                ProceduralArt.SolidSprite(new Color(0.60f, 0.48f, 0.24f, 0.9f)), Color.white);
            UIFactory.Anchor(bottomBar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(900f, 4f));

            Text title = UIFactory.CreateText(root, "Title", "三 国 志 XI", 156, TextAnchor.MiddleCenter, UIFactory.TextColor);
            UIFactory.Anchor(title.rectTransform, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 220f));

            Text sub = UIFactory.CreateText(root, "Subtitle", "六 边 形 版   ·   H E X   E D I T I O N", 46, TextAnchor.MiddleCenter, UIFactory.AccentColor);
            UIFactory.Anchor(sub.rectTransform, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 70f));

            Text tag = UIFactory.CreateText(root, "Tag", "威力加强版 · Unity 复刻（程序化占位美术）", 30, TextAnchor.MiddleCenter, UIFactory.MutedText);
            UIFactory.Anchor(tag.rectTransform, new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 50f));

            pressText = UIFactory.CreateText(root, "Press", "按 任 意 键 开 始", 40, TextAnchor.MiddleCenter, UIFactory.TextColor);
            UIFactory.Anchor(pressText.rectTransform, new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500f, 60f));

            Text ver = UIFactory.CreateText(root, "Version", "FSangou11 · Prototype 0.1", 22, TextAnchor.LowerRight, UIFactory.MutedText);
            UIFactory.Anchor(ver.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 20f), new Vector2(600f, 30f));
        }

        protected override void OnShow()
        {
            armed = false;
            if (blink != null) StopCoroutine(blink);
            blink = StartCoroutine(BlinkRoutine());
        }

        protected override void OnHide()
        {
            if (blink != null)
            {
                StopCoroutine(blink);
                blink = null;
            }
        }

        IEnumerator BlinkRoutine()
        {
            while (true)
            {
                float a = 0.30f + 0.70f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2f));
                if (pressText != null)
                {
                    Color c = pressText.color;
                    c.a = a;
                    pressText.color = c;
                }
                yield return null;
            }
        }

        void Update()
        {
            if (!IsVisible || armed) return;
            if (Input.anyKeyDown)
            {
                armed = true;
                if (StartRequested != null) StartRequested();
            }
        }
    }
}
