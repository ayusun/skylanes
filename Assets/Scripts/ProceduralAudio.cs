using UnityEngine;

/// <summary>
/// Procedural audio synthesizer for Skylanes.
/// Synthesizes authentic retro sci-fi sound effects and music directly in C# using OnAudioFilterRead.
/// Does not require external audio clips or audio files!
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class ProceduralAudio : MonoBehaviour
{
    public static ProceduralAudio Instance { get; private set; }

    private AudioSource audioSource;
    private int sampleRate = 44100;

    // Engine sound state
    private float enginePhase = 0f;
    private float targetEngineFreq = 85f;
    private float currentEngineFreq = 85f;
    private float engineVolume = 0.045f;
    private volatile float engineGain;
    private const string MutePreferenceKey = "Skylanes_AudioMuted";
    public bool IsMuted { get; private set; }

    // Sound effect trigger states
    private float jumpTimer = 0f;
    private float jumpDuration = 0.35f;
    private float jumpPhase = 0f;

    private float boostTimer = 0f;
    private float boostDuration = 0.6f;
    private float boostPhase = 0f;

    private float crashTimer = 0f;
    private float crashDuration = 1.0f;
    private System.Random random = new System.Random();

    private float victoryTimer = 0f;
    private float victoryDuration = 2.4f;
    private float victoryPhase = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = true;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f; // 2D stereo
        audioSource.volume = 0.8f;
        IsMuted = PlayerPrefs.GetInt(MutePreferenceKey, 0) == 1;
        audioSource.mute = IsMuted;
        sampleRate = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 44100;
        
        // Start playing continuous stream
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    public void SetEngineSpeedRatio(float ratio)
    {
        // Speed ratio 0.0 to 1.0 maps to 80Hz - 220Hz saw hum
        targetEngineFreq = Mathf.Lerp(80f, 230f, Mathf.Clamp01(ratio));
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        audioSource.mute = IsMuted;
        PlayerPrefs.SetInt(MutePreferenceKey, IsMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void PlayJump()
    {
        jumpTimer = jumpDuration;
        jumpPhase = 0f;
    }

    public void PlayBoost()
    {
        boostTimer = boostDuration;
        boostPhase = 0f;
    }

    public void PlayCrash()
    {
        crashTimer = crashDuration;
    }

    public void PlayVictory()
    {
        victoryTimer = victoryDuration;
        victoryPhase = 0f;
    }

    private void Update()
    {
        currentEngineFreq = Mathf.Lerp(currentEngineFreq, targetEngineFreq, Time.deltaTime * 6f);
        if (Input.GetKeyDown(KeyCode.M)) ToggleMute();

        engineGain = 0f;
        if (GameManager.Instance != null && GameManager.Instance.state == GameState.Playing && ShipController.Instance != null)
        {
            engineGain = Mathf.Lerp(0.15f, 1f, Mathf.InverseLerp(0f, ShipController.Instance.maxSpeed, ShipController.Instance.CurrentSpeed));
        }
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; i < data.Length; i += channels)
        {
            float sample = 0f;

            // 1. Engine Hum (Rich dual-saw with slight sub-harmonic)
            float engineInc = (currentEngineFreq * 2f * Mathf.PI) / sampleRate;
            enginePhase += engineInc;
            if (enginePhase > 2f * Mathf.PI) enginePhase -= 2f * Mathf.PI;
            
            // A rounded, quiet engine tone avoids the harsh buzz of the old saw wave.
            float engineTone = Mathf.Sin(enginePhase) * 0.9f + Mathf.Sin(enginePhase * 0.5f) * 0.1f;
            sample += engineTone * engineVolume * engineGain;

            // 2. Jump Sound (Ascending pitch sweep)
            if (jumpTimer > 0f)
            {
                float t = 1.0f - (jumpTimer / jumpDuration);
                float jumpFreq = Mathf.Lerp(250f, 850f, Mathf.Sqrt(t));
                jumpPhase += (jumpFreq * 2f * Mathf.PI) / sampleRate;
                float jumpSample = Mathf.Sin(jumpPhase) * (1.0f - t) * 0.18f;
                sample += jumpSample;
                jumpTimer -= 1.0f / sampleRate;
            }

            // 3. Boost Pad Sound (Rising twin arpeggio)
            if (boostTimer > 0f)
            {
                float t = 1.0f - (boostTimer / boostDuration);
                float step = Mathf.Floor(t * 6f);
                float boostFreq = 440f * Mathf.Pow(1.2599f, step); // Major third steps
                boostPhase += (boostFreq * 2f * Mathf.PI) / sampleRate;
                float boostSample = Mathf.Sin(boostPhase) * (1.0f - t * 0.5f) * 0.28f;
                sample += boostSample * 0.65f;
                boostTimer -= 1.0f / sampleRate;
            }

            // 4. Crash Sound (Distorted explosion noise burst)
            if (crashTimer > 0f)
            {
                float t = 1.0f - (crashTimer / crashDuration);
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                float envelope = Mathf.Pow(1.0f - t, 2.5f);
                sample += noise * envelope * 0.32f;
                crashTimer -= 1.0f / sampleRate;
            }

            // 5. Victory Fanfare (Celebratory multi-note arpeggio)
            if (victoryTimer > 0f)
            {
                float t = 1.0f - (victoryTimer / victoryDuration);
                // Notes: C5 (523Hz), E5 (659Hz), G5 (784Hz), C6 (1046Hz), E6 (1318Hz), G6 (1568Hz)
                float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f, 1567.98f };
                int noteIndex = Mathf.Clamp((int)(t * notes.Length * 1.5f), 0, notes.Length - 1);
                float noteFreq = notes[noteIndex];
                
                victoryPhase += (noteFreq * 2f * Mathf.PI) / sampleRate;
                float victorySample = Mathf.Sin(victoryPhase) * 0.24f;
                // Add square overtone for retro arcade charm
                victorySample += (Mathf.Sin(victoryPhase) > 0 ? 0.035f : -0.035f);
                sample += victorySample * (1.0f - t * 0.4f);
                victoryTimer -= 1.0f / sampleRate;
            }

            // Clamp sample to prevent clipping
            sample = Mathf.Clamp(sample, -1f, 1f);

            for (int c = 0; c < channels; c++)
            {
                data[i + c] = sample;
            }
        }
    }
}
