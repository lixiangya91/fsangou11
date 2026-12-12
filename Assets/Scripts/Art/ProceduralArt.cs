using System.Collections.Generic;
using UnityEngine;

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
    }
}
