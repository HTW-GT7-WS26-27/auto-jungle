using System;

namespace AutoJungle
{
    /// <summary>A random number generator whose whole state is one number, so a suspended run carries on with exactly the same luck.
    /// It stands in for System.Random wherever the rules take one.</summary>
    public class RunRandom : Random
    {
        /// <summary>The generator's state (SplitMix64). Saving and restoring it replays the same numbers.</summary>
        public ulong State;

        public RunRandom(int seed) { State = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; }
        public RunRandom(ulong state, bool raw) { State = state; }

        ulong NextBits()
        {
            ulong z = State += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        protected override double Sample() => (NextBits() >> 11) * (1.0 / (1UL << 53));
        public override double NextDouble() => Sample();
        public override int Next() => (int)(NextBits() >> 33);
        public override int Next(int maxValue) { if (maxValue < 0) throw new ArgumentOutOfRangeException(nameof(maxValue)); return (int)(Sample() * maxValue); }
        public override int Next(int minValue, int maxValue)
        {
            if (minValue > maxValue) throw new ArgumentOutOfRangeException(nameof(minValue));
            return minValue + (int)(Sample() * ((long)maxValue - minValue));
        }
        public override void NextBytes(byte[] buffer) { for (int i = 0; i < buffer.Length; i++) buffer[i] = (byte)NextBits(); }
    }
}
