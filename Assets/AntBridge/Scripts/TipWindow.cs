using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Explains something new before a level starts: a picture, one sentence and a button.</summary>
    public class TipWindow : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image picture;
        [SerializeField] private TextLabel label;
        [SerializeField] private Button closeButton;
        [SerializeField] private TweenSettings appear = new(0.35f, Ease.OutBack);

        private void OnEnable() => closeButton.onClick.AddListener(Hide);
        private void OnDisable() => closeButton.onClick.RemoveListener(Hide);

        public void Show(Sprite sprite, string textKey)
        {
            gameObject.SetActive(true);
            picture.sprite = sprite;
            label.SetKey(textKey);
            Tween.StopAll(onTarget: panel);
            panel.localScale = Vector3.zero;
            Tween.Scale(panel, new TweenSettings<Vector3>(Vector3.one, appear));
        }

        public void Hide()
        {
            Tween.StopAll(onTarget: panel);
            gameObject.SetActive(false);
        }
    }
}
