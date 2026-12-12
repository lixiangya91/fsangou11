using System.IO;
using FSangou11.Art;
using FSangou11.Core;
using FSangou11.Hex;
using FSangou11.Map;
using UnityEditor;
using UnityEngine;

namespace FSangou11.EditorTools
{
    /// <summary>
    /// 离线渲染大地图预览截图（批量模式运行，需带 GPU，勿加 -nographics）。
    /// 输出：Screenshots/map_overview.png（全图）与 Screenshots/map_closeup.png（山河局部）。
    /// </summary>
    public static class MapPreviewTool
    {
        const int ShotWidth = 1600;
        const int ShotHeight = 900;

        public static void CaptureBatch()
        {
            int exit = 0;
            try
            {
                CaptureInternal();
            }
            catch (System.Exception e)
            {
                Debug.LogError("[MapPreviewTool] 渲染失败：" + e);
                exit = 1;
            }

            if (Application.isBatchMode) EditorApplication.Exit(exit);
        }

        static void CaptureInternal()
        {
            GameContext ctx = GameContext.EnsureCreated();
            ctx.Initialize();
            if (ctx.Map == null) throw new System.Exception("地图为空");

            Shader terrainShader = Shader.Find("FSangou11/HexTerrain");
            Debug.Log("[MapPreviewTool] 地形着色器=" + (terrainShader != null ? terrainShader.name : "缺失"));

            string dir = Path.Combine(Application.dataPath, "../Screenshots");
            Directory.CreateDirectory(dir);

            SetupLighting();

            // 地图网格 + 山体立绘装饰层（放到与运行时一致的分层结构里）
            GameObject root = new GameObject("PreviewMapRoot");
            HexMapRenderer renderer = root.AddComponent<HexMapRenderer>();
            Material terrainMat = MaterialFactory.CreateTerrainMaterial();
            renderer.Render(ctx.Map, terrainMat);

            GameObject decoGo = new GameObject("MapDecorations");
            decoGo.transform.SetParent(root.transform, false);
            MapDecorationLayer deco = decoGo.AddComponent<MapDecorationLayer>();
            decoRef = deco;

            Camera cam = CreateCamera();
            deco.Build(ctx.Map, cam);
            Debug.Log("[MapPreviewTool] 地形装饰完成，立绘=" + deco.DecorationCount);

            Bounds bounds = MapBounds(ctx.Map);

            // ---- 全图 ----
            float span = Mathf.Max(bounds.size.x, bounds.size.z);
            Render(cam, bounds.center, span * 1.28f, Mathf.Min(3000f, span * 4f), 60f, 0f,
                Path.Combine(dir, "map_overview.png"));

            // ---- 山河局部（优先取河流附近且有山的格子）----
            HexCoordinates focus = FindScenicFocus(ctx.Map);
            Vector3 focusPos = focus.ToWorld(HexMetrics.OuterRadius, 0f);
            Render(cam, focusPos, 48f, 400f, 60f, 0f, Path.Combine(dir, "map_closeup.png"));

            // ---- 河流俯视（近正上方，用于判断河道宽度与高光）----
            Render(cam, focusPos, 42f, 400f, 88f, 0f, Path.Combine(dir, "river_topdown.png"));

            // ---- 低角度斜视（验证可旋转立体视角与台地/山体的立体感）----
            Render(cam, focusPos, 62f, 500f, 34f, 24f, Path.Combine(dir, "map_3d.png"));

            // ---- 四季对比（同一机位：套用季节配色 + 天光 + 立绘调色）----
            for (int i = 0; i < 4; i++)
            {
                Season season = (Season)i;
                SeasonInfo.ApplyToMaterial(terrainMat, season);
                SeasonInfo.ApplyToEnvironment(season, cam, previewSun);
                deco.ApplySeason(season);
                Render(cam, focusPos, 52f, 520f, 42f, 0f,
                    Path.Combine(dir, "season_" + SeasonInfo.Key(season) + ".png"));
                Debug.Log("[MapPreviewTool] 季节=" + SeasonInfo.DisplayName(season));
            }

            Object.DestroyImmediate(root);
            Object.DestroyImmediate(cam.gameObject);
            Debug.Log("[MapPreviewTool] 截图输出完成 → " + dir);
        }

        /// <summary>
        /// 建立受光管线所需的真实光照：方向光（软阴影）+ 平坦环境光 + 强制开启阴影。
        /// 批量渲染时质量档位可能关闭阴影，故必须显式设置 QualitySettings.shadows 与 light.shadows。
        /// </summary>
        static Light previewSun;

        static Light SetupLighting()
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowDistance = 600f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.47f, 0.52f);   // 天光灰蓝
            RenderSettings.ambientIntensity = 1f;

            GameObject lightGo = new GameObject("PreviewDirectionalLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.00f, 0.97f, 0.90f);   // 略暖阳光
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            light.shadowBias = 0.04f;
            light.shadowNormalBias = 0.4f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            previewSun = light;
            return light;
        }

        static Camera CreateCamera()
        {
            GameObject go = new GameObject("PreviewCamera");
            Camera cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f, 1f);   // 天蓝底
            cam.fieldOfView = 45f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 3000f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            return cam;
        }

        static Bounds MapBounds(HexMap map)
        {
            bool init = false;
            Bounds b = new Bounds();
            foreach (HexCell cell in map.Cells)
            {
                Vector3 p = cell.Coordinates.ToWorld(HexMetrics.OuterRadius, cell.TopY);
                if (!init) { b = new Bounds(p, Vector3.zero); init = true; }
                else b.Encapsulate(p);
            }
            return b;
        }

        /// <summary>找一个「附近有河流、近处又有山」的格子作为近距离镜头焦点。</summary>
        static HexCoordinates FindScenicFocus(HexMap map)
        {
            HexCoordinates best = new HexCoordinates(0, 0);
            int bestScore = -1;
            foreach (HexCell cell in map.Cells)
            {
                if (cell.Terrain != TerrainType.River) continue;

                int mountains = 0;
                int rivers = 0;
                for (int q = -4; q <= 4; q++)
                {
                    for (int r = -4; r <= 4; r++)
                    {
                        HexCell n = map.Get(cell.Coordinates.q + q, cell.Coordinates.r + r);
                        if (n == null) continue;
                        if (n.Terrain == TerrainType.Mountain) mountains++;
                        if (n.Terrain == TerrainType.River) rivers++;
                    }
                }

                int score = mountains * 2 + rivers;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = cell.Coordinates;
                }
            }
            return best;
        }

        static MapDecorationLayer decoRef;

        static void Render(Camera cam, Vector3 focus, float distance, float farClip, float pitch, float yaw, string path)
        {
            cam.farClipPlane = farClip;
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = focus + (rot * Vector3.back) * distance;
            // 让阴影距离覆盖当前镜头：远景全图与近景局部都能看到实时阴影。
            QualitySettings.shadowDistance = distance + 150f;
            if (decoRef != null) decoRef.FaceCamera();   // 批量渲染不跑 LateUpdate，手动让树丛朝向相机

            RenderTexture rt = new RenderTexture(ShotWidth, ShotHeight, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(ShotWidth, ShotHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ShotWidth, ShotHeight), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);

            Debug.Log("[MapPreviewTool] 写出 " + path + "（focus=" + focus + " dist=" + distance + "）");
        }
    }
}
