using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace AntBridge
{
    /// <summary>
    /// Time that does not change when the player sets the clock of the phone. It asks a web server once and counts on
    /// from there by itself. Without internet the real time stays unknown, but seconds passing in the game still count.
    /// </summary>
    public static class GameClock
    {
        private const double RetrySeconds = 30;
        private const int TimeoutSeconds = 8;

        // Small pages made for connection checks. Only the time in the answer is used, and nothing about the player is sent.
        private static readonly string[] Servers = { "https://www.apple.com/library/test/success.html", "https://www.google.com/generate_204" };

        private static long serverTime; // UTC ticks; 0 = not known yet
        private static double answeredAt, askedAt;
        private static bool isAsking;
        private static int server;

        /// <summary>Seconds since the game was opened.</summary>
        public static double Seconds => Time.realtimeSinceStartupAsDouble;

        // Also when Unity keeps static values between two Play sessions.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            serverTime = 0;
            askedAt = double.NegativeInfinity;
            isAsking = false;
            server = 0;
        }

        /// <summary>The real time in UTC ticks. False while it is not known. Asks again from time to time until it is.</summary>
        public static bool TryGetTime(out long ticks)
        {
            if (serverTime == 0 && Seconds - askedAt > RetrySeconds) Ask();
            ticks = serverTime + (long)((Seconds - answeredAt) * TimeSpan.TicksPerSecond);
            return serverTime != 0;
        }

        /// <summary>Call when the player comes back, because a sleeping phone may stop counting.</summary>
        public static void Ask()
        {
            if (isAsking) return;
            isAsking = true;
            askedAt = Seconds;
            UnityWebRequest request = UnityWebRequest.Head(Servers[server]);
            request.timeout = TimeoutSeconds;
            request.SendWebRequest().completed += _ => Read(request);
        }

        private static void Read(UnityWebRequest request)
        {
            isAsking = false;
            bool isRead = DateTime.TryParse(request.GetResponseHeader("Date"), CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime time);
            if (request.result == UnityWebRequest.Result.Success && isRead)
            {
                serverTime = time.Ticks;
                answeredAt = Seconds;
            }
            else server = (server + 1) % Servers.Length; // the next try asks the other one

            request.Dispose();
        }
    }
}
