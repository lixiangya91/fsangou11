using UnityEngine;

namespace FSangou11.Art
{
    /// <summary>季节（由游戏月份推导：春 3-5、夏 6-8、秋 9-11、冬 12/1/2）。</summary>
    public enum Season
    {
        Spring = 0,
        Summer = 1,
        Autumn = 2,
        Winter = 3
    }

    /// <summary>单个季节的外观配置：地形色调、积雪/结冰、天光、阳光。</summary>
    public struct SeasonProfile
    {
        public string Name;
        public Color Tint;          // 地形反照率整体乘色
        public float Snow;          // 陆地积雪 / 水面结冰强度 0~1
        public Color WaterTint;     // 水面乘色
        public Color Ambient;       // 环境光
        public Color Sky;           // 天空底色
        public Color Sun;           // 阳光颜色
        public float SunIntensity;  // 阳光强度
    }

    /// <summary>季节外观配置库：把季节写入地形材质、环境光与立绘调色。</summary>
    public static class SeasonInfo
    {
        // 四季配色（半写实彩色插画：绿/蓝/褐基调随令色彩变化）。
        static readonly SeasonProfile[] profiles =
        {
            // 春：清新嫩绿，天光明朗
            new SeasonProfile
            {
                Name = "春", Tint = new Color(1.05f, 1.09f, 0.98f), Snow = 0f,
                WaterTint = new Color(0.96f, 1.00f, 1.03f),
                Ambient = new Color(0.46f, 0.50f, 0.52f), Sky = new Color(0.60f, 0.80f, 0.95f),
                Sun = new Color(1.00f, 0.98f, 0.92f), SunIntensity = 1.10f
            },
            // 夏：浓郁饱和，烈日晴空
            new SeasonProfile
            {
                Name = "夏", Tint = new Color(0.98f, 1.06f, 0.94f), Snow = 0f,
                WaterTint = new Color(1.00f, 1.00f, 1.00f),
                Ambient = new Color(0.44f, 0.49f, 0.50f), Sky = new Color(0.48f, 0.74f, 0.98f),
                Sun = new Color(1.00f, 0.97f, 0.88f), SunIntensity = 1.18f
            },
            // 秋：金黄枯褐，暖阳薄雾
            new SeasonProfile
            {
                Name = "秋", Tint = new Color(1.18f, 0.93f, 0.62f), Snow = 0f,
                WaterTint = new Color(0.97f, 0.98f, 1.00f),
                Ambient = new Color(0.47f, 0.43f, 0.36f), Sky = new Color(0.74f, 0.78f, 0.80f),
                Sun = new Color(1.00f, 0.89f, 0.72f), SunIntensity = 1.05f
            },
            // 冬：冷调积雪，天光青白
            new SeasonProfile
            {
                Name = "冬", Tint = new Color(0.96f, 0.99f, 1.06f), Snow = 0.85f,
                WaterTint = new Color(0.82f, 0.90f, 1.05f),
                Ambient = new Color(0.52f, 0.57f, 0.64f), Sky = new Color(0.82f, 0.87f, 0.93f),
                Sun = new Color(0.92f, 0.95f, 1.00f), SunIntensity = 0.95f
            }
        };

        /// <summary>英文短名（用于文件命名等）。</summary>
        static readonly string[] keys = { "spring", "summer", "autumn", "winter" };

        public static SeasonProfile Profile(Season season)
        {
            int i = (int)season;
            if (i < 0 || i >= profiles.Length) i = 1;
            return profiles[i];
        }

        public static string DisplayName(Season season) { return Profile(season).Name; }

        public static string Key(Season season)
        {
            int i = (int)season;
            return (i >= 0 && i < keys.Length) ? keys[i] : "summer";
        }

        /// <summary>由月份推导季节：春 3-5、夏 6-8、秋 9-11、冬 12/1/2。</summary>
        public static Season FromMonth(int month)
        {
            if (month >= 3 && month <= 5) return Season.Spring;
            if (month >= 6 && month <= 8) return Season.Summer;
            if (month >= 9 && month <= 11) return Season.Autumn;
            return Season.Winter;
        }

        /// <summary>把季节配色写入地形材质（属性存在时）。</summary>
        public static void ApplyToMaterial(Material terrainMaterial, Season season)
        {
            if (terrainMaterial == null) return;
            SeasonProfile p = Profile(season);
            if (terrainMaterial.HasProperty("_SeasonTint")) terrainMaterial.SetColor("_SeasonTint", p.Tint);
            if (terrainMaterial.HasProperty("_SnowAmount")) terrainMaterial.SetFloat("_SnowAmount", p.Snow);
            if (terrainMaterial.HasProperty("_WaterTint")) terrainMaterial.SetColor("_WaterTint", p.WaterTint);
        }

        /// <summary>把季节天光/阳光写入环境（相机、太阳光均可空）。</summary>
        public static void ApplyToEnvironment(Season season, Camera cam, Light sun)
        {
            SeasonProfile p = Profile(season);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = p.Ambient;
            RenderSettings.ambientIntensity = 1f;
            if (cam != null) cam.backgroundColor = p.Sky;
            if (sun != null)
            {
                sun.color = p.Sun;
                sun.intensity = p.SunIntensity;
            }
        }

        /// <summary>立绘的季节乘色（春/夏 原色，冬 偏冷；秋季枯黄改由材质向金色 lerp 实现）。</summary>
        public static Color DecorationTint(Season season)
        {
            switch (season)
            {
                case Season.Winter: return new Color(0.86f, 0.92f, 1.02f);
                default: return Color.white;
            }
        }

        /// <summary>秋季枯黄：让立绘材质按亮度向金色重映射（绿 → 金黄，保留内部明暗塑形）。</summary>
        public static void ApplyToSpriteMaterial(Material spriteMaterial, Season season)
        {
            if (spriteMaterial == null) return;
            float amount = season == Season.Autumn ? 0.72f : 0f;
            if (spriteMaterial.HasProperty("_DecayAmount")) spriteMaterial.SetFloat("_DecayAmount", amount);
            if (spriteMaterial.HasProperty("_DecayColor")) spriteMaterial.SetColor("_DecayColor", new Color(0.95f, 0.74f, 0.30f));
        }
    }
}
