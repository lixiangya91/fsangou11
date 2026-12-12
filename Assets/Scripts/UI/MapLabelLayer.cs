using System.Collections.Generic;
using FSangou11.Core;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>大地图上的城市标签层：把世界坐标投影到屏幕。</summary>
    public class MapLabelLayer : UIScreen
    {
        class LabelItem
        {
            public RectTransform Root;
            public Vector3 WorldPos;
            public CityState City;
            public Image Banner;
            public Text Text;
        }

        readonly List<LabelItem> items = new List<LabelItem>();
        Camera cam;
        bool labelsBuilt;

        public void Setup(Camera camera)
        {
            cam = camera;
        }

        protected override void OnBuild(RectTransform root)
        {
        }

        public void BuildLabels(GameContext ctx)
        {
            if (labelsBuilt || ctx == null || root == null) return;
            labelsBuilt = true;

            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState city = ctx.Cities[i];
                RectTransform item = UIFactory.CreateRect("Label_" + city.Id, root);
                item.anchorMin = new Vector2(0.5f, 0.5f);
                item.anchorMax = new Vector2(0.5f, 0.5f);
                item.pivot = new Vector2(0.5f, 0f);
                item.sizeDelta = new Vector2(260f, 70f);

                Image banner = UIFactory.CreateImage(item, "Banner",
                    Art.ProceduralArt.BannerSprite(ctx.FactionColor(city.FactionId)), Color.white);
                UIFactory.Anchor(banner.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(26f, 32f));

                Color textColor = Color.Lerp(ctx.FactionColor(city.FactionId), Color.white, 0.45f);
                Text text = UIFactory.CreateText(item, "Name", city.Name, 28, TextAnchor.MiddleCenter, textColor);
                UIFactory.Anchor(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(260f, 34f));

                Outline outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.92f);
                outline.effectDistance = new Vector2(1.6f, -1.6f);

                HexCell cell = ctx.Map.Get(city.Coord);
                float topY = cell != null ? cell.TopY : 0f;
                Vector3 worldPos = city.Coord.ToWorld(HexMetrics.OuterRadius, topY) + Vector3.up * 0.9f;

                items.Add(new LabelItem { Root = item, WorldPos = worldPos, City = city, Banner = banner, Text = text });
            }
        }

        /// <summary>城市易主后刷新标签的旗帜与文字配色。</summary>
        public void RefreshColors(GameContext ctx)
        {
            if (ctx == null) return;
            for (int i = 0; i < items.Count; i++)
            {
                LabelItem it = items[i];
                if (it.City == null) continue;
                Color fc = ctx.FactionColor(it.City.FactionId);
                if (it.Banner != null) it.Banner.sprite = Art.ProceduralArt.BannerSprite(fc);
                if (it.Text != null) it.Text.color = Color.Lerp(fc, Color.white, 0.45f);
                if (it.Text != null) it.Text.text = it.City.Name;
            }
        }

        void Update()
        {
            if (!IsVisible || cam == null || root == null || items.Count == 0) return;

            RectTransform canvasRect = root.parent as RectTransform;
            if (canvasRect == null) return;

            for (int i = 0; i < items.Count; i++)
            {
                LabelItem item = items[i];
                Vector3 screenPoint = cam.WorldToScreenPoint(item.WorldPos);
                bool visible = screenPoint.z > 0.1f;
                if (item.Root.gameObject.activeSelf != visible)
                {
                    item.Root.gameObject.SetActive(visible);
                }
                if (!visible) continue;

                Vector2 local;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out local))
                {
                    item.Root.anchoredPosition = local;
                }
            }
        }
    }
}
