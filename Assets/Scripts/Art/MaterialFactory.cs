using UnityEngine;

namespace FSangou11.Art
{
    /// <summary>运行时材质工厂：自动适配 URP / 内置管线。</summary>
    public static class MaterialFactory
    {
        public static Material CreateTerrainMaterial()
        {
            Shader shader = Shader.Find("FSangou11/HexTerrain");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material material = new Material(shader);
            material.name = "HexTerrainMaterial";
            Texture2D detail = ProceduralArt.TerrainDetailTexture(256);
            material.mainTexture = detail;
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", detail);
            if (material.HasProperty("_HighlightTex"))
            {
                Texture2D highlight = ProceduralArt.WaterHighlightTexture(256);
                material.SetTexture("_HighlightTex", highlight);
            }
            SetColor(material, Color.white);
            // 受光管线：细密法线贴图 + 陆地粗糙/水面光滑，让方向光在起伏上打出立体明暗。
            if (material.HasProperty("_BumpMap"))
            {
                Texture2D normal = ProceduralArt.TerrainNormalTexture(256);
                material.SetTexture("_BumpMap", normal);
            }
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", 1.0f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.12f);
            if (material.HasProperty("_WaterSmoothness")) material.SetFloat("_WaterSmoothness", 0.85f);
            if (material.HasProperty("_Shimmer")) material.SetFloat("_Shimmer", 1.0f);
            // 季节默认（中性）：具体季节由 SeasonInfo.ApplyToMaterial 覆盖。
            if (material.HasProperty("_SeasonTint")) material.SetColor("_SeasonTint", Color.white);
            if (material.HasProperty("_SnowAmount")) material.SetFloat("_SnowAmount", 0f);
            if (material.HasProperty("_WaterTint")) material.SetColor("_WaterTint", Color.white);
            // 半写实彩色插画：格线压淡、抬饱和与明度。
            if (material.HasProperty("_InkLine")) material.SetFloat("_InkLine", 0.22f);
            if (material.HasProperty("_InkWidth")) material.SetFloat("_InkWidth", 0.08f);
            if (material.HasProperty("_Saturation")) material.SetFloat("_Saturation", 1.15f);
            if (material.HasProperty("_Brightness")) material.SetFloat("_Brightness", 1.06f);
            return material;
        }

        /// <summary>山体立绘等透明切图材质（alpha 裁剪 + 写深度，保证前后遮挡正确）。</summary>
        public static Material CreateTerrainSpriteMaterial()
        {
            Shader shader = Shader.Find("FSangou11/TerrainSprite");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            material.name = "TerrainSpriteMaterial";
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            return material;
        }

        public static Material CreateSolidMaterial(Color color, string name)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            Material material = new Material(shader);
            material.name = name;
            SetColor(material, color);
            return material;
        }

        static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Tint")) material.SetColor("_Tint", color);
        }
    }
}
