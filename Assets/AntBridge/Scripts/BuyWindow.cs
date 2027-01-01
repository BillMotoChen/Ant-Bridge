using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Shows an item, its price and the player's coins, and asks before anything is paid.</summary>
    public class BuyWindow : MonoBehaviour
    {
        [SerializeField] private GameObject screen;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image picture;
        [SerializeField] private CoinDisplay coins;
        [SerializeField] private Button buyButton;
        [SerializeField] private PriceTag priceTag;
        [SerializeField] private Button closeButton;
        [SerializeField] private TweenSettings appear = new(0.35f, Ease.OutBack);
        [Tooltip("The buy button when there are not enough coins.")]
        [SerializeField] private ShakeSettings notAllowed = new(new Vector3(20f, 0f, 0f), 0.3f, 12f);

        private Wallet wallet;
        private Action onBuy;
        private int price;

        /// <summary>Call once before the window opens for the first time.</summary>
        public void Connect(Wallet playerWallet)
        {
            wallet = playerWallet;
            coins.Connect(wallet);
        }

        private void OnEnable()
        {
            buyButton.onClick.AddListener(Buy);
            closeButton.onClick.AddListener(Hide);
        }

        private void OnDisable()
        {
            buyButton.onClick.RemoveListener(Buy);
            closeButton.onClick.RemoveListener(Hide);
        }

        /// <summary>Does the given thing only when the player agrees and has enough coins. The listener takes the coins.</summary>
        public void Ask(Sprite item, int itemPrice, Action action)
        {
            picture.sprite = item;
            price = itemPrice;
            onBuy = action;
            priceTag.ShowPrice(price, wallet.CanPay(price));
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

        private void Buy()
        {
            if (!wallet.CanPay(price))
            {
                Tween.CompleteAll(onTarget: buyButton.transform);
                Tween.ShakeLocalPosition(buyButton.transform, notAllowed);
                GameAudio.Play(SoundId.NotAllowed);
                return;
            }

            Hide();
            GameAudio.Play(SoundId.Coin);
            onBuy();
        }
    }
}
