using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SlotGame;

namespace SlotGame.Tests
{
    public sealed class SlotMachineTests
    {
        private static SlotSymbol Symbol(string id, int weight = 1, int multiplier = 0)
        {
            return new SlotSymbol(id, id, weight, multiplier);
        }

        private static SlotMachine CreateMachine(
            int startingCredits,
            IRandomSource random,
            params SlotSymbol[] symbols)
        {
            return new SlotMachine(symbols, new Wallet(startingCredits), random);
        }

        [Test]
        public void Spin_DrawsThreeSymbolsFromConfiguredSet()
        {
            SlotSymbol a = Symbol("A");
            SlotSymbol b = Symbol("B");
            SlotSymbol c = Symbol("C");
            var machine = CreateMachine(100, new SequenceRandomSource(0, 1, 2), a, b, c);

            SpinResult result = machine.Spin(10);

            Assert.That(result.Reels.Count, Is.EqualTo(SpinResult.ReelCount));
            Assert.That(result.Reels.Select(s => s.Id), Is.EqualTo(new[] { "A", "B", "C" }));
            Assert.That(result.Reels, Is.All.Matches<SlotSymbol>(s => ReferenceEquals(s, a) || ReferenceEquals(s, b) || ReferenceEquals(s, c)));
        }

        [Test]
        public void Spin_AllThreeMatch_AwardsPayoutExactlyOnce()
        {
            SlotSymbol jackpot = Symbol("JACKPOT", multiplier: 5);
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { jackpot }, wallet, new SequenceRandomSource(0, 0, 0));

            SpinResult result = machine.Spin(10);

            Assert.That(result.IsWin, Is.True);
            Assert.That(result.WinningSymbol, Is.SameAs(jackpot));
            Assert.That(result.PayoutMultiplier, Is.EqualTo(5));
            Assert.That(result.Payout, Is.EqualTo(50));
            Assert.That(wallet.Credits, Is.EqualTo(140)); // 100 - 10 + 50
        }

        [Test]
        public void Spin_OnlyTwoSymbolsMatch_IsALoss()
        {
            SlotSymbol a = Symbol("A", multiplier: 5);
            SlotSymbol b = Symbol("B");
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { a, b }, wallet, new SequenceRandomSource(0, 0, 1));

            SpinResult result = machine.Spin(10);

            Assert.That(result.IsWin, Is.False);
            Assert.That(result.WinningSymbol, Is.Null);
            Assert.That(result.Payout, Is.Zero);
            Assert.That(wallet.Credits, Is.EqualTo(90)); // bet deducted once, no payout
        }

        [Test]
        public void Spin_Loss_DeductsBetOnce()
        {
            SlotSymbol a = Symbol("A");
            SlotSymbol b = Symbol("B");
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { a, b }, wallet, new SequenceRandomSource(0, 1, 0));

            machine.Spin(25);

            Assert.That(wallet.Credits, Is.EqualTo(75));
        }

        [Test]
        public void Spin_WithInsufficientCredits_ThrowsAndLeavesBalanceUntouched()
        {
            SlotSymbol a = Symbol("A", multiplier: 10);
            var wallet = new Wallet(5);
            var machine = new SlotMachine(new[] { a }, wallet, new SequenceRandomSource(0, 0, 0));

            Assert.Throws<InvalidOperationException>(() => machine.Spin(10));
            Assert.That(wallet.Credits, Is.EqualTo(5));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Spin_WithNonPositiveBet_ThrowsAndLeavesBalanceUntouched(int bet)
        {
            SlotSymbol a = Symbol("A");
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { a }, wallet, new SequenceRandomSource(0, 0, 0));

            Assert.Throws<ArgumentOutOfRangeException>(() => machine.Spin(bet));
            Assert.That(wallet.Credits, Is.EqualTo(100));
        }

        [Test]
        public void Spin_UsesCumulativeWeights()
        {
            SlotSymbol a = Symbol("A", weight: 1);
            SlotSymbol b = Symbol("B", weight: 3);
            SlotSymbol c = Symbol("C", weight: 1);
            var random = new SequenceRandomSource(0, 1, 4);
            var machine = CreateMachine(100, random, a, b, c);

            SpinResult result = machine.Spin(1);

            Assert.That(result.Reels.Select(s => s.Id), Is.EqualTo(new[] { "A", "B", "C" }));
            Assert.That(random.RequestedMaxima, Is.All.EqualTo(5));
        }

        [Test]
        public void Spin_WithSameSeed_ProducesSameOutcomes()
        {
            SlotSymbol a = Symbol("A", weight: 2, multiplier: 4);
            SlotSymbol b = Symbol("B", weight: 3, multiplier: 2);
            SlotSymbol c = Symbol("C", weight: 5, multiplier: 1);

            var firstMachine = CreateMachine(1_000, new SystemRandomSource(12345), a, b, c);
            var secondMachine = CreateMachine(1_000, new SystemRandomSource(12345), a, b, c);

            for (int i = 0; i < 50; i++)
            {
                SpinResult first = firstMachine.Spin(10);
                SpinResult second = secondMachine.Spin(10);

                Assert.That(second.Reels.Select(s => s.Id), Is.EqualTo(first.Reels.Select(s => s.Id)));
                Assert.That(second.Payout, Is.EqualTo(first.Payout));
                Assert.That(secondMachine.Wallet.Credits, Is.EqualTo(firstMachine.Wallet.Credits));
            }
        }

        [Test]
        public void Spin_WithZeroMultiplier_StillCountsAsAWinButPaysNothing()
        {
            SlotSymbol free = Symbol("FREE", multiplier: 0);
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { free }, wallet, new SequenceRandomSource(0, 0, 0));

            SpinResult result = machine.Spin(10);

            Assert.That(result.IsWin, Is.True);
            Assert.That(result.Payout, Is.Zero);
            Assert.That(wallet.Credits, Is.EqualTo(90));
        }

        [Test]
        public void Constructor_RejectsZeroWeight()
        {
            Assert.Throws<ArgumentException>(() =>
                CreateMachine(100, new SequenceRandomSource(), Symbol("A", weight: 0)));
        }

        [Test]
        public void Constructor_RejectsNegativeMultiplier()
        {
            Assert.Throws<ArgumentException>(() =>
                CreateMachine(100, new SequenceRandomSource(), Symbol("A", multiplier: -1)));
        }

        [Test]
        public void Constructor_RejectsDuplicateSymbolIds()
        {
            Assert.Throws<ArgumentException>(() =>
                CreateMachine(100, new SequenceRandomSource(), Symbol("A"), Symbol("A")));
        }

        [Test]
        public void Constructor_RejectsEmptySymbolList()
        {
            Assert.Throws<ArgumentException>(() =>
                CreateMachine(100, new SequenceRandomSource()));
        }

        [Test]
        public void Wallet_RejectsNegativeStartingCredits()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Wallet(-1));
        }

        [Test]
        public void Wallet_RejectsNegativePayout()
        {
            var wallet = new Wallet(10);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.AddPayout(-1));
            Assert.That(wallet.Credits, Is.EqualTo(10));
        }

        [Test]
        public void Spin_WhenBetTimesMultiplierOverflows_LeavesCreditsUntouched()
        {
            SlotSymbol huge = Symbol("HUGE", multiplier: int.MaxValue);
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { huge }, wallet, new SequenceRandomSource(0, 0, 0));

            Assert.Throws<OverflowException>(() => machine.Spin(2));
            Assert.That(wallet.Credits, Is.EqualTo(100));
        }

        [Test]
        public void Spin_WhenCreditAdditionOverflows_LeavesCreditsUntouched()
        {
            const int startingCredits = int.MaxValue - 5;
            SlotSymbol symbol = Symbol("A", multiplier: 10);
            var wallet = new Wallet(startingCredits);
            var machine = new SlotMachine(new[] { symbol }, wallet, new SequenceRandomSource(0, 0, 0));

            // (int.MaxValue - 5) - 1 + 10 would overflow.
            Assert.Throws<OverflowException>(() => machine.Spin(1));
            Assert.That(wallet.Credits, Is.EqualTo(startingCredits));
        }

        [Test]
        public void Wallet_ApplySpin_WhenCreditAdditionOverflows_LeavesCreditsUntouched()
        {
            const int startingCredits = int.MaxValue - 5;
            var wallet = new Wallet(startingCredits);

            Assert.Throws<OverflowException>(() => wallet.ApplySpin(1, 10));
            Assert.That(wallet.Credits, Is.EqualTo(startingCredits));
        }

        [Test]
        public void Wallet_ApplySpin_RejectsInvalidInputsWithoutChangingCredits()
        {
            var wallet = new Wallet(10);

            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.ApplySpin(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.ApplySpin(-1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => wallet.ApplySpin(5, -1));
            Assert.Throws<InvalidOperationException>(() => wallet.ApplySpin(11, 0));
            Assert.That(wallet.Credits, Is.EqualTo(10));
        }

        [TestCase(100, true)]
        [TestCase(50, true)]
        [TestCase(101, false)]
        [TestCase(0, false)]
        [TestCase(-10, false)]
        public void CanSpin_AcceptsOnlyPositiveAffordableBets(int bet, bool expected)
        {
            var wallet = new Wallet(100);
            var machine = new SlotMachine(new[] { Symbol("A") }, wallet, new SequenceRandomSource());

            Assert.That(machine.CanSpin(bet), Is.EqualTo(expected));
            Assert.That(wallet.Credits, Is.EqualTo(100));
        }

        [Test]
        public void Spin_WithBetEqualToAvailableCredits_LossLeavesZeroCredits()
        {
            SlotSymbol a = Symbol("A");
            SlotSymbol b = Symbol("B");
            var wallet = new Wallet(50);
            var machine = new SlotMachine(new[] { a, b }, wallet, new SequenceRandomSource(0, 1, 0));

            SpinResult result = machine.Spin(50);

            Assert.That(result.IsWin, Is.False);
            Assert.That(result.Payout, Is.Zero);
            Assert.That(wallet.Credits, Is.Zero);
        }

        [Test]
        public void Spin_WithBetEqualToAvailableCredits_WinPaysCorrectly()
        {
            SlotSymbol symbol = Symbol("A", multiplier: 2);
            var wallet = new Wallet(50);
            var machine = new SlotMachine(new[] { symbol }, wallet, new SequenceRandomSource(0, 0, 0));

            SpinResult result = machine.Spin(50);

            Assert.That(result.IsWin, Is.True);
            Assert.That(result.Payout, Is.EqualTo(100));
            Assert.That(wallet.Credits, Is.EqualTo(100));
        }

        /// <summary>Scripted random source that returns preset rolls and records requested bounds.</summary>
        private sealed class SequenceRandomSource : IRandomSource
        {
            private readonly Queue<int> rolls;

            public SequenceRandomSource(params int[] rolls)
            {
                this.rolls = new Queue<int>(rolls);
            }

            public List<int> RequestedMaxima { get; } = new List<int>();

            public int Next(int maxExclusive)
            {
                RequestedMaxima.Add(maxExclusive);

                if (rolls.Count == 0)
                    throw new InvalidOperationException("The test sequence ran out of rolls.");

                int roll = rolls.Dequeue();
                Assert.That(roll, Is.InRange(0, maxExclusive - 1));
                return roll;
            }
        }
    }
}
