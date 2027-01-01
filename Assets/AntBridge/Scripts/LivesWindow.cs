using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Shows the lives, the time until the next one, and sells one more for coins.</summary>
    public class LivesWindow : MonoBehaviour
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private RectTransform panel;
        [SerializeField] private LivesDisplay lives;
        [SerializeField] private CoinDisplay coins;
        [SerializeField] private Button buyButton;
        [SerializeField] private PriceTag price;
        [SerializeField] private Button closeButton;
        [SerializeField] private EconomySettings economy;
        [SerializeField] private TweenSettings appear = new(0.35f, Ease.OutBack);
        [Tooltip("The buy button when there are not enough coins.")]
        [SerializeField] private ShakeSettings notAllowed = new(new Vector3(20f, 0f, 0f), 0.3f, 12f);

        private IPlayerSession session;

        /// <summary>The player closed the window.</summary>
        public event Action Closed;

        public bool IsOpen => screen.activeSelf;

        /// <summary>Call once before the window opens for the first time.</summary>
        public void Connect(IPlayerSession playerSession)
        {
            session = playerSession;
            lives.Connect(session.Wallet);
            coins.Connect(session.Wallet);
        }

        private void OnEnable()
        {
            buyButton.onClick.AddListener(Buy);
            closeButton.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            buyButton.onClick.RemoveListener(Buy);
            closeButton.onClick.RemoveListener(Close);
        }

        public void Open()
        {
            ShowPrice();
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

        private void Close()
        {
            Hide();
            Closed?.Invoke();
        }

        private void Buy()
        {
            if (!session.Wallet.TryPay(economy.lifePrice))
            {
                Tween.CompleteAll(onTarget: buyButton.transform);
                Tween.ShakeLocalPosition(buyButton.transform, notAllowed);
                GameAudio.Play(SoundId.NotAllowed);
                return;
            }

            session.Wallet.AddLives(1);
            session.SavePlayer();
            GameAudio.Play(SoundId.Coin);
            ShowPrice();
        }

        private void ShowPrice() => price.ShowPrice(economy.lifePrice, session.Wallet.CanPay(economy.lifePrice));
    }
}
