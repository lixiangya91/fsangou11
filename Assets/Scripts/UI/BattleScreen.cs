using System.Collections;
using System.Collections.Generic;
using System.Text;
using FSangou11.Art;
using FSangou11.Battle;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Gameplay;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>
    /// 战术战斗画面：把 BattleField 渲染为 UGUI 六角棋盘，玩家手动指挥攻方，敌方由 BattleAiDriver 驱动。
    /// 与 AI 自动结算共用同一套 BattleEngine / BattleConfig，结束时通过 BattleCoordinator.ApplyOutcome 落地。
    /// </summary>
    public class BattleScreen : UIScreen
    {
        const float HexR = 44f;
        const int BgSort = 0;

        GameContext ctx;
        BattleCoordinator coordinator;
        BattleRequest request;
        BattleState state;
        BattleEngine engine;
        BattleAiDriver driver;

        RectTransform boardRoot;
        readonly Dictionary<HexCoordinates, Image> tileImages = new Dictionary<HexCoordinates, Image>();
        readonly Dictionary<HexCoordinates, Color> tileBase = new Dictionary<HexCoordinates, Color>();
        readonly Dictionary<BattleUnit, RectTransform> unitViews = new Dictionary<BattleUnit, RectTransform>();
        readonly Dictionary<BattleUnit, Text> unitTexts = new Dictionary<BattleUnit, Text>();

        Text roundText;
        Text sideText;
        Text selectedText;
        Text logText;
        Button tacticButton;
        Button waitButton;
        Button endRoundButton;

        RectTransform resultPanel;
        Text resultText;

        readonly StringBuilder log = new StringBuilder();

        BattleUnit selected;
        TacticDef targeting;
        readonly HashSet<BattleUnit> moved = new HashSet<BattleUnit>();
        bool playerActive;
        bool resolved;

        public bool Finished { get; private set; }
        public BattleOutcome Outcome { get; private set; }

        public void Setup(GameContext context, BattleCoordinator coord, BattleRequest req, BattleState battleState)
        {
            ctx = context;
            coordinator = coord;
            request = req;
            state = battleState;
            engine = new BattleEngine(state);
            driver = new BattleAiDriver(state, engine);
        }

        protected override void OnBuild(RectTransform root)
        {
            Image bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.055f, 0.062f, 0.086f, 1f);
            bg.raycastTarget = false;

            boardRoot = UIFactory.CreateRect("Board", root);
            boardRoot.anchorMin = new Vector2(0.5f, 0.5f);
            boardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            boardRoot.pivot = new Vector2(0.5f, 0.5f);
            boardRoot.anchoredPosition = new Vector2(0f, 10f);

            // 顶栏
            Image top = UIFactory.CreatePanel(root, "TopBar", UIFactory.PanelColor);
            UIFactory.Anchor(top.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 84f));

            Text title = UIFactory.CreateText(root, "Title", "战 斗", 34, TextAnchor.MiddleLeft, UIFactory.AccentColor);
            UIFactory.Anchor(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(32f, -20f), new Vector2(240f, 46f));

            roundText = UIFactory.CreateText(root, "Round", "", 30, TextAnchor.MiddleCenter, UIFactory.TextColor);
            UIFactory.Anchor(roundText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(460f, 46f));

            sideText = UIFactory.CreateText(root, "Side", "", 30, TextAnchor.MiddleRight, UIFactory.TextColor);
            UIFactory.Anchor(sideText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -20f), new Vector2(460f, 46f));

            // 底部操作栏
            Image bottom = UIFactory.CreatePanel(root, "BottomBar", UIFactory.PanelColor);
            UIFactory.Anchor(bottom.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 150f));

            selectedText = UIFactory.CreateText(root, "Selected", "", 24, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(selectedText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 96f), new Vector2(700f, 46f));

            logText = UIFactory.CreateText(root, "Log", "", 22, TextAnchor.UpperLeft, UIFactory.MutedText);
            UIFactory.Anchor(logText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(28f, 16f), new Vector2(1120f, 78f));

            tacticButton = UIFactory.CreateButton(root, "Tactic", "战法", new Vector2(150f, 66f), OnTactic);
            UIFactory.Anchor(tacticButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-494f, 42f), new Vector2(150f, 66f));

            waitButton = UIFactory.CreateButton(root, "Wait", "待机", new Vector2(150f, 66f), OnWait);
            UIFactory.Anchor(waitButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-332f, 42f), new Vector2(150f, 66f));

            endRoundButton = UIFactory.CreateButton(root, "EndRound", "结束回合", new Vector2(200f, 66f), OnEndRound);
            UIFactory.Anchor(endRoundButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-120f, 42f), new Vector2(200f, 66f));

            // 结算面板
            resultPanel = UIFactory.CreateRect("Result", root);
            UIFactory.Anchor(resultPanel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 500f));
            Image rp = resultPanel.gameObject.AddComponent<Image>();
            rp.sprite = ProceduralArt.RoundedRectSprite(64, 16, UIFactory.PanelColor, UIFactory.PanelBorder, 3);
            rp.type = Image.Type.Sliced;
            rp.color = Color.white;

            Text rTitle = UIFactory.CreateText(resultPanel, "RTitle", "战 斗 结 果", 38, TextAnchor.UpperCenter, UIFactory.AccentColor);
            UIFactory.Anchor(rTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(700f, 50f));

            resultText = UIFactory.CreateText(resultPanel, "RText", "", 28, TextAnchor.UpperLeft, UIFactory.TextColor);
            UIFactory.Anchor(resultText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(660f, 300f));

            Button confirm = UIFactory.CreateButton(resultPanel, "Confirm", "返 回 大 地 图", new Vector2(320f, 72f), OnConfirm);
            UIFactory.Anchor(confirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(320f, 72f));

            resultPanel.gameObject.SetActive(false);
        }

        protected override void OnShow()
        {
            BuildBoard();
            log.Length = 0;
            AppendLog("战斗开始：" + string.Format("{0} → {1}", FactionName(request.AttackerFactionId), FactionName(request.DefenderFactionId)));
            RefreshAll();
            StartCoroutine(Run());
        }

        protected override void OnHide()
        {
        }

        // ---------------------------------------------------------------- 棋盘构建

        void BuildBoard()
        {
            float sq3 = Mathf.Sqrt(3f);
            float hexW = sq3 * HexR;
            float hexH = 2f * HexR;

            Dictionary<HexCoordinates, Vector2> raw = new Dictionary<HexCoordinates, Vector2>();
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;

            IList<HexCoordinates> tiles = state.Field.Tiles;
            for (int i = 0; i < tiles.Count; i++)
            {
                HexCoordinates c = tiles[i];
                float x = HexR * (sq3 * c.q + sq3 * 0.5f * c.r);
                float y = -HexR * 1.5f * c.r;
                raw[c] = new Vector2(x, y);
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;

            boardRoot.sizeDelta = new Vector2(maxX - minX + hexW + 8f, maxY - minY + hexH + 8f);

            for (int i = 0; i < tiles.Count; i++)
            {
                HexCoordinates c = tiles[i];
                TerrainType t = state.Field.TerrainAt(c);
                Color baseColor = Color.Lerp(TerrainInfo.TerrainColor(t), Color.black, 0.18f);
                if (!state.Field.Passable(c)) baseColor = Color.Lerp(baseColor, Color.black, 0.35f);
                tileBase[c] = baseColor;

                GameObject go = new GameObject("T" + c.q + "_" + c.r, typeof(Image), typeof(Button));
                Image img = go.GetComponent<Image>();
                img.sprite = ProceduralArt.HexagonSprite(Color.white, new Color(0.10f, 0.11f, 0.13f), 3, 128);
                img.color = baseColor;
                img.rectTransform.SetParent(boardRoot, false);
                img.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(hexW + 1.5f, hexH + 0.5f);
                img.rectTransform.anchoredPosition = raw[c] - new Vector2(cx, cy);

                Button btn = go.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                HexCoordinates captured = c;
                btn.onClick.AddListener(delegate { OnTileClicked(captured); });

                tileImages[c] = img;
            }

            for (int i = 0; i < state.Units.Count; i++)
            {
                CreateUnitView(state.Units[i], hexW, hexH, cx, cy, raw);
            }
        }

        void CreateUnitView(BattleUnit unit, float hexW, float hexH, float cx, float cy, Dictionary<HexCoordinates, Vector2> raw)
        {
            RectTransform rt = UIFactory.CreateRect("U_" + unit.Id, boardRoot);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(hexW, hexH);

            Color sideColor = unit.Side == BattleSide.Attacker
                ? ctx.FactionColor(request.AttackerFactionId)
                : ctx.FactionColor(request.DefenderFactionId);

            Image bg = UIFactory.CreateImage(rt, "Bg", ProceduralArt.HexagonSprite(Color.white, new Color(0.05f, 0.05f, 0.07f), 4, 128),
                Color.Lerp(sideColor, Color.white, 0.08f));
            bg.raycastTarget = false;
            UIFactory.Stretch(bg.rectTransform);
            bg.rectTransform.sizeDelta = new Vector2(-8f, -8f);

            Text txt = UIFactory.CreateText(rt, "Info", "", 22, TextAnchor.MiddleCenter, Color.white);
            UIFactory.Stretch(txt.rectTransform);
            Outline o = txt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.95f);
            o.effectDistance = new Vector2(1.5f, -1.5f);

            unitViews[unit] = rt;
            unitTexts[unit] = txt;
            PlaceUnitView(unit, raw, cx, cy);
        }

        void PlaceUnitView(BattleUnit unit, Dictionary<HexCoordinates, Vector2> raw, float cx, float cy)
        {
            RectTransform rt;
            if (!unitViews.TryGetValue(unit, out rt)) return;
            Vector2 p;
            if (raw.TryGetValue(unit.Tile, out p)) rt.anchoredPosition = p - new Vector2(cx, cy);
        }

        // ---------------------------------------------------------------- 刷新

        void RefreshAll()
        {
            RefreshTiles();
            RefreshUnitViews();
            RefreshHud();
        }

        void RefreshTiles()
        {
            HashSet<HexCoordinates> reach = null;
            HashSet<HexCoordinates> attackTiles = null;

            if (selected != null && !selected.HasActed)
            {
                if (targeting != null)
                {
                    attackTiles = new HashSet<HexCoordinates>();
                    IList<HexCoordinates> all = state.Field.Tiles;
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (HexCoordinates.Distance(selected.Tile, all[i]) <= targeting.Range) attackTiles.Add(all[i]);
                    }
                }
                else
                {
                    if (!moved.Contains(selected))
                    {
                        reach = new HashSet<HexCoordinates>(state.Reachable(selected, MoveRange(selected)));
                    }
                    attackTiles = new HashSet<HexCoordinates>();
                    List<BattleUnit> enemies = state.EnemiesInRange(selected, state.AttackRange(selected));
                    for (int i = 0; i < enemies.Count; i++) attackTiles.Add(enemies[i].Tile);
                }
            }

            foreach (KeyValuePair<HexCoordinates, Image> pair in tileImages)
            {
                Color col = tileBase[pair.Key];
                if (selected != null)
                {
                    if (pair.Key == selected.Tile) col = Color.Lerp(col, new Color(1f, 0.92f, 0.35f), 0.55f);
                    else if (reach != null && reach.Contains(pair.Key)) col = Color.Lerp(col, new Color(0.35f, 1f, 0.45f), 0.45f);
                    else if (attackTiles != null && attackTiles.Contains(pair.Key)) col = Color.Lerp(col, new Color(1f, 0.35f, 0.30f), 0.50f);
                }
                pair.Value.color = col;
            }
        }

        void RefreshUnitViews()
        {
            foreach (KeyValuePair<BattleUnit, RectTransform> pair in unitViews)
            {
                BattleUnit u = pair.Key;
                bool alive = u.IsAlive;
                pair.Value.gameObject.SetActive(alive);
                if (!alive) continue;

                Text txt = unitTexts[u];
                string status = u.HasActed ? "（已行动）" : "";
                txt.text = string.Format("{0}{1}\n兵 {2} / 气 {3}", u.Name, status, u.Troops, u.Morale);
                txt.color = u.HasActed ? new Color(0.72f, 0.72f, 0.72f) : Color.white;

                if (selected == u) pair.Value.SetAsLastSibling();
            }
        }

        void RefreshHud()
        {
            roundText.text = string.Format("第 {0} / {1} 回合", state.Round, state.MaxRounds);
            sideText.text = playerActive ? "我方行动" : (resolved ? "战斗结束" : "敌方行动");

            if (selected != null)
            {
                TacticDef t = TacticCatalog.Get(selected.SpecialtyId);
                string tacticName = t != null ? t.Name : "无";
                selectedText.text = string.Format("选中：{0}　兵 {1}　士气 {2}　气力 {3}　战法：{4}",
                    selected.Name, selected.Troops, selected.Morale, selected.TacticPoints, tacticName);
            }
            else
            {
                selectedText.text = playerActive ? "点击我方部队下达指令（绿色=可移动，红色=可攻击）" : "";
            }

            if (tacticButton != null) tacticButton.interactable = playerActive && selected != null && TacticCatalog.Get(selected.SpecialtyId) != null && selected.TacticPoints >= TacticCatalog.Get(selected.SpecialtyId).Cost;
            if (waitButton != null) waitButton.interactable = playerActive && selected != null && !selected.HasActed;
            if (endRoundButton != null) endRoundButton.interactable = playerActive;

            logText.text = log.ToString();
        }

        void AppendLog(string line)
        {
            if (log.Length > 0) log.Append('\n');
            log.Append(line);
            if (log.Length > 400) log.Remove(0, log.Length - 400);
            if (logText != null) logText.text = log.ToString();
        }

        static int MoveRange(BattleUnit u)
        {
            return u.ArmType == ArmType.Cavalry ? 4 : 3;
        }

        string FactionName(string id)
        {
            FactionState f = ctx.GetFaction(id);
            return f != null ? f.Name : (string.IsNullOrEmpty(id) ? "中立" : id);
        }

        // ---------------------------------------------------------------- 交互

        void OnTileClicked(HexCoordinates c)
        {
            if (resolved || !playerActive || state.Victory != BattleVictory.None) return;

            BattleUnit here = state.UnitAt(c);

            if (targeting != null && selected != null)
            {
                bool ok = engine.ResolveTactic(selected, targeting, c);
                if (ok)
                {
                    AppendLog(string.Format("{0} 施展【{1}】。", selected.Name, targeting.Name));
                    selected.HasActed = true;
                    moved.Remove(selected);
                    selected = null;
                }
                else
                {
                    AppendLog("战法目标无效。");
                }
                targeting = null;
                AfterAction();
                return;
            }

            if (here != null && here.Side == BattleSide.Attacker && here.IsAlive && !here.HasActed)
            {
                selected = here;
                RefreshAll();
                return;
            }

            if (selected == null) return;

            if (here != null && here.Side == BattleSide.Defender && here.IsAlive)
            {
                if (HexCoordinates.Distance(selected.Tile, here.Tile) <= state.AttackRange(selected))
                {
                    int kills = engine.Attack(selected, here, null);
                    AppendLog(string.Format("{0} 攻击 {1}，歼敌 {2}。", selected.Name, here.Name, kills));
                    selected.HasActed = true;
                    moved.Remove(selected);
                    selected = null;
                    AfterAction();
                }
                return;
            }

            if (here == null && !moved.Contains(selected))
            {
                List<HexCoordinates> reach = state.Reachable(selected, MoveRange(selected));
                if (reach.Contains(c))
                {
                    engine.MoveUnit(selected, c);
                    selected.HasActed = false; // 允许移动后继续攻击
                    moved.Add(selected);
                    RefreshAll();
                }
            }
        }

        void AfterAction()
        {
            state.CheckVictory();
            if (state.Victory != BattleVictory.None) playerActive = false;
            RefreshAll();
        }

        void OnTactic()
        {
            if (selected == null || !playerActive) return;
            TacticDef t = TacticCatalog.Get(selected.SpecialtyId);
            if (t == null || selected.TacticPoints < t.Cost)
            {
                AppendLog("无可用战法。");
                return;
            }

            bool offensive = t.Kind == TacticKind.Damage || t.Kind == TacticKind.AoeDamage
                || t.Kind == TacticKind.RangedDamage || t.Kind == TacticKind.MoraleDebuff;
            if (offensive)
            {
                targeting = t;
                AppendLog("请选择【" + t.Name + "】的目标。");
                RefreshAll();
            }
            else
            {
                if (engine.ResolveTactic(selected, t, selected.Tile))
                {
                    AppendLog(string.Format("{0} 施展【{1}】。", selected.Name, t.Name));
                    selected.HasActed = true;
                    moved.Remove(selected);
                    selected = null;
                    AfterAction();
                }
            }
        }

        void OnWait()
        {
            if (selected == null || !playerActive) return;
            engine.Wait(selected);
            moved.Remove(selected);
            selected = null;
            AfterAction();
        }

        void OnEndRound()
        {
            if (!playerActive) return;
            playerActive = false;
        }

        void OnConfirm()
        {
            Finished = true;
        }

        // ---------------------------------------------------------------- 主循环

        IEnumerator Run()
        {
            while (state.Victory == BattleVictory.None)
            {
                state.ActiveSide = BattleSide.Attacker;
                selected = null;
                targeting = null;
                playerActive = true;
                AppendLog(string.Format("— 我方回合（第 {0} 回合）—", state.Round));
                RefreshAll();

                while (playerActive && state.Victory == BattleVictory.None) yield return null;

                if (state.Victory != BattleVictory.None) break;

                engine.EndRound();
                if (state.Victory != BattleVictory.None) break;

                AppendLog("— 敌方行动 —");
                RefreshAll();
                yield return new WaitForSeconds(0.45f);

                driver.ActSide();
                RefreshAll();
                if (state.CheckVictory() || state.Victory != BattleVictory.None) break;

                yield return new WaitForSeconds(0.35f);
                engine.EndRound();
                moved.Clear();
                if (state.Victory != BattleVictory.None) break;

                yield return new WaitForSeconds(0.15f);
            }

            Finish();
        }

        void Finish()
        {
            resolved = true;
            playerActive = false;
            selected = null;
            Outcome = coordinator.BuildOutcome(request, state);
            RefreshAll();

            resultPanel.gameObject.SetActive(true);
            resultPanel.SetAsLastSibling();
            resultText.text = Outcome.Summary;
        }
    }
}
