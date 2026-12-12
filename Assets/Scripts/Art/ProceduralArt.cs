using System.Collections.Generic;
using UnityEngine;
using FSangou11.Hex;

namespace FSangou11.Art
{
    public enum ResourceIcon
    {
        Gold = 0,
        Food = 1,
        Troops = 2,
        Morale = 3,
        Durability = 4,
        City = 5,
        General = 6,
        Turn = 7
    }

    /// <summary>程序化生成占位美术（贴图 / 精灵 / 立绘 / 旗帜 / 图标）。全部由代码绘制，无版权素材。</summary>
    public static class ProceduralArt
    {
        static readonly Dictionary<string, Texture2D> texCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        public static Texture2D SolidTexture(Color color)
        {
            string key = "solid_" + ColorUtility.ToHtmlStringRGBA(color);
            Texture2D cached;
            if (texCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            texCache[key] = tex;
            return tex;
        }

        public static Sprite SolidSprite(Color color)
        {
            string key = "solidspr_" + ColorUtility.ToHtmlStringRGBA(color);
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached)) return cached;

            Sprite sprite = Sprite.Create(SolidTexture(color), new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 100f);
            spriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>圆角矩形（九宫格可拉伸）。</summary>
        public static Sprite RoundedRectSprite(int size, int radius, Color fill, Color border, int borderWidth)
        {
            string key = "rr_" + size + "_" + radius + "_" + borderWidth + "_" +
                         ColorUtility.ToHtmlStringRGBA(fill) + "_" + ColorUtility.ToHtmlStringRGBA(border);
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px0 = x + 0.5f - half;
                    float py0 = y + 0.5f - half;
                    float qx = Mathf.Abs(px0) - (half - radius);
                    float qy = Mathf.Abs(py0) - (half - radius);
                    float ox = Mathf.Max(qx, 0f);
                    float oy = Mathf.Max(qy, 0f);
                    float outside = Mathf.Sqrt(ox * ox + oy * oy);
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float sdf = outside + inside - radius;

                    Color c;
                    if (sdf > 0f) c = new Color(0f, 0f, 0f, 0f);
                    else if (sdf > -borderWidth) c = border;
                    else c = fill;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float b = radius + borderWidth;
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f,
                0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            spriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>圆形图标底 + 符号。</summary>
        public static Sprite IconSprite(ResourceIcon kind, int size = 48, Color? tintOverride = null)
        {
            string key = "icon_" + kind + "_" + size + "_" + (tintOverride.HasValue ? ColorUtility.ToHtmlStringRGBA(tintOverride.Value) : "auto");
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0f, 0f, 0f, 0f);

            Color baseColor = tintOverride.HasValue ? tintOverride.Value : IconBaseColor(kind);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float r = size * 0.44f;

            FillCircle(px, size, cx, cy, r, baseColor);
            FillCircle(px, size, cx, cy, r * 0.82f, Color.Lerp(baseColor, Color.white, 0.18f));

            Color sym = Color.Lerp(baseColor, Color.black, 0.55f);
            DrawIconSymbol(px, size, kind, sym);

            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            spriteCache[key] = sprite;
            return sprite;
        }

        static Color IconBaseColor(ResourceIcon kind)
        {
            switch (kind)
            {
                case ResourceIcon.Gold: return new Color(0.90f, 0.75f, 0.30f);
                case ResourceIcon.Food: return new Color(0.72f, 0.55f, 0.28f);
                case ResourceIcon.Troops: return new Color(0.42f, 0.50f, 0.62f);
                case ResourceIcon.Morale: return new Color(0.66f, 0.45f, 0.72f);
                case ResourceIcon.Durability: return new Color(0.60f, 0.55f, 0.50f);
                case ResourceIcon.City: return new Color(0.72f, 0.62f, 0.42f);
                case ResourceIcon.General: return new Color(0.70f, 0.35f, 0.33f);
                case ResourceIcon.Turn: return new Color(0.45f, 0.62f, 0.55f);
                default: return Color.gray;
            }
        }

        static void DrawIconSymbol(Color[] px, int size, ResourceIcon kind, Color sym)
        {
            float s = size;
            switch (kind)
            {
                case ResourceIcon.Gold:
                    FillCircle(px, size, s * 0.5f, s * 0.5f, s * 0.20f, sym);
                    FillRect(px, size, s * 0.46f, s * 0.28f, s * 0.54f, s * 0.72f, sym);
                    break;
                case ResourceIcon.Food:
                    FillRect(px, size, s * 0.48f, s * 0.26f, s * 0.52f, s * 0.70f, sym);
                    FillCircle(px, size, s * 0.38f, s * 0.62f, s * 0.10f, sym);
                    FillCircle(px, size, s * 0.62f, s * 0.60f, s * 0.10f, sym);
                    break;
                case ResourceIcon.Troops:
                    FillRect(px, size, s * 0.32f, s * 0.34f, s * 0.68f, s * 0.72f, sym);
                    FillCircle(px, size, s * 0.5f, s * 0.72f, s * 0.18f, sym);
                    break;
                case ResourceIcon.Morale:
                    FillRect(px, size, s * 0.34f, s * 0.26f, s * 0.40f, s * 0.74f, sym);
                    FillRect(px, size, s * 0.40f, s * 0.62f, s * 0.72f, s * 0.74f, sym);
                    break;
                case ResourceIcon.Durability:
                    FillRect(px, size, s * 0.30f, s * 0.30f, s * 0.70f, s * 0.70f, sym);
                    FillRect(px, size, s * 0.46f, s * 0.30f, s * 0.54f, s * 0.70f, baseWhite);
                    break;
                case ResourceIcon.City:
                    FillRect(px, size, s * 0.28f, s * 0.30f, s * 0.72f, s * 0.60f, sym);
                    FillRect(px, size, s * 0.34f, s * 0.60f, s * 0.42f, s * 0.74f, sym);
                    FillRect(px, size, s * 0.58f, s * 0.60f, s * 0.66f, s * 0.74f, sym);
                    break;
                case ResourceIcon.General:
                    FillCircle(px, size, s * 0.5f, s * 0.62f, s * 0.14f, sym);
                    FillRect(px, size, s * 0.30f, s * 0.26f, s * 0.70f, s * 0.50f, sym);
                    break;
                case ResourceIcon.Turn:
                    FillCircle(px, size, s * 0.5f, s * 0.5f, s * 0.30f, sym);
                    FillCircle(px, size, s * 0.5f, s * 0.5f, s * 0.22f, baseWhite);
                    FillRect(px, size, s * 0.48f, s * 0.50f, s * 0.52f, s * 0.72f, sym);
                    FillRect(px, size, s * 0.50f, s * 0.48f, s * 0.68f, s * 0.52f, sym);
                    break;
            }
        }

        static readonly Color baseWhite = new Color(1f, 1f, 1f, 0.92f);

        static void FillCircle(Color[] px, int size, float cx, float cy, float radius, Color color)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + radius));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + radius));
            float r2 = radius * radius;
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r2) px[y * size + x] = color;
                }
            }
        }

        static void FillRect(Color[] px, int size, float x0f, float y0f, float x1f, float y1f, Color color)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(x0f));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(x1f) - 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(y0f));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(y1f) - 1);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    px[y * size + x] = color;
                }
            }
        }

        /// <summary>正六边形（尖顶）精灵：填充白色 + 深色描边，供 Image.color 着色。</summary>
        public static Sprite HexagonSprite(Color fill, Color border, int borderWidth = 3, int size = 128)
        {
            string key = "hex_" + size + "_" + borderWidth + "_" +
                         ColorUtility.ToHtmlStringRGBA(fill) + "_" + ColorUtility.ToHtmlStringRGBA(border);
            Sprite cached;
            if (spriteCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];

            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float r = size * 0.5f - 2f;
            float shrink = Mathf.Max(0.05f, 1f - borderWidth / r);

            Vector2[] outer = new Vector2[6];
            Vector2[] inner = new Vector2[6];
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (60f * i - 30f);
                float cos = Mathf.Cos(a);
                float sin = Mathf.Sin(a);
                outer[i] = new Vector2(cx + r * cos, cy + r * sin);
                inner[i] = new Vector2(cx + r * shrink * cos, cy + r * shrink * sin);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Color c;
                    if (!PointInConvex(p, outer)) c = new Color(0f, 0f, 0f, 0f);
                    else if (!PointInConvex(p, inner)) c = border;
                    else c = fill;
                    px[y * size + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
            spriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>凸多边形点包含测试（顶点按逆时针给出）。</summary>
        static bool PointInConvex(Vector2 p, Vector2[] v)
        {
            for (int i = 0; i < v.Length; i++)
            {
                Vector2 a = v[i];
                Vector2 b = v[(i + 1) % v.Length];
                float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
                if (cross < 0f) return false;
            }
            return true;
        }

        /// <summary>程序化武将立绘占位：渐变背景 + 头肩剪影。</summary>
        public static Sprite PortraitSprite(string key, Color theme)
        {
            string cacheKey = "portrait_" + key;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int w = 128;
            int h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];

            Color dark = Color.Lerp(theme, Color.black, 0.55f);
            Color light = Color.Lerp(theme, Color.white, 0.22f);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color bg = Color.Lerp(dark, light, v);
                for (int x = 0; x < w; x++) px[y * w + x] = bg;
            }

            Color silhouette = Color.Lerp(theme, Color.black, 0.72f);
            float cx = w * 0.5f;
            float headR = w * 0.20f;
            float headCy = h * 0.70f;
            float bodyCy = h * 0.24f;
            float rx = w * 0.36f;
            float ry = h * 0.32f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - cx;
                    float dyHead = y + 0.5f - headCy;
                    bool inHead = (dx * dx + dyHead * dyHead) <= headR * headR;

                    float bx = dx / rx;
                    float by = (y + 0.5f - bodyCy) / ry;
                    bool inBody = (bx * bx + by * by) <= 1f;

                    if ((inHead || inBody) && (y + 0.5f) <= headCy + headR)
                    {
                        px[y * w + x] = silhouette;
                    }
                }
            }

            Texture2D t = tex;
            t.SetPixels(px);
            t.Apply();
            t.name = cacheKey;
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;

            Sprite sprite = Sprite.Create(t, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            spriteCache[cacheKey] = sprite;
            return sprite;
        }

        /// <summary>势力旗帜占位。</summary>
        public static Sprite BannerSprite(Color factionColor)
        {
            string cacheKey = "banner_" + ColorUtility.ToHtmlStringRGBA(factionColor);
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int w = 64;
            int h = 80;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];
            Color border = Color.Lerp(factionColor, Color.black, 0.5f);
            Color inner = Color.Lerp(factionColor, Color.white, 0.10f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool isBorder = x < 3 || x >= w - 3 || y < 3 || y >= h - 3;
                    px[y * w + x] = isBorder ? border : inner;
                }
            }
            FillCircle(px, w, w * 0.5f, h * 0.6f, w * 0.22f, Color.Lerp(factionColor, Color.black, 0.75f));
            // 顶部挂杆缺口示意
            for (int y = h - 4; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color(border.r, border.g, border.b, 0.6f);

            tex.SetPixels(px);
            tex.Apply();
            tex.name = cacheKey;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            spriteCache[cacheKey] = sprite;
            return sprite;
        }

        /// <summary>
        /// 可无缝平铺的地形细节噪声贴图（灰阶）。叠加在地形顶点色之上，弱化纯色方块的塑料感，
        /// 让地表呈现自然有机的明暗纹理（全 3D 半写实彩色插画）。采样围绕 1.0 上下浮动，不会改变地形基色。
        /// </summary>
        public static Texture2D TerrainDetailTexture(int size = 256)        {
            string key = "terrain_detail_" + size;
            Texture2D cached;
            if (texCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] px = new Color[size * size];
            int[] grids = { 4, 8, 16, 32, 64 };
            float[] amps = { 0.50f, 0.27f, 0.14f, 0.07f, 0.04f };
            float ampSum = 0f;
            for (int i = 0; i < amps.Length; i++) ampSum += amps[i];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = 0f;
                    for (int o = 0; o < grids.Length; o++)
                    {
                        n += amps[o] * ValueNoiseTileable(x / (float)size, y / (float)size, grids[o], o * 131 + 7);
                    }
                    n /= ampSum;                       // 0..1
                    float grain = Hash01(x, y, 991) - 0.5f;
                    // 自然地表微起伏：抬幅度让地表有有机明暗变化（半写实），并保留细微颗粒。
                    float v = Mathf.Clamp01(0.90f + n * 0.18f + grain * 0.03f);
                    px[y * size + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.anisoLevel = 4;
            texCache[key] = tex;
            return tex;
        }

        /// <summary>
        /// 可无缝平铺的地形法线贴图（切线空间，绿通道朝上）。由同款高度噪声求梯度生成，
        /// 让地表在真实方向光下呈现细腻凹凸起伏（配合几何法线增强立体感）。线性空间、可平铺。
        /// </summary>
        public static Texture2D TerrainNormalTexture(int size = 256)
        {
            string key = "terrain_normal_" + size;
            Texture2D cached;
            if (texCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true); // mipmap + linear
            Color[] px = new Color[size * size];
            int[] grids = { 4, 8, 16, 32, 64 };
            float[] amps = { 0.50f, 0.27f, 0.14f, 0.07f, 0.04f };
            float ampSum = 0f;
            for (int i = 0; i < amps.Length; i++) ampSum += amps[i];
            const float strength = 8f;   // 法线强度：由高度梯度放大到可感知的凹凸量

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hL = TerrainHeightSample(x - 1, y, size, grids, amps, ampSum);
                    float hR = TerrainHeightSample(x + 1, y, size, grids, amps, ampSum);
                    float hD = TerrainHeightSample(x, y - 1, size, grids, amps, ampSum);
                    float hU = TerrainHeightSample(x, y + 1, size, grids, amps, ampSum);
                    float dx = (hR - hL) * strength;
                    float dy = (hU - hD) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            texCache[key] = tex;
            return tex;
        }

        /// <summary>与细节贴图同源的高度采样（0~1，环形平铺），供法线梯度求值。</summary>
        static float TerrainHeightSample(int x, int y, int size, int[] grids, float[] amps, float ampSum)
        {
            int xi = ((x % size) + size) % size;
            int yi = ((y % size) + size) % size;
            float n = 0f;
            for (int o = 0; o < grids.Length; o++)
            {
                n += amps[o] * ValueNoiseTileable(xi / (float)size, yi / (float)size, grids[o], o * 131 + 7);
            }
            return n / ampSum;
        }

        /// <summary>手绘风山体立绘（透明背景切图，带明暗、轮廓与雪顶）。variant 决定峰形。</summary>
        public static Sprite MountainSprite(int variant)
        {
            string cacheKey = "mountain_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int w = 128;
            int h = 160;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];

            // 各变体的峰群：(中心占比, 宽度, 高度)
            float[][] peaks;
            if (variant % 3 == 0)
                peaks = new[] { new[] { 0.50f, 0.26f, 0.98f }, new[] { 0.26f, 0.16f, 0.62f }, new[] { 0.74f, 0.17f, 0.58f } };
            else if (variant % 3 == 1)
                peaks = new[] { new[] { 0.44f, 0.24f, 1.00f }, new[] { 0.70f, 0.18f, 0.72f }, new[] { 0.20f, 0.15f, 0.52f } };
            else
                peaks = new[] { new[] { 0.56f, 0.22f, 0.92f }, new[] { 0.36f, 0.15f, 0.66f }, new[] { 0.78f, 0.18f, 0.60f } };

            System.Func<float, float> profile = t =>
            {
                float hgt = 0f;
                for (int p = 0; p < peaks.Length; p++)
                {
                    float d = (t - peaks[p][0]) / peaks[p][1];
                    float g = peaks[p][2] * Mathf.Exp(-d * d);
                    if (g > hgt) hgt = g;
                }
                return Mathf.Clamp01(hgt);
            };

            Color rockDark = new Color(0.36f, 0.27f, 0.19f);
            Color rockLight = new Color(0.70f, 0.57f, 0.41f);
            Color snow = new Color(0.98f, 0.99f, 1.00f);
            Color outline = new Color(0.25f, 0.18f, 0.12f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float t = (x + 0.5f) / w;
                    float ny = (y + 0.5f) / h;                 // 0 底 -> 1 顶
                    float top = profile(t) + (Hash01(x, variant, 5) - 0.5f) * 0.015f;
                    if (ny > top) { px[y * w + x] = new Color(0f, 0f, 0f, 0f); continue; }

                    // 明暗：左侧受光、右侧阴影
                    float slope = profile(Mathf.Min(1f, t + 0.02f)) - profile(Mathf.Max(0f, t - 0.02f));
                    float shade = Mathf.Clamp01(0.5f - slope * 6f + (ny - 0.4f) * 0.5f);
                    Color c = Color.Lerp(rockDark, rockLight, shade);

                    // 雪顶
                    float snowLine = top - 0.16f - (Hash01(x, y, 9) - 0.5f) * 0.06f;
                    if (top > 0.82f && ny > snowLine)
                        c = Color.Lerp(c, snow, Mathf.Clamp01((ny - snowLine) / 0.10f));

                    // 轮廓描边
                    bool edge = profile(Mathf.Max(0f, t - 0.012f)) < ny
                                || profile(Mathf.Min(1f, t + 0.012f)) < ny
                                || ny > top - 0.02f;
                    if (edge) c = Color.Lerp(c, outline, 0.45f);

                    px[y * w + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            tex.name = cacheKey;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            // pivot 放在底部中心：便于把山脚对齐到地形表面
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0f), 100f);
            spriteCache[cacheKey] = sprite;
            return sprite;
        }

        /// <summary>森林树丛立绘：透明底的小树丛切图（深/中/浅三色分层 + 底部压暗），pivot 在底部中心。</summary>
        public static Sprite TreeSprite(int variant)
        {
            string cacheKey = "tree_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color leafDark = new Color(0.11f, 0.32f, 0.13f);
            Color leafMid = new Color(0.19f, 0.50f, 0.18f);
            Color leafLight = new Color(0.42f, 0.72f, 0.28f);
            Color trunk = new Color(0.36f, 0.25f, 0.15f);

            // 三棵小树簇拥成「丛」：{x, 冠心 y, 冠半径}（均为占比）
            float[][] trees;
            int v = ((variant % 3) + 3) % 3;
            if (v == 0)
                trees = new[] { new[] { 0.30f, 0.44f, 0.19f }, new[] { 0.70f, 0.42f, 0.18f }, new[] { 0.50f, 0.57f, 0.25f } };
            else if (v == 1)
                trees = new[] { new[] { 0.28f, 0.47f, 0.20f }, new[] { 0.68f, 0.43f, 0.19f }, new[] { 0.50f, 0.55f, 0.26f } };
            else
                trees = new[] { new[] { 0.32f, 0.42f, 0.18f }, new[] { 0.72f, 0.47f, 0.20f }, new[] { 0.48f, 0.58f, 0.24f } };

            // 树干
            for (int t = 0; t < trees.Length; t++)
            {
                float tx = trees[t][0];
                float top = trees[t][1] - trees[t][2] * 0.35f;
                FillRect(px, size, size * (tx - 0.024f), size * 0.02f, size * (tx + 0.024f), size * top, trunk);
            }
            // 树冠：深色底 → 主色 → 高光（每棵分三团，做出蓬松的丛状）
            for (int pass = 0; pass < 3; pass++)
            {
                for (int t = 0; t < trees.Length; t++)
                {
                    float cx = trees[t][0], cy = trees[t][1], r = trees[t][2];
                    if (pass == 0)
                    {
                        FillCircle(px, size, size * cx, size * cy, size * (r + 0.03f), leafDark);
                        FillCircle(px, size, size * (cx - 0.06f), size * (cy - 0.03f), size * (r * 0.72f), leafDark);
                        FillCircle(px, size, size * (cx + 0.06f), size * (cy - 0.03f), size * (r * 0.72f), leafDark);
                    }
                    else if (pass == 1)
                    {
                        FillCircle(px, size, size * cx, size * cy, size * r, leafMid);
                        FillCircle(px, size, size * (cx - 0.05f), size * (cy - 0.02f), size * (r * 0.68f), leafMid);
                        FillCircle(px, size, size * (cx + 0.05f), size * (cy - 0.02f), size * (r * 0.68f), leafMid);
                    }
                    else
                    {
                        FillCircle(px, size, size * (cx - 0.05f), size * (cy + 0.06f), size * (r * 0.55f), leafLight);
                        FillCircle(px, size, size * (cx + 0.04f), size * (cy + 0.02f), size * (r * 0.36f), leafLight);
                    }
                }
            }

            // 底部整体压暗，增强体积感
            int yCut = Mathf.RoundToInt(size * 0.30f);
            for (int y = 0; y < yCut; y++)
                for (int x = 0; x < size; x++)
                    if (px[y * size + x].a > 0f)
                        px[y * size + x] = Color.Lerp(px[y * size + x], leafDark, 0.45f);

            tex.SetPixels(px);
            tex.Apply();
            tex.name = cacheKey;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0f), 100f);
            spriteCache[cacheKey] = sprite;
            return sprite;
        }

        // ================= 各地形「彩色立绘」=================
        // 统一约定：128×128 透明底切图、pivot 底部居中、全 3D 半写实彩色插画（饱和明快、简洁明暗塑形）。
        // 水 / 浅滩 / 河流由水面着色器表现，不生成立绘。

        /// <summary>按地形类型取彩色立绘（森林/山地复用树丛/山体立绘；水域返回 null）。</summary>
        public static Sprite TerrainFeatureSprite(TerrainType type, int variant)
        {
            switch (type)
            {
                case TerrainType.Forest: return TreeSprite(variant);
                case TerrainType.Mountain: return MountainSprite(variant);
                case TerrainType.Plain: return PlainSprite(variant);
                case TerrainType.Grassland: return GrasslandSprite(variant);
                case TerrainType.Hill: return HillSprite(variant);
                case TerrainType.Desert: return DesertSprite(variant);
                case TerrainType.Marsh: return MarshSprite(variant);
                case TerrainType.Wasteland: return WastelandSprite(variant);
                default: return null;
            }
        }

        // 半写实彩色插画调色板（饱和明快；绿/蓝/褐分明）
        static readonly Color inkGrassPlain = new Color(0.45f, 0.73f, 0.34f);
        static readonly Color inkGrass = new Color(0.33f, 0.67f, 0.25f);
        static readonly Color inkGrassDeep = new Color(0.18f, 0.45f, 0.18f);
        static readonly Color inkStoneMid = new Color(0.62f, 0.52f, 0.40f);
        static readonly Color inkStoneLight = new Color(0.80f, 0.72f, 0.56f);
        static readonly Color inkStoneDark = new Color(0.40f, 0.31f, 0.22f);
        static readonly Color inkHillDark = new Color(0.40f, 0.32f, 0.22f);
        static readonly Color inkHillLight = new Color(0.68f, 0.55f, 0.36f);
        static readonly Color inkOutline = new Color(0.26f, 0.19f, 0.13f);
        static readonly Color inkSand = new Color(0.93f, 0.82f, 0.52f);
        static readonly Color inkSandDark = new Color(0.78f, 0.62f, 0.34f);
        static readonly Color inkWaterPool = new Color(0.25f, 0.55f, 0.80f, 0.90f);
        static readonly Color inkWaterShine = new Color(0.72f, 0.90f, 0.95f, 0.80f);
        static readonly Color inkReedDark = new Color(0.25f, 0.48f, 0.22f);
        static readonly Color inkReedLight = new Color(0.50f, 0.74f, 0.34f);
        static readonly Color inkWasteMid = new Color(0.70f, 0.60f, 0.44f);
        static readonly Color inkDryGrass = new Color(0.78f, 0.68f, 0.34f);

        /// <summary>平地：稀疏草簇 + 一块小石。</summary>
        public static Sprite PlainSprite(int variant)
        {
            string cacheKey = "plain_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            InkShadow(px, size, 0.24f);

            int tufts = 2;
            for (int t = 0; t < tufts; t++)
            {
                float bx = size * (0.32f + 0.30f * t + (Hash01(t, variant, 11) - 0.5f) * 0.06f);
                int blades = 3 + Mathf.FloorToInt(Hash01(t, variant, 12) * 3f);
                for (int b = 0; b < blades; b++)
                {
                    float f = (b + 0.5f) / blades;
                    float lean = (f - 0.5f) * size * 0.10f + (Hash01(t * 10 + b, variant, 13) - 0.5f) * size * 0.05f;
                    float hgt = size * (0.14f + Hash01(t * 10 + b, variant, 14) * 0.10f);
                    Color c = Color.Lerp(inkGrassPlain, inkGrassDeep, Hash01(t + b, variant, 15) * 0.45f);
                    DrawBlade(px, size, bx + (f - 0.5f) * size * 0.05f, size * 0.13f, hgt,
                        size * 0.014f, size * 0.004f, lean, c);
                }
            }

            float sx = size * (0.68f + (Hash01(1, variant, 21) - 0.5f) * 0.08f);
            DrawStone(px, size, sx, size * 0.11f, size * 0.072f, inkStoneMid);
            return MakeSprite(cacheKey, size, size, px);
        }

        /// <summary>草原：浓密青草。</summary>
        public static Sprite GrasslandSprite(int variant)
        {
            string cacheKey = "grassland_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            InkShadow(px, size, 0.30f);

            int tufts = 4;
            for (int t = 0; t < tufts; t++)
            {
                float bx = size * (0.16f + 0.68f * t / (tufts - 1f) + (Hash01(t, variant, 31) - 0.5f) * 0.05f);
                int blades = 4 + Mathf.FloorToInt(Hash01(t, variant, 32) * 3f);
                for (int b = 0; b < blades; b++)
                {
                    float f = (b + 0.5f) / blades;
                    float lean = (f - 0.5f) * size * 0.16f + (Hash01(t * 10 + b, variant, 33) - 0.5f) * size * 0.06f;
                    float hgt = size * (0.22f + Hash01(t * 10 + b, variant, 34) * 0.14f);
                    Color c = Color.Lerp(inkGrass, inkGrassDeep, Hash01(t + b, variant, 35) * 0.55f);
                    if (Hash01(t + b, variant, 36) > 0.78f) c = Color.Lerp(c, inkGrassPlain, 0.5f);
                    DrawBlade(px, size, bx + (f - 0.5f) * size * 0.06f, size * 0.11f, hgt,
                        size * 0.016f, size * 0.004f, lean, c);
                }
            }
            return MakeSprite(cacheKey, size, size, px);
        }

        /// <summary>丘陵：低压彩色山丘（明暗塑形 + 深色描边 + 小树点缀）。</summary>
        public static Sprite HillSprite(int variant)
        {
            string cacheKey = "hill_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            int h = size;

            float hcx = 0.5f + (Hash01(0, variant, 41) - 0.5f) * 0.06f;
            float hwid = 0.30f + Hash01(1, variant, 42) * 0.07f;
            float hpeak = 0.44f + Hash01(2, variant, 43) * 0.08f;

            System.Func<float, float> profile = t =>
            {
                float d = (t - hcx) / hwid;
                float g = hpeak * Mathf.Exp(-d * d);
                // 细碎起伏：避免光滑塑料感
                g += (Hash01(Mathf.RoundToInt(t * 40f), variant, 44) - 0.5f) * 0.02f;
                return Mathf.Clamp01(g);
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < size; x++)
                {
                    float t = (x + 0.5f) / size;
                    float top = profile(t);
                    if (ny > top) continue;

                    float slope = profile(Mathf.Min(1f, t + 0.02f)) - profile(Mathf.Max(0f, t - 0.02f));
                    float shade = Mathf.Clamp01(0.52f - slope * 5f + (ny - 0.2f) * 0.6f);
                    Color c = Color.Lerp(inkHillDark, inkHillLight, shade);

                    bool edge = profile(Mathf.Max(0f, t - 0.014f)) < ny
                                || profile(Mathf.Min(1f, t + 0.014f)) < ny
                                || ny > top - 0.018f;
                    if (edge) c = Color.Lerp(c, inkOutline, 0.40f);

                    px[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            // 点缀：丘顶点两颗小树
            FillCircle(px, size, size * (hcx - 0.05f), size * (hpeak - 0.015f), size * 0.026f, inkGrassDeep);
            FillCircle(px, size, size * (hcx + 0.07f), size * (hpeak - 0.03f), size * 0.020f, inkGrassDeep);
            return MakeSprite(cacheKey, size, size, px);
        }

        /// <summary>砂漠：沙丘弧线 + 枯草。</summary>
        public static Sprite DesertSprite(int variant)
        {
            string cacheKey = "desert_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            int h = size;

            float d1 = 0.40f + Hash01(0, variant, 51) * 0.06f;   // 丘心
            float w1 = 0.34f + Hash01(1, variant, 52) * 0.06f;
            float p1 = 0.30f + Hash01(2, variant, 53) * 0.06f;
            float d2 = 0.70f + Hash01(3, variant, 54) * 0.06f;
            float w2 = 0.26f + Hash01(4, variant, 55) * 0.05f;
            float p2 = 0.22f + Hash01(5, variant, 56) * 0.05f;

            System.Func<float, float> profile = t =>
            {
                float a = p1 * Mathf.Exp(-((t - d1) / w1) * ((t - d1) / w1));
                float b = p2 * Mathf.Exp(-((t - d2) / w2) * ((t - d2) / w2));
                return Mathf.Clamp01(Mathf.Max(a, b));
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < size; x++)
                {
                    float t = (x + 0.5f) / size;
                    float top = profile(t);
                    if (ny > top) continue;

                    // 迎光面亮、背光面深，越靠近丘脊越亮
                    float nearCrest = Mathf.Clamp01(1f - (top - ny) / 0.16f);
                    Color c = Color.Lerp(inkSandDark, inkSand, nearCrest);
                    // 丘脊高光
                    if (top - ny < 0.012f) c = Color.Lerp(c, Color.white, 0.35f);
                    px[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            // 枯草：两三根直立细秆
            for (int b = 0; b < 3; b++)
            {
                float bx = size * (0.16f + b * 0.03f) + (Hash01(b, variant, 57) - 0.5f) * size * 0.04f;
                float hgt = size * (0.12f + Hash01(b, variant, 58) * 0.08f);
                DrawBlade(px, size, bx, size * 0.09f, hgt, size * 0.010f, size * 0.003f,
                    (Hash01(b, variant, 59) - 0.5f) * size * 0.06f, inkDryGrass);
            }
            DrawStone(px, size, size * 0.82f, size * 0.08f, size * 0.05f, inkStoneMid);
            return MakeSprite(cacheKey, size, size, px);
        }

        /// <summary>湿地：芦苇 + 水洼。</summary>
        public static Sprite MarshSprite(int variant)
        {
            string cacheKey = "marsh_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            InkShadow(px, size, 0.26f);

            // 水洼（淡花青）+ 波光
            FillEllipseSoft(px, size, size * 0.5f, size * 0.11f, size * 0.32f, size * 0.065f, inkWaterPool, 0.55f);
            FillEllipseSoft(px, size, size * 0.44f, size * 0.12f, size * 0.16f, size * 0.026f, inkWaterShine, 0.6f);

            // 芦苇：绕水洼直立、微弯
            int reeds = 9;
            for (int b = 0; b < reeds; b++)
            {
                float f = (b + 0.5f) / reeds;
                float bx = size * (0.14f + 0.72f * f) + (Hash01(b, variant, 61) - 0.5f) * size * 0.04f;
                float hgt = size * (0.30f + Hash01(b, variant, 62) * 0.18f);
                float lean = (f - 0.5f) * size * 0.10f + (Hash01(b, variant, 63) - 0.5f) * size * 0.05f;
                Color c = Color.Lerp(inkReedDark, inkReedLight, Hash01(b, variant, 64));
                DrawBlade(px, size, bx, size * 0.09f, hgt, size * 0.011f, size * 0.003f, lean, c);
                // 芦花
                FillCircle(px, size, bx + lean, size * 0.09f + hgt - size * 0.008f, size * 0.010f,
                    Color.Lerp(inkReedLight, Color.white, 0.3f));
            }
            return MakeSprite(cacheKey, size, size, px);
        }

        /// <summary>荒地：碎石散点 + 稀疏枯草。</summary>
        public static Sprite WastelandSprite(int variant)
        {
            string cacheKey = "wasteland_" + variant;
            Sprite cached;
            if (spriteCache.TryGetValue(cacheKey, out cached)) return cached;

            int size = 128;
            Color[] px = ClearPixels(size);
            InkShadow(px, size, 0.24f);

            int stones = 7;
            for (int i = 0; i < stones; i++)
            {
                float fx = Hash01(i, variant, 71);
                float fy = Hash01(i, variant, 72);
                float cx = size * (0.14f + 0.72f * fx);
                float cy = size * (0.06f + 0.22f * fy);
                float r = size * (0.034f + Hash01(i, variant, 73) * 0.040f);
                DrawStone(px, size, cx, cy, r, Color.Lerp(inkWasteMid, inkStoneDark, Hash01(i, variant, 74) * 0.7f));
            }

            for (int b = 0; b < 3; b++)
            {
                float bx = size * (0.40f + b * 0.06f) + (Hash01(b, variant, 75) - 0.5f) * size * 0.05f;
                float hgt = size * (0.10f + Hash01(b, variant, 76) * 0.07f);
                DrawBlade(px, size, bx, size * 0.08f, hgt, size * 0.009f, size * 0.003f,
                    (Hash01(b, variant, 77) - 0.5f) * size * 0.05f, inkDryGrass);
            }
            return MakeSprite(cacheKey, size, size, px);
        }

        // ---------- 立绘绘制 helper ----------

        static Color[] ClearPixels(int size)
        {
            Color[] px = new Color[size * size];
            Color clear = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            return px;
        }

        static Sprite MakeSprite(string key, int w, int h, Color[] px)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0f), 100f);
            spriteCache[key] = sprite;
            return sprite;
        }

        /// <summary>底部柔和投影，让立绘「落地」。</summary>
        static void InkShadow(Color[] px, int size, float rxRatio)
        {
            FillEllipseSoft(px, size, size * 0.5f, size * 0.085f, size * rxRatio, size * 0.045f,
                new Color(0.12f, 0.14f, 0.12f, 0.22f), 0.70f);
        }

        /// <summary>一根草/芦苇：从 baseY 向上、逐渐收尖并可弯曲。</summary>
        static void DrawBlade(Color[] px, int size, float baseX, float baseY, float height,
            float baseHalfW, float tipHalfW, float lean, Color color)
        {
            int y0 = Mathf.Max(0, Mathf.FloorToInt(baseY - height));
            int y1 = Mathf.Min(size - 1, Mathf.FloorToInt(baseY));
            for (int y = y0; y <= y1; y++)
            {
                float t = Mathf.Clamp01((baseY - y) / Mathf.Max(1f, height));
                float cx = baseX + lean * t * t;
                float halfW = Mathf.Lerp(baseHalfW, tipHalfW, t);
                int xa = Mathf.Max(0, Mathf.FloorToInt(cx - halfW));
                int xb = Mathf.Min(size - 1, Mathf.CeilToInt(cx + halfW));
                for (int x = xa; x <= xb; x++)
                    px[y * size + x] = BlendOver(px[y * size + x], color);
            }
        }

        /// <summary>一块带高光与底部暗面的圆石。</summary>
        static void DrawStone(Color[] px, int size, float cx, float cy, float r, Color baseColor)
        {
            FillEllipseSoft(px, size, cx, cy, r, r * 0.82f, baseColor, 0.30f);
            FillEllipseSoft(px, size, cx - r * 0.28f, cy + r * 0.26f, r * 0.55f, r * 0.46f,
                Color.Lerp(baseColor, inkStoneLight, 0.55f), 0.45f);
            FillEllipseSoft(px, size, cx + r * 0.10f, cy - r * 0.34f, r * 0.72f, r * 0.34f,
                Color.Lerp(baseColor, inkStoneDark, 0.55f), 0.55f);
        }

        /// <summary>软边椭圆（alpha 羽化），用于柔和明暗过渡。</summary>
        static void FillEllipseSoft(Color[] px, int size, float cx, float cy, float rx, float ry, Color color, float softness)
        {
            if (rx <= 0f || ry <= 0f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rx - 2f));
            int x1 = Mathf.Min(size - 1, Mathf.CeilToInt(cx + rx + 2f));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - ry - 2f));
            int y1 = Mathf.Min(size - 1, Mathf.CeilToInt(cy + ry + 2f));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx;
                    float dy = (y + 0.5f - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) / Mathf.Max(0.0001f, softness));
                    if (a <= 0f) continue;
                    Color c = color;
                    c.a *= a;
                    px[y * size + x] = BlendOver(px[y * size + x], c);
                }
            }
        }

        /// <summary>标准 source-over 混合（src 覆盖在 dst 之上）。</summary>
        static Color BlendOver(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.0001f) return new Color(0f, 0f, 0f, 0f);
            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a;
            return new Color(r, g, b, a);
        }

        /// <summary>水面/河流波光高光贴图（黑底稀疏亮斑，可无缝平铺），供地形着色器叠加。</summary>
        public static Texture2D WaterHighlightTexture(int size = 256)
        {
            string key = "water_highlight_" + size;
            Texture2D cached;
            if (texCache.TryGetValue(key, out cached)) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            Color[] px = new Color[size * size];
            int[] grids = { 8, 16, 32 };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = 0f;
                    float amp = 0.55f;
                    for (int o = 0; o < grids.Length; o++)
                    {
                        n += amp * ValueNoiseTileable(x / (float)size, y / (float)size, grids[o], o * 977 + 41);
                        amp *= 0.55f;
                    }
                    float v = Mathf.SmoothStep(0.62f, 0.98f, n) * 0.85f;
                    px[y * size + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            tex.name = key;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            texCache[key] = tex;
            return tex;
        }

        static float ValueNoiseTileable(float u, float v, int grid, int seed)
        {
            float x = u * grid;
            float y = v * grid;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = x - x0;
            float ty = y - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);

            int xi0 = ((x0 % grid) + grid) % grid;
            int yi0 = ((y0 % grid) + grid) % grid;
            int xi1 = (xi0 + 1) % grid;
            int yi1 = (yi0 + 1) % grid;

            float a = Hash01(xi0, yi0, seed);
            float b = Hash01(xi1, yi0, seed);
            float c = Hash01(xi0, yi1, seed);
            float d = Hash01(xi1, yi1, seed);
            float top = Mathf.Lerp(a, b, tx);
            float bottom = Mathf.Lerp(c, d, tx);
            return Mathf.Lerp(top, bottom, ty);
        }

        static float Hash01(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695040;
            h = (h ^ (h >> 13)) * 1274126177;
            h = h ^ (h >> 16);
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }
    }
}
