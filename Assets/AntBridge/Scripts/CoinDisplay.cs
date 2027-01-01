using TMPro;
using UnityEngine;

namespace AntBridge
{
    /// <summary>Shows how many coins the player has.</summary>
    public class CoinDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        private Wallet wallet;
        private int shownCoins = -1;

        public void Connect(Wallet playerWallet) => wallet = playerWallet;

        private void Update()
        {
            if (wallet == null || wallet.Coins == shownCoins) return;
            shownCoins = wallet.Coins;
            label.SetText("{0}", shownCoins);
        }
    }
}
