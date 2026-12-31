using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Fills a label that never changes, such as a button name, from the text table.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TextLabel : MonoBehaviour
    {
        [SerializeField] private TextTable textTable;
        [SerializeField] private string key;

        private void OnEnable() => GetComponent<TMP_Text>().SetText(textTable.Get(key));
    }
}
