using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Asks before the player leaves a level that has already begun, because that costs a life.</summary>
    public class GiveUpWindow : MonoBehaviour
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button keepPlayingButton;
        [SerializeField] private Button giveUpButton;
        [SerializeField] private TweenSettings appear = new(0.35f, Ease.OutBack);

        private Action onGiveUp;

        private void OnEnable()
        {
            keepPlayingButton.onClick.AddListener(Hide);
            giveUpButton.onClick.AddListener(GiveUp);
        }

        private void OnDisable()
        {
            keepPlayingButton.onClick.RemoveListener(Hide);
            giveUpButton.onClick.RemoveListener(GiveUp);
        }

        /// <summary>Does the given thing only when the player agrees.</summary>
        public void Ask(Action action)
        {
            onGiveUp = action;
            screen.SetActive(true);
            Tween.StopAll(onTarget: panel);
            panel.localScale = Vector3.zero;
            Tween.Scale(panel, new TweenSettings<Vector3>(Vector3.one, appear));
        }

        public void Hide()
        {
            Tween.StopAll(onTarget: panel);
            screen.SetActive(false);
        }

        private void GiveUp()
        {
            Hide();
            onGiveUp();
        }
    }
}
