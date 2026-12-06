using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Auto-bootstraps the URP 2D Post-Processing pipeline (HDR Bloom + ACES Tonemapping + Vignette + ColorAdjustments)
    /// and configures the Main Camera for HDR Post-Processing on scene load.
    /// Provides shared Additive HDR Glow and Particle materials calibrated for URP 2D Bloom.
    /// </summary>
    public class GraphicsPipelineBootstrap : MonoBehaviour
    {
        private static GraphicsPipelineBootstrap _instance;
        private Volume _globalVolume;
        private VolumeProfile _runtimeProfile;
        private Bloom _bloom;
        private Vignette _vignette;

        private float _baseBloomIntensity = 0.62f;
        private float _bloomBoost = 0f;
        private float _bloomBoostDecaySpeed = 2.4f;

        private static Material _cachedAdditiveMat;
        private static Material _cachedAlphaBlendMat;

        public static GraphicsPipelineBootstrap Instance => _instance;
        public bool IsPostProcessingReady => _globalVolume != null && _bloom != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrapOnLoad()
        {
            EnsureInitialized();
        }

        public static GraphicsPipelineBootstrap EnsureInitialized()
        {
            if (_instance != null)
            {
                _instance.EnsureCameraAndVolumeConfigured();
                return _instance;
            }

            GraphicsPipelineBootstrap existing = FindAnyObjectByType<GraphicsPipelineBootstrap>();
            if (existing != null)
            {
                _instance = existing;
                _instance.EnsureCameraAndVolumeConfigured();
                return _instance;
            }

            GameObject go = new GameObject("URP2D_GraphicsPipelineBootstrap");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            _instance = go.AddComponent<GraphicsPipelineBootstrap>();
            _instance.EnsureCameraAndVolumeConfigured();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;
            EnsureCameraAndVolumeConfigured();
        }

        private void Update()
        {
            if (_bloom != null && _bloomBoost > 0.001f)
            {
                _bloomBoost = Mathf.MoveTowards(_bloomBoost, 0f, Time.unscaledDeltaTime * _bloomBoostDecaySpeed);
                _bloom.intensity.value = _baseBloomIntensity + _bloomBoost;
            }
        }

        public void EnsureCameraAndVolumeConfigured()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }
            if (cam != null)
            {
                cam.allowHDR = true;
                cam.allowMSAA = true;
                UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null)
                {
                    camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                }
                camData.renderPostProcessing = true;
            }

            if (_globalVolume == null)
            {
                _globalVolume = GetComponent<Volume>();
                if (_globalVolume == null)
                {
                    _globalVolume = gameObject.AddComponent<Volume>();
                }
                _globalVolume.isGlobal = true;
                _globalVolume.priority = 50f;
                _globalVolume.weight = 1f;
            }

            if (_runtimeProfile == null)
            {
                _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _runtimeProfile.name = "ShadowFight2D_URP2D_V2_Profile";

                // 1. Filmic HDR Bloom (makes weapon trails, eyes, void rifts, lava & neon trim glow cleanly)
                _bloom = _runtimeProfile.Add<Bloom>(true);
                _bloom.threshold.Override(0.86f);
                _bloom.intensity.Override(_baseBloomIntensity);
                _bloom.scatter.Override(0.68f);
                _bloom.clamp.Override(8.0f);
                _bloom.highQualityFiltering.Override(true);

                // 2. ACES Filmic Tonemapping (deep dark-wuxia blacks + punchy glowing highlights)
                Tonemapping tone = _runtimeProfile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);

                // 3. Subtle Midnight Vignette (frames combat focus without darkening center)
                _vignette = _runtimeProfile.Add<Vignette>(true);
                _vignette.color.Override(new Color(0.02f, 0.02f, 0.06f, 1f));
                _vignette.intensity.Override(0.22f);
                _vignette.smoothness.Override(0.45f);
                _vignette.rounded.Override(false);

                // 4. Crisp Contrast & Saturation tuning
                ColorAdjustments colorAdj = _runtimeProfile.Add<ColorAdjustments>(true);
                colorAdj.contrast.Override(10f);
                colorAdj.saturation.Override(12f);

                _globalVolume.profile = _runtimeProfile;
            }
        }

        public void PulseBloom(float extraIntensity = 0.75f, float decaySpeed = 2.2f)
        {
            if (_bloom == null) return;
            _bloomBoost = Mathf.Max(_bloomBoost, Mathf.Clamp(extraIntensity, 0f, 1.8f));
            _bloomBoostDecaySpeed = Mathf.Max(0.4f, decaySpeed);
            _bloom.intensity.value = _baseBloomIntensity + _bloomBoost;
        }

        public static Material GetSharedAdditiveGlowMaterial()
        {
            if (_cachedAdditiveMat != null) return _cachedAdditiveMat;

            // Dedicated URP 2D Sprite Additive HDR shader sampling _MainTex cleanly for SpriteRenderers & TrailRenderers
            Shader spriteAddShader = Resources.Load<Shader>("Shaders/SF2D_SpriteAdditiveHDR");
            if (spriteAddShader == null) spriteAddShader = Shader.Find("ShadowFight2D/URP2D/SpriteAdditiveHDR");

            if (spriteAddShader != null)
            {
                Material mat = new Material(spriteAddShader);
                mat.name = "SF2D_SpriteAdditiveHDRMat";
                mat.renderQueue = (int)RenderQueue.Transparent;
                _cachedAdditiveMat = mat;
                return _cachedAdditiveMat;
            }

            // Safe fallback if shader not yet imported
            Shader fallback = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            Material fbMat = new Material(fallback);
            fbMat.name = "SF2D_SpriteAdditiveFallbackMat";
            _cachedAdditiveMat = fbMat;
            return _cachedAdditiveMat;
        }

        public static Material GetSharedAlphaParticleMaterial()
        {
            if (_cachedAlphaBlendMat != null) return _cachedAlphaBlendMat;
            _cachedAlphaBlendMat = CreateParticleMaterial(null, additive: false);
            return _cachedAlphaBlendMat;
        }

        public static Material CreateParticleMaterial(Texture2D mainTex, bool additive)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            bool isUrpParticle = shader != null;
            if (shader == null && additive)
            {
                // Guaranteed bundled in Standalone builds via Assets/Resources/Shaders/SF2D_SpriteAdditiveHDR.shader
                shader = Resources.Load<Shader>("Shaders/SF2D_SpriteAdditiveHDR");
            }
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            Material mat = new Material(shader);
            mat.name = additive ? "SF2D_HDR_AdditiveParticleMat" : "SF2D_AlphaParticleMat";

            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }

            if (isUrpParticle)
            {
                // Surface = Transparent (1)
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                // Blend = Additive (2) or Alpha (0)
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
                if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f);
                mat.renderQueue = (int)RenderQueue.Transparent;
                if (additive)
                {
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                }
                else
                {
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
            }

            return mat;
        }

        public static Color ToHDRColor(Color color, float intensity = 1.55f)
        {
            return new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_runtimeProfile != null)
            {
                if (Application.isPlaying) Destroy(_runtimeProfile);
                else DestroyImmediate(_runtimeProfile);
                _runtimeProfile = null;
            }
        }
    }
}
