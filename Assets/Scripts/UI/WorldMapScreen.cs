using FSangou11.Core;
using FSangou11.Gameplay;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FSangou11.UI
{
    /// <summary>大地图画面：构建六边形地图、相机、HUD、标签与城市面板。</summary>
    public class WorldMapScreen : UIScreen
    {
        Camera cam;
        GameContext ctx;
        TurnManager turnManager;

        GameObject mapRoot;
        HexMapRenderer mapRenderer;
        HexMapCamera cameraController;
        WorldMapHud hud;
        MapLabelLayer labels;
        MapDecorationLayer decorations;
        CityPanel cityPanel;
        Material terrainMaterial;
        Light sunLight;

        bool mapBuilt;
        bool labelsBuilt;
        bool inputEnabled = true;

        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;
            if (cameraController != null) cameraController.ControlsEnabled = value;
        }

        /// <summary>战果落地 / 回合推进后刷新 HUD 与城市标签配色。</summary>
        public void RefreshDynamic()
        {
            if (labels != null) labels.RefreshColors(ctx);
            if (hud != null) hud.Refresh();
        }

        public void ShowToast(string message, float duration = 4f)
        {
            if (hud != null) hud.ShowToast(message, duration);
        }

        public void Setup(Camera camera, GameContext context, TurnManager turnManager)
        {
            cam = camera;
            ctx = context;
            this.turnManager = turnManager;
        }

        protected override void OnBuild(RectTransform root)
        {
            hud = new GameObject("WorldMapHud").AddComponent<WorldMapHud>();
            hud.transform.SetParent(transform, false);
            hud.Setup(ctx, turnManager);
            hud.Build(root);

            labels = new GameObject("MapLabels").AddComponent<MapLabelLayer>();
            labels.transform.SetParent(transform, false);
            labels.Setup(cam);
            labels.Build(root);

            cityPanel = new GameObject("CityPanel").AddComponent<CityPanel>();
            cityPanel.transform.SetParent(transform, false);
            cityPanel.Setup(ctx, turnManager);
            cityPanel.Build(root);
            cityPanel.AttackRequested += OnAttackRequested;
            GameEventBus.Subscribe(GameEvents.MonthAdvanced, OnMonthAdvanced);
        }

        void OnMonthAdvanced(object payload)
        {
            ApplySeason();
        }

        void OnDestroy()
        {
            GameEventBus.Unsubscribe(GameEvents.MonthAdvanced, OnMonthAdvanced);
        }

        /// <summary>按当前游戏月份套用季节外观（地形配色、天光、立绘调色）。</summary>
        void ApplySeason()
        {
            if (ctx == null) return;
            Art.Season season = Art.SeasonInfo.FromMonth(ctx.Month);
            Art.SeasonInfo.ApplyToMaterial(terrainMaterial, season);
            Art.SeasonInfo.ApplyToEnvironment(season, cam, sunLight);
            if (decorations != null) decorations.ApplySeason(season);
        }

        void OnAttackRequested(CityState from, CityState target, Characters.GeneralData commander, int troops)
        {
            if (SceneFlowController.Instance == null) return;
            SceneFlowController.Instance.RequestPlayerAttack(from, target, commander, troops);
        }

        protected override void OnShow()
        {
            EnsureMap();

            if (!labelsBuilt)
            {
                labels.BuildLabels(ctx);
                labelsBuilt = true;
            }

            hud.Show();
            labels.Show();
            hud.Refresh();
            if (cameraController != null) cameraController.ControlsEnabled = true;
        }

        protected override void OnHide()
        {
            if (hud != null) hud.Hide();
            if (labels != null) labels.Hide();
            if (cityPanel != null) cityPanel.Hide();
            if (cameraController != null) cameraController.ControlsEnabled = false;
        }

        void EnsureMap()
        {
            if (mapBuilt || ctx == null || ctx.Map == null) return;
            mapBuilt = true;

            sunLight = EnsureLighting();

            mapRoot = new GameObject("HexMapRoot");
            mapRenderer = mapRoot.AddComponent<HexMapRenderer>();
            terrainMaterial = Art.MaterialFactory.CreateTerrainMaterial();
            mapRenderer.Render(ctx.Map, terrainMaterial);

            if (cam != null)
            {
                cameraController = cam.GetComponent<HexMapCamera>();
                if (cameraController == null) cameraController = cam.gameObject.AddComponent<HexMapCamera>();

                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f, 1f);   // 天蓝底
                cam.fieldOfView = 45f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 1400f;

                Bounds bounds = ComputeWorldBounds();
                Vector3 center = bounds.center;
                center.y = 0f;
                float span = Mathf.Max(bounds.size.x, bounds.size.z);

                cameraController.FocusMin = new Vector2(bounds.min.x - 4f, bounds.min.z - 4f);
                cameraController.FocusMax = new Vector2(bounds.max.x + 4f, bounds.max.z + 4f);
                cameraController.Distance = Mathf.Clamp(span * 1.15f, 16f, 280f);
                cameraController.SnapToFocus(center);
            }

            decorations = new GameObject("MapDecorations").AddComponent<MapDecorationLayer>();
            decorations.transform.SetParent(transform, false);
            decorations.Build(ctx.Map, cam);

            ApplySeason();
        }

        /// <summary>
        /// 建立受光管线所需光照：方向光（软阴影）+ 平坦环境光，并强制开启实时阴影。
        /// </summary>
        Light EnsureLighting()
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 320f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.47f, 0.52f);   // 天光灰蓝
            RenderSettings.ambientIntensity = 1f;

            GameObject lightGo = new GameObject("MapDirectionalLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.00f, 0.97f, 0.90f);   // 略暖阳光
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.4f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return light;
        }

        Bounds ComputeWorldBounds()
        {
            bool hasValue = false;
            Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (HexCell cell in ctx.Map.Cells)
            {
                Vector3 p = cell.Coordinates.ToWorld(HexMetrics.OuterRadius, 0f);
                if (!hasValue)
                {
                    bounds = new Bounds(p, Vector3.zero);
                    hasValue = true;
                }
                else
                {
                    bounds.Encapsulate(p);
                }
            }
            return bounds;
        }

        void Update()
        {
            if (!IsVisible || ctx == null || !mapBuilt || !inputEnabled) return;
            if (cityPanel != null && cityPanel.IsVisible) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (Input.GetMouseButtonDown(0))
            {
                HexCell cell;
                if (HexPicker.TryPick(cam, ctx.Map, Input.mousePosition, 0f, out cell))
                {
                    CityState city = ctx.GetCityAt(cell.Coordinates);
                    if (city != null && cityPanel != null) cityPanel.ShowCity(city);
                }
            }
        }
    }
}
