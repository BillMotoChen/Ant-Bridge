using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>Music, sound and language. Every change is saved and shown at once.</summary>
    public class SettingsWindow : MonoBehaviour
    {
        [Serializable]
        private struct LanguageButton
        {
            public Language language;
            public ToggleButton button;
        }

        [SerializeField] private GameObject screen;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton;
        [SerializeField] private AudioToggles audioToggles;
        [SerializeField] private LanguageButton[] languages;
        [SerializeField] private TweenSettings panelAppear = new(0.35f, Ease.OutBack);

        private IPlayerSession session;

        /// <summary>Call once before the window opens for the first time.</summary>
        public void Connect(IPlayerSession playerSession)
        {
            session = playerSession;
            audioToggles.Connect(playerSession);
        }

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            foreach (LanguageButton item in languages) item.button.Pressed += Choose;
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            foreach (LanguageButton item in languages) item.button.Pressed -= Choose;
        }

        public void Open()
        {
            screen.SetActive(true);
            Refresh();
            Tween.StopAll(onTarget: panel);
            panel.localScale = Vector3.zero;
            Tween.Scale(panel, new TweenSettings<Vector3>(Vector3.one, panelAppear));
        }

        private void Close()
        {
            Tween.StopAll(onTarget: panel);
            screen.SetActive(false);
        }

        private void Choose(ToggleButton pressed)
        {
            foreach (LanguageButton item in languages)
                if (item.button == pressed) session.Player.language = Localization.ToCode(item.language);
            session.SavePlayer();
            session.ApplySettings();
            Refresh();
        }

        private void Refresh()
        {
            foreach (LanguageButton item in languages) item.button.Show(item.language == Localization.Current);
        }
    }
}
