using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Small sign on a lane: how many squads are still waiting outside the screen.</summary>
    public class QueueBadge : MonoBehaviour
    {
        [SerializeField] private TMP_Text countLabel;

        public void SetCount(int count) => countLabel.SetText("+{0}", count);
    }
}
