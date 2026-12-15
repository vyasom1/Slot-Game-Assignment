using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Presents one reel as a lightweight vertical strip of symbol cells inside a
    /// masked window. The strip is purely presentational: the reel is handed the
    /// symbol it must land on and animates towards it, so the animation can never
    /// decide the outcome.
    /// </summary>
    [RequireComponent(typeof(RectMask2D))]
    public sealed class ReelView : MonoBehaviour
    {
        private const float CellHorizontalPadding = 8f;

        private RectTransform content;
        private float cellHeight;
        private float cellWidth;
        private IReadOnlyList<SlotSymbol> symbols;
        private System.Random visualRandom;
        private Coroutine spinRoutine;

        /// <summary>Symbol currently centred in the window while at rest.</summary>
        public SlotSymbol RestSymbol { get; private set; }

        public bool IsSpinning => spinRoutine != null;

        /// <param name="symbols">Configured symbols used to fill the decorative part of the strip.</param>
        /// <param name="restSymbol">Symbol to show centred before any spin.</param>
        public void Initialize(IReadOnlyList<SlotSymbol> symbols, SlotSymbol restSymbol)
        {
            if (symbols == null || symbols.Count == 0)
                throw new ArgumentException("A reel needs at least one symbol.", nameof(symbols));

            // Presentation-only randomness, deliberately separate from the game RNG.
            visualRandom = new System.Random(GetInstanceID());
            this.symbols = symbols;
            EnsureContent();
            ResetTo(symbols, restSymbol);
        }

        /// <summary>Stops any animation and shows <paramref name="restSymbol"/> centred.</summary>
        public void ResetTo(IReadOnlyList<SlotSymbol> symbols, SlotSymbol restSymbol)
        {
            if (symbols == null || symbols.Count == 0)
                throw new ArgumentException("A reel needs at least one symbol.", nameof(symbols));

            this.symbols = symbols;
            if (spinRoutine != null)
            {
                StopCoroutine(spinRoutine);
                spinRoutine = null;
            }

            EnsureContent();
            BuildStrip(3, 0, restSymbol);
            content.anchoredPosition = Vector2.zero;
            RestSymbol = restSymbol;
        }

        /// <summary>
        /// Animates this reel to <paramref name="result"/>. The symbol, duration
        /// and delay are decided by the caller before the animation starts.
        /// </summary>
        /// <param name="delay">Seconds before this reel starts, used for staggered stops.</param>
        /// <param name="onComplete">Invoked once the reel has fully stopped (after the landing bounce).</param>
        public void PlaySpin(SlotSymbol result, SlotGameConfig config, float delay, Action onComplete)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            if (spinRoutine != null)
                StopCoroutine(spinRoutine);

            spinRoutine = StartCoroutine(SpinRoutine(result, config, delay, onComplete));
        }

        private void EnsureContent()
        {
            if (content != null)
                return;

            RectTransform view = (RectTransform)transform;
            cellHeight = view.rect.height;
            cellWidth = Mathf.Max(1f, view.rect.width - CellHorizontalPadding);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            content = (RectTransform)contentGo.transform;
            content.SetParent(view, false);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
        }

        /// <summary>
        /// Rebuilds the visible strip. <paramref name="finalIndex"/> receives the
        /// result symbol; every other cell is decorative filler.
        /// </summary>
        private void BuildStrip(int cellCount, int finalIndex, SlotSymbol finalSymbol)
        {
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                GameObject child = content.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            for (int i = 0; i < cellCount; i++)
                CreateCell(i, i == finalIndex ? finalSymbol : symbols[visualRandom.Next(symbols.Count)]);
        }

        private void CreateCell(int index, SlotSymbol symbol)
        {
            var cellGo = new GameObject("Cell_" + index, typeof(RectTransform));
            RectTransform cell = (RectTransform)cellGo.transform;
            cell.SetParent(content, false);
            cell.anchorMin = new Vector2(0.5f, 1f);
            cell.anchorMax = new Vector2(0.5f, 1f);
            cell.pivot = new Vector2(0.5f, 0.5f);
            // Cell 0 is centred at rest (the window is exactly one cell tall).
            cell.anchoredPosition = new Vector2(0f, -(index * cellHeight + cellHeight * 0.5f));
            cell.sizeDelta = new Vector2(cellWidth, cellHeight);

            var image = cellGo.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (symbol.Sprite != null)
            {
                image.sprite = symbol.Sprite;
                image.color = Color.white;
            }
            else
            {
                // Fallback so a symbol without art is still distinguishable.
                image.sprite = null;
                image.color = FallbackColor(symbol.Id);
            }
        }

        private IEnumerator SpinRoutine(SlotSymbol result, SlotGameConfig config, float delay, Action onComplete)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);

            int finalIndex = visualRandom.Next(config.MinSpinCells, config.MaxSpinCells + 1);
            // One extra cell below the landing spot keeps the bounce over solid artwork.
            BuildStrip(finalIndex + 2, finalIndex, result);
            content.anchoredPosition = Vector2.zero;

            float target = finalIndex * cellHeight;
            float elapsed = 0f;
            while (elapsed < config.SpinDuration)
            {
                elapsed += Time.deltaTime;
                float progress = SpinEase(Mathf.Clamp01(elapsed / config.SpinDuration));
                content.anchoredPosition = new Vector2(0f, target * progress);
                yield return null;
            }

            content.anchoredPosition = new Vector2(0f, target);

            // Subtle landing bounce: a small overshoot that settles exactly on target.
            if (config.LandingBounce > 0f && config.LandingBounceDuration > 0f)
            {
                float bounceElapsed = 0f;
                while (bounceElapsed < config.LandingBounceDuration)
                {
                    bounceElapsed += Time.deltaTime;
                    float u = Mathf.Clamp01(bounceElapsed / config.LandingBounceDuration);
                    content.anchoredPosition = new Vector2(0f, target + config.LandingBounce * Mathf.Sin(u * Mathf.PI));
                    yield return null;
                }

                content.anchoredPosition = new Vector2(0f, target);
            }

            RestSymbol = result;
            spinRoutine = null;
            if (onComplete != null)
                onComplete();
        }

        /// <summary>Quick ramp-up into a long, smoothly eased stop.</summary>
        private static float SpinEase(float t)
        {
            const float accelPortion = 0.18f;
            const float accelDistance = 0.12f;

            if (t < accelPortion)
            {
                float u = t / accelPortion;
                return accelDistance * u * u;
            }

            float d = (t - accelPortion) / (1f - accelPortion);
            float eased = 1f - Mathf.Pow(1f - d, 3f);
            return accelDistance + (1f - accelDistance) * eased;
        }

        private static Color FallbackColor(string id)
        {
            int hash = 0;
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < id.Length; i++)
                    hash = (hash * 31) + id[i];
            }

            return Color.HSVToRGB(Mathf.Abs(hash % 360) / 360f, 0.55f, 0.9f);
        }
    }
}
