using System;

namespace SlotGame
{
    /// <summary>
    /// Minimal random abstraction so spins can be driven by a seeded or scripted
    /// source in tests without changing the game rules.
    /// </summary>
    public interface IRandomSource
    {
        /// <summary>Returns a value in the range [0, <paramref name="maxExclusive"/>).</summary>
        int Next(int maxExclusive);
    }

    /// <summary>
    /// Default random source backed by a single <see cref="Random"/> instance.
    /// Pass a seed to make a run reproducible.
    /// </summary>
    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly Random random;

        public SystemRandomSource()
        {
            random = new Random();
        }

        public SystemRandomSource(int seed)
        {
            random = new Random(seed);
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "The exclusive upper bound must be positive.");

            return random.Next(maxExclusive);
        }
    }
}
