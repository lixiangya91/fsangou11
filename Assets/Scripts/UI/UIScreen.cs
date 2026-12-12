using UnityEngine;

namespace FSangou11.UI
{
    /// <summary>UI 画面基类：自建根节点，支持显示/隐藏。</summary>
    public abstract class UIScreen : MonoBehaviour
    {
        protected RectTransform root;

        public bool IsVisible { get { return root != null && root.gameObject.activeSelf; } }
        public RectTransform Root { get { return root; } }

        public void Build(Transform parent)
        {
            root = UIFactory.CreateRect(name + "Root", parent);
            UIFactory.Stretch(root);
            OnBuild(root);
            root.gameObject.SetActive(false);
        }

        protected abstract void OnBuild(RectTransform root);

        public virtual void Show()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            OnShow();
        }

        public virtual void Hide()
        {
            if (root == null) return;
            OnHide();
            root.gameObject.SetActive(false);
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}
