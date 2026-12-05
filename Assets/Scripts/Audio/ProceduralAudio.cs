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
        MenuClick,

        // Combat & Story Elite / Boss Signature SFX
        BlockHit,
        HealChime,
        WindCyclone,
        BloodmoonPulse,
        ForgeAnvil,
        CyberScan,
        ArmorBreak,
        WormholeWarp,
        PillarShatter,
        RoyalThunder,
        DragonBeam,
        VoidCataclysm,
        TypewriterTick
    }

    public enum BgmTheme
    {
        Menu = 0,
        Cyber = 1,
        Temple = 2,
        Waterfall = 3,
        Volcano = 4,
        Galaxy = 5,
        Prologue = 6,
        EliteDuel = 7,
        FinalBossP1 = 8,
        FinalBossP2 = 9
    }

    public class ProceduralAudio : MonoBehaviour
    {
        private static ProceduralAudio _instance;
        private static readonly Dictionary<SoundType, AudioClip> _clipCache = new Dictionary<SoundType, AudioClip>();
        private static readonly Dictionary<BgmTheme, AudioClip> _bgmCache = new Dictionary<BgmTheme, AudioClip>();

        public static float SfxVolume { get; private set; } = 0.85f;
        public static float BgmVolume { get; private set; } = 0.40f;
        public static bool IsMuted { get; private set; } = false;

        private const string PREF_SFX = "SF2D_SfxVol";
        private const string PREF_BGM = "SF2D_BgmVol";
        private const string PREF_MUTE = "SF2D_Muted";
        private const int SFX_POOL_SIZE = 6;

        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor = 0;
        private AudioSource _bgmSource;
        private BgmTheme _currentBgm = BgmTheme.Menu;
        private bool _hasActiveBgm = false;
        private bool _isGamePaused = false;
        private bool _prewarmStarted = false;

        public static ProceduralAudio Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("ProceduralAudioManager");
                    _instance = go.AddComponent<ProceduralAudio>();
                    if (Application.isPlaying) DontDestroyOnLoad(go);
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

            _sfxPool = new AudioSource[SFX_POOL_SIZE];
            for (int i = 0; i < SFX_POOL_SIZE; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.ignoreListenerPause = true;
                _sfxPool[i] = src;
            }

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.ignoreListenerPause = true;

            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX, 0.85f));
            BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_BGM, 0.40f));
            IsMuted = PlayerPrefs.GetInt(PREF_MUTE, 0) == 1;
            ApplyAudioSettings();

            if (!_prewarmStarted)
            {
                _prewarmStarted = true;
                StartCoroutine(PrewarmStoryBgmRoutine());
            }
        }

        private System.Collections.IEnumerator PrewarmStoryBgmRoutine()
        {
            // Warm up Story / Elite / Boss tracks staggered across idle frames to avoid mid-battle generation hitches
            BgmTheme[] priorityThemes =
            {
                BgmTheme.Prologue,
                BgmTheme.EliteDuel,
                BgmTheme.FinalBossP1,
                BgmTheme.FinalBossP2
            };
            for (int i = 0; i < priorityThemes.Length; i++)
            {
                yield return new WaitForSecondsRealtime(0.45f);
                GetOrCreateBgmClip(priorityThemes[i]);
            }
        }

        public static void SetPaused(bool paused)
        {
            if (_instance == null) return;
            _instance._isGamePaused = paused;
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
                float pauseDamp = _instance._isGamePaused ? 0.38f : 1.0f;
                _instance._bgmSource.volume = IsMuted ? 0f : (BgmVolume * pauseDamp);
                _instance._bgmSource.mute = IsMuted;
            }
            if (_instance._sfxPool != null)
            {
                for (int i = 0; i < _instance._sfxPool.Length; i++)
                {
                    if (_instance._sfxPool[i] != null)
                    {
                        _instance._sfxPool[i].mute = IsMuted;
                    }
                }
            }
        }

        public static BgmTheme GetThemeForArena(
            ArenaType arenaType,
            int storyChapterIndex = 0,
            bool isElite = false,
            bool isFinalBoss = false,
            int bossPhase = 1)
        {
            if (isFinalBoss || arenaType == ArenaType.ChaosThrone)
            {
                return bossPhase >= 2 ? BgmTheme.FinalBossP2 : BgmTheme.FinalBossP1;
            }

            if (isElite)
            {
                return BgmTheme.EliteDuel;
            }

            if ((arenaType == ArenaType.StoryPath || arenaType == ArenaType.RaidArena) && storyChapterIndex > 0)
            {
                switch (storyChapterIndex)
                {
                    case 1: return BgmTheme.Waterfall;
                    case 2: return BgmTheme.Temple;
                    case 3: return BgmTheme.Volcano;
                    case 4: return BgmTheme.Cyber;
                    default: return BgmTheme.Galaxy;
                }
            }

            switch (arenaType)
            {
                case ArenaType.AncientTemple:   return BgmTheme.Temple;
                case ArenaType.MysticWaterfall: return BgmTheme.Waterfall;
                case ArenaType.VolcanicCanyon:  return BgmTheme.Volcano;
                case ArenaType.CosmicGalaxy:    return BgmTheme.Galaxy;
                default:                        return BgmTheme.Cyber;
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
            if (!Application.isPlaying) return;
            if (Network.BossRaidNetworkBridge.CanHostBroadcast)
            {
                Network.BossRaidNetworkBridge.BroadcastSound(sound, volume, pitch);
            }
            if (Instance == null || IsMuted || SfxVolume <= 0.001f) return;
            if (Instance._sfxPool == null || Instance._sfxPool.Length == 0) return;

            AudioClip clip = GetOrCreateClip(sound);
            if (clip == null) return;

            // Dedicated rotating SFX channel prevents pitch changes from distorting overlapping combat hits
            AudioSource src = Instance._sfxPool[Instance._sfxPoolCursor];
            Instance._sfxPoolCursor = (Instance._sfxPoolCursor + 1) % Instance._sfxPool.Length;
            if (src == null) return;

            float jitter = (sound == SoundType.TypewriterTick || sound == SoundType.MenuClick)
                ? Random.Range(0.98f, 1.03f)
                : Random.Range(0.95f, 1.05f);
            src.pitch = Mathf.Clamp(pitch * jitter, 0.35f, 2.6f);
            src.PlayOneShot(clip, Mathf.Clamp01(volume) * SfxVolume);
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

        // Helper soft-clip saturation for warm, punchy synthesis without harsh digital distortion
        private static float SoftClip(float x)
        {
            if (x > 1.5f) return 0.96f;
            if (x < -1.5f) return -0.96f;
            return x - (x * x * x) / 6.75f;
        }

        private static float PluckWave(float phase)
        {
            return Mathf.Sin(phase) * 0.62f + Mathf.Sin(phase * 2f) * 0.26f + Mathf.Sin(phase * 3f) * 0.12f;
        }

        private static float BrassWave(float phase)
        {
            return Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2f) * 0.32f + Mathf.Sin(phase * 3f) * 0.22f + Mathf.Sin(phase * 5f) * 0.10f;
        }

        private static float SawApprox(float phase)
        {
            return (Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.33f * Mathf.Sin(phase * 3f) + 0.25f * Mathf.Sin(phase * 4f)) * 0.55f;
        }

        private static AudioClip GenerateBgmClip(BgmTheme theme)
        {
            int sampleRate = 22050;
            float duration = 12.8f; // 4-bar / 32-step structured musical loop
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            // 4-bar chord root frequencies (Hz)
            float[] menuRoots      = { 110.00f, 87.31f, 73.42f, 82.41f };          // Am - F - Dm - E
            float[] menuArp        = { 220f, 261.63f, 329.63f, 440f, 329.63f, 261.63f, 293.66f, 246.94f };
            float[] cyberBass      = { 73.42f, 73.42f, 87.31f, 87.31f, 98.00f, 98.00f, 82.41f, 65.41f };
            float[] cyberLead      = { 293.66f, 349.23f, 440f, 523.25f, 440f, 392f, 349.23f, 329.63f };
            float[] templeScale    = { 293.66f, 311.13f, 392.00f, 440.00f, 466.16f, 587.33f, 466.16f, 392.00f }; // Hirajoshi / Dark D
            float[] waterHarp      = { 261.63f, 293.66f, 329.63f, 392.00f, 440.00f, 523.25f, 392.00f, 329.63f };
            float[] volcanoBass    = { 73.42f, 73.42f, 77.78f, 73.42f, 98.00f, 87.31f, 77.78f, 65.41f };
            float[] galaxyNotes    = { 349.23f, 440.00f, 523.25f, 659.25f, 587.33f, 440.00f, 392.00f, 329.63f };

            // Prologue: D minor pentatonic / melancholic guzheng progression
            float[] prologueRoots  = { 73.42f, 58.27f, 65.41f, 55.00f };          // Dm - Bb - C - A
            float[] prologueMelody = { 293.66f, 349.23f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f, 220.00f,
                                       293.66f, 440.00f, 523.25f, 440.00f, 392.00f, 349.23f, 329.63f, 293.66f };

            // Elite Duel: Driving martial-arts minor pentatonic + Phrygian accents (D minor)
            float[] eliteRoots     = { 73.42f, 73.42f, 87.31f, 82.41f };          // Dm - Dm - F - E
            float[] eliteLead      = { 293.66f, 349.23f, 440.00f, 523.25f, 587.33f, 523.25f, 440.00f, 349.23f,
                                       329.63f, 392.00f, 440.00f, 523.25f, 466.16f, 440.00f, 392.00f, 329.63f };

            // Final Boss Phase 1 (Imperial Sovereign): Grand C minor / harmonic minor brass march
            float[] bossP1Roots    = { 65.41f, 77.78f, 87.31f, 98.00f };          // Cm - Eb - Fm - G
            float[] bossP1Melody   = { 261.63f, 311.13f, 392.00f, 523.25f, 493.88f, 392.00f, 349.23f, 311.13f,
                                       261.63f, 392.00f, 466.16f, 523.25f, 587.33f, 523.25f, 493.88f, 392.00f };

            // Final Boss Phase 2 (Chaos Void Sovereign): Fast Phrygian/Locrian cataclysm (C# minor / C# Phrygian)
            float[] bossP2Roots    = { 69.30f, 73.42f, 69.30f, 61.74f };          // C# - D - C# - B
            float[] bossP2Arp      = { 277.18f, 293.66f, 329.63f, 415.30f, 440.00f, 554.37f, 440.00f, 329.63f,
                                       277.18f, 329.63f, 415.30f, 554.37f, 587.33f, 554.37f, 415.30f, 293.66f };

            float smoothNoise = 0f;
            float highNoise = 0f;
            uint rngState = (uint)(12345 + (int)theme * 997);

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float barProgress = (t / duration) * 4f;
                int barIdx = Mathf.Clamp((int)barProgress, 0, 3);
                float barT = t - barIdx * (duration * 0.25f);

                float stepLen = 0.4f;
                int stepIdx = (int)(t / stepLen) % 8;
                int step16Idx = (int)(t / 0.8f) % 16;
                float stepT = t % stepLen;
                float noteEnv = Mathf.Sin(Mathf.Min(1f, stepT / 0.025f) * Mathf.PI * 0.5f) * Mathf.Exp(-stepT * 4.8f);

                rngState = rngState * 1664525u + 1013904223u;
                float rawNoise = ((rngState & 0xFFFF) / 32768f) - 1f;
                smoothNoise = smoothNoise * 0.93f + rawNoise * 0.07f;
                highNoise = rawNoise - smoothNoise;

                float val = 0f;
                switch (theme)
                {
                    case BgmTheme.Menu:
                    {
                        float root = menuRoots[barIdx];
                        float pad = Mathf.Sin(2f * Mathf.PI * root * t) * 0.26f
                                  + Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.18f
                                  + Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 0.12f;
                        float swell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 2f);
                        float arp = PluckWave(2f * Mathf.PI * menuArp[stepIdx] * t) * noteEnv * 0.24f;
                        float subPulse = Mathf.Sin(2f * Mathf.PI * root * 0.5f * t) * Mathf.Exp(-(t % 1.6f) * 2.5f) * 0.18f;
                        val = pad * swell + arp + subPulse;
                        break;
                    }
                    case BgmTheme.Cyber:
                    {
                        float beatLen = 0.2f; // 150 BPM eighth pulse
                        float beatT = t % beatLen;
                        int beatNum = (int)(t / beatLen);
                        float kick = (beatNum % 2 == 0)
                            ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(125f, 42f, beatT / beatLen) * beatT) * Mathf.Exp(-beatT * 18f) * 0.40f
                            : 0f;
                        float snare = (beatNum % 4 == 2)
                            ? (highNoise * 0.55f + Mathf.Sin(2f * Mathf.PI * 195f * beatT) * 0.35f) * Mathf.Exp(-beatT * 22f) * 0.28f
                            : 0f;
                        float hat = highNoise * Mathf.Exp(-(t % 0.1f) * 35f) * 0.10f;
                        float bassFreq = cyberBass[(barIdx * 2 + (stepIdx / 4)) % 8];
                        float bass = SawApprox(2f * Mathf.PI * bassFreq * t) * Mathf.Exp(-beatT * 6.5f) * 0.34f;
                        float lead = SawApprox(2f * Mathf.PI * cyberLead[stepIdx] * t) * noteEnv * 0.20f;
                        val = kick + snare + hat + bass + lead;
                        break;
                    }
                    case BgmTheme.Temple:
                    {
                        float drumT = t % 0.8f;
                        float taiko = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(102f, 48f, drumT / 0.8f) * drumT) * Mathf.Exp(-drumT * 6.8f) * 0.44f;
                        float subTaiko = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 38f, (t % 1.6f) / 1.6f) * (t % 1.6f)) * Mathf.Exp(-(t % 1.6f) * 5.2f) * 0.26f;
                        float drone = Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.20f + Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.14f;
                        float kotoFreq = templeScale[(stepIdx + barIdx) % 8];
                        float koto = PluckWave(2f * Mathf.PI * kotoFreq * t) * Mathf.Exp(-stepT * 7.2f) * 0.28f;
                        float bell = (barT < 1.2f) ? (Mathf.Sin(2f * Mathf.PI * 587.33f * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 880f * t)) * Mathf.Exp(-barT * 3.2f) * 0.12f : 0f;
                        val = taiko + subTaiko + drone + koto + bell;
                        break;
                    }
                    case BgmTheme.Waterfall:
                    {
                        float waterFlow = smoothNoise * (0.34f + 0.12f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 2f));
                        float root = (barIdx % 2 == 0) ? 130.81f : 146.83f;
                        float pad = (Mathf.Sin(2f * Mathf.PI * root * t) + Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.65f) * 0.18f;
                        float harp = PluckWave(2f * Mathf.PI * waterHarp[(stepIdx + barIdx * 2) % 8] * t) * noteEnv * 0.26f;
                        float flute = Mathf.Sin(2f * Mathf.PI * waterHarp[(barIdx * 2 + 4) % 8] * 1.5f * t + Mathf.Sin(2f * Mathf.PI * 5.2f * t) * 0.15f)
                                    * Mathf.Sin(Mathf.Clamp01(barT / 3.2f) * Mathf.PI) * 0.12f;
                        val = waterFlow + pad + harp + flute;
                        break;
                    }
                    case BgmTheme.Volcano:
                    {
                        float warT = t % 0.4f;
                        int beat = (int)(t / 0.4f);
                        float drum = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(112f, 38f, warT / 0.4f) * warT) * Mathf.Exp(-warT * 10.5f) * 0.48f;
                        float anvil = (beat % 4 == 2)
                            ? (Mathf.Sin(2f * Mathf.PI * 920f * warT) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1480f * warT)) * Mathf.Exp(-warT * 14f) * 0.18f
                            : 0f;
                        float bass = BrassWave(2f * Mathf.PI * volcanoBass[stepIdx] * t) * 0.28f;
                        float rumble = smoothNoise * 0.30f;
                        val = drum + anvil + bass + rumble;
                        break;
                    }
                    case BgmTheme.Galaxy:
                    {
                        float root = (barIdx % 2 == 0) ? 87.31f : 73.42f;
                        float spacePad = Mathf.Sin(2f * Mathf.PI * root * t) * 0.24f
                                       + Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.20f
                                       + Mathf.Sin(2f * Mathf.PI * root * 2.5f * t) * 0.12f;
                        float pulse = 0.68f + 0.32f * Mathf.Sin(2f * Mathf.PI * (t / duration) * 4f);
                        float chime = PluckWave(2f * Mathf.PI * galaxyNotes[(stepIdx + barIdx) % 8] * t) * noteEnv * 0.24f;
                        float deepKick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 36f, (t % 0.8f) / 0.8f) * (t % 0.8f)) * Mathf.Exp(-(t % 0.8f) * 9f) * 0.26f;
                        val = spacePad * pulse + chime + deepKick;
                        break;
                    }
                    case BgmTheme.Prologue:
                    {
                        // Tragic cinematic prologue: slow cello drone + delicate guzheng + distant temple bell + night wind
                        float root = prologueRoots[barIdx];
                        float cello = (Mathf.Sin(2f * Mathf.PI * root * t) * 0.32f
                                     + Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 0.15f
                                     + Mathf.Sin(2f * Mathf.PI * root * 1.5f * t) * 0.12f)
                                     * (0.75f + 0.25f * Mathf.Sin(Mathf.PI * barT / 3.2f));
                        float pStepT = t % 0.8f;
                        float pEnv = Mathf.Sin(Mathf.Min(1f, pStepT / 0.02f) * Mathf.PI * 0.5f) * Mathf.Exp(-pStepT * 3.1f);
                        float guzheng = PluckWave(2f * Mathf.PI * prologueMelody[step16Idx] * t) * pEnv * 0.30f;
                        float heartT = t % 1.6f;
                        float heartbeat = Mathf.Sin(2f * Mathf.PI * 52f * heartT) * Mathf.Exp(-heartT * 10f) * 0.26f
                                        + ((heartT > 0.22f) ? Mathf.Sin(2f * Mathf.PI * 46f * (heartT - 0.22f)) * Mathf.Exp(-(heartT - 0.22f) * 12f) * 0.18f : 0f);
                        float templeBell = (barT < 1.8f)
                            ? (Mathf.Sin(2f * Mathf.PI * 293.66f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 587.33f * t)) * Mathf.Exp(-barT * 2.2f) * 0.16f
                            : 0f;
                        float nightWind = smoothNoise * 0.16f;
                        val = cello + guzheng + heartbeat + templeBell + nightWind;
                        break;
                    }
                    case BgmTheme.EliteDuel:
                    {
                        // Intense 136 BPM Martial Arts Boss Duel: driving double-taiko + snare + urgent koto/flute
                        float eBeat = 0.2f; // crisp driving 16th/8th grid
                        float bT = t % eBeat;
                        int bNum = (int)(t / eBeat);
                        bool isKick = (bNum % 4 == 0) || (bNum % 8 == 3) || (bNum % 8 == 6);
                        float kick = isKick
                            ? Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(135f, 42f, bT / eBeat) * bT) * Mathf.Exp(-bT * 17f) * 0.46f
                            : 0f;
                        float snare = (bNum % 4 == 2)
                            ? (highNoise * 0.62f + Mathf.Sin(2f * Mathf.PI * 210f * bT) * 0.38f) * Mathf.Exp(-bT * 20f) * 0.32f
                            : 0f;
                        float hat = highNoise * Mathf.Exp(-(t % 0.1f) * 40f) * 0.11f;
                        float root = eliteRoots[barIdx];
                        float bass = SawApprox(2f * Mathf.PI * root * t) * Mathf.Exp(-bT * 6f) * 0.34f;
                        float melT = t % 0.4f;
                        int melIdx = (int)(t / 0.4f) % 16;
                        float melEnv = Mathf.Sin(Mathf.Min(1f, melT / 0.015f) * Mathf.PI * 0.5f) * Mathf.Exp(-melT * 5.5f);
                        float kotoLead = PluckWave(2f * Mathf.PI * eliteLead[melIdx] * t) * melEnv * 0.30f;
                        float highStrings = BrassWave(2f * Mathf.PI * root * 3f * t) * 0.12f;
                        val = kick + snare + hat + bass + kotoLead + highStrings;
                        break;
                    }
                    case BgmTheme.FinalBossP1:
                    {
                        // Sovereign Imperial March: heavy war-drums + grand royal brass chords + tolling golden bell
                        float mBeat = 0.4f;
                        float mT = t % mBeat;
                        int mNum = (int)(t / mBeat);
                        float warKick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(118f, 38f, mT / mBeat) * mT) * Mathf.Exp(-mT * 10.5f) * (mNum % 2 == 0 ? 0.52f : 0.32f);
                        float rim = (mNum % 4 == 2 || mNum % 8 == 7)
                            ? (highNoise * 0.50f + Mathf.Sin(2f * Mathf.PI * 240f * mT) * 0.40f) * Mathf.Exp(-mT * 18f) * 0.28f
                            : 0f;
                        float root = bossP1Roots[barIdx];
                        float brassChord = (BrassWave(2f * Mathf.PI * root * t) * 0.30f
                                          + BrassWave(2f * Mathf.PI * root * 1.5f * t) * 0.22f
                                          + BrassWave(2f * Mathf.PI * root * 2f * t) * 0.14f)
                                          * (0.65f + 0.35f * Mathf.Exp(-(barT % 0.8f) * 3.5f));
                        int p1Idx = (int)(t / 0.4f) % 16;
                        float leadEnv = Mathf.Sin(Mathf.Min(1f, mT / 0.02f) * Mathf.PI * 0.5f) * Mathf.Exp(-mT * 3.8f);
                        float royalLead = BrassWave(2f * Mathf.PI * bossP1Melody[p1Idx] * t) * leadEnv * 0.26f;
                        float royalBell = (barT < 1.6f)
                            ? (Mathf.Sin(2f * Mathf.PI * 523.25f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 783.99f * t)) * Mathf.Exp(-barT * 2.8f) * 0.18f
                            : 0f;
                        val = warKick + rim + brassChord + royalLead + royalBell;
                        break;
                    }
                    case BgmTheme.FinalBossP2:
                    {
                        // Chaos Void Cataclysm: blistering fast double-kick + distorted sub-bass + Phrygian chaos arp + abyss choir
                        float cBeat = 0.2f;
                        float cT = t % cBeat;
                        int cNum = (int)(t / cBeat);
                        float dblKick = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 36f, cT / cBeat) * cT) * Mathf.Exp(-cT * 19f) * (cNum % 2 == 0 ? 0.52f : 0.36f);
                        float slamSnare = (cNum % 4 == 2)
                            ? (highNoise * 0.72f + Mathf.Sin(2f * Mathf.PI * 180f * cT) * 0.45f) * Mathf.Exp(-cT * 18f) * 0.38f
                            : 0f;
                        float fastHat = highNoise * Mathf.Exp(-(t % 0.1f) * 38f) * 0.14f;
                        float root = bossP2Roots[barIdx];
                        float fmMod = Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 1.4f;
                        float chaosBass = Mathf.Sin(2f * Mathf.PI * root * t + fmMod) * Mathf.Exp(-cT * 4.5f) * 0.38f;
                        int arpIdx = (int)(t / 0.2f) % 16;
                        float arpEnv = Mathf.Exp(-cT * 9.5f);
                        float chaosArp = SawApprox(2f * Mathf.PI * bossP2Arp[arpIdx] * t) * arpEnv * 0.28f;
                        float voidChoir = (Mathf.Sin(2f * Mathf.PI * root * 4f * t) * 0.14f
                                         + Mathf.Sin(2f * Mathf.PI * root * 5.95f * t) * 0.10f)
                                         * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.5f * t));
                        val = dblKick + slamSnare + fastHat + chaosBass + chaosArp + voidChoir;
                        break;
                    }
                }

                float loopFade = Mathf.Min(1f, t / 0.04f) * Mathf.Min(1f, (duration - t) / 0.04f);
                samples[i] = Mathf.Clamp(SoftClip(val * 0.82f) * loopFade, -0.95f, 0.95f);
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
            float duration = 0.22f;

            switch (sound)
            {
                case SoundType.SwingLight:      duration = 0.16f; break;
                case SoundType.SwingHeavy:      duration = 0.32f; break;
                case SoundType.HitPunch:        duration = 0.20f; break;
                case SoundType.HitSlash:        duration = 0.28f; break;
                case SoundType.HitBlunt:        duration = 0.32f; break;
                case SoundType.Parry:           duration = 0.48f; break;
                case SoundType.Dash:            duration = 0.24f; break;
                case SoundType.EnergyCharge:    duration = 0.52f; break;
                case SoundType.EnergyBlast:     duration = 0.58f; break;
                case SoundType.GroundSlam:      duration = 0.65f; break;
                case SoundType.Teleport:        duration = 0.38f; break;
                case SoundType.KO_Gong:         duration = 1.45f; break;
                case SoundType.CountdownBeep:   duration = 0.18f; break;
                case SoundType.FightBell:       duration = 0.95f; break;
                case SoundType.MenuClick:       duration = 0.08f; break;

                // New Elite / Boss / Combat Signature SFX
                case SoundType.BlockHit:        duration = 0.22f; break;
                case SoundType.HealChime:       duration = 0.55f; break;
                case SoundType.WindCyclone:     duration = 0.62f; break;
                case SoundType.BloodmoonPulse:  duration = 0.68f; break;
                case SoundType.ForgeAnvil:      duration = 0.56f; break;
                case SoundType.CyberScan:       duration = 0.42f; break;
                case SoundType.ArmorBreak:      duration = 0.60f; break;
                case SoundType.WormholeWarp:    duration = 0.58f; break;
                case SoundType.PillarShatter:   duration = 0.72f; break;
                case SoundType.RoyalThunder:    duration = 0.78f; break;
                case SoundType.DragonBeam:      duration = 0.92f; break;
                case SoundType.VoidCataclysm:   duration = 1.15f; break;
                case SoundType.TypewriterTick:  duration = 0.045f; break;
            }

            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            // Deterministic fast PRNG + smooth noise filter for clean synthesis
            uint rng = (uint)(7919 + (int)sound * 1301);
            float lpNoise = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float progress = t / duration;
                rng = rng * 1664525u + 1013904223u;
                float rawNoise = ((rng & 0xFFFF) / 32768f) - 1f;
                lpNoise = lpNoise * 0.88f + rawNoise * 0.12f;
                float hpNoise = rawNoise - lpNoise;

                float val = 0f;

                switch (sound)
                {
                    case SoundType.SwingLight:
                    case SoundType.SwingHeavy:
                    {
                        float env = Mathf.Sin(progress * Mathf.PI);
                        float fStart = sound == SoundType.SwingLight ? 920f : 480f;
                        float fEnd = sound == SoundType.SwingLight ? 180f : 110f;
                        float freq = Mathf.Lerp(fStart, fEnd, progress);
                        float whoosh = (sound == SoundType.SwingLight ? hpNoise * 0.45f : lpNoise * 0.65f);
                        val = (whoosh + Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f) * env;
                        break;
                    }

                    case SoundType.HitPunch:
                    {
                        float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 44f, progress) * t) * Mathf.Exp(-progress * 12f);
                        float snap = rawNoise * Mathf.Exp(-progress * 30f);
                        val = sub * 0.90f + snap * 0.45f;
                        break;
                    }

                    case SoundType.HitSlash:
                    {
                        float cutNoise = hpNoise * Mathf.Exp(-progress * 15f);
                        float ring1 = Mathf.Sin(2f * Mathf.PI * 1950f * t) * Mathf.Exp(-progress * 9f);
                        float ring2 = Mathf.Sin(2f * Mathf.PI * 2920f * t) * Mathf.Exp(-progress * 11f);
                        float body = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-progress * 16f);
                        val = cutNoise * 0.65f + (ring1 + ring2) * 0.34f + body * 0.42f;
                        break;
                    }

                    case SoundType.HitBlunt:
                    {
                        float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 38f, progress) * t) * Mathf.Exp(-progress * 8f);
                        float clank = (Mathf.Sin(2f * Mathf.PI * 420f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 690f * t)) * Mathf.Exp(-progress * 18f);
                        float crunch = lpNoise * Mathf.Exp(-progress * 14f);
                        val = sub * 0.85f + clank * 0.45f + crunch * 0.40f;
                        break;
                    }

                    case SoundType.BlockHit:
                    {
                        // Crisp dull steel guard thud — distinctly different from sharp Parry
                        float guardLow = Mathf.Sin(2f * Mathf.PI * 160f * t) * Mathf.Exp(-progress * 18f);
                        float guardClang = (Mathf.Sin(2f * Mathf.PI * 760f * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * 1180f * t)) * Mathf.Exp(-progress * 20f);
                        float scrape = hpNoise * Mathf.Exp(-progress * 24f);
                        val = guardLow * 0.60f + guardClang * 0.55f + scrape * 0.25f;
                        break;
                    }

                    case SoundType.Parry:
                    {
                        // Shimmering katana deflection ring with sparkling overtones
                        float p1 = Mathf.Sin(2f * Mathf.PI * 2240f * t);
                        float p2 = Mathf.Sin(2f * Mathf.PI * 3360f * t) * 0.65f;
                        float p3 = Mathf.Sin(2f * Mathf.PI * 4480f * t) * 0.35f;
                        float impact = Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-progress * 24f) * 0.55f;
                        float pEnv = Mathf.Exp(-progress * 6.8f);
                        val = (p1 + p2 + p3) * pEnv * 0.72f + impact;
                        break;
                    }

                    case SoundType.Dash:
                    {
                        float env = Mathf.Sin(progress * Mathf.PI);
                        float air = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(680f, 190f, progress) * t);
                        val = (hpNoise * 0.55f + air * 0.45f) * env;
                        break;
                    }

                    case SoundType.EnergyCharge:
                    {
                        float cFreq = Mathf.Lerp(140f, 1020f, progress * progress);
                        float mod = Mathf.Sin(2f * Mathf.PI * 24f * t) * 0.35f;
                        float harmonic = Mathf.Sin(2f * Mathf.PI * cFreq * t + mod) + 0.35f * Mathf.Sin(4f * Mathf.PI * cFreq * t);
                        val = harmonic * Mathf.Pow(progress, 0.85f) * (1f - Mathf.Max(0f, (progress - 0.90f) * 10f)) * 0.75f;
                        break;
                    }

                    case SoundType.EnergyBlast:
                    {
                        float subDrop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(120f, 34f, progress) * t) * Mathf.Exp(-progress * 4.2f);
                        float blastNoise = (lpNoise * 0.75f + hpNoise * 0.35f) * Mathf.Exp(-progress * 5.2f);
                        val = subDrop * 0.85f + blastNoise * 0.75f;
                        break;
                    }

                    case SoundType.GroundSlam:
                    {
                        float quake = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(82f, 28f, progress) * t) * Mathf.Exp(-progress * 4.4f);
                        float crack = rawNoise * Mathf.Exp(-progress * 18f);
                        float debris = lpNoise * Mathf.Exp(-progress * 6.5f);
                        val = quake * 0.95f + crack * 0.50f + debris * 0.45f;
                        break;
                    }

                    case SoundType.Teleport:
                    {
                        float tFreq = Mathf.Lerp(950f, 180f, progress);
                        float tMod = Mathf.Sin(2f * Mathf.PI * 38f * t) * 1.4f;
                        val = Mathf.Sin(2f * Mathf.PI * tFreq * t + tMod) * Mathf.Sin(progress * Mathf.PI) * 0.85f;
                        break;
                    }

                    case SoundType.KO_Gong:
                    {
                        float gong1 = Mathf.Sin(2f * Mathf.PI * 116f * t);
                        float gong2 = Mathf.Sin(2f * Mathf.PI * 233f * t) * 0.58f;
                        float gong3 = Mathf.Sin(2f * Mathf.PI * 355f * t) * 0.34f;
                        float gong4 = Mathf.Sin(2f * Mathf.PI * 524f * t) * 0.22f;
                        float shimmer = Mathf.Sin(2f * Mathf.PI * 4.5f * t) * 0.16f + 0.84f;
                        float gEnv = Mathf.Exp(-progress * 3.1f) * shimmer;
                        float strike = rawNoise * Mathf.Exp(-progress * 26f) * 0.40f;
                        val = (gong1 + gong2 + gong3 + gong4) * gEnv * 0.65f + strike;
                        break;
                    }

                    case SoundType.CountdownBeep:
                    {
                        float beepWave = Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * 1760f * t);
                        float beepEnv = Mathf.Sin(progress * Mathf.PI) * Mathf.Exp(-progress * 4.5f);
                        val = beepWave * beepEnv * 0.78f;
                        break;
                    }

                    case SoundType.FightBell:
                    {
                        float f1 = Mathf.Sin(2f * Mathf.PI * 440f * t);
                        float f2 = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.72f;
                        float f3 = Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.42f;
                        float fClash = hpNoise * Mathf.Exp(-progress * 18f) * 0.38f;
                        float fEnv = Mathf.Exp(-progress * 3.8f);
                        val = (f1 + f2 + f3) * fEnv * 0.62f + fClash;
                        break;
                    }

                    case SoundType.MenuClick:
                    {
                        float mFreq = Mathf.Lerp(1250f, 620f, progress);
                        val = Mathf.Sin(2f * Mathf.PI * mFreq * t) * (1f - progress) * 0.58f;
                        break;
                    }

                    // ==================== NEW ELITE & BOSS SIGNATURE SFX ====================
                    case SoundType.HealChime:
                    {
                        // Rising crystalline triad chime (C5 -> E5 -> G5 -> C6)
                        float n1 = Mathf.Sin(2f * Mathf.PI * 523.25f * t) * Mathf.Exp(-t * 6.5f);
                        float n2 = (t > 0.08f) ? Mathf.Sin(2f * Mathf.PI * 659.25f * (t - 0.08f)) * Mathf.Exp(-(t - 0.08f) * 6.5f) : 0f;
                        float n3 = (t > 0.16f) ? Mathf.Sin(2f * Mathf.PI * 783.99f * (t - 0.16f)) * Mathf.Exp(-(t - 0.16f) * 6.0f) : 0f;
                        float n4 = (t > 0.24f) ? Mathf.Sin(2f * Mathf.PI * 1046.5f * (t - 0.24f)) * Mathf.Exp(-(t - 0.24f) * 5.2f) : 0f;
                        val = (n1 + n2 + n3 + n4) * 0.46f;
                        break;
                    }

                    case SoundType.WindCyclone:
                    {
                        // Swirling high-velocity emerald gale + sharp bamboo flute whistle
                        float env = Mathf.Sin(progress * Mathf.PI);
                        float swirl = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 11f * t);
                        float whistleFreq = Mathf.Lerp(540f, 1320f, Mathf.Sin(progress * Mathf.PI));
                        float whistle = Mathf.Sin(2f * Mathf.PI * whistleFreq * t) * 0.42f;
                        float gale = (lpNoise * 0.65f + hpNoise * 0.55f) * swirl;
                        val = (gale + whistle) * env * 0.90f;
                        break;
                    }

                    case SoundType.BloodmoonPulse:
                    {
                        // Ominous low bloodmoon bell + double crimson heartbeat + ghostly hiss
                        float pulse1 = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(78f, 34f, progress) * t) * Mathf.Exp(-progress * 4.5f);
                        float eerieBell = (Mathf.Sin(2f * Mathf.PI * 311.13f * t) + 0.55f * Mathf.Sin(2f * Mathf.PI * 466.16f * t)) * Mathf.Exp(-progress * 3.6f);
                        float hiss = hpNoise * Mathf.Sin(progress * Mathf.PI) * 0.35f;
                        val = pulse1 * 0.85f + eerieBell * 0.48f + hiss;
                        break;
                    }

                    case SoundType.ForgeAnvil:
                    {
                        // Heavy molten hammer ringing on steel anvil + steam hiss
                        float impact = Mathf.Sin(2f * Mathf.PI * 72f * t) * Mathf.Exp(-progress * 10f);
                        float anvil1 = Mathf.Sin(2f * Mathf.PI * 840f * t);
                        float anvil2 = Mathf.Sin(2f * Mathf.PI * 1410f * t) * 0.65f;
                        float anvil3 = Mathf.Sin(2f * Mathf.PI * 2280f * t) * 0.35f;
                        float ring = (anvil1 + anvil2 + anvil3) * Mathf.Exp(-progress * 5.8f) * 0.48f;
                        float steam = hpNoise * Mathf.Exp(-Mathf.Abs(progress - 0.35f) * 6f) * 0.38f;
                        val = impact * 0.75f + ring + steam;
                        break;
                    }

                    case SoundType.CyberScan:
                    {
                        // Rapid high-tech digital sonar lock-on chirp
                        float step = Mathf.Floor(progress * 6f);
                        float freq = 700f + step * 210f;
                        float pulse = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                        float gate = ((int)(progress * 12f) % 2 == 0) ? 1f : 0.35f;
                        val = pulse * gate * (1f - progress * 0.6f) * 0.58f;
                        break;
                    }

                    case SoundType.ArmorBreak:
                    {
                        // Dramatic crystalline / energy shield shatter + deep power-down drop
                        float shatter = hpNoise * Mathf.Exp(-progress * 6.5f) * 0.72f;
                        float shards = (Mathf.Sin(2f * Mathf.PI * 2650f * t) + Mathf.Sin(2f * Mathf.PI * 3780f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 5120f * t) * 0.5f)
                                     * Mathf.Exp(-progress * 9.5f) * 0.36f;
                        float powerDown = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 52f, progress) * t) * Mathf.Exp(-progress * 4.5f) * 0.75f;
                        val = shatter + shards + powerDown;
                        break;
                    }

                    case SoundType.WormholeWarp:
                    {
                        // Deep sci-fi space-folding wobble + gravitational swell
                        float env = Mathf.Sin(progress * Mathf.PI);
                        float sweep = Mathf.Lerp(140f, 680f, Mathf.Sin(progress * Mathf.PI));
                        float fm = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(12f, 44f, progress) * t) * 2.2f;
                        float warp = Mathf.Sin(2f * Mathf.PI * sweep * t + fm);
                        float sub = Mathf.Sin(2f * Mathf.PI * 58f * t);
                        val = (warp * 0.62f + sub * 0.45f) * env;
                        break;
                    }

                    case SoundType.PillarShatter:
                    {
                        // Massive stone monolith cracking & collapsing with astral chime echo
                        float crunch = (rawNoise * 0.65f + lpNoise * 0.55f) * Mathf.Exp(-progress * 5.0f);
                        float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 30f, progress) * t) * Mathf.Exp(-progress * 3.8f);
                        float astralEcho = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-progress * 5.2f) * 0.25f;
                        val = crunch * 0.75f + bass * 0.85f + astralEcho;
                        break;
                    }

                    case SoundType.RoyalThunder:
                    {
                        // Sharp sky-splitting lightning crack + rolling thunder boom
                        float crack = hpNoise * Mathf.Exp(-progress * 18f) * 0.95f;
                        float zap = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(2400f, 220f, Mathf.Min(1f, progress * 3.5f)) * t) * Mathf.Exp(-progress * 11f) * 0.52f;
                        float thunder = (lpNoise * 0.85f + Mathf.Sin(2f * Mathf.PI * 46f * t) * 0.55f) * Mathf.Exp(-progress * 3.2f);
                        val = crack + zap + thunder * 0.85f;
                        break;
                    }

                    case SoundType.DragonBeam:
                    {
                        // Sovereign Dragon Roar + sustained high-energy golden laser beam
                        float env = Mathf.Min(1f, progress * 10f) * Mathf.Exp(-Mathf.Max(0f, progress - 0.35f) * 3.8f);
                        float roarFreq = Mathf.Lerp(190f, 88f, progress);
                        float roar = Mathf.Sin(2f * Mathf.PI * roarFreq * t + Mathf.Sin(2f * Mathf.PI * 36f * t) * 2.0f) * 0.65f;
                        float laser = SawApprox(2f * Mathf.PI * Mathf.Lerp(640f, 380f, progress) * t) * 0.48f;
                        float hiss = (lpNoise * 0.45f + hpNoise * 0.30f);
                        val = (roar + laser + hiss) * env;
                        break;
                    }

                    case SoundType.VoidCataclysm:
                    {
                        // Apocalyptic reality-tearing sub-bass drop + shattering palace collapse
                        float subDrop = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(145f, 26f, progress) * t) * Mathf.Exp(-progress * 2.4f);
                        float rift = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(820f, 95f, progress) * t + Mathf.Sin(2f * Mathf.PI * 52f * t) * 3.2f) * Mathf.Exp(-progress * 3.5f);
                        float collapse = (lpNoise * 0.80f + rawNoise * 0.45f) * Mathf.Exp(-progress * 3.2f);
                        float gongTail = Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-progress * 2.6f) * 0.38f;
                        val = subDrop * 0.90f + rift * 0.52f + collapse * 0.72f + gongTail;
                        break;
                    }

                    case SoundType.TypewriterTick:
                    {
                        // Soft ink-brush / woodblock click for Prologue Cutscene text
                        float freq = Mathf.Lerp(950f, 420f, progress);
                        val = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f + hpNoise * 0.25f) * Mathf.Exp(-progress * 18f) * 0.45f;
                        break;
                    }
                }

                samples[i] = Mathf.Clamp(SoftClip(val), -0.98f, 0.98f);
            }

            AudioClip clip = AudioClip.Create("SFX_" + sound, sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
