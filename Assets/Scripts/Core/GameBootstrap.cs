using FSangou11.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace FSangou11.Core
{
    /// <summary>游戏引导：初始化核心服务并进入启动画面。</summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Setup();
        }

        void Setup()
        {
            EnsureEventSystem();
            Camera camera = EnsureCamera();

            GameContext context = GameContext.EnsureCreated();
            context.Initialize();

            Canvas canvas = UIFactory.CreateCanvas("GameCanvas");
            canvas.transform.SetParent(transform, false);

            FadeOverlay fade = new GameObject("FadeOverlay").AddComponent<FadeOverlay>();
            fade.transform.SetParent(transform, false);
            fade.Build(canvas.transform);

            SceneFlowController flow = new GameObject("SceneFlow").AddComponent<SceneFlowController>();
            flow.transform.SetParent(transform, false);
            flow.Initialize(canvas, fade, camera, context);
            flow.ShowTitle();
        }

        void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }
        }

        Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;

            GameObject go = new GameObject("MainCamera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.039f, 0.047f, 0.071f, 1f);
            go.transform.SetParent(transform, false);
            return cam;
        }
    }
}
