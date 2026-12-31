using PrimeTween;
using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Level number, progress bar and the windows for pausing, winning and being stuck.</summary>
    public class LevelHud : MonoBehaviour
    {
        private const string LevelTitleKey = "level_title";
        private const string LevelClearKey = "level_clear";
        private const float DisabledAlpha = 0.5f;

        [SerializeField] private TextTable textTable;
        [SerializeField] private TMP_Text levelLabel;
        [Tooltip("Orange part of the progress bar. Its right anchor moves from 0 to 1.")]
        [SerializeField] private RectTransform progressFill;

        [Tooltip("Faded while there is nothing to undo.")]
        [SerializeField] private CanvasGroup undoButton;

        [Header("Pause window")]
        [SerializeField] private GameObject pauseScreen;
        [SerializeField] private RectTransform pausePanel;

        [Header("Win window")]
        [SerializeField] private GameObject winScreen;
        [SerializeField] private RectTransform winPanel;
        [SerializeField] private TMP_Text winLabel;

        [Header("Stuck window")]
        [SerializeField] private GameObject stuckScreen;
        [SerializeField] private RectTransform stuckPanel;
        [SerializeField] private TMP_Text stuckLabel;
        [Tooltip("Works like the progress bar at the top.")]
        [SerializeField] private RectTransform stuckFill;

        [Header("Animation")]
        [SerializeField] private TweenSettings progressMove = new(0.25f, Ease.OutQuad);
        [SerializeField] private TweenSettings panelAppear = new(0.35f, Ease.OutBack);

        public void ShowLevel(int levelNumber)
        {
            levelLabel.SetText(textTable.Get(LevelTitleKey), levelNumber);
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

        public void ShowUndoAvailable(bool isAvailable)
        {
            undoButton.alpha = isAvailable ? 1f : DisabledAlpha;
            undoButton.interactable = isAvailable;
        }

        public void ShowPause() => Open(pauseScreen, pausePanel);

        public void HidePause()
        {
            Tween.StopAll(onTarget: pausePanel);
            pauseScreen.SetActive(false);
        }

        // Ants that were already walking can finish the level while the pause window is open.
        public void ShowWin()
        {
            HidePause();
            winLabel.SetText(textTable.Get(LevelClearKey));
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
