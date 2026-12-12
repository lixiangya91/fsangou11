using System.Collections;
using FSangou11.Battle;
using FSangou11.Characters;
using FSangou11.Gameplay;
using FSangou11.Map;
using FSangou11.UI;
using UnityEngine;

namespace FSangou11.Core
{
    /// <summary>
    /// 画面流转与主循环：启动画面 → 主菜单 → 大地图；大地图内驱动逐势力回合阶段（玩家操作 / AI 代打），
    /// 并负责发起玩家战术战斗、存档与读档。
    /// </summary>
    public class SceneFlowController : MonoBehaviour
    {
        public static SceneFlowController Instance { get; private set; }

        Canvas canvas;
        FadeOverlay fade;
        Camera worldCamera;
        GameContext context;
        TurnManager turnManager;
        BattleCoordinator battles;
        AIExecutor aiExecutor;

        TitleScreen title;
        MainMenuScreen menu;
        FactionSelectScreen factionSelect;
        WorldMapScreen world;
        bool busy;

        bool running;
        bool endTurnRequested;
        bool battleActive;

        public bool IsBusy { get { return busy; } }
        public TurnManager GetTurnManager { get { return turnManager; } }

        public void Initialize(Canvas canvas, FadeOverlay fade, Camera camera, GameContext context)
        {
            Instance = this;
            this.canvas = canvas;
            this.fade = fade;
            this.worldCamera = camera;
            this.context = context;

            turnManager = new TurnManager(context);
            battles = new BattleCoordinator(context);
            aiExecutor = new AIExecutor(context, turnManager, battles);

            title = new GameObject("TitleScreen").AddComponent<TitleScreen>();
            title.transform.SetParent(transform, false);
            title.Build(canvas.transform);
            title.StartRequested += OnTitleStart;

            menu = new GameObject("MainMenuScreen").AddComponent<MainMenuScreen>();
            menu.transform.SetParent(transform, false);
            menu.Build(canvas.transform);
            menu.StartGameRequested += OnStartGame;
            menu.ContinueRequested += OnContinue;
            menu.QuitRequested += OnQuit;

            factionSelect = new GameObject("FactionSelectScreen").AddComponent<FactionSelectScreen>();
            factionSelect.transform.SetParent(transform, false);
            factionSelect.Build(canvas.transform);
            factionSelect.FactionChosen += OnFactionChosen;
            factionSelect.Cancelled += OnFactionCancelled;

            world = new GameObject("WorldMapScreen").AddComponent<WorldMapScreen>();
            world.transform.SetParent(transform, false);
            world.Setup(worldCamera, context, turnManager);
            world.Build(canvas.transform);

            fade.BringToFront();
            fade.SetImmediate(1f);
        }

        // ---------------------------------------------------------------- 标题 / 菜单

        public void ShowTitle()
        {
            StartCoroutine(ShowTitleRoutine());
        }

        IEnumerator ShowTitleRoutine()
        {
            title.Show();
            yield return StartCoroutine(fade.FadeTo(0f, 0.7f));
        }

        void OnTitleStart()
        {
            if (busy) return;
            StartCoroutine(GoToMenuRoutine());
        }

        IEnumerator GoToMenuRoutine()
        {
            busy = true;
            yield return StartCoroutine(fade.FadeTo(1f, 0.5f));
            title.Hide();
            menu.Show();
            yield return StartCoroutine(fade.FadeTo(0f, 0.5f));
            busy = false;
        }

        void OnStartGame()
        {
            if (busy) return;
            StartCoroutine(GoToFactionSelectRoutine());
        }

        void OnContinue()
        {
            if (busy) return;
            StartCoroutine(StartGameRoutine(true));
        }

        IEnumerator GoToFactionSelectRoutine()
        {
            busy = true;
            yield return StartCoroutine(fade.FadeTo(1f, 0.5f));
            menu.Hide();
            factionSelect.Show();
            yield return StartCoroutine(fade.FadeTo(0f, 0.5f));
            busy = false;
        }

        void OnFactionChosen(string factionId)
        {
            if (busy) return;
            context.ForcedPlayerFactionId = factionId;
            StartCoroutine(StartGameRoutine(false));
        }

        void OnFactionCancelled()
        {
            if (busy) return;
            StartCoroutine(BackToMenuRoutine());
        }

        IEnumerator BackToMenuRoutine()
        {
            busy = true;
            yield return StartCoroutine(fade.FadeTo(1f, 0.5f));
            factionSelect.Hide();
            menu.Show();
            yield return StartCoroutine(fade.FadeTo(0f, 0.5f));
            busy = false;
        }

        IEnumerator StartGameRoutine(bool load)
        {
            busy = true;
            yield return StartCoroutine(fade.FadeTo(1f, 0.6f));

            if (load)
            {
                context.ForcedPlayerFactionId = null;
                SaveData data = SaveSystem.Load();
                bool ok = data != null && SaveSystem.Apply(context, data);
                if (!ok)
                {
                    Debug.LogWarning("[SceneFlow] 读取存档失败，改为开始新游戏。");
                    context.Initialize();
                }
            }
            else
            {
                context.Initialize();
            }

            menu.Hide();
            factionSelect.Hide();
            world.Show();

            turnManager.Begin();
            running = true;
            StartCoroutine(TurnLoop());

            yield return StartCoroutine(fade.FadeTo(0f, 0.6f));
            busy = false;
        }

        // ---------------------------------------------------------------- 主回合循环

        IEnumerator TurnLoop()
        {
            while (running)
            {
                FactionState faction = turnManager.CurrentFaction;
                if (faction == null)
                {
                    running = false;
                    break;
                }

                world.RefreshDynamic();

                if (faction.IsPlayer)
                {
                    world.SetInputEnabled(true);
                    endTurnRequested = false;
                    while (!endTurnRequested && running) yield return null;
                    if (!running) break;
                    world.SetInputEnabled(false);
                    turnManager.CompleteCurrentPhase();
                }
                else
                {
                    world.SetInputEnabled(false);
                    yield return StartCoroutine(aiExecutor.RunFactionTurn(faction));
                    turnManager.CompleteCurrentPhase();
                }

                world.RefreshDynamic();
                if (context.PlayerFaction == null || !context.PlayerFaction.IsAlive)
                {
                    running = false;
                    world.ShowToast("我方势力已灭亡，游戏结束。", 8f);
                    break;
                }

                yield return null;
            }
        }

        /// <summary>玩家点击「结束回合」。</summary>
        public void RequestEndPlayerPhase()
        {
            if (!running || battleActive) return;
            if (turnManager == null || !turnManager.IsPlayerPhase) return;
            endTurnRequested = true;
        }

        /// <summary>玩家点击「存档」。</summary>
        public void RequestSave()
        {
            if (context == null) return;
            SaveData data = SaveSystem.Capture(context);
            bool ok = SaveSystem.Save(data);
            if (world != null) world.ShowToast(ok ? "存档已保存。" : "存档保存失败。");
        }

        // ---------------------------------------------------------------- 战斗

        /// <summary>玩家从城市面板发起出征。</summary>
        public void RequestPlayerAttack(CityState from, CityState target, GeneralData commander, int troops)
        {
            if (!running || battleActive) return;
            if (from == null || target == null) return;
            if (!turnManager.IsPlayerPhase) return;

            BattleRequest req = battles.BuildRequest(from, target, commander, troops, true);
            StartCoroutine(BattleRoutine(req));
        }

        IEnumerator BattleRoutine(BattleRequest req)
        {
            battleActive = true;
            world.SetInputEnabled(false);

            BattleState state = battles.CreateTacticalState(req, BattleSide.Attacker);
            if (state == null)
            {
                battleActive = false;
                world.SetInputEnabled(running && turnManager.IsPlayerPhase);
                world.ShowToast("无法发起战斗。");
                yield break;
            }

            BattleScreen screen = new GameObject("BattleScreen").AddComponent<BattleScreen>();
            screen.transform.SetParent(transform, false);
            screen.Setup(context, battles, req, state);
            screen.Build(canvas.transform);
            screen.Show();

            while (!screen.Finished) yield return null;

            BattleOutcome outcome = screen.Outcome;
            if (outcome != null) battles.ApplyOutcome(req, outcome);

            screen.Hide();
            Destroy(screen.gameObject);

            battleActive = false;
            world.SetInputEnabled(running && turnManager.IsPlayerPhase);
            world.RefreshDynamic();
        }

        void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
