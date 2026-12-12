using FSangou11.Core;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>主菜单：剧本信息 + 开始/读取/退出。</summary>
    public class MainMenuScreen : UIScreen
    {
        public event System.Action StartGameRequested;
        public event System.Action ContinueRequested;
        public event System.Action QuitRequested;

        Text nameText;
        Text descText;
        Text statsText;
        Button continueButton;

        protected override void OnBuild(RectTransform root)
        {
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.047f, 0.055f, 0.078f, 1f);
            bg.raycastTarget = false;

            Text title = UIFactory.CreateText(root, "Title", "三国志 XI · 六边形", 58, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -70f), new Vector2(1200f, 90f));

            Image info = UIFactory.CreatePanel(root, "ScenarioInfo", UIFactory.PanelColor);
            UIFactory.Anchor(info.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, -20f), new Vector2(840f, 640f));

            Text heading = UIFactory.CreateText(info.transform, "Heading", "剧 本 情 报", 38, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(heading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(720f, 50f));

            nameText = UIFactory.CreateText(info.transform, "Name", "", 44, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(760f, 120f));

            descText = UIFactory.CreateText(info.transform, "Desc", "", 28, TextAnchor.UpperLeft, UIFactory.MutedText);
            UIFactory.Anchor(descText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -240f), new Vector2(760f, 240f));

            statsText = UIFactory.CreateText(info.transform, "Stats", "", 30, TextAnchor.LowerLeft, UIFactory.TextColor);
            UIFactory.Anchor(statsText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(760f, 170f));

            RectTransform menuColumn = UIFactory.CreateRect("MenuColumn", root);
            UIFactory.Anchor(menuColumn, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, 0f), new Vector2(440f, 620f));

            Button start = UIFactory.CreateButton(menuColumn, "StartGame", "开 始 游 戏", new Vector2(420f, 92f), OnStart);
            UIFactory.Anchor(start.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(420f, 92f));

            continueButton = UIFactory.CreateButton(menuColumn, "Continue", "读 取 存 档", new Vector2(420f, 92f), OnContinue);
            UIFactory.Anchor(continueButton.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(420f, 92f));

            Button quit = UIFactory.CreateButton(menuColumn, "Quit", "退 出 游 戏", new Vector2(420f, 92f), OnQuit);
            UIFactory.Anchor(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -244f), new Vector2(420f, 92f));

            Text tip = UIFactory.CreateText(menuColumn, "Tip", "提示：进入大地图后\nWASD/中键拖动 移动\n滚轮 缩放 · Q/E 旋转\n点击城市查看详情", 24, TextAnchor.UpperCenter, UIFactory.MutedText);
            UIFactory.Anchor(tip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -380f), new Vector2(440f, 200f));
        }

        protected override void OnShow()
        {
            if (continueButton != null) continueButton.interactable = SaveSystem.HasSave();

            GameContext ctx = GameContext.Instance;
            if (ctx == null || ctx.Scenario == null) return;

            nameText.text = ctx.Scenario.name;
            descText.text = ctx.Scenario.description;

            FactionState player = ctx.PlayerFaction;
            statsText.text = string.Format(
                "势力数量：{0}\n城池数量：{1}\n武将数量：{2}\n玩家势力：{3}",
                ctx.Factions.Count, ctx.Cities.Count, ctx.Generals.Count,
                player != null ? player.Name : "未指定");
        }

        void OnStart()
        {
            if (StartGameRequested != null) StartGameRequested();
        }

        void OnContinue()
        {
            if (ContinueRequested != null) ContinueRequested();
        }

        void OnQuit()
        {
            if (QuitRequested != null) QuitRequested();
        }
    }
}
