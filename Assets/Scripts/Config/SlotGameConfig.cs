using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// Serialized configuration shared by the rules layer and the presentation
    /// layer. The paytable, bet steps and reels all read this single asset, so
    /// displayed payout values can never drift from the values used by
    /// <see cref="SlotMachine"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SlotGameConfig", menuName = "Slot Game/Config")]
    public sealed class SlotGameConfig : ScriptableObject
    {
        [Header("Economy")]
        [SerializeField, Min(0)] private int startingCredits = 1000;
        [Tooltip("Ordered ascending, all positive. The first entry is the default bet.")]
        [SerializeField] private int[] betSteps = { 10, 25, 50, 100 };

        [Header("Symbols")]
        [Tooltip("Weight = relative draw chance. Multiplier = credits won per credit bet when three match.")]
        [SerializeField] private List<SlotSymbol> symbols = new List<SlotSymbol>();

        [Header("Reel timing")]
        [Tooltip("Seconds each reel spends travelling (excluding stagger and landing bounce).")]
        [SerializeField, Min(0.2f)] private float spinDuration = 1.5f;
        [Tooltip("Seconds between reel starts, which also staggers the stops.")]
        [SerializeField, Min(0f)] private float reelStagger = 0.15f;
        [Tooltip("Overshoot in pixels used for the subtle landing bounce.")]
        [SerializeField, Min(0f)] private float landingBounce = 6f;
        [SerializeField, Min(0.02f)] private float landingBounceDuration = 0.12f;
        [Tooltip("Randomised number of strip cells the reel travels; the result symbol always lands on the last one.")]
        [SerializeField, Min(1)] private int minSpinCells = 14;
        [SerializeField, Min(1)] private int maxSpinCells = 18;

        public int StartingCredits => startingCredits;
        public IReadOnlyList<int> BetSteps => betSteps;
        public IReadOnlyList<SlotSymbol> Symbols => symbols;
        public float SpinDuration => spinDuration;
        public float ReelStagger => reelStagger;
        public float LandingBounce => landingBounce;
        public float LandingBounceDuration => landingBounceDuration;
        public int MinSpinCells => minSpinCells;
        public int MaxSpinCells => maxSpinCells;

        public int MinBet => betSteps != null && betSteps.Length > 0 ? betSteps[0] : 0;
        public int MaxBet => betSteps != null && betSteps.Length > 0 ? betSteps[betSteps.Length - 1] : 0;

        /// <summary>Fills the playable defaults (economy, timing and the four supplied symbols).</summary>
        public void ApplyDefaults()
        {
            startingCredits = 1000;
            betSteps = new[] { 10, 50, 100 };
            spinDuration = 1.5f;
            reelStagger = 0.15f;
            landingBounce = 6f;
            landingBounceDuration = 0.12f;
            minSpinCells = 14;
            maxSpinCells = 18;
            symbols = new List<SlotSymbol>
            {
                new SlotSymbol("SEVEN", "SEVEN", 2, 50),
                new SlotSymbol("CHERRY", "CHERRY", 15, 6),
                new SlotSymbol("BELL", "BELL", 8, 12),
                new SlotSymbol("BAR", "BAR", 5, 20)
            };
        }

        /// <summary>Throws with a clear message when the configuration cannot drive a spin.</summary>
        public void Validate()
        {
            if (startingCredits < 0)
                throw new InvalidOperationException("Starting credits cannot be negative.");

            if (betSteps == null || betSteps.Length == 0)
                throw new InvalidOperationException("At least one bet step is required.");

            int previous = 0;
            for (int i = 0; i < betSteps.Length; i++)
            {
                if (betSteps[i] <= 0)
                    throw new InvalidOperationException("Bet steps must be positive.");
                if (betSteps[i] <= previous)
                    throw new InvalidOperationException("Bet steps must be sorted ascending.");
                previous = betSteps[i];
            }

            if (symbols == null || symbols.Count == 0)
                throw new InvalidOperationException("At least one symbol is required.");

            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i] == null)
                    throw new InvalidOperationException("Symbol list contains an empty entry.");
                symbols[i].Validate();
            }

            if (spinDuration <= 0f || landingBounceDuration <= 0f)
                throw new InvalidOperationException("Reel durations must be positive.");
            if (minSpinCells < 1 || maxSpinCells < minSpinCells)
                throw new InvalidOperationException("Spin cell range is invalid.");
        }

        /// <summary>Creates an in-memory default config, used as a fallback when no asset is assigned.</summary>
        public static SlotGameConfig CreateDefault()
        {
            SlotGameConfig config = CreateInstance<SlotGameConfig>();
            config.ApplyDefaults();
            return config;
        }

        // Unity editor callback: populates defaults when a new asset is created/reset.
        private void Reset()
        {
            ApplyDefaults();
        }
    }
}
