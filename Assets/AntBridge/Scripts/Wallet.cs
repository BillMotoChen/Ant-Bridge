using System;

namespace AntBridge
{
    /// <summary>
    /// The player's lives, coins and golden ants. The only script that changes them, apart from the debug menu.
    /// It works with the clock of the phone, so lives also come back while the game is closed.
    /// </summary>
    public class Wallet
    {
        private readonly PlayerData player;
        private readonly EconomySettings settings;

        /// <summary>Something in the wallet has a new value.</summary>
        public event Action Changed;

        public int Lives => player.lives;
        public int Coins => player.coins;
        public int GoldenAnts => player.goldenAnts;

        /// <summary>Time until the next life. Zero when no life is on its way.</summary>
        public TimeSpan TimeToNextLife =>
            player.lifeTimerStart == 0 ? TimeSpan.Zero : new TimeSpan(Math.Max(0, player.lifeTimerStart + TicksPerLife - DateTime.UtcNow.Ticks));

        private long TicksPerLife => (long)(settings.minutesPerLife * TimeSpan.TicksPerMinute);

        public Wallet(PlayerData player, EconomySettings settings)
        {
            this.player = player;
            this.settings = settings;
            Update();
        }

        /// <summary>Adds the lives that came back since the last call, and tells everybody who shows the wallet.</summary>
        public void Refresh()
        {
            Update();
            Changed?.Invoke();
        }

        /// <summary>Like Refresh, but stays quiet when no life came back. Cheap enough to call in every frame.</summary>
        public void CheckLives()
        {
            if (Update()) Changed?.Invoke();
        }

        public bool CanPay(int price) => player.coins >= price;

        public bool TryPay(int price)
        {
            if (!CanPay(price)) return false;
            player.coins -= price;
            Changed?.Invoke();
            return true;
        }

        public void AddCoins(int count)
        {
            player.coins += count;
            Changed?.Invoke();
        }

        /// <summary>Bought or won lives. They may go above the normal maximum.</summary>
        public void AddLives(int count)
        {
            player.lives += count;
            Refresh();
        }

        public void LoseLife()
        {
            Update();
            player.lives--;
            Refresh(); // starts the countdown when it is needed
        }

        /// <summary>Takes one golden squad, or its price in coins when there is none left.</summary>
        public bool TryTakeGoldenAnt()
        {
            if (player.goldenAnts <= 0) return TryPay(settings.goldenAntPrice);
            player.goldenAnts--;
            Changed?.Invoke();
            return true;
        }

        // True when the number of lives changed.
        private bool Update()
        {
            if (!player.hasStartGift)
            {
                player.hasStartGift = true;
                player.lives = settings.maxLives;
                player.coins = settings.startCoins;
                player.goldenAnts = settings.startGoldenAnts;
            }

            int before = player.lives;
            player.lives = Math.Max(0, player.lives);
            if (player.lives >= settings.maxLives)
            {
                player.lifeTimerStart = 0;
                return player.lives != before;
            }

            long now = DateTime.UtcNow.Ticks;
            if (player.lifeTimerStart <= 0 || player.lifeTimerStart > now) player.lifeTimerStart = now; // not started yet, or the clock was set back
            long gained = Math.Min((now - player.lifeTimerStart) / TicksPerLife, settings.maxLives - player.lives);
            player.lives += (int)gained;
            player.lifeTimerStart = player.lives >= settings.maxLives ? 0 : player.lifeTimerStart + gained * TicksPerLife;
            return player.lives != before;
        }
    }
}
