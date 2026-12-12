using System.Collections.Generic;
using System.Text;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Gameplay;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>城市面板：城市信息 + 内政指令 + 出征（发起战术战斗）。</summary>
    public class CityPanel : UIScreen
    {
        const int AttackRange = 4;

        GameContext ctx;
        TurnManager turnManager;
        CityState current;
        GeneralData selectedGeneral;
        string lastMessage = "";

        Image banner;
        Text titleText;
        Text subText;
        Text infoText;
        Text devText;
        Text terrainText;
        Text msgText;
        RectTransform generalRow;

        RectTransform attackPicker;
        RectTransform attackList;

        /// <summary>玩家发起出征：(出发城, 目标城, 主将, 投入兵力)。</summary>
        public event System.Action<CityState, CityState, GeneralData, int> AttackRequested;

        public void Setup(GameContext context, TurnManager turnManager)
        {
            ctx = context;
            this.turnManager = turnManager;
        }

        protected override void OnBuild(RectTransform root)
        {
            Image dim = root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.45f);
            Button dimButton = root.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.targetGraphic = dim;
            dimButton.onClick.AddListener(Hide);

            Image panel = UIFactory.CreatePanel(root, "Panel", UIFactory.PanelColor);
            UIFactory.Anchor(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 760f));

            banner = UIFactory.CreateImage(panel.transform, "Banner", Art.ProceduralArt.BannerSprite(Color.gray), Color.white);
            UIFactory.Anchor(banner.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(48f, 60f));

            titleText = UIFactory.CreateText(panel.transform, "Title", "", 50, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(108f, -26f), new Vector2(560f, 64f));

            subText = UIFactory.CreateText(panel.transform, "Sub", "", 26, TextAnchor.UpperLeft, UIFactory.MutedText);
            UIFactory.Anchor(subText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -94f), new Vector2(700f, 34f));

            Text infoHeading = UIFactory.CreateText(panel.transform, "InfoHeading", "城 市 数 据", 30, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(infoHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -146f), new Vector2(500f, 36f));

            infoText = UIFactory.CreateText(panel.transform, "Info", "", 24, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(infoText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -190f), new Vector2(260f, 250f));

            devText = UIFactory.CreateText(panel.transform, "Dev", "", 24, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(devText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(310f, -190f), new Vector2(260f, 250f));

            terrainText = UIFactory.CreateText(panel.transform, "Terrain", "", 24, TextAnchor.UpperLeft, UIFactory.MutedText);
            UIFactory.Anchor(terrainText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -446f), new Vector2(520f, 120f));

            Text cmdHeading = UIFactory.CreateText(panel.transform, "CmdHeading", "内 政 指 令", 30, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(cmdHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(590f, -146f), new Vector2(460f, 36f));

            BuildCommand(panel.transform, "DevelopFarm", "开发农业", DomesticCommand.DevelopFarm, new Vector2(590f, -192f));
            BuildCommand(panel.transform, "DevelopCommerce", "开发商业", DomesticCommand.DevelopCommerce, new Vector2(820f, -192f));
            BuildCommand(panel.transform, "DevelopTech", "开发技术", DomesticCommand.DevelopTech, new Vector2(590f, -258f));
            BuildCommand(panel.transform, "Patrol", "巡查治安", DomesticCommand.Patrol, new Vector2(820f, -258f));
            BuildCommand(panel.transform, "Conscript", "征　兵", DomesticCommand.Conscript, new Vector2(590f, -324f));
            BuildCommand(panel.transform, "Train", "训　练", DomesticCommand.Train, new Vector2(820f, -324f));
            BuildCommand(panel.transform, "Levy", "征　收", DomesticCommand.Levy, new Vector2(590f, -390f));
            BuildCommand(panel.transform, "Recruit", "登　用", DomesticCommand.Recruit, new Vector2(820f, -390f));

            Button attack = UIFactory.CreateButton(panel.transform, "Attack", "出　征", new Vector2(458f, 64f), OnAttack);
            UIFactory.Anchor(attack.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(590f, -466f), new Vector2(458f, 64f));

            msgText = UIFactory.CreateText(panel.transform, "Msg", "", 24, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(msgText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(590f, -548f), new Vector2(458f, 160f));

            Text genHeading = UIFactory.CreateText(panel.transform, "GenHeading", "执行武将（点击选择）", 28, TextAnchor.UpperLeft, UIFactory.AccentColor);
            UIFactory.Anchor(genHeading.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -586f), new Vector2(520f, 36f));

            generalRow = UIFactory.CreateRect("GeneralRow", panel.transform);
            UIFactory.Anchor(generalRow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -626f), new Vector2(1000f, 100f));

            Button close = UIFactory.CreateButton(panel.transform, "Close", "关闭", new Vector2(140f, 56f), Hide);
            UIFactory.Anchor(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -26f), new Vector2(140f, 56f));

            BuildAttackPicker(root);
        }

        void BuildCommand(Transform parent, string name, string label, DomesticCommand cmd, Vector2 pos)
        {
            Button b = UIFactory.CreateButton(parent, name, label, new Vector2(218f, 56f), delegate { OnCommand(cmd); });
            UIFactory.Anchor(b.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(218f, 56f));
        }

        void BuildAttackPicker(RectTransform root)
        {
            attackPicker = UIFactory.CreateRect("AttackPicker", root);
            UIFactory.Anchor(attackPicker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 620f));
            Image p = attackPicker.gameObject.AddComponent<Image>();
            p.sprite = Art.ProceduralArt.RoundedRectSprite(64, 16, UIFactory.PanelColor, UIFactory.PanelBorder, 3);
            p.type = Image.Type.Sliced;
            p.color = Color.white;

            Text heading = UIFactory.CreateText(attackPicker, "Heading", "选 择 出 征 目 标", 34, TextAnchor.UpperCenter, UIFactory.AccentColor);
            UIFactory.Anchor(heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(700f, 50f));

            attackList = UIFactory.CreateRect("List", attackPicker);
            UIFactory.Anchor(attackList, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(680f, 440f));

            Button cancel = UIFactory.CreateButton(attackPicker, "Cancel", "取消", new Vector2(240f, 64f), HideAttackPicker);
            UIFactory.Anchor(cancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(240f, 64f));

            attackPicker.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- 显示

        public void ShowCity(CityState city)
        {
            current = city;
            selectedGeneral = FirstPlayerGeneral();
            lastMessage = "";
            attackPicker.gameObject.SetActive(false);
            Refresh();
            Show();
        }

        public void Refresh()
        {
            if (current == null || ctx == null) return;

            FactionState faction = ctx.GetFaction(current.FactionId);
            banner.sprite = Art.ProceduralArt.BannerSprite(ctx.FactionColor(current.FactionId));
            titleText.text = current.Name;
            subText.text = string.Format("{0}　·　{1}",
                BuildingInfo.DisplayName(current.Type),
                faction != null ? faction.Name : "中立势力");

            infoText.text = string.Format(
                "资金：{0}\n兵粮：{1}\n兵力：{2} / {3}\n民忠：{4}\n耐久：{5} / {6}",
                current.Gold, current.Food, current.Troops, current.MaxTroops,
                current.Morale, current.Durability, current.MaxDurability);

            devText.text = string.Format(
                "农业：{0}\n商业：{1}\n技术：{2}\n治安：{3}\n训练：{4}",
                current.Agriculture, current.Commerce, current.Technology, current.Order, current.Training);

            HexCell cell = ctx.Map.Get(current.Coord);
            if (cell != null)
            {
                int col, row;
                current.Coord.ToOffset(out col, out row);
                terrainText.text = string.Format(
                    "地形：{0}　·　高度：{1}　·　坐标：第{2}行 第{3}列\n势力范围：{4}",
                    TerrainInfo.DisplayName(cell.Terrain), cell.Elevation, row + 1, col + 1,
                    string.IsNullOrEmpty(cell.OwnerFactionId) ? "无" : OwnerName(cell.OwnerFactionId));
            }
            else
            {
                terrainText.text = "";
            }

            RefreshGenerals();
            RefreshMessage();
        }

        void RefreshGenerals()
        {
            for (int i = generalRow.childCount - 1; i >= 0; i--)
            {
                Destroy(generalRow.GetChild(i).gameObject);
            }

            if (current == null) return;
            List<GeneralData> generals = ctx.Generals.GetMany(current.GeneralIds);
            if (generals.Count == 0)
            {
                Text none = UIFactory.CreateText(generalRow, "None", "（无武将驻扎）", 24, TextAnchor.UpperLeft, UIFactory.MutedText);
                UIFactory.Anchor(none.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(400f, 40f));
                return;
            }

            int perRow = 5;
            float bw = 190f;
            float bh = 46f;
            for (int i = 0; i < generals.Count; i++)
            {
                GeneralData g = generals[i];
                int col = i % perRow;
                int row = i / perRow;
                bool isSel = g == selectedGeneral;
                string label = (isSel ? "▶ " : "") + g.Name;

                Button b = UIFactory.CreateButton(generalRow, "G_" + g.Id, label, new Vector2(bw, bh),
                    delegate { SelectGeneral(g); });
                UIFactory.Anchor(b.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col * (bw + 10f), -row * (bh + 8f)), new Vector2(bw, bh));

                Text t = b.GetComponentInChildren<Text>();
                if (t != null) t.color = isSel ? UIFactory.AccentColor : UIFactory.TextColor;
            }
        }

        void SelectGeneral(GeneralData g)
        {
            selectedGeneral = g;
            RefreshGenerals();
            RefreshMessage();
        }

        void RefreshMessage()
        {
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(lastMessage)) sb.Append(lastMessage).Append('\n');

            if (selectedGeneral != null)
            {
                sb.AppendFormat("{0}（{1}）　统{2} 武{3} 智{4} 政{5} 魅{6}\n特技：{7}　本月任务：{8}",
                    selectedGeneral.Name, selectedGeneral.Courtesy,
                    selectedGeneral.Stats.Lead, selectedGeneral.Stats.War, selectedGeneral.Stats.Intel,
                    selectedGeneral.Stats.Politics, selectedGeneral.Stats.Charm,
                    selectedGeneral.Specialty.Name,
                    string.IsNullOrEmpty(selectedGeneral.AssignedTaskId) ? "空闲" : selectedGeneral.AssignedTaskId);
            }
            msgText.text = sb.ToString();
        }

        GeneralData FirstPlayerGeneral()
        {
            if (current == null || ctx == null) return null;
            List<GeneralData> generals = ctx.Generals.GetMany(current.GeneralIds);
            for (int i = 0; i < generals.Count; i++)
            {
                if (generals[i].FactionId == ctx.PlayerFactionId && string.IsNullOrEmpty(generals[i].AssignedTaskId)) return generals[i];
            }
            for (int i = 0; i < generals.Count; i++)
            {
                if (generals[i].FactionId == ctx.PlayerFactionId) return generals[i];
            }
            return generals.Count > 0 ? generals[0] : null;
        }

        void OnCommand(DomesticCommand cmd)
        {
            if (current == null || turnManager == null) return;
            if (turnManager.CurrentFaction == null || !turnManager.IsPlayerPhase)
            {
                lastMessage = "当前不是你的回合，无法下达指令。";
                RefreshMessage();
                return;
            }
            if (current.FactionId != ctx.PlayerFactionId)
            {
                lastMessage = "只能对本方城市下令。";
                RefreshMessage();
                return;
            }
            if (selectedGeneral == null)
            {
                lastMessage = "请先选择执行武将。";
                RefreshMessage();
                return;
            }

            string param = "";
            if (cmd == DomesticCommand.Recruit)
            {
                List<GeneralData> cands = turnManager.Domestic.GetRecruitCandidates(ctx);
                if (cands.Count == 0)
                {
                    lastMessage = "当前没有可登用的在野武将。";
                    RefreshMessage();
                    return;
                }
                param = cands[Random.Range(0, cands.Count)].Id;
            }

            DomesticResult r = turnManager.Domestic.Execute(ctx, current, selectedGeneral, cmd, param);
            lastMessage = r.Message;
            selectedGeneral = FirstPlayerGeneral();
            Refresh();
        }

        void OnAttack()
        {
            if (current == null || turnManager == null) return;
            if (turnManager.CurrentFaction == null || !turnManager.IsPlayerPhase)
            {
                lastMessage = "当前不是你的回合，无法出征。";
                RefreshMessage();
                return;
            }
            if (current.FactionId != ctx.PlayerFactionId)
            {
                lastMessage = "只能从本方城市出征。";
                RefreshMessage();
                return;
            }
            if (current.Troops <= 0)
            {
                lastMessage = "本城没有可派出的兵力。";
                RefreshMessage();
                return;
            }
            ShowAttackPicker();
        }

        void ShowAttackPicker()
        {
            for (int i = attackList.childCount - 1; i >= 0; i--)
            {
                Destroy(attackList.GetChild(i).gameObject);
            }

            List<CityState> targets = new List<CityState>();
            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState c = ctx.Cities[i];
                if (c.Type != BuildingType.City) continue;
                if (c.Id == current.Id) continue;
                if (c.FactionId == ctx.PlayerFactionId) continue;
                if (HexCoordinates.Distance(current.Coord, c.Coord) > AttackRange) continue;
                targets.Add(c);
            }

            if (targets.Count == 0)
            {
                Text none = UIFactory.CreateText(attackList, "None", "附近没有可攻击的目标（范围 " + AttackRange + " 格）。", 26, TextAnchor.UpperLeft, UIFactory.MutedText);
                UIFactory.Anchor(none.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(680f, 60f));
            }
            else
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    CityState c = targets[i];
                    string label = string.Format("{0}（兵力 {1}　{2}）", c.Name, c.Troops, OwnerName(c.FactionId));
                    CityState captured = c;
                    Button b = UIFactory.CreateButton(attackList, "T_" + c.Id, label, new Vector2(660f, 56f),
                        delegate { OnAttackTarget(captured); });
                    UIFactory.Anchor(b.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(0f, -i * 64f), new Vector2(660f, 56f));
                }
            }

            attackPicker.gameObject.SetActive(true);
            attackPicker.SetAsLastSibling();
        }

        void HideAttackPicker()
        {
            attackPicker.gameObject.SetActive(false);
        }

        void OnAttackTarget(CityState target)
        {
            GeneralData commander = selectedGeneral != null ? selectedGeneral : BestGeneral();
            int reserve = Mathf.Max(1000, current.Troops / 4);
            int commit = Mathf.Max(1000, current.Troops - reserve);
            if (commit > current.Troops) commit = current.Troops;

            HideAttackPicker();
            Hide();
            if (AttackRequested != null) AttackRequested(current, target, commander, commit);
        }

        GeneralData BestGeneral()
        {
            if (current == null) return null;
            List<GeneralData> generals = ctx.Generals.GetMany(current.GeneralIds);
            GeneralData best = null;
            for (int i = 0; i < generals.Count; i++)
            {
                if (generals[i].FactionId != ctx.PlayerFactionId) continue;
                if (best == null || generals[i].Overall > best.Overall) best = generals[i];
            }
            return best;
        }

        string OwnerName(string factionId)
        {
            FactionState f = ctx.GetFaction(factionId);
            return f != null ? f.Name : "中立";
        }
    }
}
