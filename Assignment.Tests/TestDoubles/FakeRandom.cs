using System;
using System.Collections.Generic;

namespace Assignment.Tests.TestDoubles
{
    /// <summary>
    /// Deterministicka zamena za Random: Next(min, max) vraca vrednost koju izracuna zadata funkcija
    /// i pamti argumente poziva, da test moze da proveri trazeni opseg.
    /// </summary>
    public class FakeRandom : Random
    {
        private readonly Func<int, int, int> _next;

        public FakeRandom(Func<int, int, int> next)
        {
            _next = next;
        }

        public List<Tuple<int, int>> Calls { get; } = new List<Tuple<int, int>>();

        /// <summary>Uvek vraca najmanju dozvoljenu vrednost (minValue).</summary>
        public static FakeRandom AlwaysMin() => new FakeRandom((min, max) => min);

        /// <summary>Uvek vraca najvecu dozvoljenu vrednost (maxValue - 1, jer je gornja granica ekskluzivna).</summary>
        public static FakeRandom AlwaysMax() => new FakeRandom((min, max) => max - 1);

        public override int Next(int minValue, int maxValue)
        {
            Calls.Add(Tuple.Create(minValue, maxValue));
            return _next(minValue, maxValue);
        }
    }
}
