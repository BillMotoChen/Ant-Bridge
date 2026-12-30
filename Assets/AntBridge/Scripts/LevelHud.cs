using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Shows the level number at the top of the screen.</summary>
    public class LevelHud : MonoBehaviour
    {
        private const string LevelTitleKey = "level_title";

        [SerializeField] private TextTable textTable;
        [SerializeField] private TMP_Text levelLabel;
        [SerializeField, Min(1)] private int levelNumber = 1;

        private void Awake()
        {
            levelLabel.SetText(textTable.Get(LevelTitleKey), levelNumber);
        }
    }
}
