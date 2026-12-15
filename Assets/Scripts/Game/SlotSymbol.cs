using System;
using UnityEngine;

namespace SlotGame
{
    /// <summary>
    /// A single symbol that can appear on a reel. Symbols are plain data so that
    /// the slot rules stay independent of any scene, UI, or animation.
    /// </summary>
    [Serializable]
    public sealed class SlotSymbol
    {
        [SerializeField] private string id = string.Empty;
        [SerializeField] private string displayName = string.Empty;
        [SerializeField] private Sprite sprite;
        [SerializeField, Min(1)] private int reelWeight = 1;
        [SerializeField, Min(0)] private int payoutMultiplier;

        /// <summary>Stable identifier used to compare symbols on the payline.</summary>
        public string Id => id;

        public string DisplayName => displayName;

        /// <summary>Sprite used by the reels when this symbol is displayed. May be null.</summary>
        public Sprite Sprite => sprite;

        /// <summary>Relative chance of drawing this symbol. Must be at least 1.</summary>
        public int ReelWeight => reelWeight;

        /// <summary>Credits won per credit bet when three of this symbol match.</summary>
        public int PayoutMultiplier => payoutMultiplier;

        /// <summary>Creates a symbol. Intended for code and tests; Unity serializes the fields directly.</summary>
        public SlotSymbol(string id, string displayName, int reelWeight, int payoutMultiplier, Sprite sprite = null)
        {
            this.id = id;
            this.displayName = displayName;
            this.reelWeight = reelWeight;
            this.payoutMultiplier = payoutMultiplier;
            this.sprite = sprite;
        }

        /// <summary>Parameterless constructor required for Unity serialization.</summary>
        public SlotSymbol()
        {
        }

        /// <summary>Throws when this symbol cannot be used by <see cref="SlotMachine"/>.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A slot symbol must have a non-empty id.", nameof(id));
            if (reelWeight < 1)
                throw new ArgumentException($"Symbol '{id}' must have a reel weight of at least 1.", nameof(reelWeight));
            if (payoutMultiplier < 0)
                throw new ArgumentException($"Symbol '{id}' cannot have a negative payout multiplier.", nameof(payoutMultiplier));
        }
    }
}
