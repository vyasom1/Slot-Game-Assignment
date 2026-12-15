using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SlotGame.Audio;

namespace SlotGame.UI
{
    /// <summary>
    /// Owns the single <see cref="Wallet"/> and <see cref="SlotMachine"/> and
    /// drives the presentation. The spin result is always produced before any
    /// animation starts, and the controller never mutates the wallet itself:
    /// SlotMachine performs the one bet deduction and at most one payout.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        public const string StatusPlaceYourBet = "PLACE YOUR BET";
        public const string StatusSpinning = "SPINNING...";
        public const string StatusTryAgain = "TRY AGAIN";
        public const string StatusInsufficientCredits = "INSUFFICIENT CREDITS";

        [Header("Configuration")]
        [SerializeField] private SlotGameConfig config;

        [Header("Reels")]
        [SerializeField] private ReelView[] reels = new ReelView[SpinResult.ReelCount];

        [Header("UI")]
        [SerializeField] private Text creditsValue;
        [SerializeField] private Text betValue;
        [SerializeField] private Text lastWinValue;
        [SerializeField] private Text statusText;
        [SerializeField] private Button spinButton;
        [SerializeField] private Button betMinusButton;
        [SerializeField] private Button betPlusButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private Button leverButton;
        [SerializeField] private PaytableView paytable;
        [SerializeField] private Color statusColor = Color.white;
        [SerializeField] private Color winColor = new Color(0.96f, 0.77f, 0.26f);

        [Header("Audio")]
        [SerializeField] private AudioController audioController;

        [Header("Start Overlay")]
        [SerializeField] private GameObject startOverlay;
        [SerializeField] private Button playButton;

        [Header("Lever")]
        [Tooltip("Cabinet image whose sprite is swapped during the lever pull animation.")]
        [SerializeField] private Image cabinetImage;
        [Tooltip("Idle cabinet frame (supplied slot-machine1 artwork).")]
        [SerializeField] private Sprite cabinetIdle;
        [Tooltip("Lever pull sequence frames (supplied slot-machine2/3/4 artwork), shown in order.")]
        [SerializeField] private Sprite[] leverFrames;

        private Wallet wallet;
        private SlotMachine machine;
        private int betIndex;
        private bool spinning;
        private SpinResult lastResult;
        private Coroutine pulseRoutine;
        private Coroutine leverRoutine;

        /// <summary>True while the reels are animating towards a result.</summary>
        public bool IsSpinning => spinning;

        public int Credits => wallet != null ? wallet.Credits : 0;

        public int CurrentBet
        {
            get
            {
                if (config == null || config.BetSteps == null || config.BetSteps.Count == 0)
                    return 0;
                int index = Mathf.Clamp(betIndex, 0, config.BetSteps.Count - 1);
                return config.BetSteps[index];
            }
        }

        /// <summary>The most recent resolved spin, or null before the first spin.</summary>
        public SpinResult LastResult => lastResult;

        public string Status => statusText != null ? statusText.text : string.Empty;

        public SlotGameConfig Config => config;

        private void Awake()
        {
            if (config == null)
            {
                config = SlotGameConfig.CreateDefault();
                Debug.LogWarning("[Slot Game] No SlotGameConfig assigned; using built-in defaults.", this);
            }

            try
            {
                config.Validate();
            }
            catch (Exception ex)
            {
                Debug.LogError("[Slot Game] Invalid SlotGameConfig (" + ex.Message + "); using built-in defaults.", this);
                config = SlotGameConfig.CreateDefault();
            }

            // One wallet and one machine for the whole session.
            wallet = new Wallet(config.StartingCredits);
            machine = new SlotMachine(config.Symbols, wallet);
            betIndex = 0;

            if (reels == null || reels.Length != SpinResult.ReelCount)
            {
                Debug.LogError("[Slot Game] GameController requires exactly " + SpinResult.ReelCount + " reels.", this);
            }
            else
            {
                for (int i = 0; i < reels.Length; i++)
                {
                    if (reels[i] == null)
                        Debug.LogError("[Slot Game] Reel " + i + " is not assigned.", this);
                    else
                        reels[i].Initialize(config.Symbols, InitialSymbol(i));
                }
            }

            if (paytable != null)
                paytable.Build(config);

            if (spinButton != null)
                spinButton.onClick.AddListener(Spin);
            if (betMinusButton != null)
                betMinusButton.onClick.AddListener(delegate { ChangeBet(-1); });
            if (betPlusButton != null)
                betPlusButton.onClick.AddListener(delegate { ChangeBet(1); });
            if (resetButton != null)
                resetButton.onClick.AddListener(ResetDemo);
            if (leverButton != null)
                leverButton.onClick.AddListener(Spin);

            UpdateDisplays();
            SetStatus(StatusPlaceYourBet, statusColor);
            RefreshControls();
        }

        /// <summary>
        /// Spin entry point (wired to the Spin button). Expected validation
        /// problems are handled here so they never surface as UI exceptions.
        /// </summary>
        public void Spin()
        {
            if (spinning)
                return; // ignore repeat input while the reels are moving

            int bet = CurrentBet;
            if (!machine.CanSpin(bet))
            {
                SetStatus(StatusInsufficientCredits, statusColor);
                return;
            }

            spinning = true;
            RefreshControls(); // disable spin, bet controls and reset immediately
            SetStatus(StatusSpinning, statusColor);

            audioController?.PlayUIClick();
            audioController?.PlaySpinLoop();

            SpinResult result;
            try
            {
                // Exactly one wallet transaction, resolved before any animation.
                result = machine.Spin(bet);
            }
            catch (Exception ex)
            {
                spinning = false;
                RefreshControls();
                SetStatus(StatusPlaceYourBet, statusColor);
                audioController?.StopSpinLoop();
                Debug.LogException(ex, this);
                return;
            }

            lastResult = result;
            StartCoroutine(SpinRoutine(result));
            StartCoroutine(LeverPullRoutine());
        }

        /// <summary>Restores the configured starting state (enabled only while idle).</summary>
        public void ResetDemo()
        {
            if (spinning)
                return;

            audioController?.StopSpinLoop();
            audioController?.PlayUIClick();

            wallet = new Wallet(config.StartingCredits);
            machine = new SlotMachine(config.Symbols, wallet);
            betIndex = 0;
            lastResult = null;

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                    reels[i].ResetTo(config.Symbols, InitialSymbol(i));
            }

            if (pulseRoutine != null)
            {
                StopCoroutine(pulseRoutine);
                pulseRoutine = null;
                statusText.rectTransform.localScale = Vector3.one;
            }

            if (leverRoutine != null)
            {
                StopCoroutine(leverRoutine);
                leverRoutine = null;
            }
            if (cabinetImage != null && cabinetIdle != null)
                cabinetImage.sprite = cabinetIdle;

            UpdateDisplays();
            SetStatus(StatusPlaceYourBet, statusColor);
            RefreshControls();
        }

        private IEnumerator SpinRoutine(SpinResult result)
        {
            int remaining = 0;
            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] == null || i >= SpinResult.ReelCount)
                    continue;

                remaining++;
                ReelView reel = reels[i];
                int index = i;
                reel.PlaySpin(result.Reels[index], config, index * config.ReelStagger, delegate
                {
                    audioController?.PlayStopTick();
                    remaining--;
                });
            }

            while (remaining > 0)
                yield return null;

            audioController?.StopSpinLoop();

            // All reels stopped: refresh the readouts from the resolved result.
            UpdateDisplays();

            if (result.IsWin)
            {
                audioController?.PlayWinSound();
                SetStatus("YOU WIN " + result.Payout, winColor);
                StartWinPulse();
            }
            else
            {
                SetStatus(StatusTryAgain, statusColor);
            }

            spinning = false;
            RefreshControls();
        }

        private void ChangeBet(int direction)
        {
            if (spinning || config == null || config.BetSteps == null)
                return;

            int next = betIndex + direction;
            if (next < 0 || next >= config.BetSteps.Count)
                return;

            audioController?.PlayUIClick();
            betIndex = next;
            UpdateDisplays();
            RefreshControls();
        }

        /// <summary>Toggles audio mute via the SOUND ON/OFF toggle.</summary>
        public void ToggleSound()
        {
            audioController?.ToggleMuted();
        }

        public bool SoundMuted => audioController?.IsMuted ?? false;

        /// <summary>
        /// Briefly swaps the cabinet sprite through the supplied lever frames,
        /// then restores the idle frame. Runs concurrently with the reel animation
        /// and never touches the RNG or the resolved <see cref="SpinResult"/>.
        /// </summary>
        private IEnumerator LeverPullRoutine()
        {
            if (cabinetImage == null)
                yield break;

            var frames = leverFrames != null ? leverFrames : Array.Empty<Sprite>();
            if (frames.Length == 0)
                yield break;

            const float frameDuration = 0.12f;
            for (int i = 0; i < frames.Length; i++)
            {
                cabinetImage.sprite = frames[i];
                yield return new WaitForSeconds(frameDuration);
            }

            if (cabinetIdle != null)
                cabinetImage.sprite = cabinetIdle;
        }

        private void RefreshControls()
        {
            if (spinButton != null)
                spinButton.interactable = !spinning;
            if (resetButton != null)
                resetButton.interactable = !spinning;

            bool canChangeBet = !spinning && config != null && config.BetSteps != null;
            if (betMinusButton != null)
                betMinusButton.interactable = canChangeBet && betIndex > 0;
            if (betPlusButton != null)
                betPlusButton.interactable = canChangeBet && betIndex < config.BetSteps.Count - 1;
        }

        private void UpdateDisplays()
        {
            if (creditsValue != null)
                creditsValue.text = wallet.Credits.ToString();
            if (betValue != null)
                betValue.text = CurrentBet.ToString();
            if (lastWinValue != null)
                lastWinValue.text = (lastResult != null ? lastResult.Payout : 0).ToString();
        }

        private void SetStatus(string message, Color color)
        {
            if (statusText == null)
                return;

            statusText.text = message;
            statusText.color = color;
        }

        private SlotSymbol InitialSymbol(int reelIndex)
        {
            IReadOnlyList<SlotSymbol> symbols = config.Symbols;
            return symbols[reelIndex % symbols.Count];
        }

        private void StartWinPulse()
        {
            if (statusText == null)
                return;

            if (pulseRoutine != null)
                StopCoroutine(pulseRoutine);
            pulseRoutine = StartCoroutine(WinPulseRoutine());
        }

        /// <summary>Short, lightweight win pulse on the status text only.</summary>
        private IEnumerator WinPulseRoutine()
        {
            RectTransform rect = statusText.rectTransform;
            Vector3 baseScale = rect.localScale;
            Color baseColor = statusText.color;
            const float duration = 0.4f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
                rect.localScale = baseScale * (1f + 0.12f * k);
                statusText.color = Color.Lerp(baseColor, Color.white, k * 0.6f);
                yield return null;
            }

            rect.localScale = baseScale;
            statusText.color = baseColor;
            pulseRoutine = null;
        }
    }
}
