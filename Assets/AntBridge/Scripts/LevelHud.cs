using PrimeTween;
using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Level number, progress bar, the coin and item buttons, and the windows for pausing, winning and being stuck.</summary>
    public class LevelHud : MonoBehaviour
    {
        private const float DisabledAlpha = 0.5f;

        [SerializeField] private TextLabel levelLabel;
        [Tooltip("Orange part of the progress bar. Its right anchor moves from 0 to 1.")]
        [SerializeField] private RectTransform progressFill;

        [Tooltip("Faded while there is nothing to undo.")]
        [SerializeField] private CanvasGroup undoButton;
        [SerializeField] private PriceTag undoPrice;
        [Tooltip("Hidden until golden ants are unlocked, faded when they cannot be used.")]
        [SerializeField] private CanvasGroup goldenAntButton;
        [SerializeField] private PriceTag goldenAntPrice;
        [SerializeField] private CoinDisplay coins;
        [Tooltip("Shows the coins for a moment when some are spent.")]
        [SerializeField] private Toast coinNotice;

        [Header("Pause window")]
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private RectTransform pausePanel;

        [Header("Win window")]
        [SerializeField] private GameObject winScreen;
        [SerializeField] private RectTransform winPanel;
        [SerializeField] private TMP_Text winReward;

        [Header("Stuck window")]
        [SerializeField] private GameObject stuckScreen;
        [SerializeField] private RectTransform stuckPanel;
        [SerializeField] private TMP_Text stuckLabel;
        [Tooltip("Works like the progress bar at the top.")]
        [SerializeField] private RectTransform stuckFill;
        [SerializeField] private GameObject stuckButtons;
        [SerializeField] private PriceTag stuckUndoPrice;
        [Tooltip("Only there when the golden ants would really help.")]
        [SerializeField] private GameObject stuckGoldenAntButton;
        [SerializeField] private PriceTag stuckGoldenAntPrice;

        [Header("Animation")]
        [SerializeField] private TweenSettings progressMove = new(0.25f, Ease.OutQuad);
        [SerializeField] private TweenSettings panelAppear = new(0.35f, Ease.OutBack);
        [Tooltip("A button that cannot be paid for.")]
        [SerializeField] private ShakeSettings notAllowed = new(new Vector3(20f, 0f, 0f), 0.3f, 12f);

        /// <summary>Call once before the first level starts.</summary>
        public void Connect(Wallet wallet) => coins.Connect(wallet);

        public void ShowLevel(int levelNumber)
        {
            levelLabel.SetNumber(levelNumber);
            Tween.StopAll(onTarget: winPanel);
            winScreen.SetActive(false);
            HideStuck();
            HidePause();
        }

        public void ShowProgress(int delivered, int total)
        {
            float progress = total > 0 ? (float)delivered / total : 0f;
            progressFill.gameObject.SetActive(progress > 0f);
            Tween.StopAll(onTarget: progressFill);
            if (progress <= 0f) progressFill.anchorMax = new Vector2(0f, 1f);
            else if (!Mathf.Approximately(progressFill.anchorMax.x, progress)) Tween.UIAnchorMax(progressFill, new TweenSettings<Vector2>(new Vector2(progress, 1f), progressMove));
        }

        public void ShowUndoAvailable(bool isAvailable) => SetAvailable(undoButton, isAvailable);

        public void ShowUndoPrice(int price, bool canPay)
        {
            undoPrice.ShowPrice(price, canPay);
            stuckUndoPrice.ShowPrice(price, canPay);
        }

        public void ShowGoldenAnt(bool isUnlocked, bool isAvailable)
        {
            goldenAntButton.gameObject.SetActive(isUnlocked);
            SetAvailable(goldenAntButton, isAvailable);
            stuckGoldenAntButton.SetActive(isUnlocked && isAvailable);
        }

        public void ShowGoldenAntPrice(int price, bool canPay)
        {
            goldenAntPrice.ShowPrice(price, canPay);
            stuckGoldenAntPrice.ShowPrice(price, canPay);
        }

        public void ShowGoldenAntCount(int count)
        {
            goldenAntPrice.ShowCount(count);
            stuckGoldenAntPrice.ShowCount(count);
        }

        public void ShowCoins() => coinNotice.Show();
        public void ShakeUndo() => Shake(undoButton.transform);

        // Shakes the whole row in the stuck window, because a layout group places the buttons there.
        private void Shake(Transform button)
        {
            Transform target = stuckScreen.activeSelf ? stuckButtons.transform : button;
            Tween.CompleteAll(onTarget: target);
            Tween.ShakeLocalPosition(target, notAllowed);
        }

        private static void SetAvailable(CanvasGroup button, bool isAvailable)
        {
            button.alpha = isAvailable ? 1f : DisabledAlpha;
            button.interactable = isAvailable;
        }

        public void ShowPause() => Open(pauseScreen, pausePanel);

        public void HidePause()
        {
            Tween.StopAll(onTarget: pausePanel);
            pauseScreen.SetActive(false);
        }

        // Ants that were already walking can finish the level while the pause window is open.
        public void ShowWin(int reward)
        {
            winReward.SetText("+{0}", reward);
            HidePause();
            Open(winScreen, winPanel);
        }

        /// <summary>Shows how much of the food was brought home.</summary>
        public void ShowStuck(int delivered, int total)
        {
            HidePause();
            float progress = total > 0 ? (float)delivered / total : 0f;
            stuckLabel.SetText("{0}%", Mathf.FloorToInt(progress * 100f));
            stuckFill.gameObject.SetActive(progress > 0f);
            stuckFill.anchorMax = new Vector2(progress, 1f);
            Open(stuckScreen, stuckPanel);
        }

        public void HideStuck()
        {
            Tween.StopAll(onTarget: stuckPanel);
            stuckScreen.SetActive(false);
        }

        private void Open(GameObject screen, RectTransform panel)
        {
            screen.SetActive(true);
            panel.localScale = Vector3.zero;
            Tween.Scale(panel, new TweenSettings<Vector3>(Vector3.one, panelAppear));
        }
    }
}
