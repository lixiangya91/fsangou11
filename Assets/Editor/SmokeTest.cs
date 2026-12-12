using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using FSangou11.Battle;
using FSangou11.Characters;
using FSangou11.Core;
using FSangou11.Gameplay;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FSangou11.EditorTools
{
    /// <summary>
    /// 批量模式运行时冒烟测试（无需打开 Unity 图形界面即可运行）。
    ///
    /// 入口一 RunAll（同步，配合 -batchmode -quit）：
    ///   载入场景 → 初始化 GameContext → 推进回合（内政 + AI + 战斗）→ 显式战术战斗 → 存档往返，
    ///   全程捕获异常/错误日志，并写出报告文件。
    ///
    /// 入口二 RunPlayMode（异步，配合 -batchmode 且【不带】-quit）：
    ///   真正进入播放模式拉起游戏引导（GameBootstrap/SceneFlow/UI），运行数秒捕获运行时异常后自动退出。
    ///
    /// 退出码：0 = 全部通过；1 = 有失败/捕获到异常。
    /// </summary>
    public static class SmokeTest
    {
        static readonly string[] SceneNames = { "Boot", "Title", "MainMenu", "WorldMap" };

        static readonly List<string> report = new List<string>();
        static readonly List<string> problems = new List<string>();
        static int failCount;
        static GameContext ctx;
        static int battleReports;
        static bool capturing;

        /// <summary>true = 由批量模式入口调用（结束后退出编辑器并设置退出码）；false = 编辑器菜单内运行（不退出）。</summary>
        internal static bool BatchExit;

        static string ReportPath
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "../smoke_test_report.txt")); }
        }

        // ================================================================ 入口一：无头全流程

        public static void RunAll()
        {
            BatchExit = true;
            ExecuteAll();
            Finish("RunAll（批量模式）");
        }

        /// <summary>无头全流程（编辑器菜单入口，不会退出编辑器）。</summary>
        [MenuItem("三国11/冒烟测试/无头全流程（战斗 + 存档）")]
        static void MenuRunHeadless()
        {
            BatchExit = false;
            ExecuteAll();
            Finish("无头全流程（编辑器内）");
        }

        /// <summary>播放模式冒烟（编辑器菜单入口，拉起游戏引导与 UI 后自动回到编辑模式）。</summary>
        [MenuItem("三国11/冒烟测试/播放模式冒烟（启动游戏）")]
        static void MenuRunPlay()
        {
            SessionState.SetBool(PlayWatcher.BatchKey, false);
            RunPlayModeInternal();
        }

        static void ExecuteAll()
        {
            report.Clear();
            problems.Clear();
            failCount = 0;
            battleReports = 0;
            BeginCapture();
            GameEventBus.Subscribe(GameEvents.BattleReport, OnBattleReport);

            Step("载入场景（缺失时自动生成）", LoadScenes);
            Step("初始化 GameContext", InitContext);
            Step("推进回合（内政 + AI + 战斗）", RunTurnLoop);
            Step("显式战术战斗（BattleEngine 全流程）", RunExplicitBattle);
            Step("存档往返（Capture/Save/Load/Apply）", RunSaveRoundTrip);

            GameEventBus.Unsubscribe(GameEvents.BattleReport, OnBattleReport);
            GameEventBus.Clear();
            EndCapture();
        }

        // ================================================================ 入口二：播放模式

        public static void RunPlayMode()
        {
            SessionState.SetBool(PlayWatcher.BatchKey, true);
            RunPlayModeInternal();
        }

        static void RunPlayModeInternal()
        {
            report.Clear();
            problems.Clear();
            failCount = 0;
            report.Add("== 播放模式冒烟：拉起 Boot 场景并运行数秒，捕获运行时异常 ==");

            try
            {
                EnsureScenes();
                Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity", OpenSceneMode.Single);
                if (!scene.IsValid()) throw new Exception("Boot 场景无效");
            }
            catch (Exception e)
            {
                report.Add("[FAIL] 打开 Boot 场景失败：" + e.Message);
                failCount++;
                Finish("RunPlayMode（预检失败）");
                return;
            }

            SessionState.SetBool(PlayWatcher.FlagKey, true);
            SessionState.SetFloat(PlayWatcher.FallbackKey, (float)EditorApplication.timeSinceStartup);
            SessionState.SetFloat(PlayWatcher.StartKey, 0f);
            EditorApplication.EnterPlaymode();
        }

        // ================================================================ 各步骤

        static void LoadScenes()
        {
            EnsureScenes();
            for (int i = 0; i < SceneNames.Length; i++)
            {
                string path = "Assets/Scenes/" + SceneNames[i] + ".unity";
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (!scene.IsValid()) throw new Exception("场景无效：" + path);
                report.Add("   场景 " + SceneNames[i] + " 载入成功（根对象 " + scene.rootCount + "）");
            }
        }

        static void EnsureScenes()
        {
            bool missing = false;
            for (int i = 0; i < SceneNames.Length; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/" + SceneNames[i] + ".unity") == null)
                {
                    missing = true;
                    break;
                }
            }
            if (missing) SceneGenerator.GenerateScenes();
            AssetDatabase.Refresh();
        }

        static void InitContext()
        {
            ctx = GameContext.EnsureCreated();
            ctx.Initialize();
            if (!ctx.IsReady) throw new Exception("GameContext.IsReady = false");
            if (ctx.Map == null) throw new Exception("地图为空");
            if (ctx.Cities.Count == 0) throw new Exception("城市列表为空");
            if (ctx.PlayerFaction == null) throw new Exception("玩家势力未解析：" + ctx.PlayerFactionId);

            report.Add("   地图格 " + ctx.Map.Count + " / 势力 " + ctx.Factions.Count
                + " / 城市 " + ctx.Cities.Count + " / 武将 " + ctx.Generals.Count);
        }

        static void RunTurnLoop()
        {
            TurnManager tm = new TurnManager(ctx);
            BattleCoordinator battles = new BattleCoordinator(ctx);
            AIExecutor ai = new AIExecutor(ctx, tm, battles);

            tm.Begin();
            int guard = 0;
            while (guard++ < 400)
            {
                FactionState cur = tm.CurrentFaction;
                if (cur == null) break;

                if (tm.IsPlayerPhase)
                {
                    TryPlayerDomestic(tm);
                }
                else
                {
                    IEnumerator e = ai.RunFactionTurn(cur);
                    while (e.MoveNext()) { }
                }
                tm.CompleteCurrentPhase();

                if (ctx.TurnNumber > 4) break;
            }

            report.Add("   推进至 " + ctx.Year + " 年 " + ctx.Month + " 月；BattleReport 事件 " + battleReports + " 次");
        }

        static void TryPlayerDomestic(TurnManager tm)
        {
            FactionState pf = ctx.PlayerFaction;
            if (pf == null) return;

            List<CityState> cities = ctx.GetCitiesOfFaction(pf.Id);
            for (int i = 0; i < cities.Count; i++)
            {
                CityState city = cities[i];
                for (int k = 0; k < city.GeneralIds.Count; k++)
                {
                    GeneralData g = ctx.Generals.Get(city.GeneralIds[k]);
                    if (g == null || !string.IsNullOrEmpty(g.AssignedTaskId)) continue;

                    DomesticResult r = tm.Domestic.Execute(ctx, city, g, DomesticCommand.DevelopFarm, "");
                    report.Add("   玩家内政(" + (r.Ok ? "成功" : "失败") + ")：" + r.Message);
                    return;
                }
            }
        }

        static void RunExplicitBattle()
        {
            CityState from;
            CityState target;
            if (!FindBattlePair(out from, out target)) throw new Exception("未找到可交战的相邻城市对");

            GeneralData commander = FindCommander(from);
            int commit = Mathf.Max(1000, from.Troops / 2);
            BattleCoordinator battles = new BattleCoordinator(ctx);
            BattleRequest req = battles.BuildRequest(from, target, commander, commit, true);

            report.Add("   交战：" + from.Name + " → " + target.Name + "（守军 " + target.Troops + "，投入 " + commit + "）");

            // 1) 自动结算（AI 与玩家共用同一套规则）
            BattleOutcome outcome = battles.AutoResolve(req);

            // 2) 手动推进一场，验证 BattleEngine 的移动/攻击/结束回合全流程
            BattleState st = battles.CreateState(req);
            if (st == null) throw new Exception("创建战场失败");
            BattleEngine engine = new BattleEngine(st);
            List<BattleUnit> attackers = st.UnitsOf(BattleSide.Attacker);
            if (attackers.Count == 0) throw new Exception("战场无攻方单位");
            List<HexCoordinates> reach = st.Reachable(attackers[0], 3);
            for (int i = 0; i < reach.Count; i++)
            {
                if (!reach[i].Equals(attackers[0].Tile)) { engine.MoveUnit(attackers[0], reach[i]); break; }
            }
            engine.Wait(attackers[0]);
            BattleAutoResolver.Resolve(st);
            if (st.Phase != BattlePhase.Resolved) throw new Exception("战斗未在限定回合内结束");

            // 3) 战果落地必须发布 BattleReport
            int before = battleReports;
            battles.ApplyOutcome(req, outcome);
            if (battleReports <= before) throw new Exception("ApplyOutcome 未发布 BattleReport 事件");

            report.Add("   战果：" + outcome.Summary.Replace("\n", " / "));
        }

        static void RunSaveRoundTrip()
        {
            string path = SaveSystem.SavePath;
            bool hadSave = File.Exists(path);
            string backup = hadSave ? File.ReadAllText(path) : null;

            try
            {
                SaveData data = SaveSystem.Capture(ctx);
                if (data.cities.Count == 0) throw new Exception("Capture 城市数为 0");
                if (!SaveSystem.Save(data)) throw new Exception("Save 返回 false");

                SaveData loaded = SaveSystem.Load();
                if (loaded == null) throw new Exception("Load 返回 null");
                if (loaded.cities.Count != data.cities.Count || loaded.generals.Count != data.generals.Count)
                    throw new Exception("Load 与 Capture 数量不一致");

                if (!SaveSystem.Apply(ctx, loaded)) throw new Exception("Apply 返回 false");
                if (!ctx.IsReady) throw new Exception("Apply 后上下文未就绪");

                report.Add("   存档往返：城市 " + loaded.cities.Count + " / 武将 " + loaded.generals.Count);
            }
            finally
            {
                if (hadSave) File.WriteAllText(path, backup);
                else if (File.Exists(path)) File.Delete(path);
            }
        }

        // ================================================================ 辅助

        static bool FindBattlePair(out CityState from, out CityState target)
        {
            from = null;
            target = null;
            int best = int.MaxValue;
            for (int i = 0; i < ctx.Cities.Count; i++)
            {
                CityState a = ctx.Cities[i];
                if (a.Type != BuildingType.City || a.IsNeutral) continue;
                for (int j = 0; j < ctx.Cities.Count; j++)
                {
                    CityState b = ctx.Cities[j];
                    if (b.Type != BuildingType.City || b.IsNeutral) continue;
                    if (b.FactionId == a.FactionId) continue;
                    int d = HexCoordinates.Distance(a.Coord, b.Coord);
                    if (d < best) { best = d; from = a; target = b; }
                }
            }
            return from != null && target != null;
        }

        static GeneralData FindCommander(CityState city)
        {
            for (int i = 0; i < city.GeneralIds.Count; i++)
            {
                GeneralData g = ctx.Generals.Get(city.GeneralIds[i]);
                if (g != null) return g;
            }
            return null;
        }

        // ================================================================ 日志捕获 / 报告

        static void BeginCapture()
        {
            if (capturing) return;
            Application.logMessageReceived += OnGlobalLog;
            capturing = true;
        }

        static void EndCapture()
        {
            if (!capturing) return;
            Application.logMessageReceived -= OnGlobalLog;
            capturing = false;
        }

        static void OnGlobalLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            {
                if (IsEditorNoise(stackTrace)) return;
                problems.Add("[" + type + "] " + condition + "\n" + stackTrace);
            }
        }

        /// <summary>过滤 Unity 编辑器自身（如资源搜索索引 SearchDatabase）启动时的内部异常，与本游戏无关。</summary>
        internal static bool IsEditorNoise(string stackTrace)
        {
            if (string.IsNullOrEmpty(stackTrace)) return false;
            return stackTrace.Contains("UnityEditor.Search") || stackTrace.Contains("SearchInit");
        }

        static void OnBattleReport(object payload)
        {
            battleReports++;
        }

        /// <summary>供 PlayWatcher 记录播放模式期间捕获到的问题。</summary>
        internal static void AddProblem(string text)
        {
            problems.Add(text);
        }

        static void Step(string name, Action body)
        {
            int before = problems.Count;
            try
            {
                body();
                if (problems.Count > before)
                {
                    failCount++;
                    report.Add("[FAIL] " + name + "（执行中产生 " + (problems.Count - before) + " 条异常/错误）");
                }
                else
                {
                    report.Add("[PASS] " + name);
                }
            }
            catch (Exception e)
            {
                failCount++;
                report.Add("[FAIL] " + name + " : " + e.GetType().Name + " - " + e.Message);
            }
        }

        internal static void Finish(string title)
        {
            bool pass = failCount == 0 && problems.Count == 0;

            List<string> lines = new List<string>();
            lines.Add("===== 三国志11 六边形版 · 运行时冒烟测试报告 =====");
            lines.Add("入口：" + title);
            lines.Add("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            lines.Add("结果：" + (pass ? "PASS ✅" : "FAIL ❌"));
            lines.Add("");
            lines.AddRange(report);

            if (problems.Count > 0)
            {
                lines.Add("");
                lines.Add("-- 捕获到的异常/错误（" + problems.Count + "）--");
                lines.AddRange(problems);
            }

            string text = string.Join("\n", lines.ToArray());
            Debug.Log(text);
            try { File.WriteAllText(ReportPath, text); }
            catch (Exception e) { Debug.LogWarning("[SmokeTest] 写报告失败：" + e.Message); }

            if (BatchExit) EditorApplication.Exit(pass ? 0 : 1);
        }
    }

    /// <summary>
    /// 播放模式看门狗：进入播放模式会触发域重载，静态字段被重置；
    /// 该 [InitializeOnLoad] 类会在重载后重新挂载回调，等待游戏引导运行数秒后写报告并退出编辑器。
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayWatcher
    {
        internal const string FlagKey = "FS11.Smoke.Playing";
        internal const string FallbackKey = "FS11.Smoke.Fallback";
        internal const string StartKey = "FS11.Smoke.Start";
        internal const string BatchKey = "FS11.Smoke.Batch";

        const float PlaySeconds = 8f;
        const float EnterTimeout = 60f;

        static PlayWatcher()
        {
            if (!SessionState.GetBool(FlagKey, false)) return;

            SmokeTest.BatchExit = SessionState.GetBool(BatchKey, false);
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            Debug.Log("[SmokeTest] 播放模式看门狗已挂载。");
        }

        static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
            {
                if (SmokeTest.IsEditorNoise(stackTrace)) return;
                SmokeTest.AddProblem("[" + type + "] " + condition + "\n" + stackTrace);
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                float fallback = SessionState.GetFloat(FallbackKey, 0f);
                if (fallback > 0f && EditorApplication.timeSinceStartup - fallback > EnterTimeout)
                {
                    Cleanup();
                    SmokeTest.AddProblem("进入播放模式超时（" + EnterTimeout + "s）。");
                    FinishPlay();
                }
                return;
            }

            float start = SessionState.GetFloat(StartKey, 0f);
            if (start <= 0f)
            {
                SessionState.SetFloat(StartKey, (float)EditorApplication.timeSinceStartup);
                return;
            }

            if (EditorApplication.timeSinceStartup - start < PlaySeconds) return;

            Cleanup();
            FinishPlay();
        }

        static void FinishPlay()
        {
            SmokeTest.Finish("播放模式冒烟");
            if (!SmokeTest.BatchExit) EditorApplication.ExitPlaymode();
        }

        static void Cleanup()
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            SessionState.SetBool(FlagKey, false);
            SessionState.SetFloat(FallbackKey, 0f);
            SessionState.SetFloat(StartKey, 0f);
        }
    }
}
