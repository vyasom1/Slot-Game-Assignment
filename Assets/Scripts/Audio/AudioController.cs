using System;
using UnityEngine;

namespace SlotGame.Audio
{
    /// <summary>
    /// Minimal, WebGL-safe audio for the slot game.
    ///
    /// - Low-volume spin loop while the reels are moving.
    /// - One short stop tick as each reel lands.
    /// - Win sound only for a winning result.
    /// - Optional quiet UI click on bet / lever / reset.
    /// - No background music; nothing plays before the first user gesture.
    /// - Missing clips are silently ignored so gameplay always works.
    ///
    /// Audio sources are created on demand and reused. WebGL audio requires a
    /// user gesture to unlock, which every entry point here satisfies because it
    /// is only called from button/lever interaction.
    /// </summary>
    public sealed class AudioController : MonoBehaviour
    {
        [Header("Clips (optional)")]
        [Tooltip("Looped quietly while the reels are moving.")]
        [SerializeField] private AudioClip spinLoop;
        [Tooltip("Short tick played as each reel stops.")]
        [SerializeField] private AudioClip stopTick;
        [Tooltip("Played only when the spin is a win.")]
        [SerializeField] private AudioClip winSound;
        [Tooltip("Quiet click for UI interactions.")]
        [SerializeField] private AudioClip uiClick;

        [Header("Spin music")]
        [Tooltip("Requested MP3 played once when a valid spin starts.")]
        [SerializeField] private AudioClip spinMusic;
        [Range(0f, 1f)] [SerializeField] private float spinMusicVolume = 0.7f;

        [Header("Levels")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float spinLoopVolume = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float stopTickVolume = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float winVolume = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float uiClickVolume = 0.4f;

        private bool muted;
        private AudioSource spinSource;
        private AudioSource oneShotSource;

        public bool IsMuted => muted;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);

            spinSource = gameObject.AddComponent<AudioSource>();
            spinSource.loop = true;
            spinSource.playOnAwake = false;
            spinSource.volume = spinLoopVolume * masterVolume;

            oneShotSource = gameObject.AddComponent<AudioSource>();
            oneShotSource.playOnAwake = false;
            oneShotSource.volume = masterVolume;
        }

        public void SetMuted(bool value)
        {
            muted = value;
            oneShotSource.volume = muted ? 0f : masterVolume;
            spinSource.volume = muted ? 0f : spinLoopVolume * masterVolume;
            if (muted && spinSource.isPlaying)
                spinSource.Stop();
        }

        public void ToggleMuted()
        {
            SetMuted(!muted);
        }

        /// <summary>Starts the quiet spin loop. Safe to call while already looping.</summary>
        public void PlaySpinLoop()
        {
            if (muted || spinLoop == null)
                return;

            if (!spinSource.isPlaying)
            {
                spinSource.clip = spinLoop;
                spinSource.Play();
            }
        }

        /// <summary>Stops the spin loop. Safe to call when not playing.</summary>
        public void StopSpinLoop()
        {
            if (spinSource != null && spinSource.isPlaying)
                spinSource.Stop();
        }

        /// <summary>Plays one short stop tick as a reel lands.</summary>
        public void PlayStopTick()
        {
            PlayOneShot(stopTick, stopTickVolume);
        }

        /// <summary>Plays the win sound, only meaningful for a winning result.</summary>
        public void PlayWinSound()
        {
            PlayOneShot(winSound, winVolume);
        }

        /// <summary>Plays a quiet UI click.</summary>
        public void PlayUIClick()
        {
            PlayOneShot(uiClick, uiClickVolume);
        }

        /// <summary>Plays the requested music once when a valid spin starts. Respects mute; silent if clip missing.</summary>
        public void PlaySpinMusic()
        {
            PlayOneShot(spinMusic, spinMusicVolume);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (muted || clip == null || oneShotSource == null)
                return;

            oneShotSource.PlayOneShot(clip, volume);
        }

        private void OnDestroy()
        {
            if (spinSource != null)
                spinSource.Stop();
        }
    }
}
