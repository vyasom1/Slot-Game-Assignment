using System;

namespace SlotGame
{
    /// <summary>
    /// Owns the player's credits. Bets and payouts are applied exactly once by
    /// <see cref="SlotMachine.Spin(int)"/> through this class.
    /// </summary>
    public sealed class Wallet
    {
        public int StartingCredits { get; }

        public int Credits { get; private set; }

        public Wallet(int startingCredits)
        {
            if (startingCredits < 0)
                throw new ArgumentOutOfRangeException(nameof(startingCredits), "Starting credits cannot be negative.");

            StartingCredits = startingCredits;
            Credits = startingCredits;
        }

        /// <summary>True when <paramref name="bet"/> is a valid bet the wallet can cover.</summary>
        public bool CanAfford(int bet)
        {
            return bet > 0 && Credits >= bet;
        }

        /// <summary>
        /// Deducts the bet if it is positive and affordable. Returns false and
        /// leaves the balance untouched otherwise.
        /// </summary>
        public bool TryPlaceBet(int bet)
        {
            if (!CanAfford(bet))
                return false;

            Credits -= bet;
            return true;
        }

        /// <summary>Adds a payout once. A zero payout is allowed; negative payouts are not.</summary>
        public void AddPayout(int payout)
        {
            if (payout < 0)
                throw new ArgumentOutOfRangeException(nameof(payout), "Payout cannot be negative.");

            Credits = checked(Credits + payout);
        }

        /// <summary>
        /// Atomically applies one spin's bet and payout. Validation and the
        /// complete checked calculation happen before <see cref="Credits"/> is
        /// assigned, so any exception leaves the balance untouched.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The bet is not positive or the payout is negative.</exception>
        /// <exception cref="InvalidOperationException">The wallet cannot cover the bet.</exception>
        /// <exception cref="OverflowException">The resulting balance would overflow.</exception>
        public void ApplySpin(int bet, int payout)
        {
            if (bet <= 0)
                throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be greater than zero.");

            if (payout < 0)
                throw new ArgumentOutOfRangeException(nameof(payout), "Payout cannot be negative.");

            if (Credits < bet)
                throw new InvalidOperationException($"Not enough credits for a bet of {bet}.");

            // The assignment only happens after the whole checked expression succeeds.
            Credits = checked(Credits - bet + payout);
        }
    }
}
