using FSangou11.Core;
using FSangou11.Gameplay;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>大地图 HUD：顶栏（势力/日期/统计）+ 结束回合 / 存档按钮 + 操作提示 + 战报提示。</summary>
    public class WorldMapHud : UIScreen
    {
        GameContext ctx;
        TurnManager turnManager;

        Image factionBanner;
        Text factionText;
        Text dateText;
        Text statText;
        Text hintText;
        Text toastText;
        Button endTurnButton;

        float toastTimer;

        public void Setup(GameContext context, TurnManager turnManager)
        {
            ctx = context;
            this.turnManager = turnManager;
        }

        protected override void OnBuild(RectTransform root)
        {
            Image top = UIFactory.CreatePanel(root, "TopBar", UIFactory.PanelColor);
            top.rectTransform.anchorMin = new Vector2(0f, 1f);
            top.rectTransform.anchorMax = new Vector2(1f, 1f);
            top.rectTransform.pivot = new Vector2(0.5f, 1f);
            top.rectTransform.sizeDelta = new Vector2(0f, 96f);
            top.rectTransform.anchoredPosition = Vector2.zero;

            factionBanner = UIFactory.CreateImage(top.transform, "Banner", Art.ProceduralArt.BannerSprite(Color.gray), Color.white);
            UIFactory.Anchor(factionBanner.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(42f, 56f));

            factionText = UIFactory.CreateText(top.transform, "Faction", "", 30, TextAnchor.MiddleLeft, UIFactory.TextColor);
            UIFactory.Anchor(factionText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(84f, 0f), new Vector2(620f, 72f));

            dateText = UIFactory.CreateText(top.transform, "Date", "", 34, TextAnchor.MiddleCenter, UIFactory.AccentColor);
            UIFactory.Anchor(dateText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(420f, 72f));

            statText = UIFactory.CreateText(top.transform, "Stats", "", 24, TextAnchor.MiddleRight, UIFactory.TextColor);
            UIFactory.Anchor(statText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-474f, 0f), new Vector2(560f, 72f));

            Button save = UIFactory.CreateButton(top.transform, "Save", "存档", new Vector2(120f, 68f), OnSave);
            UIFactory.Anchor(save.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-262f, 0f), new Vector2(120f, 68f));

            endTurnButton = UIFactory.CreateButton(top.transform, "EndTurn", "结束回合", new Vector2(220f, 68f), OnEndTurn);
            UIFactory.Anchor(endTurnButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(220f, 68f));

            hintText = UIFactory.CreateText(root, "Hint", "WASD / 中键拖动 移动　滚轮 缩放　Q / E 旋转　左键点击城市查看详情", 24, TextAnchor.LowerLeft, UIFactory.MutedText);
            UIFactory.Anchor(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 18f), new Vector2(1100f, 34f));

            toastText = UIFactory.CreateText(root, "Toast", "", 30, TextAnchor.UpperCenter, UIFactory.AccentColor);
            UIFactory.Anchor(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(1200f, 120f));
            toastText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            toastText.gameObject.SetActive(false);

            GameEventBus.Subscribe(GameEvents.BattleReport, OnBattleReport);
        }

        protected override void OnShow()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (ctx == null) return;

            FactionState faction = turnManager != null ? turnManager.CurrentFaction : ctx.PlayerFaction;
            if (faction == null) faction = ctx.PlayerFaction;

            if (faction != null)
            {
                factionBanner.sprite = Art.ProceduralArt.BannerSprite(faction.Color);
                string leaderName = faction.LeaderGeneralId;
                var leader = ctx.Generals.Get(faction.LeaderGeneralId);
                if (leader != null) leaderName = leader.Name;
                factionText.text = string.Format("{0}　君主：{1}{2}",
                    faction.Name, leaderName, faction.IsPlayer ? "（玩家）" : "（AI）");
            }
            else
            {
                factionText.text = "—";
            }

            dateText.text = string.Format("{0} 年 {1} 月", ctx.Year, ctx.Month);

            FactionState player = ctx.PlayerFaction;
            int playerCities = ctx.GetCitiesOfFaction(ctx.PlayerFactionId).Count;
            statText.text = string.Format("我方据点 {0}　回合 {1}", playerCities, ctx.TurnNumber);

            if (endTurnButton != null)
            {
                endTurnButton.interactable = turnManager != null && turnManager.IsPlayerPhase;
            }
        }

        public void ShowToast(string message, float duration = 4f)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (toastText == null) return;
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            toastTimer = duration;
        }

        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.gameObject.SetActive(false);
            }
        }

        void OnBattleReport(object payload)
        {
            BattleOutcome o = payload as BattleOutcome;
            if (o == null) return;
            string headline = o.Summary;
            int nl = headline.IndexOf('\n');
            if (nl >= 0) headline = headline.Substring(0, nl);
            ShowToast("【战报】" + headline, 5f);
        }

        void OnEndTurn()
        {
            if (SceneFlowController.Instance != null) SceneFlowController.Instance.RequestEndPlayerPhase();
        }

        void OnSave()
        {
            if (SceneFlowController.Instance != null) SceneFlowController.Instance.RequestSave();
        }
    }
}
