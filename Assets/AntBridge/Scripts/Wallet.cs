using System;

namespace AntBridge
{
    /// <summary>
    /// The player's lives, coins and golden ants. The only script that changes them, apart from the debug menu.
    /// Lives also come back while the game is closed. That time comes from GameClock, never from the phone,
    /// so without internet it is added later, as soon as the real time is known.
    /// </summary>
    public class Wallet
    {
        private readonly PlayerData player;
        private readonly EconomySettings settings;
        private double countedUntil; // GameClock.Seconds of the last update

        /// <summary>Something in the wallet has a new value.</summary>
        public event Action Changed;

        public int Lives => player.lives;
        public int Coins => player.coins;
        public int GoldenAnts => player.goldenAnts;

        /// <summary>Time until the next life. Zero when no life is on its way.</summary>
        public TimeSpan TimeToNextLife =>
            player.lives >= settings.maxLives ? TimeSpan.Zero : new TimeSpan(Math.Max(0, TicksPerLife - player.lifeProgress));

        private long TicksPerLife => (long)(settings.minutesPerLife * TimeSpan.TicksPerMinute);

        public Wallet(PlayerData player, EconomySettings settings)
        {
            this.player = player;
            this.settings = settings;
            countedUntil = GameClock.Seconds;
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
            player.lifeProgress = Math.Max(0, player.lifeProgress) + TimeSinceLastUpdate();
            if (player.lives < settings.maxLives)
            {
                long gained = Math.Min(player.lifeProgress / TicksPerLife, settings.maxLives - player.lives);
                player.lives += (int)gained;
                player.lifeProgress -= gained * TicksPerLife;
            }

            if (player.lives >= settings.maxLives) player.lifeProgress = 0; // the next countdown starts from the beginning
            return player.lives != before;
        }

        private long TimeSinceLastUpdate()
        {
            double seconds = GameClock.Seconds;
            long passed = (long)((seconds - countedUntil) * TimeSpan.TicksPerSecond);
            countedUntil = seconds;
            if (player.lifeClock > 0) player.lifeClock += passed;
            if (!GameClock.TryGetTime(out long now)) return passed;

            // The real time is known: also count what passed while the game was closed or asleep.
            long missed = player.lifeClock > 0 ? Math.Max(0, now - player.lifeClock) : 0;
            player.lifeClock = Math.Max(now, player.lifeClock);
            return passed + missed;
        }
    }
}
