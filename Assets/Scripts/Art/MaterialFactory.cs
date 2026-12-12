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
            SetColor(material, Color.white);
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
