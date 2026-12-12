using UnityEngine;

namespace FSangou11.Bootstrap
{
    /// <summary>进入 Play 时自动拉起游戏，无需手动搭建场景。</summary>
    public static class RuntimeAutoBootstrap
    {
        static bool booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            booted = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (booted) return;
            booted = true;

            if (Object.FindObjectOfType<Core.GameBootstrap>() != null) return;

            GameObject go = new GameObject("GameBootstrap");
            go.AddComponent<Core.GameBootstrap>();
        }
    }
}
