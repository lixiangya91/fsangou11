using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FSangou11.EditorTools
{
    /// <summary>菜单「三国11 / 生成游戏场景」：生成 4 个场景并写入 Build Settings。</summary>
    public static class SceneGenerator
    {
        [MenuItem("三国11/生成游戏场景")]
        public static void GenerateScenes()
        {
            string folder = "Assets/Scenes";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            string[] names = { "Boot", "Title", "MainMenu", "WorldMap" };
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

            for (int i = 0; i < names.Length; i++)
            {
                UnityEngine.SceneManagement.Scene scene =
                    EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

                GameObject bootstrap = new GameObject("GameBootstrap");
                bootstrap.AddComponent<Core.GameBootstrap>();

                string path = folder + "/" + names[i] + ".unity";
                EditorSceneManager.SaveScene(scene, path);
                buildScenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SceneGenerator] 已生成 4 个场景并写入 Build Settings。");
        }
    }
}
