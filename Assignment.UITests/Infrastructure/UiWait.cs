using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics;
using System.Threading;

namespace Assignment.UITests.Infrastructure
{
    /// <summary>Ceka da se stanje na ekranu promeni umesto fiksnih pauza.</summary>
    internal static class UiWait
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(100);

        public static void Until(Func<bool> condition, string description) =>
            Until(condition, DefaultTimeout, description);

        public static void Until(Func<bool> condition, TimeSpan timeout, string description)
        {
            if (!TryUntil(condition, timeout))
            {
                Assert.Fail($"Timed out after {timeout.TotalSeconds:0.#} s waiting for: {description}");
            }
        }

        public static bool TryUntil(Func<bool> condition, TimeSpan timeout)
        {
            var stopwatch = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    if (condition()) return true;
                }
                catch (Exception)
                {
                    // UI se moze menjati dok ga citamo (element nestane izmedju dva poziva) - pokusaj ponovo.
                }

                if (stopwatch.Elapsed > timeout) return false;
                Thread.Sleep(PollInterval);
            }
        }
    }
}
