using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Diagnostics;
using System.Threading;

namespace Assignment.Tests.Integration
{
    // Ceka da uslov postane tacan umesto fiksne pauze, pada sa jasnom porukom po isteku vremena
    internal static class Wait
    {
        public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(5);

        public static void Until(Func<bool> condition, string description) =>
            Until(condition, DefaultTimeout, description);

        public static void Until(Func<bool> condition, TimeSpan timeout, string description)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!condition())
            {
                if (stopwatch.Elapsed > timeout)
                {
                    Assert.Fail($"Timed out after {timeout.TotalSeconds:0.#} s waiting for: {description}");
                }
                Thread.Sleep(PollInterval);
            }
        }
    }
}
