using System;
using System.Security.Cryptography;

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
        // Null for real games: every roll and shuffle then comes from the OS's cryptographic generator, so it is
        // unbiased and can't be predicted from the clock. A seed gives a repeatable sequence for tests.
        readonly Random seeded;

        public SystemRandom() { }
        public SystemRandom(int seed) { seeded = new Random(seed); }

        public int Next(int max) => seeded != null ? seeded.Next(max) : RandomNumberGenerator.GetInt32(max);
        public int[] Roll() => new[] { Next(6) + 1, Next(6) + 1 };
    }
}
