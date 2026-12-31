using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Small sign with a number: how many squads or piles are still to come, or how many squads a food needs.</summary>
    public class QueueBadge : MonoBehaviour
    {
        [SerializeField] private TMP_Text countLabel;

        public void SetCount(int count) => countLabel.SetText("+{0}", count);
        public void SetNeeded(int count) => countLabel.SetText("x{0}", count);
    }
}
