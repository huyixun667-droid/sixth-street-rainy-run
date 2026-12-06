using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ZenlessRunner
{
    /// <summary>
    /// Procedural PCM synthesizer creating a seamless 128 BPM electronic groove BGM
    /// and crisp arcade SFX (whoosh, jump, slide, pickup, ZZZ metallic parry clang, damage, UI click).
    /// </summary>
    public class RunnerAudioController : MonoBehaviour
    {
        private const int SampleRate = 44100;

        [Header("Gain Layer")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.78f;

        public float MusicVolume => IsMuted ? 0f : musicVolume;
        public float SfxVolume => IsMuted ? 0f : sfxVolume;
        public bool IsMuted { get; private set; }
        public AudioSource MusicSource => musicSource;
        public AudioSource SfxSource => sfxSource;
        public bool HasValidClips { get; private set; }

        public event Action<bool> MuteChanged;

        private AudioSource musicSource;
        private AudioSource sfxSource;

        private AudioClip bgmClip;
        private AudioClip sfxLaneWhoosh;
        private AudioClip sfxJump;
        private AudioClip sfxSlide;
        private AudioClip sfxPickup;
        private AudioClip sfxParry;
        private AudioClip sfxDamage;
        private AudioClip sfxUiClick;
        private AudioClip sfxFootstep;

        private void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            SynthesizeAllClips();
            ApplyEffectiveVolumes();

            if (bgmClip != null)
            {
                musicSource.clip = bgmClip;
                musicSource.Play();
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                ToggleMute();
            }

            if (musicSource != null)
            {
                // Subtle bullet-time pitch dip and idle attenuation
                float targetPitch = Mathf.Lerp(0.65f, 1.0f, Mathf.Clamp01(Time.timeScale));
                musicSource.pitch = Mathf.Lerp(musicSource.pitch, targetPitch, 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));

                bool isRunning = GameLoopManager.Instance != null && GameLoopManager.Instance.State == RunState.Running;
                float stateScale = isRunning ? 1f : 0.35f;
                musicSource.volume = MusicVolume * stateScale;
            }
        }

        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            ApplyEffectiveVolumes();
        }

        public void SetSfxVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            ApplyEffectiveVolumes();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            ApplyEffectiveVolumes();
            MuteChanged?.Invoke(IsMuted);
        }

        public void PlayLaneWhoosh() => PlaySfx(sfxLaneWhoosh, 0.55f, UnityEngine.Random.Range(0.95f, 1.08f));
        public void PlayJump() => PlaySfx(sfxJump, 0.72f, UnityEngine.Random.Range(0.96f, 1.05f));
        public void PlaySlide() => PlaySfx(sfxSlide, 0.65f, 1.0f);
        public void PlayPickup() => PlaySfx(sfxPickup, 0.7f, UnityEngine.Random.Range(0.92f, 1.08f));
        public void PlayParry() => PlaySfx(sfxParry, 1.0f, 1.0f);
        public void PlayDamage() => PlaySfx(sfxDamage, 0.9f, 1.0f);
        public void PlayUiClick() => PlaySfx(sfxUiClick, 0.55f, 1.0f);
        public void PlayFootstep() => PlaySfx(sfxFootstep, 0.52f, UnityEngine.Random.Range(0.92f, 1.12f));

        private void PlaySfx(AudioClip clip, float scale, float pitch)
        {
            if (clip == null || sfxSource == null || IsMuted || sfxVolume <= 0.001f)
            {
                return;
            }

            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, sfxVolume * scale);
        }

        private void ApplyEffectiveVolumes()
        {
            if (musicSource != null)
            {
                bool isRunning = GameLoopManager.Instance != null && GameLoopManager.Instance.State == RunState.Running;
                musicSource.volume = MusicVolume * (isRunning ? 1f : 0.35f);
            }
            if (sfxSource != null)
            {
                sfxSource.volume = SfxVolume;
            }
        }

        private void SynthesizeAllClips()
        {
            bgmClip = BuildFunkElectronicBgm();
            sfxLaneWhoosh = BuildNoiseSweepClip("SFX_LaneWhoosh", 0.09f, 0.35f);
            sfxJump = BuildSweepClip("SFX_Jump", 0.11f, 320f, 780f, 0.45f);
            sfxSlide = BuildSweepClip("SFX_Slide", 0.17f, 880f, 240f, 0.42f);
            sfxPickup = BuildSweepClip("SFX_Pickup", 0.09f, 880f, 1320f, 0.48f);
            sfxParry = BuildParryClangClip("SFX_Parry", 0.38f);
            sfxDamage = BuildDamageClip("SFX_Damage", 0.22f);
            sfxUiClick = BuildNoiseSweepClip("SFX_UiClick", 0.025f, 0.38f);
            sfxFootstep = BuildFootstepClip("SFX_Footstep", 0.055f);

            HasValidClips = bgmClip != null && bgmClip.length > 0f
                && sfxParry != null && sfxParry.length > 0f
                && sfxPickup != null && sfxPickup.length > 0f;
        }

        private static AudioClip BuildFunkElectronicBgm()
        {
            // 4 bars of 128 BPM = 16 beats = 7.5 seconds seamless loop
            const float bpm = 128f;
            float beatSec = 60f / bpm;
            float totalSec = beatSec * 16f;
            int totalSamples = Mathf.RoundToInt(totalSec * SampleRate);
            float[] samples = new float[totalSamples];

            // A-minor bass root per bar (A1=55, F1=43.65, G1=49, E1=41.2)
            float[] barRoots = { 55f, 43.65f, 49f, 52f };
            var rng = new System.Random(1337);
            float lpNoise = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = i / (float)SampleRate;
                float beatPos = t / beatSec;
                int beatIdx = Mathf.FloorToInt(beatPos) % 16;
                float fracBeat = beatPos - Mathf.Floor(beatPos);
                int bar = beatIdx / 4;

                // 1. Punchy 4-on-the-floor kick
                float kickEnv = Mathf.Exp(-fracBeat * 14f);
                float kickFreq = Mathf.Lerp(135f, 46f, Mathf.Min(1f, fracBeat * 5f));
                float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * (fracBeat * beatSec)) * kickEnv * 0.55f;

                // 2. Snare on beats 1 and 3 (2 & 4 in 1-based)
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.7f + rawNoise * 0.3f;
                float snare = 0f;
                if (beatIdx % 2 == 1)
                {
                    snare = (rawNoise * 0.6f + Mathf.Sin(2f * Mathf.PI * 185f * t) * 0.4f) * Mathf.Exp(-fracBeat * 18f) * 0.32f;
                }

                // 3. Crisp 8th-note hi-hat
                float eighthFrac = (beatPos * 2f) - Mathf.Floor(beatPos * 2f);
                float hat = (rawNoise - lpNoise) * Mathf.Exp(-eighthFrac * 36f) * 0.14f;

                // 4. Driving 16th-note funky synth bass
                float sixteenthPos = beatPos * 4f;
                int step16 = Mathf.FloorToInt(sixteenthPos);
                float frac16 = sixteenthPos - step16;
                float root = barRoots[bar] * ((step16 % 4 == 2) ? 2f : 1f);
                float bassWave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * root * t)) * 0.4f + Mathf.Sin(2f * Mathf.PI * root * t) * 0.6f;
                float bassEnv = Mathf.Exp(-frac16 * 5.5f);
                float bass = bassWave * bassEnv * 0.28f;

                // 5. Retro stab chord accent on beat 0 & 2.5
                float arp = 0f;
                if (step16 % 8 == 0 || step16 % 8 == 5)
                {
                    float f1 = root * 4f;
                    float f2 = root * 6f;
                    arp = (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t)) * 0.5f * Mathf.Exp(-frac16 * 7f) * 0.16f;
                }

                samples[i] = Mathf.Clamp(kick + snare + hat + bass + arp, -0.92f, 0.92f);
            }

            ApplyEdgeFade(samples);
            var clip = AudioClip.Create("BGM_NeonGroove128", totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildFootstepClip(string name, float duration)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(duration * SampleRate));
            float[] samples = new float[count];
            var rng = new System.Random(2026);
            float prevNoise = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                float env = Mathf.Exp(-t * 68f);
                float freq = Mathf.Lerp(320f, 140f, Mathf.Min(1f, u * 2.2f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thump = Mathf.Sin(phase) * 0.65f;

                float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = raw - prevNoise * 0.85f;
                prevNoise = raw;
                float tap = hp * Mathf.Exp(-t * 110f) * 0.45f;

                samples[i] = Mathf.Clamp((thump + tap) * env * 0.72f, -0.9f, 0.9f);
            }
            ApplyEdgeFade(samples);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildSweepClip(string name, float duration, float fStart, float fEnd, float gain)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float freq = Mathf.Lerp(fStart, fEnd, u);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = (1f - u) * (1f - u);
                samples[i] = Mathf.Sin(phase) * env * gain;
            }

            ApplyEdgeFade(samples);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildNoiseSweepClip(string name, float duration, float gain)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            var rng = new System.Random(name.GetHashCode());
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(0.15f, 0.55f, u);
                prev = prev * (1f - alpha) + n * alpha;
                float env = Mathf.Sin(Mathf.PI * u);
                samples[i] = prev * env * gain;
            }

            ApplyEdgeFade(samples);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildParryClangClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            float subPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;

                // Bright metallic bell triad + sub-bass impact drop
                float metalEnv = Mathf.Exp(-u * 6.5f);
                float bell = (Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.35f
                            + Mathf.Sin(2f * Mathf.PI * 2637f * t) * 0.25f) * metalEnv;

                float subFreq = Mathf.Lerp(160f, 44f, Mathf.Min(1f, u * 4f));
                subPhase += 2f * Mathf.PI * subFreq / SampleRate;
                float sub = Mathf.Sin(subPhase) * Mathf.Exp(-u * 8f) * 0.55f;

                samples[i] = Mathf.Clamp((bell + sub) * 0.85f, -0.95f, 0.95f);
            }

            ApplyEdgeFade(samples);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip BuildDamageClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(duration * SampleRate);
            float[] samples = new float[count];
            var rng = new System.Random(9001);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float u = i / (float)count;
                float saw = (2f * ((95f * t) % 1f) - 1f) * 0.45f;
                float crunch = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f;
                float env = Mathf.Exp(-u * 7f);
                samples[i] = Mathf.Clamp((saw + crunch) * env * 0.7f, -0.9f, 0.9f);
            }

            ApplyEdgeFade(samples);
            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static void ApplyEdgeFade(float[] samples)
        {
            int fadeSamples = Mathf.Min(samples.Length / 4, Mathf.RoundToInt(0.005f * SampleRate));
            for (int i = 0; i < fadeSamples; i++)
            {
                float w = i / (float)Mathf.Max(1, fadeSamples);
                samples[i] *= w;
                samples[samples.Length - 1 - i] *= w;
            }
        }
    }
}
