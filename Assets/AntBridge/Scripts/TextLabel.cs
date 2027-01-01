using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Shows one entry of the text table in the current language, with the right font.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TextLabel : MonoBehaviour
    {
        [SerializeField] private TextTable textTable;
        [SerializeField] private string key;

        private TMP_Text label;
        private int number; // takes the place of {0} in the text

        private void Awake() => label = GetComponent<TMP_Text>();

        private void OnEnable()
        {
            Localization.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Localization.Changed -= Refresh;

        /// <summary>Shows another entry of the text table.</summary>
        public void SetKey(string newKey)
        {
            key = newKey;
            if (isActiveAndEnabled) Refresh(); // otherwise OnEnable does it
        }

        public void SetNumber(int value)
        {
            number = value;
            if (isActiveAndEnabled) Refresh(); // otherwise OnEnable does it
        }

        private void Refresh()
        {
            label.font = textTable.FontFor(Localization.Current);
            label.SetText(textTable.Get(key), number);
        }
    }
}
