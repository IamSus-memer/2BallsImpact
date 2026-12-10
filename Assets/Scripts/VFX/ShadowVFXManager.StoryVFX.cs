using System.Collections;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Story Mode & Boss-specific visual effects (Active Healing bursts, clear telegraphs,
    /// and bespoke Elite 1..5 / Final Boss VFX added across Steps 6..13).
    /// </summary>
    public partial class ShadowVFXManager
    {
        public void SpawnHealBurst(Vector3 position, Color color, float scale = 1.6f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.HealBurst, posA = position, color = color, param1 = scale })
                : default;
            SpawnShockwave(position, color, scale * 1.45f, 0.34f);

            // Rising emerald/gold light motes
            int count = 8;
            for (int i = 0; i < count; i++)
            {
                GameObject mote = new GameObject("HealMote");
                float angle = (i / (float)count) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.55f, Mathf.Sin(angle) * 0.35f, 0f);
                mote.transform.position = position + offset;
                mote.transform.localScale = Vector3.one * Random.Range(0.18f, 0.30f);

                SpriteRenderer sr = mote.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0) ? ProceduralSprites.GetDiamondStar(64) : ProceduralSprites.GetCircle(32);
                sr.color = Color.Lerp(color, Color.white, 0.35f);
                sr.sortingOrder = 26;

                StartCoroutine(AnimateRisingMote(mote, sr, Random.Range(1.6f, 2.8f), Random.Range(0.45f, 0.72f)));
            }
        }

        private IEnumerator AnimateRisingMote(GameObject obj, SpriteRenderer sr, float riseSpeed, float duration)
        {
            float elapsed = 0f;
            Vector3 startPos = obj.transform.position;
            Color init = sr.color;
            Vector3 initScale = obj.transform.localScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float sway = Mathf.Sin(t * Mathf.PI * 3f) * 0.14f;
                obj.transform.position = startPos + new Vector3(sway, t * riseSpeed, 0f);
                obj.transform.localScale = initScale * Mathf.Lerp(1.1f, 0.2f, t);
                sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        /// <summary>
        /// Spawns a crisp, high-visibility rectangular telegraph zone so players can read & dodge Boss attacks.
        /// Uses translucent fill + pulsing border to never obscure character silhouettes.
        /// </summary>
        public void SpawnTelegraphZone(Vector3 position, Vector2 size, Color color, float duration = 0.55f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.TelegraphZone, posA = position, posB = size, color = color, param1 = duration })
                : default;
            GameObject zone = new GameObject("BossTelegraphZone");
            zone.transform.position = position;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(zone.transform, false);
            SpriteRenderer fsr = fill.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralSprites.GetSolidSquare(32);
            fsr.color = new Color(color.r, color.g, color.b, 0.16f);
            fsr.sortingOrder = 6;
            ProceduralSprites.SetWorldSize(fill.transform, fsr.sprite, size.x, size.y);

            GameObject edge = new GameObject("EdgeLine");
            edge.transform.SetParent(zone.transform, false);
            SpriteRenderer esr = edge.AddComponent<SpriteRenderer>();
            esr.sprite = ProceduralSprites.GetSolidSquare(32);
            esr.color = new Color(color.r, color.g, color.b, 0.85f);
            esr.sortingOrder = 7;
            ProceduralSprites.SetWorldSize(edge.transform, esr.sprite, size.x, Mathf.Max(0.08f, size.y * 0.08f));

            StartCoroutine(AnimateTelegraphZone(zone, fsr, esr, color, duration));
        }

        private IEnumerator AnimateTelegraphZone(GameObject zone, SpriteRenderer fsr, SpriteRenderer esr, Color col, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 6f);
                if (fsr != null) fsr.color = new Color(col.r, col.g, col.b, Mathf.Lerp(0.10f, 0.30f, t) * pulse);
                if (esr != null) esr.color = new Color(col.r, col.g, col.b, Mathf.Lerp(0.55f, 1f, t));
                yield return null;
            }
            if (zone != null) Destroy(zone);
        }

        /// <summary>
        /// Spawns a circular warning ring (for meteor impacts, gravity fields, quake bursts, etc.).
        /// </summary>
        public void SpawnTelegraphCircle(Vector3 position, float radius, Color color, float duration = 0.6f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.TelegraphCircle, posA = position, color = color, param1 = radius, param2 = duration })
                : default;
            GameObject ring = new GameObject("BossTelegraphCircle");
            ring.transform.position = position;

            SpriteRenderer rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.09f);
            rsr.color = new Color(color.r, color.g, color.b, 0.85f);
            rsr.sortingOrder = 7;
            ProceduralSprites.SetWorldSize(ring.transform, rsr.sprite, radius * 2f, radius * 2f);

            GameObject inner = new GameObject("InnerFill");
            inner.transform.SetParent(ring.transform, false);
            inner.transform.localScale = Vector3.zero;
            SpriteRenderer isr = inner.AddComponent<SpriteRenderer>();
            isr.sprite = ProceduralSprites.GetCircle(128);
            isr.color = new Color(color.r, color.g, color.b, 0.22f);
            isr.sortingOrder = 6;

            StartCoroutine(AnimateTelegraphCircle(ring, rsr, inner.transform, isr, color, duration));
        }

        private IEnumerator AnimateTelegraphCircle(GameObject ring, SpriteRenderer rsr, Transform inner, SpriteRenderer isr, Color col, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (inner != null) inner.localScale = Vector3.one * t;
                if (rsr != null) rsr.color = new Color(col.r, col.g, col.b, Mathf.Lerp(0.6f, 1f, t));
                if (isr != null) isr.color = new Color(col.r, col.g, col.b, Mathf.Lerp(0.12f, 0.32f, t));
                yield return null;
            }
            if (ring != null) Destroy(ring);
        }

        // ============================================================
        // V2 KENNEY 512x512 HDR ADDITIVE BURST HELPER (URP 2D BLOOM READY)
        // ============================================================

        private void SpawnKenneyAdditiveBurst(
            Vector3 pos,
            string kenneyVfxName,
            Color color,
            float startScale,
            float endScale,
            float duration,
            float spinDegPerSec = 140f,
            int sortingOrder = 23,
            float hdrIntensity = 1.55f,
            float startAlpha = 0.92f)
        {
            if (!Application.isPlaying) return;
            Sprite spr = ArtAssetLoader.LoadKenneyVfxSprite(kenneyVfxName);
            if (spr == null) return;

            // Normalize 512x512 Kenney sprites (5.12m at 100 PPU) to 1.28m procedural unit convention so bursts stay proportional!
            float spriteNorm = spr.bounds.size.x > 0.01f ? (1.28f / spr.bounds.size.x) : 1f;
            float normStart = startScale * spriteNorm;
            float normEnd = endScale * spriteNorm;

            GameObject go = new GameObject($"VFX_Kenney_{kenneyVfxName}");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * normStart;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Color hdr = GraphicsPipelineBootstrap.ToHDRColor(color, hdrIntensity);
            hdr.a = startAlpha;
            sr.color = hdr;
            sr.sortingOrder = sortingOrder;

            StartCoroutine(AnimateKenneyAdditiveBurst(go, sr, hdr, normStart, normEnd, duration, spinDegPerSec));
        }

        private IEnumerator AnimateKenneyAdditiveBurst(GameObject go, SpriteRenderer sr, Color baseHdr, float startScale, float endScale, float duration, float spinDegPerSec)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float easeOut = 1f - Mathf.Pow(1f - t, 2.2f);
                if (go != null)
                {
                    go.transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, easeOut);
                    if (Mathf.Abs(spinDegPerSec) > 0.1f)
                        go.transform.Rotate(0f, 0f, spinDegPerSec * Time.deltaTime);
                }
                if (sr != null)
                {
                    float alpha = baseHdr.a * Mathf.Pow(1f - t, 1.35f);
                    sr.color = new Color(baseHdr.r, baseHdr.g, baseHdr.b, alpha);
                }
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public void SpawnBossAuraPulse(Vector3 position, Color color, float maxScale = 4.2f, float duration = 0.45f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.BossAuraPulse, posA = position, color = color, param1 = maxScale, param2 = duration })
                : default;
            SpawnShockwave(position, color, maxScale, duration);
            SpawnImpactFlash(position, color, maxScale * 0.6f);
            SpawnKenneyAdditiveBurst(position, "magic_04", color, maxScale * 0.35f, maxScale * 1.15f, duration, 120f, 22, 1.50f, 0.88f);
            SpawnKenneyAdditiveBurst(position, "flare_01", Color.Lerp(color, Color.white, 0.45f), maxScale * 0.25f, maxScale * 0.85f, duration * 0.72f, -85f, 23, 1.65f, 0.85f);
            ParticleVFXFactory.SpawnHitBurstParticles(position, color, 16, 8.5f, 1.15f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.45f, 2.4f);
        }

        // ============================================================
        // ELITE 1 (ĐẠI SƯ HUYNH — BÍCH THỦY THÁC) WIND & BAMBOO VFX
        // ============================================================

        public void SpawnWindLeavesBurst(Vector3 position, int count = 8, Color? overrideColor = null)
        {
            Color jade = overrideColor ?? new Color(0.31f, 0.89f, 0.93f);
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.WindLeavesBurst, posA = position, color = jade, intParam = count }, Mirror.Channels.Unreliable)
                : default;
            Color ivory = new Color(0.95f, 0.99f, 1f);
            Color bamboo = new Color(0.54f, 0.96f, 0.72f);

            for (int i = 0; i < count; i++)
            {
                GameObject leaf = new GameObject("WindBambooLeaf");
                leaf.transform.position = position + new Vector3(Random.Range(-0.55f, 0.55f), Random.Range(-0.4f, 0.45f), 0f);
                leaf.transform.localScale = new Vector3(Random.Range(0.28f, 0.44f), Random.Range(0.11f, 0.16f), 1f);
                leaf.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                SpriteRenderer sr = leaf.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetSlashCrescent(64);
                sr.color = (i % 3 == 0) ? ivory : ((i % 3 == 1) ? jade : bamboo);
                sr.sortingOrder = 22;

                Vector2 vel = new Vector2(Random.Range(-4.5f, 4.5f), Random.Range(1.2f, 4.2f));
                StartCoroutine(AnimateWindLeaf(leaf, sr, vel, Random.Range(0.45f, 0.80f)));
            }
        }

        private IEnumerator AnimateWindLeaf(GameObject leaf, SpriteRenderer sr, Vector2 vel, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            float spin = Random.Range(-320f, 320f);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (leaf != null)
                {
                    float flutter = Mathf.Sin(elapsed * 14f) * 1.6f;
                    leaf.transform.position += new Vector3((vel.x + flutter) * Time.deltaTime, vel.y * (1f - t * 0.7f) * Time.deltaTime, 0f);
                    leaf.transform.Rotate(0f, 0f, spin * Time.deltaTime);
                }
                if (sr != null)
                {
                    sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                }
                yield return null;
            }
            if (leaf != null) Destroy(leaf);
        }

        public void SpawnWindTornado(Vector3 basePosition, float height = 5.4f, float duration = 0.52f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.WindTornado, posA = basePosition, param1 = height, param2 = duration })
                : default;
            GameObject root = new GameObject("EmeraldWindTornado");
            root.transform.position = basePosition;

            int ringCount = 8;
            Transform[] rings = new Transform[ringCount];
            SpriteRenderer[] srs = new SpriteRenderer[ringCount];
            Color jade = new Color(0.22f, 0.96f, 0.94f, 0.95f);
            Color paleCyan = new Color(0.88f, 1.00f, 1.00f, 0.98f);

            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Sprite twirlSpr = ArtAssetLoader.LoadKenneyVfxSprite("twirl_02") ?? ProceduralSprites.GetRing(128, 0.22f);
            Sprite ringSpr = ArtAssetLoader.LoadKenneyVfxSprite("slash_02") ?? ProceduralSprites.GetRing(128, 0.22f);
            float tornadoRingNorm = twirlSpr != null && twirlSpr.bounds.size.x > 0.01f ? (1.28f / twirlSpr.bounds.size.x) : 1f;

            // Dark emerald backing column so the tornado pops crisply even against bright waterfall skies
            GameObject shadowCol = new GameObject("TornadoContrastBack");
            shadowCol.transform.SetParent(root.transform, false);
            shadowCol.transform.localPosition = new Vector3(0f, height * 0.48f, 0.02f);
            shadowCol.transform.localScale = new Vector3(2.35f, height * 0.98f, 1f);
            SpriteRenderer scsr = shadowCol.AddComponent<SpriteRenderer>();
            scsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            scsr.color = new Color(0.02f, 0.20f, 0.26f, 0.52f);
            scsr.sortingOrder = 18;

            for (int i = 0; i < ringCount; i++)
            {
                float ratio = i / (float)(ringCount - 1);
                GameObject rObj = new GameObject($"TornadoRing_{i}");
                rObj.transform.SetParent(root.transform, false);
                rObj.transform.localPosition = new Vector3(0f, ratio * height, 0f);
                float w = Mathf.Lerp(1.65f, 3.85f, ratio) * tornadoRingNorm;
                rObj.transform.localScale = new Vector3(w, (0.56f + ratio * 0.22f) * tornadoRingNorm, 1f);

                SpriteRenderer sr = rObj.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0) ? twirlSpr : ringSpr;
                sr.sharedMaterial = hdrAdd;
                Color rc = GraphicsPipelineBootstrap.ToHDRColor((i % 2 == 0) ? jade : paleCyan, 1.55f);
                rc.a = 0.95f;
                sr.color = rc;
                sr.sortingOrder = 21;

                rings[i] = rObj.transform;
                srs[i] = sr;
            }

            // Central rising blazing white-jade HDR wind shaft
            GameObject core = new GameObject("TornadoCore");
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            core.transform.localScale = new Vector3(2.15f, height * 1.10f, 1f);
            SpriteRenderer csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("light_02") ?? ProceduralSprites.GetGradientVertical(32, 128);
            csr.sharedMaterial = hdrAdd;
            csr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.75f, 1.00f, 1.00f, 0.80f), 1.55f);
            csr.sortingOrder = 20;

            SpawnKenneyAdditiveBurst(basePosition + Vector3.up * 0.45f, "twirl_02", jade, 1.8f, 4.6f, duration * 0.95f, 340f, 22, 1.60f, 0.95f);
            SpawnKenneyAdditiveBurst(basePosition + Vector3.up * 2.2f, "slash_02", paleCyan, 1.4f, 3.6f, duration * 0.72f, -260f, 23, 1.65f, 0.92f);
            ParticleVFXFactory.SpawnHitBurstParticles(basePosition + Vector3.up * 1.4f, jade, 26, 11.5f, 1.25f);
            SpawnWindLeavesBurst(basePosition + Vector3.up * 1.6f, 14, jade);
            StartCoroutine(AnimateWindTornado(root, rings, srs, csr, height, duration));
        }

        private IEnumerator AnimateWindTornado(GameObject root, Transform[] rings, SpriteRenderer[] srs, SpriteRenderer csr, float height, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float fade = 1f - Mathf.Pow(t, 1.5f);

                for (int i = 0; i < rings.Length; i++)
                {
                    if (rings[i] == null) continue;
                    float ratio = i / (float)(rings.Length - 1);
                    float wobbleX = Mathf.Sin(elapsed * 22f + i * 1.1f) * (0.14f + ratio * 0.22f);
                    rings[i].localPosition = new Vector3(wobbleX, ratio * height * Mathf.Lerp(0.35f, 1.12f, Mathf.Min(1f, t * 2.2f)), 0f);
                    float baseW = Mathf.Lerp(1.05f, 2.85f, ratio) * Mathf.Lerp(0.6f, 1.25f, t);
                    float norm = (srs[i] != null && srs[i].sprite != null && srs[i].sprite.bounds.size.x > 0.01f) ? (1.28f / srs[i].sprite.bounds.size.x) : 1f;
                    rings[i].localScale = new Vector3(baseW * norm, (0.34f + ratio * 0.14f) * norm, 1f);
                    if (srs[i] != null)
                    {
                        Color c = srs[i].color;
                        srs[i].color = new Color(c.r, c.g, c.b, 0.88f * fade);
                    }
                }
                if (csr != null)
                {
                    csr.color = new Color(0.66f, 0.97f, 1f, 0.36f * fade);
                }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        public void SpawnWindLandingRing(Vector3 position, float scale = 2.6f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.WindLandingRing, posA = position, param1 = scale })
                : default;
            Color jade = new Color(0.38f, 0.94f, 0.96f);
            SpawnShockwave(position + Vector3.down * 0.35f, jade, scale, 0.26f);
            SpawnShockwave(position + Vector3.down * 0.35f, Color.white, scale * 0.72f, 0.18f);
            SpawnWindLeavesBurst(position, 6, jade);
        }

        public void SpawnWindTempestFinisher(Vector3 groundPos, float scale = 3.8f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.WindTempestFinisher, posA = groundPos, param1 = scale })
                : default;
            Color jade = new Color(0.31f, 0.92f, 0.96f);
            Color ivory = new Color(0.95f, 0.99f, 1.00f);

            SpawnShockwave(groundPos, jade, scale * 1.18f, 0.34f);
            SpawnShockwave(groundPos, ivory, scale * 0.78f, 0.24f);
            SpawnImpactFlash(groundPos + Vector3.up * 0.45f, ivory, scale * 0.65f);
            SpawnKenneyAdditiveBurst(groundPos + Vector3.up * 0.4f, "twirl_02", jade, scale * 0.45f, scale * 1.45f, 0.38f, 290f, 23, 1.60f, 0.92f);
            SpawnKenneyAdditiveBurst(groundPos + Vector3.up * 0.5f, "slash_02", ivory, scale * 0.55f, scale * 1.25f, 0.28f, -210f, 24, 1.65f, 0.95f);
            ParticleVFXFactory.SpawnHitBurstParticles(groundPos + Vector3.up * 0.4f, jade, 22, 11.5f, 1.25f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.50f, 2.4f);
            SpawnWindLeavesBurst(groundPos + Vector3.up * 0.35f, 12, jade);

            // Crisp twin horizontal wind-gust ribbons along floor
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject gust = new GameObject("WindFinisherGust");
                gust.transform.position = groundPos + new Vector3(side * 1.1f, 0.25f, 0f);
                gust.transform.localScale = new Vector3(scale * 0.85f, 0.28f, 1f);
                var gsr = gust.AddComponent<SpriteRenderer>();
                gsr.sprite = ProceduralSprites.GetSlashCrescent(64);
                gsr.color = new Color(jade.r, jade.g, jade.b, 0.88f);
                gsr.sortingOrder = 22;
                StartCoroutine(AnimateWindLeaf(gust, gsr, new Vector2(side * 7.5f, 0.8f), 0.34f));
            }
        }

        public void SpawnWindFlightTelegraph(Transform target, float duration = 0.4f)
        {
            if (target == null) return;
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.WindFlightTelegraph, posA = target.position, param1 = duration })
                : default;
            GameObject ring = new GameObject("WindFlightTelegraph");
            ring.transform.position = target.position + Vector3.down * 0.55f;
            ring.transform.localScale = new Vector3(2.2f, 0.75f, 1f);

            SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
            sr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_02") ?? ProceduralSprites.GetRing(128, 0.16f);
            sr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            sr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.31f, 0.89f, 0.93f, 0.95f), 1.45f);
            sr.sortingOrder = 16;

            // Inner counter-rotating jade rune ring for instant visual readability
            GameObject inner = new GameObject("WindFlightTelegraphInner");
            inner.transform.SetParent(ring.transform, false);
            inner.transform.localScale = Vector3.one * 0.68f;
            SpriteRenderer isr = inner.AddComponent<SpriteRenderer>();
            isr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("twirl_01") ?? ProceduralSprites.GetRing(128, 0.14f);
            isr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            isr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.92f, 1f, 1f, 0.88f), 1.50f);
            isr.sortingOrder = 17;

            SpawnWindLeavesBurst(target.position + Vector3.down * 0.2f, 5, new Color(0.38f, 0.95f, 0.96f));
            StartCoroutine(AnimateWindFlightTelegraph(ring, sr, inner.transform, isr, target, duration));
        }

        private IEnumerator AnimateWindFlightTelegraph(GameObject ring, SpriteRenderer sr, Transform inner, SpriteRenderer isr, Transform target, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (ring != null && target != null)
                {
                    ring.transform.position = target.position + Vector3.down * 0.52f;
                    float sc = Mathf.Lerp(1.6f, 2.85f, t);
                    ring.transform.localScale = new Vector3(sc, sc * 0.34f, 1f);
                    ring.transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                    if (inner != null) inner.Rotate(0f, 0f, -640f * Time.deltaTime);
                }
                if (sr != null)
                {
                    sr.color = new Color(0.31f, 0.92f, 0.95f, Mathf.Lerp(0.95f, 0.2f, t));
                }
                if (isr != null)
                {
                    isr.color = new Color(0.92f, 1f, 1f, Mathf.Lerp(0.90f, 0.15f, t));
                }
                yield return null;
            }
            if (ring != null) Destroy(ring);
        }

        // ============================================================
        // ELITE 2 (THỦ LĨNH HUYẾT NGUYỆT) BLOODMOON & SMOKY SWIRL VFX
        // ============================================================

        public void SpawnBloodmoonSmokeSwirl(Vector3 position, float scale = 1.6f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.BloodmoonSmokeSwirl, posA = position, param1 = scale })
                : default;
            Color bloodRed = new Color(0.54f, 0.012f, 0.012f, 0.85f);
            Color darkCrimson = new Color(0.16f, 0.01f, 0.02f, 0.80f);
            Color crimsonEmber = new Color(0.95f, 0.16f, 0.22f, 0.92f);

            SpawnShockwave(position, new Color(0.75f, 0.05f, 0.08f), scale * 1.45f, 0.28f);
            SpawnShockwave(position, crimsonEmber, scale * 0.85f, 0.20f);
            SpawnKenneyAdditiveBurst(position, "twirl_03", crimsonEmber, scale * 0.55f, scale * 1.65f, 0.36f, -260f, 22, 1.55f, 0.90f);
            SpawnKenneyAdditiveBurst(position, "slash_04", new Color(1f, 0.32f, 0.38f), scale * 0.45f, scale * 1.35f, 0.26f, 220f, 23, 1.60f, 0.88f);

            Sprite kenneySmoke = ArtAssetLoader.LoadKenneyVfxSprite("smoke_04") ?? ProceduralSprites.GetSoftSmokePuff(64);
            for (int i = 0; i < 6; i++)
            {
                GameObject puff = new GameObject("BloodSmokeSwirlPuff");
                float ang = i * (Mathf.PI * 2f / 6f);
                puff.transform.position = position + new Vector3(Mathf.Cos(ang) * 0.38f * scale, Mathf.Sin(ang) * 0.38f * scale, 0f);
                puff.transform.localScale = Vector3.one * (0.52f * scale);

                SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
                sr.sprite = kenneySmoke;
                sr.color = (i % 2 == 0) ? bloodRed : darkCrimson;
                sr.sortingOrder = 21;

                StartCoroutine(AnimateBloodSmokePuff(puff, sr, position, ang, scale, 0.42f));
            }

            // Crisp crimson sparks accentuating smoky swirl without blocking sightlines
            SpawnHitSparks(position, crimsonEmber, Mathf.Clamp(Mathf.RoundToInt(scale * 4f), 6, 14));
        }

        private IEnumerator AnimateBloodSmokePuff(GameObject puff, SpriteRenderer sr, Vector3 center, float startAngle, float scale, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ang = startAngle + t * 4.5f;
                float radius = Mathf.Lerp(0.25f, 1.15f, t) * scale;
                if (puff != null)
                {
                    puff.transform.position = center + new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f);
                    puff.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.85f, t) * scale;
                }
                if (sr != null)
                {
                    sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                }
                yield return null;
            }
            if (puff != null) Destroy(puff);
        }

        public void SpawnBloodSiphonStream(Vector3 fromPos, Vector3 toPos)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.BloodSiphonStream, posA = fromPos, posB = toPos }, Mirror.Channels.Unreliable)
                : default;
            Color bloodGlow = new Color(0.82f, 0.06f, 0.10f, 0.95f);
            Sprite orbSpr = ArtAssetLoader.LoadKenneyVfxSprite("light_01") ?? ProceduralSprites.GetCircle(32);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            for (int i = 0; i < 5; i++)
            {
                GameObject orb = new GameObject("BloodSiphonOrb");
                orb.transform.position = fromPos + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f), 0f);
                orb.transform.localScale = Vector3.one * Random.Range(0.32f, 0.52f);

                SpriteRenderer sr = orb.AddComponent<SpriteRenderer>();
                sr.sprite = orbSpr;
                sr.sharedMaterial = hdrAdd;
                sr.color = GraphicsPipelineBootstrap.ToHDRColor(bloodGlow, 1.65f);
                sr.sortingOrder = 23;

                StartCoroutine(AnimateBloodSiphonOrb(orb, sr, orb.transform.position, toPos, 0.38f + i * 0.06f));
            }
        }

        private IEnumerator AnimateBloodSiphonOrb(GameObject orb, SpriteRenderer sr, Vector3 start, Vector3 end, float duration)
        {
            float elapsed = 0f;
            float arcH = Random.Range(-1.1f, 1.4f);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t * (3f - 2f * t);
                Vector3 pos = Vector3.Lerp(start, end, ease);
                pos.y += Mathf.Sin(t * Mathf.PI) * arcH;
                if (orb != null) orb.transform.position = pos;
                if (sr != null) sr.color = new Color(0.82f, 0.06f, 0.10f, 1f - t * 0.35f);
                yield return null;
            }
            if (orb != null) Destroy(orb);
        }

        // ============================================================
        // ELITE 3 (TỔNG QUẢN LÒ RÈN) MOLTEN FORGE & TEMPERED ARMOR VFX
        // ============================================================

        public void SpawnForgeLavaBurst(Vector3 position, float radius = 2.4f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ForgeLavaBurst, posA = position, param1 = radius })
                : default;
            Color moltenOrange = new Color(1f, 0.37f, 0.10f);  // #FF5E1A
            Color ancientGold = new Color(1.00f, 0.82f, 0.22f); // #FFD138
            Color crimsonCore = new Color(1.00f, 0.16f, 0.06f);

            SpawnShockwave(position, moltenOrange, radius * 1.65f, 0.38f);
            SpawnShockwave(position, ancientGold, radius * 1.08f, 0.28f);
            SpawnKenneyAdditiveBurst(position + Vector3.up * 0.55f, "fire_02", moltenOrange, radius * 0.72f, radius * 2.15f, 0.52f, 65f, 22, 1.75f, 0.98f);
            SpawnKenneyAdditiveBurst(position + Vector3.up * 0.75f, "flame_04", ancientGold, radius * 0.58f, radius * 1.75f, 0.44f, -95f, 23, 1.85f, 0.96f);
            SpawnKenneyAdditiveBurst(position + Vector3.up * 0.20f, "scorch_02", crimsonCore, radius * 0.75f, radius * 1.85f, 0.58f, 25f, 19, 1.45f, 0.90f);
            SpawnFireBurst(position + Vector3.up * 0.35f, moltenOrange, 16, radius * 0.62f);
            ParticleVFXFactory.SpawnHitBurstParticles(position + Vector3.up * 0.55f, moltenOrange, 26, 12.5f, 1.35f);
            SpawnHitSparks(position + Vector3.up * 0.35f, ancientGold, 18);
            SpawnImpactFlash(position + Vector3.up * 0.25f, ancientGold, radius * 1.18f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.65f, 2.4f);
        }

        /// <summary>
        /// High-visibility vertical magma eruption warning beam stretching from floor through all platforms.
        /// </summary>
        public void SpawnVerticalMagmaTelegraph(Vector3 basePos, float height = 8.5f, float width = 2.0f, float duration = 0.45f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg
                {
                    vfxKind = Network.RaidVfxKind.VerticalMagmaTelegraph,
                    posA = basePos,
                    posB = new Vector2(width, height),
                    param1 = duration
                })
                : default;
            if (!Application.isPlaying) return;
            Color moltenOrange = new Color(1.00f, 0.38f, 0.08f);
            Color warnGold = new Color(1.00f, 0.84f, 0.24f);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();

            GameObject root = new GameObject("VerticalMagmaTelegraph");
            root.transform.position = basePos;

            GameObject colObj = new GameObject("WarningColumn");
            colObj.transform.SetParent(root.transform, false);
            colObj.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            SpriteRenderer csr = colObj.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetSolidSquare(32);
            csr.color = new Color(moltenOrange.r, moltenOrange.g, moltenOrange.b, 0.24f);
            csr.sortingOrder = 16;
            ProceduralSprites.SetWorldSize(colObj.transform, csr.sprite, width, height);

            GameObject beamObj = new GameObject("WarningCenterBeam");
            beamObj.transform.SetParent(root.transform, false);
            beamObj.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            beamObj.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            SpriteRenderer bsr = beamObj.AddComponent<SpriteRenderer>();
            bsr.sprite = GetFeatheredBeamSprite();
            bsr.sharedMaterial = hdrAdd;
            bsr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(warnGold.r, warnGold.g, warnGold.b, 0.82f), 1.45f);
            bsr.sortingOrder = 17;
            ProceduralSprites.SetWorldSize(beamObj.transform, bsr.sprite, height, width * 0.35f);

            SpawnTelegraphCircle(basePos + Vector3.up * 0.12f, width * 0.72f, moltenOrange, duration);
            StartCoroutine(AnimateVerticalMagmaTelegraph(root, csr, bsr, moltenOrange, warnGold, duration));
        }

        private IEnumerator AnimateVerticalMagmaTelegraph(GameObject root, SpriteRenderer csr, SpriteRenderer bsr, Color colA, Color colB, float duration)
        {
            float elapsed = 0f;
            float safeDur = Mathf.Max(0.05f, duration);
            while (elapsed < safeDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDur);
                float pulse = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 10f);
                if (csr != null) csr.color = new Color(colA.r, colA.g, colA.b, Mathf.Lerp(0.14f, 0.38f, t) * pulse);
                if (bsr != null) bsr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(colB.r, colB.g, colB.b, Mathf.Lerp(0.45f, 0.98f, t)), 1.45f);
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        /// <summary>
        /// Towering vertical volcanic magma eruption pillar (cuts through all 5 platforms on VolcanicCanyon!).
        /// </summary>
        public void SpawnForgeMagmaGeyser(Vector3 basePos, float height = 8.5f, float width = 2.1f, float duration = 0.65f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg
                {
                    vfxKind = Network.RaidVfxKind.ForgeMagmaGeyser,
                    posA = basePos,
                    posB = new Vector2(width, height),
                    param1 = duration
                })
                : default;
            if (!Application.isPlaying) return;
            Color moltenOrange = new Color(1.00f, 0.34f, 0.06f);
            Color coreGold = new Color(1.00f, 0.92f, 0.48f);
            Color darkLava = new Color(0.45f, 0.06f, 0.02f);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();

            GameObject root = new GameObject("ForgeMagmaGeyser");
            root.transform.position = basePos;

            // Dark-crimson heat silhouette for bold readability against bright arenas
            GameObject outerBack = new GameObject("MagmaBackSilhouette");
            outerBack.transform.SetParent(root.transform, false);
            outerBack.transform.localPosition = new Vector3(0f, height * 0.5f, 0.01f);
            SpriteRenderer obsr = outerBack.AddComponent<SpriteRenderer>();
            obsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            obsr.color = new Color(darkLava.r, darkLava.g, darkLava.b, 0.72f);
            obsr.sortingOrder = 19;
            ProceduralSprites.SetWorldSize(outerBack.transform, obsr.sprite, width * 1.18f, height);

            // Blazing outer magma pillar
            GameObject plume = new GameObject("MagmaOuterPlume");
            plume.transform.SetParent(root.transform, false);
            plume.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            plume.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            SpriteRenderer psr = plume.AddComponent<SpriteRenderer>();
            psr.sprite = GetFeatheredBeamSprite();
            psr.sharedMaterial = hdrAdd;
            psr.color = GraphicsPipelineBootstrap.ToHDRColor(moltenOrange, 1.70f);
            psr.sortingOrder = 21;
            ProceduralSprites.SetWorldSize(plume.transform, psr.sprite, height * 1.04f, width * 1.15f);

            // White-gold superheated center jet
            GameObject core = new GameObject("MagmaHotCore");
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = new Vector3(0f, height * 0.5f, -0.01f);
            core.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            SpriteRenderer csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = GetFeatheredBeamSprite();
            csr.sharedMaterial = hdrAdd;
            csr.color = GraphicsPipelineBootstrap.ToHDRColor(coreGold, 1.90f);
            csr.sortingOrder = 22;
            ProceduralSprites.SetWorldSize(core.transform, csr.sprite, height, width * 0.48f);

            // Rising Kenney HDR flame bursts stacked along the entire column height!
            for (int seg = 0; seg < 4; seg++)
            {
                Vector3 segPos = basePos + new Vector3(Random.Range(-0.22f, 0.22f), 0.7f + seg * (height * 0.23f), 0f);
                SpawnKenneyAdditiveBurst(segPos, seg % 2 == 0 ? "fire_02" : "flame_04",
                    seg % 2 == 0 ? moltenOrange : coreGold, width * 0.65f, width * 1.45f, duration * 0.85f,
                    (seg % 2 == 0 ? 90f : -90f), 23, 1.75f, 0.95f);
            }

            SpawnShockwave(basePos + Vector3.up * 0.2f, moltenOrange, width * 1.55f, 0.34f);
            SpawnFireBurst(basePos + Vector3.up * 0.5f, moltenOrange, 10, width * 0.55f);
            ParticleVFXFactory.SpawnHitBurstParticles(basePos + Vector3.up * (height * 0.45f), coreGold, 16, 10.5f, 1.2f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.55f, 2.6f);

            StartCoroutine(AnimateForgeMagmaGeyser(root, obsr, psr, csr, duration));
        }

        private IEnumerator AnimateForgeMagmaGeyser(GameObject root, SpriteRenderer obsr, SpriteRenderer psr, SpriteRenderer csr, float duration)
        {
            float elapsed = 0f;
            float safeDur = Mathf.Max(0.08f, duration);
            Vector3 initScale = root.transform.localScale;
            while (elapsed < safeDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDur);
                float riseY = Mathf.Clamp01(t * 5.5f);
                float widthFactor = t < 0.22f ? Mathf.Lerp(0.45f, 1.22f, t / 0.22f) : Mathf.Lerp(1.22f, 0.15f, (t - 0.22f) / 0.78f);
                float fade = t < 0.55f ? 1f : Mathf.Clamp01(1f - (t - 0.55f) / 0.45f);
                if (root != null)
                {
                    root.transform.localScale = new Vector3(initScale.x * widthFactor, initScale.y * riseY, 1f);
                }
                if (obsr != null) { Color c = obsr.color; obsr.color = new Color(c.r, c.g, c.b, 0.72f * fade); }
                if (psr != null) { Color c = psr.color; psr.color = new Color(c.r, c.g, c.b, fade); }
                if (csr != null) { Color c = csr.color; csr.color = new Color(c.r, c.g, c.b, fade); }
                yield return null;
            }
            if (root != null) Destroy(root);
        }

        public void SpawnArmorDeflectSparks(Vector3 position)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ArmorDeflectSparks, posA = position }, Mirror.Channels.Unreliable)
                : default;
            Color steelGray = new Color(0.76f, 0.80f, 0.86f);
            Color sparkOrange = new Color(1.00f, 0.62f, 0.24f);

            SpawnShockwave(position, steelGray, 1.55f, 0.16f);
            SpawnImpactFlash(position, Color.white, 0.95f);
            SpawnHitSparks(position, sparkOrange, 12);
            SpawnHitSparks(position, steelGray, 7);
        }

        public void SpawnForgeSteamPuff(Vector3 position)
        {
            GameObject puff = new GameObject("ForgeOverheatSteam");
            puff.transform.position = position + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.2f, 0.65f), 0f);
            puff.transform.localScale = Vector3.one * Random.Range(0.32f, 0.50f);

            SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
            sr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("smoke_07") ?? ProceduralSprites.GetSoftSmokePuff(64);
            sr.color = new Color(0.88f, 0.85f, 0.82f, 0.48f);
            sr.sortingOrder = 18;

            StartCoroutine(AnimateRisingMote(puff, sr, 2.2f, 0.45f));
        }

        // ============================================================
        // ELITE 4 (THỐNG LĨNH CẬN VỆ CYBER) DIGITAL NEON & LASER VFX
        // ============================================================

        public void SpawnDigitalShards(Vector3 position, Color color, int count = 10)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.DigitalShards, posA = position, color = color, intParam = count }, Mirror.Channels.Unreliable)
                : default;
            Color elecWhite = new Color(0.90f, 0.98f, 1.00f);
            for (int i = 0; i < count; i++)
            {
                GameObject shard = new GameObject("CyberDigitalShard");
                shard.transform.position = position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.35f, 0.35f), 0f);
                shard.transform.localScale = new Vector3(Random.Range(0.14f, 0.28f), Random.Range(0.08f, 0.16f), 1f);
                shard.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0, 8) * 45f);

                SpriteRenderer sr = shard.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 2 == 0) ? ProceduralSprites.GetDiamondStar(32) : ProceduralSprites.GetSolidSquare(16);
                sr.color = (i % 3 == 0) ? elecWhite : color;
                sr.sortingOrder = 24;

                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(3.5f, 8.2f);
                StartCoroutine(AnimateDigitalShard(shard, sr, vel, Random.Range(0.22f, 0.42f)));
            }
        }

        private IEnumerator AnimateDigitalShard(GameObject obj, SpriteRenderer sr, Vector2 vel, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (obj != null)
                {
                    obj.transform.position += (Vector3)(vel * (1f - t * 0.65f) * Time.deltaTime);
                    obj.transform.Rotate(0f, 0f, 420f * Time.deltaTime);
                }
                if (sr != null)
                {
                    sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t));
                }
                yield return null;
            }
            if (obj != null) Destroy(obj);
        }

        public void SpawnCyberScanBeam(Vector3 fromPos, Vector3 toPos, float duration = 0.35f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.CyberScanBeam, posA = fromPos, posB = toPos, param1 = duration })
                : default;
            GameObject beam = new GameObject("CyberVisorScanBeam");
            Vector3 mid = (fromPos + toPos) * 0.5f;
            Vector3 diff = toPos - fromPos;
            float dist = Mathf.Max(0.4f, diff.magnitude);
            float ang = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            beam.transform.position = mid;
            beam.transform.rotation = Quaternion.Euler(0f, 0f, ang);

            SpriteRenderer sr = beam.AddComponent<SpriteRenderer>();
            sr.sprite = GetFeatheredBeamSprite();
            sr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            sr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.15f, 0.94f, 1.00f, 0.96f), 1.75f);
            sr.sortingOrder = 23;
            ProceduralSprites.SetWorldSize(beam.transform, sr.sprite, dist, 0.48f);
            SpawnKenneyAdditiveBurst(toPos, "spark_05", new Color(0.05f, 0.94f, 1.00f), 0.55f, 1.75f, duration * 0.85f, 220f, 24, 1.65f, 0.90f);

            StartCoroutine(AnimateFadeBeam(beam, sr, duration));
        }

        private IEnumerator AnimateFadeBeam(GameObject beam, SpriteRenderer sr, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            Vector3 baseScale = beam.transform.localScale;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float flicker = 0.65f + 0.35f * Mathf.Sin(elapsed * 45f);
                if (beam != null)
                {
                    beam.transform.localScale = new Vector3(baseScale.x, baseScale.y * Mathf.Lerp(1.3f, 0.2f, t), 1f);
                }
                if (sr != null)
                {
                    sr.color = new Color(init.r, init.g, init.b, init.a * (1f - t) * flicker);
                }
                yield return null;
            }
            if (beam != null) Destroy(beam);
        }

        public void SpawnCyberTitanMorphBurst(Vector3 position, float telegraphDuration = 0.55f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.CyberTitanMorphBurst, posA = position, param1 = telegraphDuration }, Mirror.Channels.Reliable)
                : default;
            Color plasmaPurple = new Color(0.48f, 0.40f, 0.96f);
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);

            SpawnBossAuraPulse(position, plasmaPurple, 3.8f, telegraphDuration);
            SpawnKenneyAdditiveBurst(position, "magic_05", neonCyan, 1.2f, 4.4f, telegraphDuration, 160f, 23, 1.65f, 0.92f);
            SpawnKenneyAdditiveBurst(position, "spark_05", plasmaPurple, 1.0f, 3.6f, telegraphDuration * 0.85f, -210f, 24, 1.65f, 0.90f);
            SpawnEnergyConvergence(position, neonCyan, 12);
            SpawnSkillChargingSigil(position + Vector3.down * 0.45f, plasmaPurple, telegraphDuration);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.65f, 2.0f);
        }

        public void SpawnCyberLaserGridBlast(Vector3 center, float radius = 2.0f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.CyberLaserGridBlast, posA = center, param1 = radius })
                : default;
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Color plasmaPurple = new Color(0.42f, 0.36f, 0.91f);

            SpawnShockwave(center, neonCyan, radius * 1.50f, 0.28f);
            SpawnShockwave(center, plasmaPurple, radius * 1.08f, 0.22f);
            SpawnImpactFlash(center, neonCyan, radius * 1.12f);
            SpawnKenneyAdditiveBurst(center, "spark_05", neonCyan, radius * 0.45f, radius * 1.85f, 0.32f, 180f, 25, 1.70f, 0.95f);
            SpawnKenneyAdditiveBurst(center, "flare_01", Color.white, radius * 0.35f, radius * 1.30f, 0.24f, -120f, 26, 1.75f, 0.95f);
            ParticleVFXFactory.SpawnHitBurstParticles(center, neonCyan, 20, 11f, 1.15f);
            SpawnDigitalShards(center, neonCyan, 16);

            // Intersecting X and + Feathered HDR neon laser beams (no flat rectangle edges!)
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Sprite beamSpr = GetFeatheredBeamSprite();
            float[] angles = { 0f, 45f, 90f, 135f };
            for (int i = 0; i < angles.Length; i++)
            {
                GameObject line = new GameObject($"CyberLaserLine_{i}");
                line.transform.position = center;
                line.transform.rotation = Quaternion.Euler(0f, 0f, angles[i]);
                SpriteRenderer sr = line.AddComponent<SpriteRenderer>();
                sr.sprite = beamSpr;
                sr.sharedMaterial = hdrAdd;
                sr.color = GraphicsPipelineBootstrap.ToHDRColor((i % 2 == 0) ? neonCyan : new Color(0.90f, 0.98f, 1f, 0.95f), 1.75f);
                sr.sortingOrder = 24;
                ProceduralSprites.SetWorldSize(line.transform, sr.sprite, radius * 2.35f, 0.36f);
                StartCoroutine(AnimateFadeBeam(line, sr, 0.26f));
            }
        }

        // ============================================================
        // ELITE 5 (HỘ VỆ TINH TÚ) COSMIC WORMHOLE, GRAVITY & SHATTER VFX
        // ============================================================

        public void SpawnCosmicStarBurst(Vector3 position, Color color, int count = 10, float radius = 2.0f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.CosmicStarBurst, posA = position, color = color, intParam = count, param1 = radius }, Mirror.Channels.Unreliable)
                : default;
            Color starWhite = new Color(0.86f, 0.94f, 1.00f);
            Color eventGold = new Color(0.96f, 0.72f, 0.25f);

            SpawnShockwave(position, color, radius * 1.3f, 0.28f);
            SpawnImpactFlash(position, starWhite, radius * 0.85f);
            SpawnKenneyAdditiveBurst(position, "star_08", eventGold, radius * 0.35f, radius * 1.45f, 0.36f, 140f, 24, 1.65f, 0.94f);
            SpawnKenneyAdditiveBurst(position, "magic_03", color, radius * 0.45f, radius * 1.55f, 0.40f, -90f, 23, 1.50f, 0.85f);
            ParticleVFXFactory.SpawnHitBurstParticles(position, color, Mathf.Clamp(count + 6, 12, 24), 9.5f, 1.1f);

            Sprite starSpr = ArtAssetLoader.LoadKenneyVfxSprite("star_07") ?? ProceduralSprites.GetDiamondStar(64);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            for (int i = 0; i < count; i++)
            {
                GameObject star = new GameObject("CosmicStarSpark");
                star.transform.position = position;
                star.transform.localScale = Vector3.one * Random.Range(0.24f, 0.44f);

                SpriteRenderer sr = star.AddComponent<SpriteRenderer>();
                sr.sprite = starSpr;
                sr.sharedMaterial = hdrAdd;
                sr.color = GraphicsPipelineBootstrap.ToHDRColor((i % 3 == 0) ? eventGold : ((i % 3 == 1) ? starWhite : color), 1.55f);
                sr.sortingOrder = 24;

                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(2.8f, 7.5f);
                StartCoroutine(AnimateDigitalShard(star, sr, vel, Random.Range(0.30f, 0.55f)));
            }
        }

        public void SpawnSpaceCrackPulse(Vector3 center, float crackPercent)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.SpaceCrackPulse, posA = center, param1 = crackPercent })
                : default;
            float ratio = Mathf.Clamp01(crackPercent / 100f);
            float scale = Mathf.Lerp(2.0f, 8.2f, ratio);
            Color crackCol = Color.Lerp(new Color(0.60f, 0.85f, 1.00f), new Color(1.00f, 0.24f, 0.50f), ratio);

            SpawnShockwave(center, crackCol, scale, 0.42f);
            SpawnKenneyAdditiveBurst(center, "magic_03", crackCol, scale * 0.35f, scale * 1.15f, 0.48f, 95f, 6, 1.50f, 0.78f);
            SpawnKenneyAdditiveBurst(center, "spark_06", Color.white, scale * 0.28f, scale * 1.05f, 0.38f, -150f, 7, 1.60f, 0.80f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.55f, 2.0f);
            int rays = crackPercent >= 60f ? 8 : 6;
            Sprite crackBeam = GetFeatheredBeamSprite();
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            for (int i = 0; i < rays; i++)
            {
                GameObject ray = new GameObject($"SpaceCrackRay_{i}");
                ray.transform.position = center;
                ray.transform.rotation = Quaternion.Euler(0f, 0f, i * (180f / rays) + Random.Range(-10f, 10f));
                SpriteRenderer sr = ray.AddComponent<SpriteRenderer>();
                sr.sprite = crackBeam;
                sr.sharedMaterial = hdrAdd;
                sr.color = GraphicsPipelineBootstrap.ToHDRColor(crackCol, 1.55f);
                ProceduralSprites.SetWorldSize(ray.transform, sr.sprite, scale * 1.55f, Mathf.Lerp(0.28f, 0.48f, ratio));
                // Keep sortingOrder behind fighters and pillars so player sightlines remain crystal clear
                sr.sortingOrder = 5;
                StartCoroutine(AnimateFadeBeam(ray, sr, 0.48f));
            }
        }

        // ============================================================
        // FINAL BOSS (VỊ VUA HẮC HÓA — 2 PHASE) IMPERIAL & CHAOS VOID VFX
        // ============================================================

        public void SpawnRoyalDecreePulse(Vector3 position, Color color, float maxScale = 4.5f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.RoyalDecreePulse, posA = position, color = color, param1 = maxScale })
                : default;
            SpawnShockwave(position, color, maxScale, 0.42f);
            SpawnSkillChargingSigil(position + Vector3.down * 0.4f, color, 0.65f);
            SpawnImpactFlash(position, Color.white, maxScale * 0.45f);
            SpawnKenneyAdditiveBurst(position, "magic_01", color, maxScale * 0.38f, maxScale * 1.35f, 0.52f, 110f, 22, 1.65f, 0.94f);
            SpawnKenneyAdditiveBurst(position, "star_07", Color.Lerp(color, Color.white, 0.5f), maxScale * 0.25f, maxScale * 0.95f, 0.38f, -140f, 23, 1.75f, 0.92f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.60f, 2.0f);
        }

        public void SpawnChaosVoidExplosion(Vector3 position, float maxScale = 11.0f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ChaosVoidExplosion, posA = position, param1 = maxScale })
                : default;
            Color voidPurple = new Color(0.58f, 0.14f, 0.96f);
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);

            SpawnShockwave(position, voidCrimson, maxScale, 0.58f);
            SpawnShockwave(position, voidPurple, maxScale * 0.72f, 0.46f);
            SpawnKenneyAdditiveBurst(position, "twirl_03", voidCrimson, maxScale * 0.28f, maxScale * 1.25f, 0.62f, -240f, 23, 1.75f, 0.96f);
            SpawnKenneyAdditiveBurst(position, "magic_04", voidPurple, maxScale * 0.35f, maxScale * 1.35f, 0.68f, 130f, 22, 1.65f, 0.92f);
            SpawnKenneyAdditiveBurst(position, "flame_05", voidCrimson, maxScale * 0.32f, maxScale * 1.15f, 0.52f, 95f, 24, 1.75f, 0.90f);
            SpawnKenneyAdditiveBurst(position, "flare_01", Color.white, maxScale * 0.22f, maxScale * 0.95f, 0.38f, -110f, 25, 1.85f, 0.98f);
            ParticleVFXFactory.SpawnHitBurstParticles(position, voidCrimson, 32, 14.5f, 1.45f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(1.15f, 1.6f);
            SpawnEnergyPillar(position, voidCrimson, maxScale * 0.75f, 0.55f);
            SpawnLightningStrike(position + new Vector3(-3.8f, 0f, 0f), neonCyan, 0.28f);
            SpawnLightningStrike(position + new Vector3(3.8f, 0f, 0f), voidPurple, 0.28f);
            SpawnCosmicStarBurst(position, voidCrimson, 16, maxScale * 0.4f);
            SpawnDigitalShards(position, neonCyan, 12);
        }

        public void SpawnVoidEclipseHalo(Vector3 position, float duration = 0.75f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.VoidEclipseHalo, posA = position, param1 = duration })
                : default;
            GameObject go = new GameObject("VoidEclipseHalo");
            go.transform.position = position;

            GameObject disc = new GameObject("EclipseCore");
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = Vector3.one * 3.8f;
            var dsr = disc.AddComponent<SpriteRenderer>();
            dsr.sprite = ProceduralSprites.GetCircle(128);
            dsr.color = new Color(0.02f, 0.01f, 0.05f, 0.90f);
            dsr.sortingOrder = 6;

            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            GameObject corona = new GameObject("EclipseCorona");
            corona.transform.SetParent(go.transform, false);
            corona.transform.localScale = Vector3.one * 5.8f;
            var csr = corona.AddComponent<SpriteRenderer>();
            csr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_04") ?? ProceduralSprites.GetRing(128, 0.14f);
            csr.sharedMaterial = hdrAdd;
            csr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.95f, 0.14f, 0.45f, 0.96f), 1.65f);
            csr.sortingOrder = 7;

            SpawnKenneyAdditiveBurst(position, "twirl_03", new Color(0.62f, 0.16f, 0.98f), 2.4f, 6.2f, duration, -210f, 6, 1.55f, 0.88f);
            SpawnKenneyAdditiveBurst(position, "flare_01", new Color(1.00f, 0.32f, 0.62f), 1.8f, 4.8f, duration * 0.75f, 95f, 8, 1.65f, 0.85f);

            StartCoroutine(AnimateVoidEclipseHalo(go, dsr, csr, corona.transform, duration));
        }

        private IEnumerator AnimateVoidEclipseHalo(GameObject go, SpriteRenderer dsr, SpriteRenderer csr, Transform ringT, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float fade = t < 0.75f ? 1f : (1f - (t - 0.75f) / 0.25f);
                if (ringT != null) ringT.Rotate(0f, 0f, 180f * Time.deltaTime);
                if (dsr != null) dsr.color = new Color(0.02f, 0.01f, 0.05f, 0.90f * fade);
                if (csr != null) csr.color = new Color(0.95f, 0.14f, 0.45f, 0.95f * fade);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ============================================================
        // FINAL BOSS UPGRADED VFX: TEMPORARY RUBBLE, FLOOR CRATERS & NEW SKILLS
        // ============================================================

        public void SpawnBattleDebrisBurst(Vector3 origin, bool isVoidPhase, int count = 10, float spreadForce = 7.5f)
        {
            SpawnBattleDebrisBurst(origin, isVoidPhase ? BattleDebrisTheme.ChaosVoid : BattleDebrisTheme.ImperialGold, count, spreadForce);
        }

        public void SpawnBattleDebrisBurst(Vector3 origin, BattleDebrisTheme theme, int count = 10, float spreadForce = 7.5f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.BattleDebrisBurst, posA = origin, intParam = (int)theme, param1 = count, param2 = spreadForce })
                : default;
            float floorTopY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : -3.80f;
            for (int i = 0; i < count; i++)
            {
                TempBattleDebris.Spawn(origin, floorTopY, theme, spreadForce);
            }
        }

        public void SpawnFloorCrater(Vector3 position, bool isVoidPhase, float width = 3.2f, float duration = 5.2f)
        {
            SpawnFloorCrater(position, isVoidPhase ? BattleDebrisTheme.ChaosVoid : BattleDebrisTheme.ImperialGold, width, duration);
        }

        public void SpawnFloorCrater(Vector3 position, BattleDebrisTheme theme, float width = 3.2f, float duration = 5.2f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.FloorCrater, posA = position, intParam = (int)theme, param1 = width, param2 = duration })
                : default;
            float floorTopY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : -3.80f;
            Vector3 floorPos = new Vector3(position.x, floorTopY + 0.04f, 0f);
            TempFloorCrater.Spawn(floorPos, theme, width, duration);
        }

        public void SpawnGoldDustTrail(Vector3 position, int count = 6)
        {
            Color royalGold = new Color(1.00f, 0.84f, 0.28f);
            Color warmWhite = new Color(1.00f, 0.96f, 0.80f);
            for (int i = 0; i < count; i++)
            {
                GameObject mote = new GameObject("RoyalGoldDust");
                mote.transform.position = position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.45f, 0.55f), 0f);
                mote.transform.localScale = Vector3.one * Random.Range(0.10f, 0.20f);
                var sr = mote.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetDiamondStar(32);
                sr.color = (i % 2 == 0) ? royalGold : warmWhite;
                sr.sortingOrder = 22;
                StartCoroutine(AnimateRisingMote(mote, sr, Random.Range(-1.2f, -0.4f), Random.Range(0.40f, 0.72f)));
            }
        }

        public void SpawnTriRealmWeaponSlash(Vector3 position, int facingDir, float angleZ, float scale = 2.9f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.TriRealmWeaponSlash, posA = position, intParam = facingDir, param1 = angleZ, param2 = scale })
                : default;
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color voidPurple = new Color(0.58f, 0.14f, 0.96f);
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);

            // Layer 1: Blood-crimson scythe arc + compact HDR Kenney slash_04 crescent
            SpawnSlashArc(position, facingDir, angleZ, voidCrimson, scale, 0.22f, -110f);
            SpawnKenneyAdditiveBurst(position, "slash_04", voidCrimson, scale * 0.42f, scale * 0.92f, 0.24f, facingDir * -220f, 24, 1.50f, 0.85f);
            // Layer 2: Electric Cyber cyan/purple shards
            SpawnDigitalShards(position, (Random.value > 0.5f) ? neonCyan : voidPurple, 6);
            // Layer 3: Cosmic void star burst
            SpawnCosmicStarBurst(position, voidPurple, 5, scale * 0.52f);
        }

        public void SpawnImperialJudgmentBeam(Vector3 origin, int facingDir, float length = 14.5f, float duration = 0.42f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ImperialJudgmentBeam, posA = origin, intParam = facingDir, param1 = length, param2 = duration })
                : default;
            Color royalGold = new Color(1.00f, 0.84f, 0.24f);
            Color imperialCrimson = new Color(0.95f, 0.22f, 0.18f);

            Vector3 center = origin + new Vector3(facingDir * (length * 0.5f), 0f, 0f);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Sprite beamSpr = GetFeatheredBeamSprite();

            GameObject outerBeam = new GameObject("ImperialJudgmentBeamOuter");
            outerBeam.transform.position = center;
            var osr = outerBeam.AddComponent<SpriteRenderer>();
            osr.sprite = beamSpr;
            osr.sharedMaterial = hdrAdd;
            osr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(imperialCrimson.r, imperialCrimson.g, imperialCrimson.b, 0.78f), 1.65f);
            osr.sortingOrder = 21;
            ProceduralSprites.SetWorldSize(outerBeam.transform, osr.sprite, length, 3.10f);
            StartCoroutine(AnimateFadeBeam(outerBeam, osr, duration));

            GameObject midBeam = new GameObject("ImperialJudgmentBeamGold");
            midBeam.transform.position = center;
            var msr = midBeam.AddComponent<SpriteRenderer>();
            msr.sprite = beamSpr;
            msr.sharedMaterial = hdrAdd;
            msr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(royalGold.r, royalGold.g, royalGold.b, 0.98f), 1.80f);
            msr.sortingOrder = 22;
            ProceduralSprites.SetWorldSize(midBeam.transform, msr.sprite, length, 1.85f);
            StartCoroutine(AnimateFadeBeam(midBeam, msr, duration * 0.92f));

            GameObject coreBeam = new GameObject("ImperialJudgmentBeamCore");
            coreBeam.transform.position = center;
            var csr = coreBeam.AddComponent<SpriteRenderer>();
            csr.sprite = beamSpr;
            csr.sharedMaterial = hdrAdd;
            csr.color = GraphicsPipelineBootstrap.ToHDRColor(Color.white, 1.95f);
            csr.sortingOrder = 23;
            ProceduralSprites.SetWorldSize(coreBeam.transform, csr.sprite, length, 0.72f);
            StartCoroutine(AnimateFadeBeam(coreBeam, csr, duration * 0.78f));

            SpawnKenneyAdditiveBurst(origin, "magic_01", royalGold, 1.6f, 4.6f, duration, 180f, 24, 1.70f, 0.95f);
            SpawnKenneyAdditiveBurst(origin, "flare_01", Color.white, 1.4f, 4.0f, duration * 0.8f, -120f, 25, 1.85f, 0.98f);
            ParticleVFXFactory.SpawnHitBurstParticles(origin + new Vector3(facingDir * 3.5f, 0f, 0f), royalGold, 22, 12.5f, 1.25f);
            if (GraphicsPipelineBootstrap.Instance != null) GraphicsPipelineBootstrap.Instance.PulseBloom(0.85f, 1.9f);
            SpawnShockwave(origin, royalGold, 3.6f, 0.30f);
            SpawnGoldDustTrail(center, 10);
        }

        public void SpawnChaosRiftSlashLine(Vector3 a, Vector3 b, float duration = 0.45f)
        {
            using var _raidVfx = Network.BossRaidNetworkBridge.CanHostBroadcast
                ? Network.BossRaidNetworkBridge.BroadcastVfxScoped(new Network.RaidVfxEventMsg { vfxKind = Network.RaidVfxKind.ChaosRiftSlashLine, posA = a, posB = b, param1 = duration })
                : default;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 diff = b - a;
            float dist = Mathf.Max(0.6f, diff.magnitude);
            float ang = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Sprite beamSpr = GetFeatheredBeamSprite();
            GameObject outer = new GameObject("ChaosRiftOuter");
            outer.transform.position = mid;
            outer.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            var osr = outer.AddComponent<SpriteRenderer>();
            osr.sprite = beamSpr;
            osr.sharedMaterial = hdrAdd;
            osr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.82f, 0.14f, 1.00f, 0.96f), 1.75f);
            osr.sortingOrder = 22;
            ProceduralSprites.SetWorldSize(outer.transform, osr.sprite, dist, 1.05f);
            StartCoroutine(AnimateFadeBeam(outer, osr, duration));

            GameObject core = new GameObject("ChaosRiftCore");
            core.transform.position = mid;
            core.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = beamSpr;
            csr.sharedMaterial = hdrAdd;
            csr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.92f, 0.98f, 1.00f), 1.95f);
            csr.sortingOrder = 23;
            ProceduralSprites.SetWorldSize(core.transform, csr.sprite, dist, 0.36f);
            StartCoroutine(AnimateFadeBeam(core, csr, duration));

            SpawnKenneyAdditiveBurst(mid, "spark_05", new Color(0.95f, 0.14f, 0.48f), 0.75f, 2.4f, duration * 0.85f, 240f, 24, 1.70f, 0.92f);
            ParticleVFXFactory.SpawnHitBurstParticles(mid, new Color(0.85f, 0.16f, 0.96f), 14, 10f, 1.05f);
        }

        public static void ClearAllBattleDebris()
        {
            TempBattleDebris.ClearAll();
            TempFloorCrater.ClearAll();
        }
    }

    public enum BattleDebrisTheme
    {
        ImperialGold = 0,
        ChaosVoid = 1,
        VolcanicBasalt = 2,
        CyberAlloy = 3,
        AstralStone = 4
    }

    /// <summary>
    /// Purely visual bouncing battle rubble piece supporting Elite & Final Boss themes.
    /// Rests on the arena floor for 3.6s - 5.5s then fades cleanly.
    /// Zero physics colliders — never obstructs fighter movement!
    /// </summary>
    public class TempBattleDebris : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<TempBattleDebris> _active =
            new System.Collections.Generic.List<TempBattleDebris>();
        private const int MAX_DEBRIS = 45;

        private Vector2 _vel;
        private float _groundY;
        private float _rotSpeed;
        private float _lifetime;
        private float _elapsed = 0f;
        private int _bounces = 0;
        private bool _settled = false;
        private SpriteRenderer _sr;
        private Color _baseColor;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void Spawn(Vector3 origin, float groundY, bool isVoidPhase, float spreadForce)
        {
            Spawn(origin, groundY, isVoidPhase ? BattleDebrisTheme.ChaosVoid : BattleDebrisTheme.ImperialGold, spreadForce);
        }

        public static void Spawn(Vector3 origin, float groundY, BattleDebrisTheme theme, float spreadForce)
        {
            _active.RemoveAll(d => d == null);
            if (_active.Count >= MAX_DEBRIS && _active[0] != null)
            {
                Destroy(_active[0].gameObject);
                _active.RemoveAt(0);
            }

            GameObject go = new GameObject("TempBattleDebris");
            go.transform.position = origin + new Vector3(Random.Range(-0.85f, 0.85f), Random.Range(0.05f, 0.65f), 0f);
            float sx = Random.Range(0.22f, 0.56f);
            float sy = Random.Range(0.16f, 0.40f);
            go.transform.localScale = new Vector3(sx, sy, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = (Random.value < 0.65f) ? ProceduralSprites.GetRoundedRect(32, 24, 5) : ProceduralSprites.GetDiamondStar(32);

            float r = Random.value;
            Color col;
            switch (theme)
            {
                case BattleDebrisTheme.ChaosVoid:
                    col = r < 0.45f ? new Color(0.22f, 0.12f, 0.30f)
                        : (r < 0.78f ? new Color(0.75f, 0.12f, 0.38f) : new Color(0.12f, 0.72f, 0.92f));
                    break;
                case BattleDebrisTheme.VolcanicBasalt:
                    col = r < 0.50f ? new Color(0.20f, 0.17f, 0.16f)
                        : (r < 0.82f ? new Color(0.95f, 0.38f, 0.12f) : new Color(1.00f, 0.76f, 0.20f));
                    break;
                case BattleDebrisTheme.CyberAlloy:
                    col = r < 0.45f ? new Color(0.18f, 0.24f, 0.34f)
                        : (r < 0.80f ? new Color(0.00f, 0.88f, 1.00f) : new Color(0.48f, 0.40f, 0.96f));
                    break;
                case BattleDebrisTheme.AstralStone:
                    col = r < 0.45f ? new Color(0.22f, 0.26f, 0.42f)
                        : (r < 0.78f ? new Color(0.96f, 0.74f, 0.26f) : new Color(0.62f, 0.88f, 1.00f));
                    break;
                default: // ImperialGold
                    col = r < 0.45f ? new Color(0.95f, 0.84f, 0.52f)
                        : (r < 0.80f ? new Color(0.84f, 0.78f, 0.68f) : new Color(1.00f, 0.78f, 0.18f));
                    break;
            }
            sr.color = col;
            sr.sortingOrder = 5;

            TempBattleDebris d = go.AddComponent<TempBattleDebris>();
            d._vel = new Vector2(Random.Range(-spreadForce, spreadForce), Random.Range(4.2f, spreadForce * 1.15f));
            d._groundY = groundY + Random.Range(0.08f, 0.24f);
            d._rotSpeed = Random.Range(-420f, 420f);
            d._lifetime = Random.Range(3.6f, 5.5f);
            d._sr = sr;
            d._baseColor = col;
            _active.Add(d);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (!_settled)
            {
                _vel.y -= 26.0f * dt;
                Vector3 p = transform.position + (Vector3)(_vel * dt);
                transform.Rotate(0f, 0f, _rotSpeed * dt);

                if (p.y <= _groundY)
                {
                    p.y = _groundY;
                    _bounces++;
                    if (_bounces >= 2 || Mathf.Abs(_vel.y) < 2.2f)
                    {
                        _settled = true;
                        _vel = Vector2.zero;
                        _rotSpeed = 0f;
                    }
                    else
                    {
                        _vel.y = Mathf.Abs(_vel.y) * 0.38f;
                        _vel.x *= 0.55f;
                        _rotSpeed *= 0.45f;
                    }
                }
                transform.position = p;
            }

            // Smooth fade out during final 1.2s
            float timeLeft = _lifetime - _elapsed;
            if (timeLeft < 1.2f && _sr != null)
            {
                float a = Mathf.Clamp01(timeLeft / 1.2f);
                _sr.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, a);
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    /// <summary>
    /// Temporary cracked floor crater + resting stone rubble pile beneath fighters (sortingOrder = 4).
    /// Glows golden marble in Phase 1 or boiling void-crimson fissure in Phase 2 for 4.5s - 6.0s then fades.
    /// </summary>
    public class TempFloorCrater : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<TempFloorCrater> _active =
            new System.Collections.Generic.List<TempFloorCrater>();
        private const int MAX_CRATERS = 8;

        private float _duration;
        private float _elapsed = 0f;
        private SpriteRenderer[] _renderers;
        private Color[] _baseColors;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void Spawn(Vector3 floorPos, bool isVoidPhase, float width, float duration)
        {
            Spawn(floorPos, isVoidPhase ? BattleDebrisTheme.ChaosVoid : BattleDebrisTheme.ImperialGold, width, duration);
        }

        public static void Spawn(Vector3 floorPos, BattleDebrisTheme theme, float width, float duration)
        {
            _active.RemoveAll(c => c == null);
            if (_active.Count >= MAX_CRATERS && _active[0] != null)
            {
                if (Application.isPlaying) Destroy(_active[0].gameObject);
                else DestroyImmediate(_active[0].gameObject);
                _active.RemoveAt(0);
            }

            GameObject go = new GameObject("TempFloorCrater");
            go.transform.position = floorPos;

            Color scorchCol;
            Color glowCol;
            Color rockCol;
            switch (theme)
            {
                case BattleDebrisTheme.ChaosVoid:
                    scorchCol = new Color(0.08f, 0.02f, 0.12f, 0.85f);
                    glowCol = new Color(0.95f, 0.14f, 0.45f, 0.85f);
                    rockCol = new Color(0.28f, 0.14f, 0.36f, 0.95f);
                    break;
                case BattleDebrisTheme.VolcanicBasalt:
                    scorchCol = new Color(0.12f, 0.06f, 0.04f, 0.86f);
                    glowCol = new Color(1.00f, 0.42f, 0.10f, 0.88f);
                    rockCol = new Color(0.24f, 0.20f, 0.18f, 0.95f);
                    break;
                case BattleDebrisTheme.CyberAlloy:
                    scorchCol = new Color(0.04f, 0.08f, 0.14f, 0.84f);
                    glowCol = new Color(0.00f, 0.90f, 1.00f, 0.86f);
                    rockCol = new Color(0.22f, 0.28f, 0.38f, 0.94f);
                    break;
                case BattleDebrisTheme.AstralStone:
                    scorchCol = new Color(0.05f, 0.07f, 0.16f, 0.84f);
                    glowCol = new Color(0.96f, 0.74f, 0.26f, 0.86f);
                    rockCol = new Color(0.26f, 0.30f, 0.48f, 0.94f);
                    break;
                default: // ImperialGold
                    scorchCol = new Color(0.18f, 0.14f, 0.10f, 0.78f);
                    glowCol = new Color(1.00f, 0.82f, 0.24f, 0.82f);
                    rockCol = new Color(0.86f, 0.76f, 0.56f, 0.95f);
                    break;
            }

            var srs = new System.Collections.Generic.List<SpriteRenderer>();
            var cols = new System.Collections.Generic.List<Color>();

            // Base scorched crater depression
            GameObject scorch = new GameObject("CraterScorch");
            scorch.transform.SetParent(go.transform, false);
            var ssr = scorch.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetCircle(64);
            ssr.color = scorchCol;
            ssr.sortingOrder = 4;
            ProceduralSprites.SetWorldSize(scorch.transform, ssr.sprite, width, 0.44f);
            srs.Add(ssr);
            cols.Add(scorchCol);

            // Glowing crack fissure lines radiating out
            for (int i = 0; i < 3; i++)
            {
                GameObject crack = new GameObject($"CraterCrack_{i}");
                crack.transform.SetParent(go.transform, false);
                crack.transform.localPosition = new Vector3((i - 1) * width * 0.16f, 0.02f, 0f);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f));
                var csr = crack.AddComponent<SpriteRenderer>();
                csr.sprite = ProceduralSprites.GetSolidSquare(16);
                csr.color = glowCol;
                csr.sortingOrder = 5;
                ProceduralSprites.SetWorldSize(crack.transform, csr.sprite, width * Random.Range(0.45f, 0.80f), 0.08f);
                srs.Add(csr);
                cols.Add(glowCol);
            }

            // 4 Resting rubble chunks framing the crater edge
            for (int r = 0; r < 4; r++)
            {
                GameObject chunk = new GameObject($"CraterRubble_{r}");
                chunk.transform.SetParent(go.transform, false);
                float side = (r < 2) ? -1f : 1f;
                float dist = width * Random.Range(0.26f, 0.46f);
                chunk.transform.localPosition = new Vector3(side * dist, Random.Range(0.06f, 0.20f), 0f);
                chunk.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-28f, 28f));
                var rsr = chunk.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.GetRoundedRect(32, 24, 5);
                rsr.color = rockCol;
                rsr.sortingOrder = 5;
                ProceduralSprites.SetWorldSize(chunk.transform, rsr.sprite, Random.Range(0.26f, 0.46f), Random.Range(0.16f, 0.28f));
                srs.Add(rsr);
                cols.Add(rockCol);
            }

            TempFloorCrater c = go.AddComponent<TempFloorCrater>();
            c._duration = duration;
            c._renderers = srs.ToArray();
            c._baseColors = cols.ToArray();
            _active.Add(c);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            float timeLeft = _duration - _elapsed;
            float fade = timeLeft < 1.35f ? Mathf.Clamp01(timeLeft / 1.35f) : 1f;
            float pulse = 0.85f + 0.15f * Mathf.Sin(_elapsed * 6.5f);

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                Color bc = _baseColors[i];
                float alpha = bc.a * fade * (i >= 1 && i <= 3 ? pulse : 1f);
                _renderers[i].color = new Color(bc.r, bc.g, bc.b, alpha);
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }
}
