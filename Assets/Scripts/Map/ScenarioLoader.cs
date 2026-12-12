using UnityEngine;

namespace FSangou11.Map
{
    /// <summary>从 Resources/Data 下加载 JSON 数据的工具。</summary>
    public static class ScenarioLoader
    {
        public static T LoadJson<T>(string resourcePath) where T : class
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogError("[ScenarioLoader] 找不到数据文件: Resources/" + resourcePath + ".json");
                return null;
            }
            return JsonUtility.FromJson<T>(asset.text);
        }

        public static Color ParseColor(string hex, Color fallback)
        {
            Color parsed;
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }
}
