using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    public partial class ShadowVFXManager : MonoBehaviour
    {
        private static ShadowVFXManager _instance;
        private Coroutine _hitStopCoroutine;

        public static ShadowVFXManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("ShadowVFXManager");
                    _instance = go.AddComponent<ShadowVFXManager>();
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
        }

        // ==================================================
        //  HIT STOP
        // ==================================================
        public void CancelHitStop()
        {
            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
                _hitStopCoroutine = null;
            }
        }

        public void TriggerHitStop(float duration = 0.055f)
        {
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != Core.MatchState.Fighting)
                return;
            if (Story.BossMechanicController.IsAnyBossOwningTimeScale())
                return;
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.IsRoundEnding)
                return;

            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
            }
            _hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = 0.06f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            bool fighting = UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState == Core.MatchState.Fighting;
            bool roundEnding = Core.GameManager.Instance != null && Core.GameManager.Instance.IsRoundEnding;
            if (fighting && !roundEnding && !Story.BossMechanicController.IsAnyBossOwningTimeScale())
            {
                Time.timeScale = 1f;
            }
            _hitStopCoroutine = null;
        }

        private static Sprite _featheredBeamSprite;

        /// <summary>
        /// High-resolution 256x64 smooth Gaussian-core laser/energy beam sprite (bright core tapering
        /// cleanly to transparent edges — completely replaces crude hard-edge solid squares on beams & rifts!).
        /// </summary>
        public static Sprite GetFeatheredBeamSprite()
        {
            if (_featheredBeamSprite != null) return _featheredBeamSprite;
            int w = 256, h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[w * h];
            float halfH = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs((y - halfH) / halfH); // 0 at beam center, 1 at top/bottom edge
                float coreY = Mathf.Exp(-ny * ny * 7.5f);
                float haloY = Mathf.Pow(Mathf.Clamp01(1f - ny), 2.1f);
                float vy = Mathf.Clamp01(coreY * 0.72f + haloY * 0.45f);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float endFade = Mathf.Clamp01(Mathf.Min(nx * 14f, (1f - nx) * 14f));
                    float a = vy * endFade;
                    float whiten = Mathf.Clamp01(coreY * 0.85f);
                    px[y * w + x] = new Color(Mathf.Lerp(0.85f, 1f, whiten), Mathf.Lerp(0.85f, 1f, whiten), Mathf.Lerp(0.85f, 1f, whiten), a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _featheredBeamSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            _featheredBeamSprite.name = "V3_FeatheredBeamSprite";
            return _featheredBeamSprite;
        }

        // ==================================================
        //  SLASH ARC (V3.1: Unit-normalized Kenney HDR Slash + Crisp Core Streak)
        // ==================================================
        public void SpawnSlashArc(Vector3 position, int facingDir, float angleZ, Color color, float scale = 1.6f, float duration = 0.18f, float sweepAngle = 45f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.SlashArc, posA = position, posB = new Vector2(angleZ, sweepAngle), color = color, intParam = facingDir, param1 = scale, param2 = duration }, Mirror.Channels.Unreliable)
                : default;
            Sprite kenneySlash = ArtAssetLoader.LoadKenneyVfxSprite("slash_02") ?? ProceduralSprites.GetSlashCrescent(128);
            Sprite kenneyCore = ArtAssetLoader.LoadKenneyVfxSprite("slash_04") ?? ProceduralSprites.GetSlashStreak(192, 48);
            // Kenney 512x512 PNGs import at 100 PPU (5.12m world size); normalize to 1.0m unit scale so arcs fit weapon reach cleanly.
            float slashNorm = (kenneySlash != null && kenneySlash.bounds.size.x > 0.01f) ? (1.0f / kenneySlash.bounds.size.x) : 1f;
            float coreNorm = (kenneyCore != null && kenneyCore.bounds.size.x > 0.01f) ? (1.0f / kenneyCore.bounds.size.x) : 1f;

            // Layer 1 - Sleek weapon-colored HDR slash crescent (compact, readable)
            SpawnSlashLayer(position, facingDir, angleZ, GraphicsPipelineBootstrap.ToHDRColor(color, 1.28f), scale * 0.94f * slashNorm, duration, sweepAngle, kenneySlash, 0.80f, 20, true);
            // Layer 2 - Thin hot core edge (tinted, never blinding white cloud)
            SpawnSlashLayer(position, facingDir, angleZ + facingDir * 4f, GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(color, Color.white, 0.42f), 1.35f), scale * 0.62f * coreNorm, duration * 0.60f, sweepAngle * 1.05f, kenneyCore, 0.66f, 21, true);
        }

        private void SpawnSlashLayer(Vector3 pos, int dir, float angle, Color col, float scale, float dur, float sweepAngle, Sprite spr, float initAlpha, int sortOrder, bool additive = false)
        {
            GameObject obj = new GameObject("SlashLayer");
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(dir * scale, scale, 1f);
            obj.transform.rotation = Quaternion.Euler(0, 0, angle * dir);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            if (additive) sr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            sr.color = new Color(col.r, col.g, col.b, initAlpha);
            sr.sortingOrder = sortOrder;
            StartCoroutine(AnimateSlashLayer(obj, sr, dir, scale, dur, angle * dir, sweepAngle));
        }

        private IEnumerator AnimateSlashLayer(GameObject obj, SpriteRenderer sr, int dir, float baseScale, float duration, float startAngle, float sweepAngle)
        {
            float elapsed = 0f;
            float safeDur = Mathf.Max(0.01f, duration);
            Color init = sr.color;
            Vector3 startPos = obj.transform.position;
            while (elapsed < safeDur)
            {
                if (obj == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDur);
                float ease = 1f - Mathf.Pow(1f - t, 2.5f);
                float s = baseScale * Mathf.Lerp(0.85f, 1.06f, ease);
                obj.transform.localScale = new Vector3(dir * s, s, 1f);
                obj.transform.position = startPos + new Vector3(dir * ease * 0.14f, ease * 0.03f, 0);

                // Dynamic cutting rotation sweep!
                float curRot = startAngle + dir * sweepAngle * ease;
                obj.transform.rotation = Quaternion.Euler(0, 0, curRot);

                float alpha = init.a * Mathf.Pow(1f - t, 1.3f);
                sr.color = new Color(init.r, init.g, init.b, Mathf.Clamp01(alpha));
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        // ==================================================
        //  CROSS SLASH (X-shape dual cut)
        // ==================================================
        public void SpawnCrossSlash(Vector3 position, int facingDir, Color color, float scale = 2.4f, float duration = 0.28f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.CrossSlash, posA = position, color = color, intParam = facingDir, param1 = scale, param2 = duration }, Mirror.Channels.Unreliable)
                : default;
            SpawnSlashArc(position, facingDir, 35f, color, scale, duration, -75f);
            SpawnSlashArc(position, facingDir, -35f, Color.Lerp(color, Color.white, 0.35f), scale * 0.88f, duration, 75f);
            SpawnImpactFlash(position, color, scale * 0.65f);
            SpawnShockwave(position, Color.Lerp(color, Color.white, 0.28f), scale * 0.55f, 0.18f);
        }

        // ==================================================
        //  IMPACT FLASH (Radial starburst speed lines + core)
        // ==================================================
        public void SpawnImpactFlash(Vector3 position, Color color, float scale = 2.2f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ImpactFlash, posA = position, color = color, param1 = scale }, Mirror.Channels.Unreliable)
                : default;
            float compactScale = scale * 0.68f;
            GameObject burst = new GameObject("ImpactBurst");
            burst.transform.position = position;
            burst.transform.localScale = Vector3.one * compactScale * 0.4f;
            SpriteRenderer bsr = burst.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetImpactBurst(128, 16);
            Color bCol = Color.Lerp(color, Color.white, 0.48f);
            bCol.a = 0.78f;
            bsr.color = bCol;
            bsr.sortingOrder = 25;
            StartCoroutine(AnimateImpactFlash(burst, bsr, compactScale));

            GameObject core = new GameObject("ImpactCore");
            core.transform.position = position;
            core.transform.localScale = Vector3.one * compactScale * 0.16f;
            SpriteRenderer csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCircle(64);
            csr.color = new Color(1f, 1f, 1f, 0.85f);
            csr.sortingOrder = 26;
            StartCoroutine(FadeAndDestroy(core, csr, 0.06f));
        }

        private IEnumerator AnimateImpactFlash(GameObject obj, SpriteRenderer sr, float maxScale)
        {
            float dur = 0.14f;
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < dur)
            {
                if (obj == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float s = maxScale * Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(t));
                obj.transform.localScale = Vector3.one * s;
                obj.transform.rotation = Quaternion.Euler(0, 0, t * 35f);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t * t));
                yield return null;
            }
            Destroy(obj);
        }

        // ==================================================
        //  HIT SPARKS (Streaks + glow dots + center flash)
        // ==================================================
        public void SpawnHitSparks(Vector3 position, Color color, int count = 8)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.HitSparks, posA = position, color = color, intParam = count }, Mirror.Channels.Unreliable)
                : default;
            int streaks = Mathf.CeilToInt(count * 0.65f);
            for (int i = 0; i < streaks; i++)
            {
                GameObject spark = new GameObject("SparkStreak");
                spark.transform.position = position;
                float sz = Random.Range(0.06f, 0.14f);
                spark.transform.localScale = new Vector3(sz * Random.Range(2.5f, 5f), sz, 1f);
                SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetEnergyStreak(128, 24);
                sr.color = Color.Lerp(color, Color.white, 0.55f);
                sr.sortingOrder = 20;
                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(5.5f, 14f);
                float initAngle = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                spark.transform.rotation = Quaternion.Euler(0, 0, initAngle);
                StartCoroutine(AnimateStreakSpark(spark, sr, vel));
            }

            int dots = count - streaks;
            for (int i = 0; i < dots; i++)
            {
                GameObject dot = new GameObject("SparkDot");
                dot.transform.position = position;
                float sz = Random.Range(0.06f, 0.18f);
                dot.transform.localScale = Vector3.one * sz;
                SpriteRenderer sr = dot.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetGlowHalo(64);
                sr.color = Color.Lerp(color, Color.white, 0.4f);
                sr.sortingOrder = 19;
                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(4f, 10f);
                StartCoroutine(AnimateSpark(dot, sr, vel));
            }

            SpawnImpactFlash(position, color, count >= 16 ? 1.80f : 1.05f);
            ParticleVFXFactory.SpawnHitBurstParticles(position, color, Mathf.Clamp(count, 6, 20), count >= 16 ? 9.5f : 6.8f, count >= 16 ? 1.0f : 0.72f);
            if (count >= 14 && GraphicsPipelineBootstrap.Instance != null)
            {
                GraphicsPipelineBootstrap.Instance.PulseBloom(0.42f, 2.8f);
            }
        }

        private IEnumerator AnimateStreakSpark(GameObject obj, SpriteRenderer sr, Vector2 velocity)
        {
            float elapsed = 0f;
            float life = Random.Range(0.12f, 0.26f);
            Vector3 pos = obj.transform.position;
            Color init = sr.color;
            while (elapsed < life)
            {
                if (obj == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                velocity += Vector2.down * 18f * Time.deltaTime;
                pos += (Vector3)velocity * Time.deltaTime;
                obj.transform.position = pos;
                if (velocity.sqrMagnitude > 0.01f)
                    obj.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
                float speed01 = Mathf.Clamp01(velocity.magnitude / 14f);
                obj.transform.localScale = new Vector3(obj.transform.localScale.x * (0.92f + speed01 * 0.08f), obj.transform.localScale.y, 1f);
                float t = Mathf.Clamp01(elapsed / life);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                yield return null;
            }
            Destroy(obj);
        }

        private IEnumerator AnimateSpark(GameObject spark, SpriteRenderer sr, Vector2 velocity)
        {
            float elapsed = 0f;
            float life = Random.Range(0.15f, 0.3f);
            Vector3 pos = spark.transform.position;
            Color init = sr.color;
            while (elapsed < life)
            {
                if (spark == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                velocity += Vector2.down * 15f * Time.deltaTime;
                pos += (Vector3)velocity * Time.deltaTime;
                spark.transform.position = pos;
                float t = Mathf.Clamp01(elapsed / life);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                yield return null;
            }
            Destroy(spark);
        }

        // ==================================================
        //  SHOCKWAVE (Multi-layer double ring)
        // ==================================================
        public void SpawnShockwave(Vector3 position, Color color, float maxRadius = 3f, float duration = 0.35f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.Shockwave, posA = position, color = color, param1 = maxRadius, param2 = duration })
                : default;
            SpawnRingLayer(position, color, maxRadius, duration, 0.55f, 8, ProceduralSprites.GetDustRing(128));
            SpawnRingLayer(position, Color.Lerp(color, Color.white, 0.5f), maxRadius * 0.65f, duration * 0.65f, 0.9f, 9, ProceduralSprites.GetRing(128, 0.12f));
            if (maxRadius >= 6.0f && GraphicsPipelineBootstrap.Instance != null)
            {
                GraphicsPipelineBootstrap.Instance.PulseBloom(0.55f, 2.0f);
            }
        }

        private void SpawnRingLayer(Vector3 pos, Color col, float maxRadius, float dur, float initAlpha, int sortOrder, Sprite spr)
        {
            GameObject ring = new GameObject("ShockwaveRing");
            ring.transform.position = pos;
            SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = new Color(col.r, col.g, col.b, initAlpha);
            sr.sortingOrder = sortOrder;
            StartCoroutine(AnimateRingLayer(ring, sr, maxRadius, dur));
        }

        private IEnumerator AnimateRingLayer(GameObject ring, SpriteRenderer sr, float maxRadius, float duration)
        {
            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.01f, duration);
            Color init = sr.color;
            while (elapsed < safeDuration)
            {
                if (ring == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float scale = Mathf.Lerp(0.1f, maxRadius * 2f, 1f - Mathf.Pow(1f - t, 2.2f));
                ring.transform.localScale = new Vector3(scale, scale * 0.65f, 1f);
                sr.color = new Color(init.r, init.g, init.b, init.a * Mathf.Pow(1f - t, 1.4f));
                yield return null;
            }
            Destroy(ring);
        }

        // ==================================================
        //  ENERGY PILLAR (Rising column of energy)
        // ==================================================
        public void SpawnEnergyPillar(Vector3 position, Color color, float height = 6f, float duration = 0.45f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.EnergyPillar, posA = position, color = color, param1 = height, param2 = duration }, Mirror.Channels.Unreliable)
                : default;
            GameObject root = new GameObject("EnergyPillar");
            root.transform.position = position;

            GameObject outer = new GameObject("PillarOuter");
            outer.transform.SetParent(root.transform, false);
            outer.transform.localScale = new Vector3(1.6f, 0f, 1f);
            SpriteRenderer osr = outer.AddComponent<SpriteRenderer>();
            osr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            osr.color = new Color(color.r, color.g, color.b, 0.5f);
            osr.sortingOrder = 16;

            GameObject core = new GameObject("PillarCore");
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = new Vector3(0.65f, 0f, 1f);
            SpriteRenderer csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            csr.color = Color.Lerp(color, Color.white, 0.65f);
            csr.sortingOrder = 17;

            GameObject top = new GameObject("PillarTop");
            top.transform.SetParent(root.transform, false);
            SpriteRenderer tsr = top.AddComponent<SpriteRenderer>();
            tsr.sprite = ProceduralSprites.GetGlowHalo(64);
            tsr.color = Color.white;
            tsr.sortingOrder = 18;
            top.transform.localScale = Vector3.one * 0.1f;

            StartCoroutine(AnimatePillar(root, outer.transform, core.transform, top.transform, osr, csr, tsr, height, duration));
        }

        private IEnumerator AnimatePillar(GameObject root, Transform outer, Transform core, Transform top,
                                          SpriteRenderer osr, SpriteRenderer csr, SpriteRenderer tsr,
                                          float height, float duration)
        {
            float riseTime = duration * 0.4f;
            float holdTime = duration * 0.25f;
            float fadeTime = duration * 0.35f;
            float elapsed = 0f;
            Color oc = osr.color, cc = csr.color, tc = tsr.color;

            while (elapsed < riseTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / riseTime);
                float h = height * Mathf.Pow(t, 0.65f);
                outer.localScale = new Vector3(1.6f, h, 1f);
                core.localScale = new Vector3(0.65f, h, 1f);
                top.position = root.transform.position + Vector3.up * h;
                top.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.8f, t);
                tsr.color = new Color(tc.r, tc.g, tc.b, t * 0.9f);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeTime);
                osr.color = new Color(oc.r, oc.g, oc.b, oc.a * (1f - t));
                csr.color = new Color(cc.r, cc.g, cc.b, cc.a * (1f - t));
                tsr.color = new Color(tc.r, tc.g, tc.b, (1f - t) * 0.9f);
                top.localScale = Vector3.one * Mathf.Lerp(1.8f, 2.8f, t);
                yield return null;
            }
            Destroy(root);
        }

        // ==================================================
        //  LIGHTNING BOLT (Jagged strike from heaven)
        // ==================================================
        public void SpawnLightningStrike(Vector3 target, Color color, float duration = 0.22f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.LightningStrike, posA = target, color = color, param1 = duration }, Mirror.Channels.Unreliable)
                : default;
            Vector3 origin = target + Vector3.up * 7f;
            GameObject root = new GameObject("LightningStrike");
            root.transform.position = (origin + target) * 0.5f;

            float height = Vector3.Distance(origin, target);
            GameObject bolt = new GameObject("Bolt");
            bolt.transform.SetParent(root.transform, false);
            SpriteRenderer bsr = bolt.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetLightningBolt(48, 192);
            bsr.color = Color.Lerp(color, Color.white, 0.65f);
            bsr.sortingOrder = 22;
            bolt.transform.localScale = new Vector3(1f, height / 1.92f, 1f);

            GameObject glow = new GameObject("BoltGlow");
            glow.transform.SetParent(root.transform, false);
            SpriteRenderer gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetGlowHalo(64);
            gsr.color = new Color(color.r, color.g, color.b, 0.5f);
            gsr.sortingOrder = 21;
            glow.transform.localScale = new Vector3(2.4f, height / 1.92f, 1f);

            SpawnShockwave(target, Color.Lerp(color, Color.white, 0.35f), 2.2f, 0.22f);
            SpawnImpactFlash(target, color, 2.6f);

            StartCoroutine(AnimateLightningBolt(root, bsr, gsr, duration));
        }

        private IEnumerator AnimateLightningBolt(GameObject root, SpriteRenderer bsr, SpriteRenderer gsr, float duration)
        {
            float elapsed = 0f;
            Color bc = bsr.color, gc = gsr.color;
            float flickerTimer = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                flickerTimer += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float flicker = (flickerTimer > 0.03f) ? Random.Range(0.65f, 1f) : 1f;
                if (flickerTimer > 0.03f) flickerTimer = 0f;
                float a = (1f - t) * flicker;
                bsr.color = new Color(bc.r, bc.g, bc.b, a);
                gsr.color = new Color(gc.r, gc.g, gc.b, gc.a * a);
                yield return null;
            }
            Destroy(root);
        }

        // ==================================================
        //  FIRE BURST (Fiery sparks & flame tongues)
        // ==================================================
        public void SpawnFireBurst(Vector3 position, Color color, int count = 8, float scale = 1f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.FireBurst, posA = position, color = color, intParam = count, param1 = scale }, Mirror.Channels.Unreliable)
                : default;
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / count) * i + Random.Range(-18f, 18f);
                float rad = angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                GameObject flame = new GameObject("FlameTongue");
                flame.transform.position = position;
                flame.transform.rotation = Quaternion.Euler(0, 0, angle - 90f);
                float sz = scale * Random.Range(0.4f, 0.75f);
                flame.transform.localScale = new Vector3(sz, sz * Random.Range(1.2f, 2f), 1f);

                SpriteRenderer sr = flame.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetFlameTongue(48, 128);
                sr.color = Color.Lerp(color, Color.white, 0.45f);
                sr.sortingOrder = 17;

                float speed = Random.Range(2.5f, 5.5f);
                float life = Random.Range(0.2f, 0.42f);
                StartCoroutine(AnimateFlame(flame, sr, (Vector3)dir * speed, life));
            }
        }

        private IEnumerator AnimateFlame(GameObject obj, SpriteRenderer sr, Vector3 velocity, float life)
        {
            float elapsed = 0f;
            float safeLife = Mathf.Max(0.01f, life);
            Color init = sr.color;
            Vector3 startScale = obj.transform.localScale;
            while (elapsed < safeLife)
            {
                if (obj == null || sr == null) yield break;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeLife);
                obj.transform.position += velocity * Time.deltaTime;
                velocity = Vector3.Lerp(velocity, Vector3.up * velocity.magnitude * 0.3f, Time.deltaTime * 3f);
                obj.transform.localScale = new Vector3(startScale.x * Mathf.Lerp(1f, 0.1f, t),
                                                       startScale.y * Mathf.Lerp(1f, 1.6f, t), 1f);
                float heatLerp = 1f - t;
                sr.color = new Color(init.r, Mathf.Lerp(0f, init.g, heatLerp), Mathf.Lerp(0f, init.b, heatLerp),
                                     Mathf.Clamp01(init.a * Mathf.Pow(1f - t, 1.2f)));
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        // ==================================================
        //  SKILL CHARGING SIGIL (Rotating magical floor array)
        // ==================================================
        public void SpawnSkillChargingSigil(Vector3 position, Color color, float duration = 0.4f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.SkillChargingSigil, posA = position, color = color, param1 = duration }, Mirror.Channels.Unreliable)
                : default;
            GameObject sigil = new GameObject("SkillChargingSigil");
            sigil.transform.position = position;
            sigil.transform.localScale = new Vector3(2.5f, 0.95f, 1f);

            SpriteRenderer sr = sigil.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetBaguaRing(128);
            sr.color = new Color(color.r, color.g, color.b, 0.85f);
            sr.sortingOrder = 3;

            GameObject aura = new GameObject("SigilAura");
            aura.transform.SetParent(sigil.transform, false);
            aura.transform.localScale = Vector3.one * 1.35f;
            SpriteRenderer asr = aura.AddComponent<SpriteRenderer>();
            asr.sprite = ProceduralSprites.GetGlowHalo(128);
            asr.color = new Color(color.r, color.g, color.b, 0.45f);
            asr.sortingOrder = 2;

            StartCoroutine(AnimateChargingSigil(sigil, sr, asr, duration));
        }

        private IEnumerator AnimateChargingSigil(GameObject sigil, SpriteRenderer sr, SpriteRenderer asr, float duration)
        {
            float elapsed = 0f;
            Color initC = sr.color;
            Color initA = asr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                sigil.transform.Rotate(0, 0, -220f * Time.deltaTime);
                float pulse = 1f + Mathf.Sin(elapsed * 24f) * 0.1f;
                sigil.transform.localScale = new Vector3(2.5f * pulse, 0.95f * pulse, 1f);

                float fade = t > 0.7f ? (1f - (t - 0.7f) / 0.3f) : 1f;
                sr.color = new Color(initC.r, initC.g, initC.b, initC.a * fade);
                asr.color = new Color(initA.r, initA.g, initA.b, initA.a * fade);
                yield return null;
            }
            Destroy(sigil);
        }

        // ==================================================
        //  ENERGY CONVERGENCE (Gathering particles sucking in)
        // ==================================================
        public void SpawnEnergyConvergence(Vector3 center, Color color, int count = 8)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.EnergyConvergence, posA = center, color = color, intParam = count }, Mirror.Channels.Unreliable)
                : default;
            for (int i = 0; i < count; i++)
            {
                float angle = (360f / count) * i + Random.Range(-15f, 15f);
                float rad = angle * Mathf.Deg2Rad;
                float dist = Random.Range(1.8f, 2.6f);
                Vector3 startPos = center + new Vector3(Mathf.Cos(rad) * dist, Mathf.Sin(rad) * dist, 0);

                GameObject mote = new GameObject("ConvergenceMote");
                mote.transform.position = startPos;
                mote.transform.localScale = Vector3.one * Random.Range(0.12f, 0.22f);

                SpriteRenderer sr = mote.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetDiamondStar(64);
                sr.color = Color.Lerp(color, Color.white, 0.6f);
                sr.sortingOrder = 18;

                StartCoroutine(AnimateConvergenceMote(mote, sr, center, Random.Range(0.24f, 0.38f)));
            }
        }

        private IEnumerator AnimateConvergenceMote(GameObject mote, SpriteRenderer sr, Vector3 target, float duration)
        {
            float elapsed = 0f;
            Vector3 startPos = mote.transform.position;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeIn = t * t * t;
                mote.transform.position = Vector3.Lerp(startPos, target, easeIn);
                mote.transform.Rotate(0, 0, 360f * Time.deltaTime);
                float s = Mathf.Lerp(0.5f, 1.3f, Mathf.Sin(t * Mathf.PI));
                mote.transform.localScale = Vector3.one * s * 0.18f;
                sr.color = new Color(init.r, init.g, init.b, Mathf.Clamp01(t * 1.5f));
                yield return null;
            }
            Destroy(mote);
        }

        // ==================================================
        //  SHIELD BARRIER (Protective shimmering energy bubble)
        // ==================================================
        public void SpawnShieldBarrier(Vector3 position, Color color, float duration = 0.85f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ShieldBarrier, posA = position, color = color, param1 = duration }, Mirror.Channels.Unreliable)
                : default;
            GameObject shield = new GameObject("ShieldBarrierVFX");
            shield.transform.position = position;
            shield.transform.localScale = Vector3.one * 2.2f;

            SpriteRenderer sr = shield.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetHexShield(128);
            sr.color = new Color(color.r, color.g, color.b, 0.75f);
            sr.sortingOrder = 14;

            GameObject innerGlow = new GameObject("ShieldGlow");
            innerGlow.transform.SetParent(shield.transform, false);
            innerGlow.transform.localScale = Vector3.one * 1.15f;
            SpriteRenderer igsr = innerGlow.AddComponent<SpriteRenderer>();
            igsr.sprite = ProceduralSprites.GetGlowHalo(128);
            igsr.color = new Color(color.r, color.g, color.b, 0.35f);
            igsr.sortingOrder = 13;

            StartCoroutine(AnimateShieldBarrier(shield, sr, igsr, duration));
        }

        private IEnumerator AnimateShieldBarrier(GameObject shield, SpriteRenderer sr, SpriteRenderer igsr, float duration)
        {
            float elapsed = 0f;
            Color initC = sr.color;
            Color initG = igsr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                shield.transform.Rotate(0, 0, 60f * Time.deltaTime);
                float pulse = 1f + Mathf.Sin(elapsed * 18f) * 0.08f;
                shield.transform.localScale = Vector3.one * 2.2f * pulse;

                float fade = (t > 0.8f) ? (1f - (t - 0.8f) / 0.2f) : 1f;
                sr.color = new Color(initC.r, initC.g, initC.b, initC.a * fade);
                igsr.color = new Color(initG.r, initG.g, initG.b, initG.a * fade);
                yield return null;
            }
            Destroy(shield);
        }

        // ==================================================
        //  MULTI-LAYER BEAM (Plasma laser beam)
        // ==================================================
        public void SpawnMultiLayerBeam(Vector3 origin, int facingDir, Color color, float duration = 0.32f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.MultiLayerBeam, posA = origin, color = color, intParam = facingDir, param1 = duration })
                : default;
            GameObject beamRoot = new GameObject("ExecutionMultiBeam");
            float len = 17f;
            beamRoot.transform.position = origin + new Vector3(facingDir * len * 0.5f, 0, 0);

            GameObject outer = new GameObject("BeamOuter");
            outer.transform.SetParent(beamRoot.transform, false);
            outer.transform.localScale = new Vector3(len, 2.6f, 1f);
            var osr = outer.AddComponent<SpriteRenderer>();
            osr.sprite = ProceduralSprites.GetEnergyStreak(128, 24);
            osr.color = new Color(color.r, color.g, color.b, 0.5f);
            osr.sortingOrder = 21;

            GameObject mid = new GameObject("BeamMid");
            mid.transform.SetParent(beamRoot.transform, false);
            mid.transform.localScale = new Vector3(len, 1.3f, 1f);
            var msr = mid.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetEnergyStreak(128, 24);
            msr.color = Color.Lerp(color, Color.white, 0.5f);
            msr.sortingOrder = 22;

            GameObject core = new GameObject("BeamCore");
            core.transform.SetParent(beamRoot.transform, false);
            core.transform.localScale = new Vector3(len, 0.52f, 1f);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetEnergyStreak(128, 24);
            csr.color = Color.white;
            csr.sortingOrder = 23;

            GameObject flare = new GameObject("BeamMuzzleFlare");
            flare.transform.SetParent(beamRoot.transform, false);
            flare.transform.localPosition = new Vector3(-len * 0.5f, 0, 0);
            flare.transform.localScale = Vector3.one * 3.6f;
            var fsr = flare.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralSprites.GetDiamondStar(64);
            fsr.color = Color.white;
            fsr.sortingOrder = 24;

            SpawnFireBurst(origin + new Vector3(facingDir * len, 0, 0), color, 10, 1.2f);
            SpawnShockwave(origin + new Vector3(facingDir * len, 0, 0), Color.Lerp(color, Color.white, 0.5f), 3.5f, 0.3f);

            StartCoroutine(AnimateBeam(beamRoot, outer.transform, mid.transform, core.transform, osr, msr, csr, fsr, duration));
        }

        private IEnumerator AnimateBeam(GameObject root, Transform outer, Transform mid, Transform core,
                                        SpriteRenderer osr, SpriteRenderer msr, SpriteRenderer csr, SpriteRenderer fsr,
                                        float duration)
        {
            float elapsed = 0f;
            Color oc = osr.color, mc = msr.color, cc = csr.color, fc = fsr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float w = Mathf.Sin((1f - t) * Mathf.PI * 0.5f);
                float pulse = 1f + Mathf.Sin(elapsed * 48f) * 0.08f;
                outer.localScale = new Vector3(outer.localScale.x, 2.6f * w * pulse, 1f);
                mid.localScale = new Vector3(mid.localScale.x, 1.3f * w * pulse, 1f);
                core.localScale = new Vector3(core.localScale.x, 0.52f * w, 1f);
                osr.color = new Color(oc.r, oc.g, oc.b, oc.a * (1f - t));
                msr.color = new Color(mc.r, mc.g, mc.b, mc.a * (1f - t));
                csr.color = new Color(cc.r, cc.g, cc.b, cc.a * (1f - t));
                fsr.color = new Color(fc.r, fc.g, fc.b, fc.a * (1f - t * t));
                fsr.transform.Rotate(0, 0, 220f * Time.deltaTime);
                yield return null;
            }
            Destroy(root);
        }

        // ==================================================
        //  DASH AFTERIMAGE GHOST
        // ==================================================
        public void SpawnAfterimage(Vector3 position, Quaternion rotation, Vector3 scale, Color color, float lifetime = 0.25f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.Afterimage, posA = position, posB = new Vector2(scale.x, scale.y), color = color, param1 = lifetime, param2 = rotation.eulerAngles.z }, Mirror.Channels.Unreliable)
                : default;
            GameObject ghost = new GameObject("DashGhost");
            ghost.transform.position = position;
            ghost.transform.rotation = rotation;
            ghost.transform.localScale = scale;

            SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetCircle(128);
            sr.color = new Color(color.r, color.g, color.b, 0.52f);
            sr.sortingOrder = 5;

            GameObject halo = new GameObject("GhostHalo");
            halo.transform.SetParent(ghost.transform, false);
            halo.transform.localScale = Vector3.one * 1.5f;
            SpriteRenderer hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetGlowHalo(64);
            hsr.color = new Color(color.r, color.g, color.b, 0.22f);
            hsr.sortingOrder = 4;

            StartCoroutine(FadeAndDestroy(ghost, sr, lifetime));
        }

        private IEnumerator FadeAndDestroy(GameObject obj, SpriteRenderer sr, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(init.a, 0f, Mathf.Clamp01(elapsed / duration));
                sr.color = new Color(init.r, init.g, init.b, a);
                yield return null;
            }
            Destroy(obj);
        }

        // ==================================================
        //  GROUND DEBRIS
        // ==================================================
        public void SpawnGroundDebris(Vector3 position, Color color, int count = 10)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.GroundDebris, posA = position, color = color, intParam = count }, Mirror.Channels.Unreliable)
                : default;
            for (int i = 0; i < count; i++)
            {
                GameObject rock = new GameObject("GroundDebris");
                rock.transform.position = position + new Vector3(Random.Range(-1.2f, 1.2f), 0.1f, 0);
                float sz = Random.Range(0.14f, 0.35f);
                rock.transform.localScale = new Vector3(sz, sz * 0.75f, 1f);

                SpriteRenderer sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = i % 3 == 0 ? ProceduralSprites.GetDiamondStar(32) : ProceduralSprites.GetRoundedRect(32, 32, 4);
                sr.color = i % 2 == 0 ? Color.Lerp(color, Color.white, 0.3f) : new Color(0.22f, 0.25f, 0.32f);
                sr.sortingOrder = 18;

                Vector2 vel = new Vector2(Random.Range(-8f, 8f), Random.Range(7f, 15f));
                StartCoroutine(AnimateDebrisChunk(rock, sr, vel));
            }
            SpawnDustCloud(position, color);
        }

        private IEnumerator AnimateDebrisChunk(GameObject chunk, SpriteRenderer sr, Vector2 velocity)
        {
            float elapsed = 0f;
            float life = Random.Range(0.32f, 0.6f);
            float rotSpeed = Random.Range(-420f, 420f);
            Vector3 pos = chunk.transform.position;
            Color init = sr.color;
            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                velocity += Vector2.down * 28f * Time.deltaTime;
                pos += (Vector3)velocity * Time.deltaTime;
                chunk.transform.position = pos;
                chunk.transform.Rotate(0, 0, rotSpeed * Time.deltaTime);
                float t = Mathf.Clamp01(elapsed / life);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t * t));
                yield return null;
            }
            Destroy(chunk);
        }

        // ==================================================
        //  DUST CLOUD
        // ==================================================
        public void SpawnDustCloud(Vector3 position, Color color, int puffs = 5)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.DustCloud, posA = position, color = color, intParam = puffs }, Mirror.Channels.Unreliable)
                : default;
            for (int i = 0; i < puffs; i++)
            {
                float delay = i * 0.04f;
                StartCoroutine(SpawnDustPuffDelayed(position, color, delay));
            }
        }

        private IEnumerator SpawnDustPuffDelayed(Vector3 pos, Color color, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            GameObject puff = new GameObject("DustPuff");
            Vector2 offset = Random.insideUnitCircle * 0.6f;
            puff.transform.position = pos + new Vector3(offset.x, offset.y * 0.5f, 0);
            SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetDustRing(128);
            sr.color = new Color(color.r * 0.7f + 0.3f, color.g * 0.5f + 0.3f, color.b * 0.3f + 0.3f, 0.5f);
            sr.sortingOrder = 7;
            float startSz = Random.Range(0.3f, 0.7f);
            puff.transform.localScale = Vector3.one * startSz;
            float life = Random.Range(0.3f, 0.55f);
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / life);
                float sz = Mathf.Lerp(startSz, startSz * 2.8f, Mathf.Sqrt(t));
                puff.transform.localScale = new Vector3(sz, sz * 0.55f, 1f);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                yield return null;
            }
            Destroy(puff);
        }

        // ==================================================
        //  TELEPORT FLASH
        // ==================================================
        public void SpawnTeleportEffect(Vector3 position, Color color)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.TeleportEffect, posA = position, color = color }, Mirror.Channels.Unreliable)
                : default;
            for (int i = 0; i < 3; i++)
            {
                float delay = i * 0.05f;
                float r = 1.2f + i * 0.8f;
                StartCoroutine(DelayedShockwave(position, Color.Lerp(color, Color.white, i * 0.25f), r, 0.28f - i * 0.04f, delay));
            }
            SpawnImpactFlash(position, color, 3f);
            SpawnDustCloud(position, color, 6);
        }

        private IEnumerator DelayedShockwave(Vector3 pos, Color col, float radius, float dur, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            SpawnRingLayer(pos, col, radius, dur, 0.8f, 10, ProceduralSprites.GetRing(128, 0.1f));
        }

        // ==================================================
        //  DAMAGE NUMBER
        // ==================================================
        public void SpawnDamageNumber(Vector3 position, int damage, bool isCrit = false, bool isParry = false)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.DamageNumber, posA = position, intParam = damage, flag = isCrit, param1 = isParry ? 1f : 0f })
                : default;
            GameObject shadow = new GameObject("DmgShadow");
            shadow.transform.position = position + new Vector3(Random.Range(-0.3f, 0.3f) + 0.06f, Random.Range(0.4f, 0.8f) - 0.06f, 0f);
            TextMesh stm = shadow.AddComponent<TextMesh>();
            stm.alignment = TextAlignment.Center;
            stm.anchor = TextAnchor.MiddleCenter;
            stm.characterSize = 0.14f;
            stm.fontSize = isCrit ? 68 : 50;
            stm.fontStyle = FontStyle.Bold;
            stm.text = isParry ? "PARRY!" : (isCrit ? $"CRIT! -{damage}" : $"-{damage}");
            stm.color = new Color(0, 0, 0, 0.5f);
            shadow.GetComponent<MeshRenderer>().sortingOrder = 29;

            GameObject txtObj = new GameObject("DamageText");
            txtObj.transform.position = position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 0.8f), 0f);
            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.14f;
            tm.fontSize = isCrit ? 68 : 50;
            tm.fontStyle = FontStyle.Bold;

            if (isParry)
            {
                tm.text = "PARRY!";
                tm.color = new Color(1f, 0.95f, 0f);
            }
            else if (isCrit)
            {
                tm.text = $"CRIT! -{damage}";
                tm.color = new Color(1f, 0.15f, 0.1f);
            }
            else
            {
                tm.text = $"-{damage}";
                tm.color = Color.white;
            }
            txtObj.GetComponent<MeshRenderer>().sortingOrder = 30;

            StartCoroutine(AnimateDamageText(txtObj, tm, shadow, stm, isCrit));
        }

        public void SpawnStatusText(Vector3 position, string message, Color color)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.StatusText, posA = position, color = color, text = message })
                : default;
            GameObject txtObj = new GameObject("StatusText");
            txtObj.transform.position = position + new Vector3(0f, 0.95f, 0f);

            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.115f;
            tm.fontSize = 44;
            tm.fontStyle = FontStyle.Bold;
            tm.text = message;
            tm.color = color;

            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            mr.sortingOrder = 31;

            StartCoroutine(AnimateStatusText(txtObj, tm));
        }

        private IEnumerator AnimateStatusText(GameObject obj, TextMesh tm)
        {
            float duration = 0.72f;
            float elapsed = 0f;
            Vector3 startPos = obj.transform.position;
            Vector3 endPos = startPos + Vector3.up * 1.35f;
            Color initColor = tm.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (obj == null) yield break;
                obj.transform.position = Vector3.Lerp(startPos, endPos, 1f - Mathf.Pow(1f - t, 2f));
                Color c = initColor;
                c.a = 1f - t;
                tm.color = c;
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        private IEnumerator AnimateDamageText(GameObject obj, TextMesh tm, GameObject shadowObj, TextMesh stm, bool isCrit)
        {
            float duration = isCrit ? 0.85f : 0.65f;
            float elapsed = 0f;
            Vector3 startPos = obj.transform.position;
            Vector3 endPos = startPos + Vector3.up * 1.8f + Vector3.right * Random.Range(-0.5f, 0.5f);
            Color initColor = tm.color;
            Color initShadow = stm.color;

            obj.transform.localScale = isCrit ? Vector3.one * 1.5f : Vector3.one * 1.2f;
            shadowObj.transform.position = obj.transform.position + new Vector3(0.06f, -0.06f, 0);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easedT = Mathf.Sin(t * Mathf.PI * 0.5f);
                obj.transform.position = Vector3.Lerp(startPos, endPos, easedT);
                shadowObj.transform.position = obj.transform.position + new Vector3(0.06f, -0.06f, 0);
                float scaleT = t < 0.12f ? Mathf.Lerp(isCrit ? 1.5f : 1.2f, 1f, t / 0.12f) : 1f;
                obj.transform.localScale = Vector3.one * scaleT;
                shadowObj.transform.localScale = Vector3.one * scaleT;
                tm.color = new Color(initColor.r, initColor.g, initColor.b, initColor.a * (1f - t * t));
                stm.color = new Color(0, 0, 0, initShadow.a * (1f - t * t));
                yield return null;
            }
            Destroy(shadowObj);
            Destroy(obj);
        }
    }
}
