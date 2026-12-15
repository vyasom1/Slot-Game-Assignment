using System;
using System.Collections.Generic;
using System.Linq;

namespace SlotGame
{
    /// <summary>
    /// Core three-reel, single-payline slot rules. This class has no Unity
    /// lifecycle or UI dependency: call <see cref="Spin(int)"/> to receive a
    /// fully resolved result, then let the presentation layer animate towards it.
    /// </summary>
    public sealed class SlotMachine
    {
        private readonly SlotSymbol[] symbols;
        private readonly int[] cumulativeWeights;
        private readonly int totalWeight;
        private readonly Wallet wallet;
        private readonly IRandomSource random;

        public IReadOnlyList<SlotSymbol> Symbols => symbols;

        public Wallet Wallet => wallet;

        /// <param name="symbols">Configured symbol definitions with positive weights and unique ids.</param>
        /// <param name="wallet">Wallet that receives the bet and any payout.</param>
        /// <param name="random">
        /// Injectable random source. When omitted, one <see cref="SystemRandomSource"/>
        /// instance is created and reused for every spin. Pass a seeded source for
        /// deterministic runs.
        /// </param>
        public SlotMachine(IEnumerable<SlotSymbol> symbols, Wallet wallet, IRandomSource random = null)
        {
            if (symbols == null)
                throw new ArgumentNullException(nameof(symbols));

            this.symbols = symbols.ToArray();
            if (this.symbols.Length == 0)
                throw new ArgumentException("At least one slot symbol is required.", nameof(symbols));

            this.wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            this.random = random ?? new SystemRandomSource();

            cumulativeWeights = new int[this.symbols.Length];
            long weightSum = 0;

            for (int i = 0; i < this.symbols.Length; i++)
            {
                SlotSymbol symbol = this.symbols[i] ?? throw new ArgumentException("Slot symbols cannot be null.", nameof(symbols));
                symbol.Validate();

                if (this.symbols.Take(i).Any(other => other.Id == symbol.Id))
                    throw new ArgumentException($"Duplicate slot symbol id '{symbol.Id}'.", nameof(symbols));

                weightSum += symbol.ReelWeight;
                if (weightSum > int.MaxValue)
                    throw new ArgumentException("The combined reel weight is too large.", nameof(symbols));

                cumulativeWeights[i] = (int)weightSum;
            }

            totalWeight = (int)weightSum;
        }

        /// <summary>True when the bet is positive and the wallet can cover it.</summary>
        public bool CanSpin(int bet)
        {
            return wallet.CanAfford(bet);
        }

        /// <summary>
        /// Draws three independent weighted symbols, then atomically applies the
        /// bet and any payout once. The wallet is only changed after the payout
        /// has been calculated and the resulting balance is known to fit.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The bet is not positive.</exception>
        /// <exception cref="InvalidOperationException">The wallet cannot cover the bet.</exception>
        /// <exception cref="OverflowException">The payout or resulting balance would overflow.</exception>
        public SpinResult Spin(int bet)
        {
            if (bet <= 0)
                throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be greater than zero.");

            if (!wallet.CanAfford(bet))
                throw new InvalidOperationException($"Not enough credits for a bet of {bet}.");

            var reels = new SlotSymbol[SpinResult.ReelCount];
            for (int i = 0; i < reels.Length; i++)
                reels[i] = DrawSymbol();

            // Single payline: every reel must resolve to the same configured symbol.
            SlotSymbol winningSymbol = reels.All(symbol => symbol.Id == reels[0].Id) ? reels[0] : null;

            // Calculate the payout before touching the wallet so overflow cannot strand a deducted bet.
            int payout = winningSymbol == null ? 0 : checked(bet * winningSymbol.PayoutMultiplier);

            // One atomic wallet update applies the bet deduction and payout together.
            wallet.ApplySpin(bet, payout);

            return new SpinResult(reels, bet, payout, winningSymbol);
        }

        private SlotSymbol DrawSymbol()
        {
            // One roll over the cumulative weight table gives each symbol a chance
            // proportional to its configured weight.
            int roll = random.Next(totalWeight);
            if (roll < 0 || roll >= totalWeight)
                throw new InvalidOperationException($"Random source returned {roll}, outside [0, {totalWeight}).");

            for (int i = 0; i < cumulativeWeights.Length; i++)
            {
                if (roll < cumulativeWeights[i])
                    return symbols[i];
            }

            throw new InvalidOperationException("Weighted symbol lookup failed.");
        }
    }
}
