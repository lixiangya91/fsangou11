using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FSangou11.UI
{
    /// <summary>全屏淡入淡出遮罩。</summary>
    public class FadeOverlay : MonoBehaviour
    {
        CanvasGroup group;
        Image image;

        public void Build(Transform parent)
        {
            RectTransform rt = UIFactory.CreateRect("FadeOverlay", parent);
            UIFactory.Stretch(rt);

            group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;

            image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 1f);
            image.raycastTarget = false;
        }

        public void BringToFront()
        {
            transform.SetAsLastSibling();
        }

        public void SetImmediate(float alpha)
        {
            if (group == null) return;
            group.alpha = Mathf.Clamp01(alpha);
            group.blocksRaycasts = group.alpha > 0.99f;
        }

        public IEnumerator FadeTo(float targetAlpha, float duration)
        {
            if (group == null) yield break;

            group.blocksRaycasts = true;
            float start = group.alpha;
            if (duration <= 0.0001f)
            {
                group.alpha = targetAlpha;
            }
            else
            {
                float t = 0f;
                while (t < duration)
                {
                    t += Time.unscaledDeltaTime;
                    group.alpha = Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / duration));
                    yield return null;
                }
                group.alpha = targetAlpha;
            }
            group.blocksRaycasts = group.alpha > 0.99f;
        }
    }
}
