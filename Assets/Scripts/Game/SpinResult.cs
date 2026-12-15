using System;
using System.Collections.Generic;

namespace SlotGame
{
    /// <summary>
    /// The predetermined outcome of one spin. The UI and reels should read this
    /// result; animation must never decide which symbols were drawn.
    /// </summary>
    public sealed class SpinResult
    {
        public const int ReelCount = 3;

        private readonly SlotSymbol[] reels;

        public IReadOnlyList<SlotSymbol> Reels => reels;

        public int Bet { get; }

        /// <summary>Credits returned by this spin. Zero for a loss.</summary>
        public int Payout { get; }

        /// <summary>The matching symbol when all three reels match, otherwise null.</summary>
        public SlotSymbol WinningSymbol { get; }

        public bool IsWin => WinningSymbol != null;

        /// <summary>Winning symbol's multiplier, or zero for a loss.</summary>
        public int PayoutMultiplier => WinningSymbol?.PayoutMultiplier ?? 0;

        internal SpinResult(SlotSymbol[] reels, int bet, int payout, SlotSymbol winningSymbol)
        {
            if (reels == null || reels.Length != ReelCount)
                throw new ArgumentException($"A spin result must contain exactly {ReelCount} reels.", nameof(reels));

            this.reels = reels;
            Bet = bet;
            Payout = payout;
            WinningSymbol = winningSymbol;
        }

        public SlotSymbol this[int reelIndex] => reels[reelIndex];
    }
}
