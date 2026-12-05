using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Standard Unity ParticleSystem factory backed by high-res soft alpha textures
    /// (auto-prefers custom CC0 particle PNGs placed in Assets/Resources/VFX/ with clean procedural soft-alpha fallback).
    /// Powers combat hit sparks, Boss/Elite continuous energy auras, and themed Arena atmospheric particles.
    /// </summary>
    public static class ParticleVFXFactory
    {
        private static readonly Dictionary<string, Texture2D> _texCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Material> _matCache = new Dictionary<string, Material>();

        public static Texture2D GetParticleTexture(string name)
        {
            if (_texCache.TryGetValue(name, out Texture2D cached) && cached != null)
                return cached;

            // Prefer installed 512x512 CC0 Kenney VFX PNGs for ultra-crisp particles, then Assets/Resources/VFX/{name}
            string kenneyMap = null;
            switch (name)
            {
                case "SparkStreak": kenneyMap = "VFX/Kenney/spark_05"; break;
                case "SmokePuff": kenneyMap = "VFX/Kenney/smoke_04"; break;
                case "StarMote": kenneyMap = "VFX/Kenney/star_07"; break;
                case "SoftGlowOrb": kenneyMap = "VFX/Kenney/light_01"; break;
                case "FlamePlume": kenneyMap = "VFX/Kenney/flame_04"; break;
                case "MagicCircle": kenneyMap = "VFX/Kenney/magic_04"; break;
            }
            if (!string.IsNullOrEmpty(kenneyMap))
            {
                Texture2D kTex = Resources.Load<Texture2D>(kenneyMap);
                if (kTex == null)
                {
                    Sprite kSpr = Resources.Load<Sprite>(kenneyMap);
                    if (kSpr != null) kTex = kSpr.texture;
                }
                if (kTex != null)
                {
                    _texCache[name] = kTex;
                    return kTex;
                }
            }

            Texture2D resTex = Resources.Load<Texture2D>("VFX/" + name);
            if (resTex != null)
            {
                _texCache[name] = resTex;
                return resTex;
            }

            Texture2D generated = BuildSoftParticleTexture(name);
            _texCache[name] = generated;
            return generated;
        }

        public static Material GetParticleMaterial(string texName, bool additive)
        {
            string key = texName + (additive ? "_add" : "_alpha");
            if (_matCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Texture2D tex = GetParticleTexture(texName);
            Material mat = GraphicsPipelineBootstrap.CreateParticleMaterial(tex, additive);
            _matCache[key] = mat;
            return mat;
        }

        private static Texture2D BuildSoftParticleTexture(string name)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[size * size];

            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 0f;

                    switch (name)
                    {
                        case "SparkStreak":
                        {
                            float ex = nx * 1.05f;
                            float ey = ny * 3.8f;
                            float d = Mathf.Sqrt(ex * ex + ey * ey);
                            a = Mathf.Clamp01(1f - d);
                            a = Mathf.Pow(a, 1.8f);
                            break;
                        }
                        case "SmokePuff":
                        {
                            float wobble = 0.08f * Mathf.Sin(nx * 5f + ny * 3f) + 0.06f * Mathf.Cos(ny * 6f - nx * 4f);
                            float d = Mathf.Clamp01(1f - (r + wobble));
                            a = Mathf.Pow(d, 2.2f) * 0.72f;
                            break;
                        }
                        case "BambooLeaf":
                        {
                            // Tapered leaf silhouette tilted at 35 deg
                            float ca = 0.819f;
                            float sa = 0.573f;
                            float rx = nx * ca - ny * sa;
                            float ry = nx * sa + ny * ca;
                            float leafWidth = Mathf.Max(0.01f, 0.28f * (1f - rx * rx));
                            if (Mathf.Abs(rx) <= 0.92f)
                            {
                                float edge = 1f - Mathf.Abs(ry) / leafWidth;
                                a = Mathf.Clamp01(edge * 2.5f) * Mathf.Clamp01((0.95f - Mathf.Abs(rx)) * 4f);
                            }
                            break;
                        }
                        case "RainDrop":
                        {
                            float d = Mathf.Sqrt((nx * 5.2f) * (nx * 5.2f) + (ny * 1.05f) * (ny * 1.05f));
                            a = Mathf.Clamp01(1f - d);
                            a = Mathf.Pow(a, 1.5f);
                            break;
                        }
                        case "StarMote":
                        {
                            float core = Mathf.Pow(Mathf.Clamp01(1f - r * 1.8f), 2.5f);
                            float crossH = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny) * 8.5f), 2f) * Mathf.Clamp01(1f - Mathf.Abs(nx));
                            float crossV = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(nx) * 8.5f), 2f) * Mathf.Clamp01(1f - Mathf.Abs(ny));
                            a = Mathf.Clamp01(core + (crossH + crossV) * 0.85f);
                            break;
                        }
                        default: // "SoftGlowOrb"
                        {
                            float d = Mathf.Clamp01(1f - r);
                            a = Mathf.Pow(d, 2.4f);
                            break;
                        }
                    }

                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        /// <summary>
        /// Spawns a crisp one-shot HDR burst of directional sparks + soft glow motes on weapon/skill hits.
        /// Auto-destroys cleanly after particles finish.
        /// </summary>
        public static void SpawnHitBurstParticles(Vector3 position, Color color, int sparkCount = 16, float speed = 9.5f, float scale = 1.0f)
        {
            if (!Application.isPlaying) return;

            GameObject go = new GameObject("VFX_HitBurstPS");
            go.transform.position = new Vector3(position.x, position.y, -0.25f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed * 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f * scale, 0.34f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(
                GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(color, Color.white, 0.55f), 1.65f),
                GraphicsPipelineBootstrap.ToHDRColor(color, 1.45f)
            );
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(24, sparkCount * 2);
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(sparkCount, 4, 60)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f * scale;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.45f), new GradientColorKey(color * 0.5f, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.45f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = grad;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.08f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.renderMode = ParticleSystemRenderMode.Stretch;
            psr.velocityScale = 0.08f;
            psr.lengthScale = 1.65f;
            psr.material = GetParticleMaterial("SparkStreak", additive: true);
            psr.sortingOrder = 26;

            ps.Play();
        }

        /// <summary>
        /// Attaches a continuous HDR Boss/Elite energy aura ParticleSystem onto a Fighter's visual root.
        /// </summary>
        public static ParticleSystem AttachBossAuraParticles(Transform parent, Color primaryColor, Color secondaryColor, float radius = 1.05f, float emissionRate = 20f, bool chaoticVoid = false)
        {
            if (parent == null) return null;

            GameObject go = new GameObject("BossAura_Particles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, -0.15f, 0.05f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, chaoticVoid ? 2.8f : 1.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, chaoticVoid ? 0.42f : 0.32f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                GraphicsPipelineBootstrap.ToHDRColor(primaryColor, 1.45f),
                GraphicsPipelineBootstrap.ToHDRColor(secondaryColor, 1.35f)
            );
            main.gravityModifier = chaoticVoid ? -0.35f : -0.22f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = emissionRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.65f;

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = chaoticVoid ? 0.75f : 0.42f;
            noise.frequency = 1.4f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(primaryColor, 0.4f), new GradientColorKey(secondaryColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.82f, 0.25f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = g;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 0.05f));

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = GetParticleMaterial(chaoticVoid ? "StarMote" : "SoftGlowOrb", additive: true);
            psr.sortingOrder = 4;

            ps.Play();
            return ps;
        }

        /// <summary>
        /// Spawns a rich themed Unity ParticleSystem atmospheric layer for any Story/Raid/ChaosThrone Arena.
        /// Theme IDs: 1=Bamboo, 2=Bloodmoon, 3=Forge, 4=CyberRain, 5=Astral, 6=GoldenPalace, 7=ChaosVoid.
        /// </summary>
        public static ParticleSystem CreateArenaAtmosphereParticles(Transform parent, int themeId, float arenaWidth, float groundY)
        {
            if (parent == null) return null;

            GameObject go = new GameObject($"ArenaAtmosphere_Theme{themeId}_PS");
            go.transform.SetParent(parent, false);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 96;

            var emission = ps.emission;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            var noise = ps.noise;
            noise.enabled = true;

            string texName = "SoftGlowOrb";
            bool additive = true;
            Color colA = Color.white;
            Color colB = Color.cyan;
            float spawnY = groundY + 7.5f;

            switch (themeId)
            {
                case 1: // Sơn Môn Trúc Lâm: Drifting emerald leaves & warm lantern fireflies
                    texName = "BambooLeaf";
                    additive = false;
                    colA = new Color(0.28f, 0.85f, 0.56f, 0.85f);
                    colB = new Color(0.95f, 0.82f, 0.35f, 0.85f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 9.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.45f);
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                    emission.rateOverTime = 14f;
                    spawnY = groundY + 12.0f;
                    shape.scale = new Vector3(arenaWidth * 1.05f, 3.0f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-1.4f, -0.5f);
                    vel.y = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
                    noise.strength = 0.65f;
                    break;

                case 2: // Huyết Đền Trăng Máu: Rising crimson embers & blood ash
                    texName = "SoftGlowOrb";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.96f, 0.14f, 0.22f, 0.9f), 1.45f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.65f, 0.05f, 0.14f, 0.7f), 1.25f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.34f);
                    emission.rateOverTime = 18f;
                    spawnY = groundY + 1.2f;
                    shape.scale = new Vector3(arenaWidth * 0.96f, 1.6f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.9f, 2.2f);
                    noise.strength = 0.55f;
                    break;

                case 3: // Hắc Hỏa Lò Rèn: Intense rising glowing lava sparks
                    texName = "SparkStreak";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.52f, 0.08f, 1f), 1.65f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.88f, 0.25f, 1f), 1.55f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
                    emission.rateOverTime = 24f;
                    spawnY = groundY + 0.8f;
                    shape.scale = new Vector3(arenaWidth * 0.96f, 1.2f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
                    vel.y = new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
                    noise.strength = 0.85f;
                    break;

                case 4: // Pháo Đài Cyber Neon: Slanted cyan/magenta neon rain streaks
                    texName = "RainDrop";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.05f, 0.92f, 1.00f, 0.65f), 1.35f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.88f, 0.22f, 0.96f, 0.55f), 1.30f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.48f);
                    emission.rateOverTime = 42f;
                    spawnY = groundY + 14.0f;
                    shape.scale = new Vector3(arenaWidth * 1.1f, 2.0f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-2.4f, -1.8f);
                    vel.y = new ParticleSystem.MinMaxCurve(-11.5f, -8.5f);
                    noise.enabled = false;
                    break;

                case 5: // Đài Thiên Văn Tinh Tú: Twinkling gold/cyan stardust
                    texName = "StarMote";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.45f, 0.86f, 1.00f, 0.9f), 1.50f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.86f, 0.42f, 0.9f), 1.45f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(4.0f, 7.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
                    emission.rateOverTime = 18f;
                    spawnY = groundY + 7.5f;
                    shape.scale = new Vector3(arenaWidth * 0.98f, 11.0f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.15f, 0.55f);
                    noise.strength = 0.35f;
                    break;

                case 6: // Đại Điện Hoàng Kim (Phase 1): Sunlit golden palace dust & incense embers
                    texName = "SoftGlowOrb";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.86f, 0.36f, 0.82f), 1.40f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.96f, 0.72f, 0.65f), 1.30f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 8.0f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
                    emission.rateOverTime = 20f;
                    spawnY = groundY + 5.5f;
                    shape.scale = new Vector3(arenaWidth * 0.95f, 9.0f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                    vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
                    noise.strength = 0.40f;
                    break;

                default: // 7: Hư Không Hỗn Mang (Phase 2): Reverse-gravity void shards & crimson lightning motes
                    texName = "StarMote";
                    additive = true;
                    colA = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.96f, 0.14f, 0.48f, 0.95f), 1.65f);
                    colB = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.62f, 0.18f, 1.00f, 0.90f), 1.55f);
                    main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 5.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.48f);
                    emission.rateOverTime = 28f;
                    spawnY = groundY + 1.5f;
                    shape.scale = new Vector3(arenaWidth * 0.96f, 3.0f, 1f);
                    vel.x = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
                    vel.y = new ParticleSystem.MinMaxCurve(1.6f, 3.8f);
                    noise.strength = 0.95f;
                    break;
            }

            go.transform.localPosition = new Vector3(0f, spawnY, -0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(colA, colB);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0.85f, 0.78f), new GradientAlphaKey(0f, 1f) }
            );
            colOverLife.color = g;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.material = GetParticleMaterial(texName, additive);
            psr.sortingOrder = -2;
            if (themeId == 4)
            {
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.velocityScale = 0.05f;
                psr.lengthScale = 2.2f;
            }

            ps.Play();
            return ps;
        }
    }
}
