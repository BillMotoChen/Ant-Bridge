using System;
using UnityEngine;
using UnityEngine.UI;

namespace AntBridge
{
    /// <summary>A button that looks different when it is on. What it switches is up to whoever listens.</summary>
    [RequireComponent(typeof(Button))]
    public class ToggleButton : MonoBehaviour
    {
        [SerializeField] private Image back;
        [SerializeField] private Sprite backOn;
        [SerializeField] private Sprite backOff;

        [Tooltip("Can stay empty when the button has text instead of an icon.")]
        [SerializeField] private Image icon;
        [SerializeField] private Sprite iconOn;
        [SerializeField] private Sprite iconOff;

        private Button button;

        public event Action<ToggleButton> Pressed;

        private void Awake() => button = GetComponent<Button>();
        private void OnEnable() => button.onClick.AddListener(Press);
        private void OnDisable() => button.onClick.RemoveListener(Press);

        public void Show(bool isOn)
        {
            back.sprite = isOn ? backOn : backOff;
            if (icon != null) icon.sprite = isOn ? iconOn : iconOff;
        }

        private void Press() => Pressed?.Invoke(this);
    }
}
