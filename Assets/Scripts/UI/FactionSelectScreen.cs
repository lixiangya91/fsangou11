using System.Collections.Generic;
using FSangou11.Core;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>选择势力画面：列出全部可选势力，选定后开始新游戏。</summary>
    public class FactionSelectScreen : UIScreen
    {
        public event System.Action<string> FactionChosen;
        public event System.Action Cancelled;

        RectTransform listColumn;
        Text detailName;
        Text detailInfo;
        Text detailDesc;
        Button startButton;

        readonly List<FactionState> factions = new List<FactionState>();
        readonly List<Image> rowImages = new List<Image>();
        readonly List<Text> rowLabels = new List<Text>();

        string selectedId;

        protected override void OnBuild(RectTransform root)
        {
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.047f, 0.055f, 0.078f, 1f);
            bg.raycastTarget = false;

            Text title = UIFactory.CreateText(root, "Title", "选 择 势 力", 58, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -70f), new Vector2(900f, 90f));

            Text hint = UIFactory.CreateText(root, "Hint", "点选右侧势力列表中的一项，查看其情报后点击「开始游戏」。", 26, TextAnchor.UpperLeft, UIFactory.MutedText);
            UIFactory.Anchor(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(122f, -150f), new Vector2(900f, 40f));

            // 左侧：势力列表容器
            Image listPanel = UIFactory.CreatePanel(root, "ListPanel", UIFactory.PanelColor);
            UIFactory.Anchor(listPanel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, 0f), new Vector2(660f, 860f));

            listColumn = UIFactory.CreateRect("ListColumn", listPanel.transform);
            UIFactory.Anchor(listColumn, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(620f, 820f));

            // 右侧：详情面板
            Image detail = UIFactory.CreatePanel(root, "DetailPanel", UIFactory.PanelColor);
            UIFactory.Anchor(detail.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-120f, 0f), new Vector2(960f, 860f));

            detailName = UIFactory.CreateText(detail.transform, "FactionName", "", 64, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(detailName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(860f, 90f));

            detailInfo = UIFactory.CreateText(detail.transform, "Info", "", 32, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(detailInfo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -150f), new Vector2(860f, 120f));

            detailDesc = UIFactory.CreateText(detail.transform, "Desc", "", 30, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(detailDesc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -300f), new Vector2(860f, 420f));

            startButton = UIFactory.CreateButton(detail.transform, "StartGame", "开 始 游 戏", new Vector2(420f, 96f), OnStart);
            UIFactory.Anchor(startButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 130f), new Vector2(420f, 96f));

            Button back = UIFactory.CreateButton(detail.transform, "Back", "返 回", new Vector2(300f, 96f), OnBack);
            UIFactory.Anchor(back.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 130f), new Vector2(300f, 96f));
        }

        protected override void OnShow()
        {
            BuildRows();
            string initial = selectedId;
            GameContext ctx = GameContext.Instance;
            if (string.IsNullOrEmpty(initial) && ctx != null) initial = ctx.PlayerFactionId;
            if (string.IsNullOrEmpty(initial) && factions.Count > 0) initial = factions[0].Id;
            Select(initial);
        }

        void BuildRows()
        {
            if (factions.Count > 0) return; // 只构建一次
            GameContext ctx = GameContext.Instance;
            if (ctx == null) return;

            for (int i = 0; i < ctx.Factions.Count; i++)
            {
                FactionState faction = ctx.Factions[i];
                if (faction == null) continue;
                int index = factions.Count;
                factions.Add(faction);
                CreateRow(faction, index);
            }
        }

        void CreateRow(FactionState faction, int index)
        {
            GameObject go = new GameObject("Faction_" + faction.Id, typeof(Image), typeof(Button));
            Image img = go.GetComponent<Image>();
            img.sprite = Art.ProceduralArt.RoundedRectSprite(64, 16, UIFactory.ButtonColor, UIFactory.PanelBorder, 2);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            RectTransform rt = img.rectTransform;
            rt.SetParent(listColumn, false);
            UIFactory.Anchor(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -index * 68f), new Vector2(620f, 60f));

            Button button = go.GetComponent<Button>();
            button.targetGraphic = img;
            string id = faction.Id;
            button.onClick.AddListener(delegate { Select(id); });
            rowImages.Add(img);

            // 势力色条
            Image swatch = UIFactory.CreateImage(rt, "Swatch", Art.ProceduralArt.SolidSprite(faction.Color), Color.white);
            UIFactory.Anchor(swatch.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(14f, 40f));

            Text label = UIFactory.CreateText(rt, "Label", RowLabel(faction), 28, TextAnchor.MiddleLeft, UIFactory.TextColor);
            UIFactory.Anchor(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(44f, 0f), new Vector2(560f, 56f));
            rowLabels.Add(label);
        }

        string RowLabel(FactionState faction)
        {
            GameContext ctx = GameContext.Instance;
            int cityCount = ctx != null ? ctx.GetCitiesOfFaction(faction.Id).Count : 0;
            return string.Format("{0}　　{1}城", faction.Name, cityCount);
        }

        void Select(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            selectedId = id;

            for (int i = 0; i < factions.Count; i++)
            {
                bool on = factions[i].Id == id;
                if (i < rowImages.Count)
                {
                    rowImages[i].color = on ? UIFactory.AccentColor : Color.white;
                    rowLabels[i].color = on ? UIFactory.DimColor : UIFactory.TextColor;
                }
            }

            FactionState faction = FindFaction(id);
            if (faction == null) return;

            GameContext ctx = GameContext.Instance;
            CityState capital = ctx != null ? ctx.GetCity(faction.CapitalCityId) : null;
            int cityCount = ctx != null ? ctx.GetCitiesOfFaction(faction.Id).Count : 0;
            int generalCount = faction.GeneralIds.Count;

            detailName.text = faction.Name;
            detailName.color = faction.Color;
            detailInfo.text = string.Format("都城：{0}　　城池：{1}　　武将：{2}",
                capital != null ? capital.Name : "—", cityCount, generalCount);
            detailDesc.text = string.IsNullOrEmpty(faction.Description) ? "（暂无势力简介）" : faction.Description;

            if (startButton != null) startButton.interactable = true;
        }

        FactionState FindFaction(string id)
        {
            for (int i = 0; i < factions.Count; i++)
            {
                if (factions[i].Id == id) return factions[i];
            }
            return null;
        }

        void OnStart()
        {
            if (string.IsNullOrEmpty(selectedId)) return;
            if (FactionChosen != null) FactionChosen(selectedId);
        }

        void OnBack()
        {
            if (Cancelled != null) Cancelled();
        }
    }
}
