using System.Collections.Generic;
using UnityEngine;
using FSangou11.Art;
using FSangou11.Hex;

namespace FSangou11.Map
{
    /// <summary>
    /// 地貌装饰层：为每种陆地地形稀疏散布对应的「水墨立绘」（始终朝向相机）。
    /// 山川河谷的立体起伏已由 HexTerrainField 连续高度场直接烘焙进地形网格；
    /// 水 / 浅滩 / 河流由水面着色器表现，本层不生成立绘。
    /// </summary>
    public class MapDecorationLayer : MonoBehaviour
    {
        /// <summary>本层生成的立绘数量（原 TreeCount）。</summary>
        public int DecorationCount { get { return features.Count; } }

        HexMap map;
        Camera cam;
        Material spriteMaterial;
        TerrainDecor[] decors;
        readonly List<Transform> features = new List<Transform>();
        readonly List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        Color seasonTint = Color.white;

        /// <summary>某种地形的立绘配置：变体贴图 + 稀疏密度 + 缩放区间。</summary>
        class TerrainDecor
        {
            public Sprite[] sprites;
            public int divisor;      // 每 divisor 格放一个（稀疏化）
            public float scaleMin;
            public float scaleMax;
        }

        public void Build(HexMap hexMap, Camera camera)
        {
            Clear();
            map = hexMap;
            cam = camera;
            if (map == null) return;
            BuildDecorSprites();
            BuildFeatures();
        }

        void BuildDecorSprites()
        {
            if (spriteMaterial == null) spriteMaterial = MaterialFactory.CreateTerrainSpriteMaterial();

            decors = new TerrainDecor[(int)TerrainType.River + 1];
            Register(TerrainType.Plain, 8, 1.40f, 1.90f);
            Register(TerrainType.Grassland, 5, 1.40f, 1.90f);
            Register(TerrainType.Forest, 2, 1.10f, 1.70f);
            Register(TerrainType.Hill, 4, 1.50f, 2.00f);
            Register(TerrainType.Mountain, 4, 1.15f, 1.60f);
            Register(TerrainType.Desert, 6, 1.50f, 2.00f);
            Register(TerrainType.Marsh, 5, 1.50f, 2.00f);
            Register(TerrainType.Wasteland, 6, 1.40f, 1.90f);
        }

        void Register(TerrainType type, int divisor, float scaleMin, float scaleMax)
        {
            Sprite[] arr = new Sprite[3];
            bool any = false;
            for (int i = 0; i < arr.Length; i++)
            {
                arr[i] = ProceduralArt.TerrainFeatureSprite(type, i);
                if (arr[i] != null) any = true;
            }
            decors[(int)type] = any
                ? new TerrainDecor { sprites = arr, divisor = divisor, scaleMin = scaleMin, scaleMax = scaleMax }
                : null;
        }

        void BuildFeatures()
        {
            foreach (HexCell cell in map.Cells)
            {
                TerrainDecor d = decors[(int)cell.Terrain];
                if (d == null) continue;

                HexCoordinates coord = cell.Coordinates;
                int hash = coord.q * 73856093 ^ coord.r * 19349663;
                hash &= 0x7fffffff;
                if (hash % d.divisor != 0) continue;    // 稀疏化：避免 4 万格全铺

                Vector3 pos = coord.ToWorld(HexMetrics.OuterRadius, 0f);
                // 每格错开一点，避免整齐排列
                pos.x += ((hash % 100) / 100f - 0.5f) * 0.35f;
                pos.z += (((hash / 100) % 100) / 100f - 0.5f) * 0.35f;
                pos.y = HexTerrainField.HeightAt(map, pos.x, pos.z);

                Sprite sprite = d.sprites[hash % d.sprites.Length];
                if (sprite == null) sprite = d.sprites[0];

                GameObject go = new GameObject("Deco_" + cell.Terrain);
                go.transform.SetParent(transform, false);
                go.transform.position = pos;
                if (cam != null) go.transform.rotation = cam.transform.rotation;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = spriteMaterial;
                float t = (hash % 89) / 89f;
                float scale = Mathf.Lerp(d.scaleMin, d.scaleMax, t);
                go.transform.localScale = new Vector3(scale, scale, scale);
                float shade = 0.86f + ((hash / 7) % 23) / 23f * 0.22f;
                Color baseColor = new Color(shade, shade, shade, 1f);
                sr.color = Multiply(baseColor, seasonTint);

                features.Add(go.transform);
                spriteRenderers.Add(sr);
                baseColors.Add(baseColor);
            }
        }

        void LateUpdate()
        {
            FaceCamera();
        }

        /// <summary>让立绘朝向相机（运行时由 LateUpdate 每帧调用；批量预览渲染时手动调用）。</summary>
        public void FaceCamera()
        {
            if (cam == null || features.Count == 0) return;
            Quaternion rot = cam.transform.rotation;
            for (int i = 0; i < features.Count; i++)
            {
                if (features[i] != null) features[i].rotation = rot;
            }
        }

        /// <summary>套用季节外观：立绘随时令变色（秋转金黄枯黄、冬偏冷），并驱动共享材质的枯黄混色。</summary>
        public void ApplySeason(Season season)
        {
            seasonTint = SeasonInfo.DecorationTint(season);
            for (int i = 0; i < spriteRenderers.Count; i++)
            {
                if (spriteRenderers[i] == null) continue;
                spriteRenderers[i].color = Multiply(baseColors[i], seasonTint);
            }
            SeasonInfo.ApplyToSpriteMaterial(spriteMaterial, season);
        }

        static Color Multiply(Color a, Color b)
        {
            return new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a);
        }

        void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }
            features.Clear();
            spriteRenderers.Clear();
            baseColors.Clear();
        }

        void OnDestroy()
        {
            Clear();
        }
    }
}
