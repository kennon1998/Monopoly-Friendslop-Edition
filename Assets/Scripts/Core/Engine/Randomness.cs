using System;

namespace Monopoly.Core
{
    public interface IDice
    {
        /// <summary>Two values from 1 to 6.</summary>
        int[] Roll();
    }

    public interface IRandom
    {
        /// <summary>A value from 0 (inclusive) to max (exclusive).</summary>
        int Next(int max);
    }

    public sealed class SystemRandom : IRandom, IDice
    {
        readonly Random random;

        public SystemRandom() : this(Environment.TickCount) { }
        public SystemRandom(int seed) { random = new Random(seed); }

        public int Next(int max) => random.Next(max);
        public int[] Roll() => new[] { random.Next(1, 7), random.Next(1, 7) };
    }
}
