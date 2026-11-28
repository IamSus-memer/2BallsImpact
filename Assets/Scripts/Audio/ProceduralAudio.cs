using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Audio
{
    public enum SoundType
    {
        SwingLight,
        SwingHeavy,
        HitPunch,
        HitSlash,
        HitBlunt,
        Parry,
        Dash,
        EnergyCharge,
        EnergyBlast,
        GroundSlam,
        Teleport,
        KO_Gong,
        CountdownBeep,
        FightBell,
        MenuClick
    }

    public enum BgmTheme
    {
        Menu = 0,
        Cyber = 1,
        Temple = 2,
        Waterfall = 3,
        Volcano = 4,
        Galaxy = 5
    }

    public class ProceduralAudio : MonoBehaviour
    {
        private static ProceduralAudio _instance;
        private static Dictionary<SoundType, AudioClip> _clipCache = new Dictionary<SoundType, AudioClip>();
        private static Dictionary<BgmTheme, AudioClip> _bgmCache = new Dictionary<BgmTheme, AudioClip>();

        public static float SfxVolume { get; private set; } = 0.85f;
        public static float BgmVolume { get; private set; } = 0.36f;
        public static bool IsMuted { get; private set; } = false;

        private const string PREF_SFX = "SF2D_SfxVol";
        private const string PREF_BGM = "SF2D_BgmVol";
        private const string PREF_MUTE = "SF2D_Muted";

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private BgmTheme _currentBgm = BgmTheme.Menu;
        private bool _hasActiveBgm = false;

        public static ProceduralAudio Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("ProceduralAudioManager");
                    _instance = go.AddComponent<ProceduralAudio>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;

            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX, 0.85f));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_BGM, 0.36f));
            IsMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;
            ApplyAudioSettings();
        }

        public static void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_SFX, SfxVolume);
            ApplyAudioSettings();
        }

        public static void SetBgmVolume(float value)
        {
            BgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PREF_BGM, BgmVolume);
            ApplyAudioSettings();
        }

        public static void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(PREF_MUTE, IsMuted ? 1 : 0);
            ApplyAudioSettings();
        }

        public static void ToggleMute()
        {
            SetMuted(!IsMuted);
        }

        public static void ApplyAudioSettings()
        {
            if (_instance == null) return;
            if (_instance._bgmSource != null)
            {
                _instance._bgmSource.volume = IsMuted ? 0f : BgmVolume;
                _instance._bgmSource.mute = IsMuted;
            }
            if (_instance._sfxSource != null)
            {
                _instance._sfxSource.mute = IsMuted;
            }
        }

        public static BgmTheme GetThemeForArena(ArenaType arenaType)
        {
            switch (arenaType)
            {
                case ArenaType.AncientTemple: return BgmTheme.Temple;
                case ArenaType.MysticWaterfall: return BgmTheme.Waterfall;
                case ArenaType.VolcanicCanyon: return BgmTheme.Volcano;
                case ArenaType.CosmicGalaxy: return BgmTheme.Galaxy;
                default: return BgmTheme.Cyber;
            }
        }

        public static void PlayBgm(BgmTheme theme)
        {
            if (Instance == null || Instance._bgmSource == null) return;
            if (Instance._hasActiveBgm && Instance._currentBgm == theme && Instance._bgmSource.isPlaying)
                return;

            AudioClip clip = GetOrCreateBgmClip(theme);
            if (clip == null) return;

            Instance._currentBgm = theme;
            Instance._hasActiveBgm = true;
            Instance._bgmSource.clip = clip;
            ApplyAudioSettings();
            Instance._bgmSource.Play();
        }

        public static void Play(SoundType sound, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null || IsMuted || SfxVolume <= 0.001f) return;
            AudioClip clip = GetOrCreateClip(sound);
            if (clip != null)
            {
                Instance._sfxSource.pitch = pitch * Random.Range(0.95f, 1.05f);
                Instance._sfxSource.PlayOneShot(clip, volume * SfxVolume);
            }
        }

        private static AudioClip GetOrCreateBgmClip(BgmTheme theme)
        {
            if (_bgmCache.TryGetValue(theme, out var clip) && clip != null)
                return clip;

            clip = GenerateBgmClip(theme);
            if (clip != null)
                _bgmCache[theme] = clip;

            return clip;
        }

        private static AudioClip GenerateBgmClip(BgmTheme theme)
        {
            int sampleRate = 22050;
            float duration = 6.4f;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            float[] menuArp = { 220f, 261.63f, 329.63f, 392f, 329.63f, 261.63f, 196f, 246.94f };
            float[] cyberBass = { 73.42f, 73.42f, 87.31f, 98.00f, 110.00f, 98.00f, 87.31f, 82.41f };
            float[] cyberLead = { 293.66f, 349.23f, 440f, 523.25f, 440f, 392f, 349.23f, 329.63f };
            float[] templeScale = { 293.66f, 311.13f, 392.00f, 440.00f, 466.16f, 587.33f, 440.00f, 392.00f };
            float[] waterHarp = { 261.63f, 329.63f, 392.00f, 493.88f, 587.33f, 493.88f, 392.00f, 329.63f };
            float[] volcanoBass = { 82.41f, 82.41f, 87.31f, 82.41f, 98.00f, 87.31f, 82.41f, 73.42f };
            float[] galaxyNotes = { 349.23f, 440.00f, 523.25f, 659.25f, 523.25f, 440.00f, 392.00f, 329.63f };

            float smoothNoise = 0f;
            uint rngState = (uint)(12345 + (int)theme * 997);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float stepLen = 0.4f;
                int stepIdx = (int)(t / stepLen) % 8;
                float stepT = t % stepLen;
                float noteEnv = Mathf.Sin(Mathf.Min(1f, stepT / 0.03f) * Mathf.PI * 0.5f) * Mathf.Exp(-stepT * 5.2f);

                rngState = rngState * 1664525u + 1013904223u;
                float rawNoise = ((rngState & 0xFFFF) / 32768f) - 1f;
                smoothNoise = smoothNoise * 0.93f + rawNoise * 0.07f;

                float val = 0f;
                switch (theme)
                {
                    case BgmTheme.Menu:
                    {
                        float pad = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.28f
                                  + Mathf.Sin(2f * Mathf.PI * 164.81f * t) * 0.18f
                                  + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.12f;
                        float swell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 2f);
                        float arp = Mathf.Sin(2f * Mathf.PI * menuArp[stepIdx] * t) * noteEnv * 0.24f;
                        val = pad * swell + arp;
                        break;
                    }
                    case BgmTheme.Cyber:
                    {
                        float beatT = t % 0.2f;
                        float kick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 45f, beatT / 0.2f) * beatT) * Mathf.Exp(-beatT * 18f) * 0.34f;
                        float bassFreq = cyberBass[stepIdx];
                        float bassWave = (Mathf.Sin(2f * Mathf.PI * bassFreq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * bassFreq * t)) * Mathf.Exp(-(t % 0.2f) * 6f) * 0.30f;
                        float lead = Mathf.Sin(2f * Mathf.PI * cyberLead[stepIdx] * t) * noteEnv * 0.20f;
                        val = kick + bassWave + lead;
                        break;
                    }
                    case BgmTheme.Temple:
                    {
                        float drumT = t % 0.8f;
                        float taiko = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 52f, drumT / 0.8f) * drumT) * Mathf.Exp(-drumT * 7.5f) * 0.42f;
                        float drone = Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.18f;
                        float kotoFreq = templeScale[stepIdx];
                        float koto = (Mathf.Sin(2f * Mathf.PI * kotoFreq * t) + 0.4f * Mathf.Sin(4f * Mathf.PI * kotoFreq * t)) * Mathf.Exp(-stepT * 7.5f) * 0.26f;
                        val = taiko + drone + koto;
                        break;
                    }
                    case BgmTheme.Waterfall:
                    {
                        float waterFlow = smoothNoise * (0.48f + 0.14f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 2f));
                        float pad = (Mathf.Sin(2f * Mathf.PI * 130.81f * t) + Mathf.Sin(2f * Mathf.PI * 196.00f * t) * 0.7f) * 0.16f;
                        float harp = Mathf.Sin(2f * Mathf.PI * waterHarp[stepIdx] * t) * noteEnv * 0.24f;
                        val = waterFlow + pad + harp;
                        break;
                    }
                    case BgmTheme.Volcano:
                    {
                        float warT = t % 0.4f;
                        float drum = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(105f, 40f, warT / 0.4f) * warT) * Mathf.Exp(-warT * 11f) * 0.45f;
                        float bass = Mathf.Sin(2f * Mathf.PI * volcanoBass[stepIdx] * t) * 0.28f;
                        float rumble = smoothNoise * 0.35f;
                        val = drum + bass + rumble;
                        break;
                    }
                    case BgmTheme.Galaxy:
                    {
                        float spacePad = Mathf.Sin(2f * Mathf.PI * 87.31f * t) * 0.26f
                                       + Mathf.Sin(2f * Mathf.PI * 130.81f * t) * 0.20f
                                       + Mathf.Sin(2f * Mathf.PI * 220.00f * t) * 0.14f;
                        float pulse = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 2f);
                        float chime = Mathf.Sin(2f * Mathf.PI * galaxyNotes[stepIdx] * t) * noteEnv * 0.22f;
                        val = spacePad * pulse + chime;
                        break;
                    }
                }

                float loopFade = Mathf.Min(1f, t / 0.04f) * Mathf.Min(1f, (duration - t) / 0.04f);
                samples[i] = Mathf.Clamp(val * loopFade * 0.75f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("BGM_" + theme, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip GetOrCreateClip(SoundType sound)
        {
            if (_clipCache.TryGetValue(sound, out var clip) && clip != null)
                return clip;

            clip = GenerateClip(sound);
            if (clip != null)
                _clipCache[sound] = clip;

            return clip;
        }

        private static AudioClip GenerateClip(SoundType sound)
        {
            int sampleRate = 44100;
            float duration = 0.2f;

            switch (sound)
            {
                case SoundType.SwingLight:
                    duration = 0.15f;
                    break;
                case SoundType.SwingHeavy:
                    duration = 0.3f;
                    break;
                case SoundType.HitPunch:
                    duration = 0.18f;
                    break;
                case SoundType.HitSlash:
                    duration = 0.25f;
                    break;
                case SoundType.HitBlunt:
                    duration = 0.28f;
                    break;
                case SoundType.Parry:
                    duration = 0.4f;
                    break;
                case SoundType.Dash:
                    duration = 0.22f;
                    break;
                case SoundType.EnergyCharge:
                    duration = 0.45f;
                    break;
                case SoundType.EnergyBlast:
                    duration = 0.5f;
                    break;
                case SoundType.GroundSlam:
                    duration = 0.55f;
                    break;
                case SoundType.Teleport:
                    duration = 0.35f;
                    break;
                case SoundType.KO_Gong:
                    duration = 1.2f;
                    break;
                case SoundType.CountdownBeep:
                    duration = 0.16f;
                    break;
                case SoundType.FightBell:
                    duration = 0.9f;
                    break;
                case SoundType.MenuClick:
                    duration = 0.08f;
                    break;
            }

            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                float val = 0f;

                switch (sound)
                {
                    case SoundType.SwingLight:
                    case SoundType.SwingHeavy:
                        // Filtered noise with pitch sweep downward
                        float noise = (Random.value * 2f - 1f);
                        float env = Mathf.Sin(progress * Mathf.PI);
                        float freq = Mathf.Lerp(sound == SoundType.SwingLight ? 800f : 400f, 150f, progress);
                        val = (noise * 0.4f + Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f) * env;
                        break;

                    case SoundType.HitPunch:
                        // Thump: low freq sine + fast decaying noise burst
                        float punchLow = Mathf.Sin(2f * Mathf.PI * 90f * (1f - progress * 0.5f) * t) * Mathf.Exp(-progress * 14f);
                        float punchSnap = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 28f);
                        val = punchLow * 0.8f + punchSnap * 0.4f;
                        break;

                    case SoundType.HitSlash:
                        // High noise transient + metallic ring
                        float slashNoise = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 18f);
                        float ring1 = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-progress * 10f);
                        float ring2 = Mathf.Sin(2f * Mathf.PI * 2700f * t) * Mathf.Exp(-progress * 12f);
                        val = slashNoise * 0.6f + (ring1 + ring2) * 0.3f;
                        break;

                    case SoundType.HitBlunt:
                        // Deep resonant strike
                        float sub = Mathf.Sin(2f * Mathf.PI * 65f * t) * Mathf.Exp(-progress * 9f);
                        float clank = Mathf.Sin(2f * Mathf.PI * 450f * t) * Mathf.Exp(-progress * 22f);
                        val = sub * 0.7f + clank * 0.5f;
                        break;

                    case SoundType.Parry:
                        // High resonant metal ping
                        float p1 = Mathf.Sin(2f * Mathf.PI * 2200f * t);
                        float p2 = Mathf.Sin(2f * Mathf.PI * 3300f * t) * 0.6f;
                        float p3 = Mathf.Sin(2f * Mathf.PI * 4400f * t) * 0.3f;
                        float pEnv = Mathf.Exp(-progress * 8f);
                        val = (p1 + p2 + p3) * pEnv * 0.8f;
                        break;

                    case SoundType.Dash:
                        // Airy whoosh with high-pass
                        float dNoise = (Random.value * 2f - 1f) * Mathf.Sin(progress * Mathf.PI);
                        float air = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(600f, 200f, progress) * t);
                        val = (dNoise * 0.6f + air * 0.4f) * Mathf.Sin(progress * Mathf.PI);
                        break;

                    case SoundType.EnergyCharge:
                        // Rising pitch sine + harmonic
                        float cFreq = Mathf.Lerp(150f, 900f, progress * progress);
                        val = (Mathf.Sin(2f * Mathf.PI * cFreq * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * cFreq * t)) * progress;
                        break;

                    case SoundType.EnergyBlast:
                        // Explosion + low rumble
                        float bNoise = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 6f);
                        float bRumble = Mathf.Sin(2f * Mathf.PI * 80f * t) * Mathf.Exp(-progress * 4f);
                        val = bNoise * 0.6f + bRumble * 0.6f;
                        break;

                    case SoundType.GroundSlam:
                        // Earth shockwave
                        float gLow = Mathf.Sin(2f * Mathf.PI * 50f * t) * Mathf.Exp(-progress * 5f);
                        float gCrunch = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 15f);
                        val = gLow * 0.8f + gCrunch * 0.5f;
                        break;

                    case SoundType.Teleport:
                        // Phasing sci-fi shadow shift
                        float tFreq = Mathf.Lerp(800f, 200f, progress);
                        float tMod = Mathf.Sin(2f * Mathf.PI * 30f * t);
                        val = Mathf.Sin(2f * Mathf.PI * tFreq * t + tMod) * Mathf.Sin(progress * Mathf.PI);
                        break;

                    case SoundType.KO_Gong:
                        // Deep resonant strike gong
                        float gong1 = Mathf.Sin(2f * Mathf.PI * 130f * t);
                        float gong2 = Mathf.Sin(2f * Mathf.PI * 260f * t) * 0.5f;
                        float gong3 = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.25f;
                        float gEnv = Mathf.Exp(-progress * 3.5f);
                        val = (gong1 + gong2 + gong3) * gEnv * 0.9f;
                        break;

                    case SoundType.CountdownBeep:
                        // High clear electronic prompt tone
                        float beepFreq = 880f;
                        float beepWave = Mathf.Sin(2f * Mathf.PI * beepFreq * t);
                        float beepEnv = Mathf.Sin(progress * Mathf.PI) * Mathf.Exp(-progress * 5f);
                        val = beepWave * beepEnv * 0.85f;
                        break;

                    case SoundType.FightBell:
                        // Resonant gong clash
                        float f1 = Mathf.Sin(2f * Mathf.PI * 440f * t);
                        float f2 = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.7f;
                        float f3 = Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.4f;
                        float fClash = (Random.value * 2f - 1f) * Mathf.Exp(-progress * 18f) * 0.3f;
                        float fEnv = Mathf.Exp(-progress * 4.2f);
                        val = (f1 + f2 + f3 + fClash) * fEnv * 0.95f;
                        break;

                    case SoundType.MenuClick:
                        // Crisp UI blip
                        float mFreq = Mathf.Lerp(1200f, 600f, progress);
                        val = Mathf.Sin(2f * Mathf.PI * mFreq * t) * (1f - progress) * 0.6f;
                        break;
                }

                samples[i] = Mathf.Clamp(val, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("SFX_" + sound, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
