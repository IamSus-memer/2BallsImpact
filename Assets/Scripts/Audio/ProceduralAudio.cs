using System.Collections.Generic;
using UnityEngine;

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

    public class ProceduralAudio : MonoBehaviour
    {
        private static ProceduralAudio _instance;
        private static Dictionary<SoundType, AudioClip> _clipCache = new Dictionary<SoundType, AudioClip>();
        private AudioSource _sfxSource;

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
        }

        public static void Play(SoundType sound, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null) return;
            AudioClip clip = GetOrCreateClip(sound);
            if (clip != null)
            {
                Instance._sfxSource.pitch = pitch * Random.Range(0.95f, 1.05f);
                Instance._sfxSource.PlayOneShot(clip, volume);
            }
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
