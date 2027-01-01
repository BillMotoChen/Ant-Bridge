using System;
using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Shows the number of lives and the time until the next one.</summary>
    public class LivesDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text countLabel;
        [Tooltip("Empty while no life is on its way.")]
        [SerializeField] private TMP_Text timerLabel;
        [Tooltip("The background. It gets smaller while there is no time to show.")]
        [SerializeField] private RectTransform back;
        [SerializeField] private Vector2 sizeWithTimer;
        [SerializeField] private Vector2 sizeWithoutTimer;

        private Wallet wallet;
        private int shownLives = -1, shownSeconds = -1;

        public void Connect(Wallet playerWallet) => wallet = playerWallet;

        private void Update()
        {
            if (wallet == null) return;
            wallet.CheckLives();

            if (wallet.Lives != shownLives)
            {
                shownLives = wallet.Lives;
                countLabel.SetText("{0}", shownLives);
            }

            int seconds = (int)Math.Ceiling(wallet.TimeToNextLife.TotalSeconds);
            if (seconds == shownSeconds) return;
            shownSeconds = seconds;
            back.sizeDelta = seconds > 0 ? sizeWithTimer : sizeWithoutTimer;
            if (seconds > 0) timerLabel.SetText("{0}:{1:00}", seconds / 60, seconds % 60);
            else timerLabel.SetText("");
        }
    }
}
