using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>The small text on a button that costs something: a price in coins, or how many the player still has.</summary>
    public class PriceTag : MonoBehaviour
    {
        [SerializeField] private GameObject coin;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color tooExpensiveColor = Color.red;

        public void ShowPrice(int price, bool canPay)
        {
            coin.SetActive(true);
            label.SetText("{0}", price);
            label.color = canPay ? normalColor : tooExpensiveColor;
        }

        public void ShowCount(int count)
        {
            coin.SetActive(false);
            label.SetText("x{0}", count);
            label.color = normalColor;
        }
    }
}
