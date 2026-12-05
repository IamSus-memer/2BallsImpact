using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Arena
{
    public partial class ArenaBuilder
    {
        [Header("Boss Raid 50m Arena")]
        public int raidArenaChapterIndex = 1;

        public const float RAID_ARENA_WIDTH = 50f;

        private readonly List<Transform> _raidSpinningRings = new List<Transform>();
        private readonly List<float> _raidSpinSpeeds = new List<float>();
        private readonly List<Transform> _raidSwayingDecor = new List<Transform>();
        private readonly List<SpriteRenderer> _raidPulsingGlows = new List<SpriteRenderer>();
        private readonly List<float> _raidPulseBaseAlphas = new List<float>();
        private float _raidArenaAnimTimer = 0f;

        private void ResetRaidArenaReferences()
        {
            _raidSpinningRings.Clear();
            _raidSpinSpeeds.Clear();
            _raidSwayingDecor.Clear();
            _raidPulsingGlows.Clear();
            _raidPulseBaseAlphas.Clear();
            _raidArenaAnimTimer = 0f;
        }

        public void RebuildRaidArena(int eliteChapterIndex)
        {
            raidArenaChapterIndex = Mathf.Clamp(eliteChapterIndex, 1, 5);
            currentArenaType = Core.ArenaType.RaidArena;
            BuildArena();
        }

        private void UpdateRaidArenaVisuals()
        {
            if (currentArenaType != Core.ArenaType.RaidArena) return;

            _raidArenaAnimTimer += Time.deltaTime;

            for (int i = 0; i < _raidSpinningRings.Count; i++)
            {
                Transform ring = _raidSpinningRings[i];
                if (ring != null && i < _raidSpinSpeeds.Count)
                {
                    ring.Rotate(0f, 0f, _raidSpinSpeeds[i] * Time.deltaTime);
                }
            }

            for (int i = 0; i < _raidSwayingDecor.Count; i++)
            {
                Transform d = _raidSwayingDecor[i];
                if (d != null)
                {
                    float sway = Mathf.Sin(_raidArenaAnimTimer * 1.8f + i * 1.35f) * 3.8f;
                    d.localRotation = Quaternion.Euler(0f, 0f, sway);
                }
            }

            for (int i = 0; i < _raidPulsingGlows.Count; i++)
            {
                SpriteRenderer sr = _raidPulsingGlows[i];
                if (sr != null && i < _raidPulseBaseAlphas.Count)
                {
                    float baseA = _raidPulseBaseAlphas[i];
                    float pulse = 0.78f + 0.22f * Mathf.Sin(_raidArenaAnimTimer * (2.2f + (i % 3) * 0.6f) + i * 1.1f);
                    Color c = sr.color;
                    c.a = Mathf.Clamp01(baseA * pulse);
                    sr.color = c;
                }
            }
        }

        // =========================================================================
        // BOSS RAID ARENA (50m WIDE, 5 ELITE CHAPTER PALETTES, 4 SYMMETRICAL PLATFORMS)
        // Strict Invariant #1: BoxCollider2D roots always keep localScale = (1,1,1);
        // all SpriteRenderer visuals live on child GameObjects via CreateWorldSprite.
        // =========================================================================
        private void BuildRaidArena(int eliteChapterIndex)
        {
            int ch = Mathf.Clamp(eliteChapterIndex, 1, 5);
            arenaWidth = RAID_ARENA_WIDTH;

            Color skyBot, skyMid, skyTop, floorBase, floorTrim, accent, platBody, fogCol;
            int driftTheme;
            switch (ch)
            {
                case 2: // Elite 2: Cổ Đền Huyết Nguyệt
                    skyBot = new Color(0.28f, 0.04f, 0.08f);
                    skyMid = new Color(0.14f, 0.02f, 0.06f);
                    skyTop = new Color(0.04f, 0.01f, 0.03f);
                    floorBase = new Color(0.10f, 0.05f, 0.06f);
                    floorTrim = new Color(0.88f, 0.14f, 0.22f);
                    accent = new Color(1.0f, 0.34f, 0.38f);
                    platBody = new Color(0.15f, 0.07f, 0.09f);
                    fogCol = new Color(0.62f, 0.06f, 0.12f, 0.20f);
                    driftTheme = 1;
                    break;
                case 3: // Elite 3: Cổ Nham Lò Rèn
                    skyBot = new Color(0.36f, 0.12f, 0.05f);
                    skyMid = new Color(0.19f, 0.07f, 0.04f);
                    skyTop = new Color(0.06f, 0.03f, 0.03f);
                    floorBase = new Color(0.11f, 0.08f, 0.07f);
                    floorTrim = new Color(1.0f, 0.44f, 0.12f);
                    accent = new Color(1.0f, 0.68f, 0.22f);
                    platBody = new Color(0.16f, 0.10f, 0.08f);
                    fogCol = new Color(0.72f, 0.26f, 0.08f, 0.18f);
                    driftTheme = 3;
                    break;
                case 4: // Elite 4: Thành Trì Cyber
                    skyBot = new Color(0.03f, 0.14f, 0.24f);
                    skyMid = new Color(0.05f, 0.07f, 0.16f);
                    skyTop = new Color(0.01f, 0.02f, 0.07f);
                    floorBase = new Color(0.06f, 0.09f, 0.14f);
                    floorTrim = new Color(0.0f, 0.90f, 1.0f);
                    accent = new Color(0.92f, 0.22f, 0.68f);
                    platBody = new Color(0.09f, 0.13f, 0.19f);
                    fogCol = new Color(0.0f, 0.72f, 0.92f, 0.14f);
                    driftTheme = 0;
                    break;
                case 5: // Elite 5: Tinh Không Vô Tận
                    skyBot = new Color(0.13f, 0.06f, 0.27f);
                    skyMid = new Color(0.05f, 0.03f, 0.15f);
                    skyTop = new Color(0.01f, 0.01f, 0.05f);
                    floorBase = new Color(0.06f, 0.05f, 0.12f);
                    floorTrim = new Color(0.62f, 0.48f, 1.0f);
                    accent = new Color(0.54f, 0.88f, 1.0f);
                    platBody = new Color(0.10f, 0.08f, 0.19f);
                    fogCol = new Color(0.45f, 0.26f, 0.88f, 0.16f);
                    driftTheme = 4;
                    break;
                default: // Elite 1: Bích Thủy Thác
                    skyBot = new Color(0.07f, 0.24f, 0.30f);
                    skyMid = new Color(0.04f, 0.13f, 0.21f);
                    skyTop = new Color(0.02f, 0.05f, 0.10f);
                    floorBase = new Color(0.07f, 0.11f, 0.13f);
                    floorTrim = new Color(0.31f, 0.89f, 0.93f);
                    accent = new Color(0.45f, 1.0f, 0.84f);
                    platBody = new Color(0.10f, 0.15f, 0.18f);
                    fogCol = new Color(0.20f, 0.78f, 0.85f, 0.18f);
                    driftTheme = 2;
                    break;
            }

            // 1. Wide 120m x 60m full-bleed sky so 50m arena never exposes empty viewport margins
            BuildRaidFullBleedSky($"RaidArenaSky_Ch{ch}", skyBot, skyMid, skyTop, $"RaidArenaCh{ch}");

            // 2. Solid 50m physical floor with sculpted V2 architectural tiles (Strict Invariant #1: root scale = 1, top at FloorTopY = -3.80f)
            BuildRaidPhysicalFloor(_arenaRoot, arenaWidth, floorBase, floorTrim, accent, ch);
            BuildSubtleEdgeMarker("RaidEdgeLeft", -arenaWidth * 0.5f + 0.40f, floorTrim);
            BuildSubtleEdgeMarker("RaidEdgeRight", arenaWidth * 0.5f - 0.40f, floorTrim);

            // 3. Four symmetrical tactical one-way platforms at x = -16, -7, +7, +16 (sculpted V2 decks)
            BuildStoryOneWayPlatform(_arenaRoot, "RaidPlat_OuterLeft", -16f, -1.55f, 5.6f, 0.42f, platBody, floorTrim, ch);
            BuildStoryOneWayPlatform(_arenaRoot, "RaidPlat_OuterRight", 16f, -1.55f, 5.6f, 0.42f, platBody, floorTrim, ch);
            BuildStoryOneWayPlatform(_arenaRoot, "RaidPlat_InnerLeft", -7f, 0.55f, 5.2f, 0.42f, platBody, accent, ch);
            BuildStoryOneWayPlatform(_arenaRoot, "RaidPlat_InnerRight", 7f, 0.55f, 5.2f, 0.42f, platBody, accent, ch);

            // 4. Chapter-specific panoramic backdrop (V2 Parallax Art + Kenney HDR VFX + Unity ParticleSystem atmosphere)
            GameObject bg = new GameObject($"RaidArenaBackdrop_Ch{ch}");
            bg.transform.SetParent(_arenaRoot, false);
            bool hasArtBg = ArenaVisualCraft.TryMountPanoramicArtBackdrop(bg.transform, ch, arenaWidth, groundY, fogCol);
            ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(bg.transform, ch, arenaWidth, groundY, floorTrim, accent, fogCol);
            if (!hasArtBg)
            {
                BuildRaidChapterBackdrop(bg.transform, ch, skyMid, floorBase, floorTrim, accent, fogCol);
            }

            // 5. Full-width ambient particle drift spanning all 50m
            GameObject driftObj = new GameObject($"RaidAmbientDrift_Ch{ch}");
            driftObj.transform.SetParent(_arenaRoot, false);
            var drift = driftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = driftTheme;
            drift.bitCount = 56;
            drift.minX = -arenaWidth * 0.5f;
            drift.maxX = arenaWidth * 0.5f;
            drift.minY = FloorTopY + 0.25f;
            drift.maxY = 11.5f;
        }

        private void BuildRaidFullBleedSky(string name, Color bottomCol, Color midCol, Color topCol, string id)
        {
            GameObject sky = new GameObject(name);
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0f, 7.5f, 15f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            Sprite skySpr = ProceduralSprites.GetSkyGradientTexture(bottomCol, midCol, topCol, id);
            ssr.sprite = skySpr;
            ssr.color = Color.white;
            ssr.sortingOrder = -16;
            SetSpriteWorldSize(sky, skySpr, 124f, 62f);
        }

        private void BuildRaidPhysicalFloor(Transform parent, float width, Color baseCol, Color trimCol, Color accentCol, int themeId = 1)
        {
            GameObject ground = new GameObject("RaidMainGround");
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, groundY, 0f);
            ground.transform.localScale = Vector3.one;

            var col = ground.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, 1.4f);

            // Sculpted V2 architectural stone/metal tiles strictly on child GameObjects (BoxCollider2D stays exact 50m x 1.4m!)
            ArenaVisualCraft.BuildArchitecturalFloorVisuals(ground.transform, parent, width, groundY, themeId, baseCol, trimCol, accentCol);

            // Subtle arena floor distance ticks every 8m so 3P teams can judge spacing easily
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            for (int x = -20; x <= 20; x += 8)
            {
                Color tickCol = (x == 0)
                    ? new Color(accentCol.r, accentCol.g, accentCol.b, 0.78f)
                    : new Color(trimCol.r, trimCol.g, trimCol.b, 0.38f);
                CreateWorldSprite(parent, $"RaidFloorTick_{x}", sq, new Vector3(x, groundY + 0.36f, 0f), x == 0 ? 0.24f : 0.12f, 0.42f, tickCol, -1);
            }

            GameObject glowObj = CreateWorldSprite(parent, "RaidGroundGlow", ProceduralSprites.GetGlowHalo(128),
                new Vector3(0f, FloorTopY + 0.05f, 0f), width * 0.76f, 1.8f, new Color(accentCol.r, accentCol.g, accentCol.b, 0.16f), -4);
            RegisterRaidPulsingGlow(glowObj, 0.16f);
        }

        private void BuildRaidChapterBackdrop(Transform bg, int ch, Color skyMid, Color floorBase, Color floorTrim, Color accent, Color fogCol)
        {
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            Sprite fadeUp = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            Sprite fog = ProceduralSprites.GetSoftSmokePuff(128);

            if (ch == 1)
            {
                // Elite 1: Bích Thủy Thác — Panoramic misty cliffs, twin jade waterfalls & dojo stone lanterns
                Sprite mt1 = ProceduralSprites.GetLayeredMountainRange(320, 128, 1);
                Sprite mt2 = ProceduralSprites.GetLayeredMountainRange(320, 128, 11);
                Color farCol = Color.Lerp(skyMid, Color.black, 0.34f);
                CreateWorldSprite(bg, "RaidWaterfallMt_L", mt1, new Vector3(-18f, 0.4f, 0f), 34f, 12.5f, farCol, -14);
                CreateWorldSprite(bg, "RaidWaterfallMt_C", mt2, new Vector3(0f, 0.9f, 0f), 32f, 13.5f, Color.Lerp(skyMid, Color.black, 0.42f), -15);
                CreateWorldSprite(bg, "RaidWaterfallMt_R", mt1, new Vector3(18f, 0.4f, 0f), 34f, 12.5f, farCol, -14);

                // Twin shimmering cascades flanking the central sanctuary
                float[] fallXs = { -11.5f, 11.5f };
                for (int i = 0; i < fallXs.Length; i++)
                {
                    CreateWorldSprite(bg, $"RaidCascadeCore_{i}", fadeUp, new Vector3(fallXs[i], 3.4f, 0f), 3.8f, 15.2f, new Color(0.32f, 0.92f, 0.98f, 0.26f), -12);
                    CreateWorldSprite(bg, $"RaidCascadeFoam_{i}", halo, new Vector3(fallXs[i], FloorTopY + 0.8f, 0f), 6.8f, 2.6f, new Color(0.55f, 1.0f, 0.98f, 0.30f), -11);
                }

                // Grand Taiji-inspired sanctuary ring behind center
                GameObject ring = CreateWorldSprite(bg, "RaidSanctuaryRing", ProceduralSprites.GetBaguaRing(128),
                    new Vector3(0f, 3.8f, 0f), 11.2f, 11.2f, new Color(floorTrim.r, floorTrim.g, floorTrim.b, 0.22f), -12);
                RegisterRaidSpinningRing(ring.transform, 10f);

                Sprite trees = ProceduralSprites.GetPineForestSilhouette(256, 96, 1);
                Color treeCol = Color.Lerp(floorBase, Color.black, 0.48f);
                for (int i = -1; i <= 1; i++)
                {
                    CreateWorldSprite(bg, $"RaidPine_{i + 1}", trees, new Vector3(i * 18f, FloorTopY + 2.2f, 0f), 20f, 5.4f, treeCol, -10);
                }

                BuildRaidLanternRow(bg, new float[] { -20.5f, -12f, 12f, 20.5f }, floorTrim, accent);
            }
            else if (ch == 2)
            {
                // Elite 2: Cổ Đền Huyết Nguyệt — Colossal blood moon, crimson torii pillars & swaying shrine lanterns
                Sprite moon = ProceduralSprites.GetRealisticBloodMoon(256);
                CreateWorldSprite(bg, "RaidGiantBloodMoon", moon, new Vector3(0f, 5.4f, 0f), 10.6f, 10.6f, new Color(1f, 0.84f, 0.86f, 0.82f), -15);
                GameObject moonGlow = CreateWorldSprite(bg, "RaidBloodMoonHalo", halo, new Vector3(0f, 5.4f, 0f), 19.5f, 19.5f, new Color(0.88f, 0.08f, 0.16f, 0.22f), -15);
                RegisterRaidPulsingGlow(moonGlow, 0.22f);

                Sprite mt = ProceduralSprites.GetLayeredMountainRange(320, 128, 2);
                Color farCol = Color.Lerp(skyMid, Color.black, 0.45f);
                CreateWorldSprite(bg, "RaidTempleMt_L", mt, new Vector3(-16f, -0.3f, 0f), 34f, 10.5f, farCol, -13);
                CreateWorldSprite(bg, "RaidTempleMt_R", mt, new Vector3(16f, -0.3f, 0f), 34f, 10.5f, farCol, -13);

                // Grand Torii shrine columns across the 50m courtyard
                float[] pillarXs = { -21f, -11.5f, 11.5f, 21f };
                for (int i = 0; i < pillarXs.Length; i++)
                {
                    float px = pillarXs[i];
                    CreateWorldSprite(bg, $"RaidCrimsonPillar_{i}", sq, new Vector3(px, 2.2f, 0f), 1.35f, 12.6f, new Color(0.24f, 0.04f, 0.06f, 0.90f), -11);
                    CreateWorldSprite(bg, $"RaidCrimsonTrim_{i}", sq, new Vector3(px, 2.2f, 0f), 0.14f, 12.2f, new Color(floorTrim.r, floorTrim.g, floorTrim.b, 0.55f), -10);
                }
                CreateWorldSprite(bg, "RaidToriiBeamTop", sq, new Vector3(0f, 8.6f, 0f), 46f, 0.72f, new Color(0.22f, 0.04f, 0.06f, 0.88f), -11);
                CreateWorldSprite(bg, "RaidToriiBeamLine", sq, new Vector3(0f, 8.22f, 0f), 46f, 0.12f, floorTrim, -10);

                BuildRaidLanternRow(bg, new float[] { -18f, -8.5f, 8.5f, 18f }, floorTrim, accent);
            }
            else if (ch == 3)
            {
                // Elite 3: Cổ Nham Lò Rèn — Twin caldera peaks, molten crucibles & foundry girders
                Sprite peak = ProceduralSprites.GetVolcanoPeakWithCaldera(320, 224);
                CreateWorldSprite(bg, "RaidVolcanoCenter", peak, new Vector3(0f, 1.8f, 0f), 30f, 16.5f, new Color(0.86f, 0.54f, 0.42f, 0.55f), -15);
                CreateWorldSprite(bg, "RaidVolcanoLeft", peak, new Vector3(-21f, 0.4f, 0f), 22f, 12.5f, new Color(0.62f, 0.34f, 0.28f, 0.48f), -14);
                CreateWorldSprite(bg, "RaidVolcanoRight", peak, new Vector3(21f, 0.4f, 0f), 22f, 12.5f, new Color(0.62f, 0.34f, 0.28f, 0.48f), -14);

                // Heavy foundry iron columns & glowing lava ducts
                float[] forgeXs = { -20f, -10f, 0f, 10f, 20f };
                for (int i = 0; i < forgeXs.Length; i++)
                {
                    float fx = forgeXs[i];
                    CreateWorldSprite(bg, $"RaidForgeCol_{i}", sq, new Vector3(fx, 2.5f, 0f), 1.6f, 13.8f, new Color(0.11f, 0.08f, 0.07f, 0.90f), -11);
                    GameObject duct = CreateWorldSprite(bg, $"RaidLavaDuct_{i}", fadeUp, new Vector3(fx, 1.4f, 0f), 0.36f, 10.6f, new Color(1f, 0.45f, 0.10f, 0.55f), -10);
                    RegisterRaidPulsingGlow(duct, 0.55f);
                }

                // Horizon magma furnace glow
                GameObject magmaGlow = CreateWorldSprite(bg, "RaidMagmaGlow", halo, new Vector3(0f, FloorTopY + 1.2f, 0f), 44f, 5.2f, new Color(1.0f, 0.32f, 0.06f, 0.22f), -9);
                RegisterRaidPulsingGlow(magmaGlow, 0.22f);
            }
            else if (ch == 4)
            {
                // Elite 4: Thành Trì Cyber — Panoramic neon megacity towers, holographic data rings & searchlights
                float[] towerXs = { -22f, -15f, -8.5f, 0f, 8.5f, 15f, 22f };
                float[] towerHs = { 13.5f, 16.5f, 12.0f, 17.5f, 12.0f, 16.5f, 13.5f };
                for (int i = 0; i < towerXs.Length; i++)
                {
                    float tx = towerXs[i];
                    float th = towerHs[i];
                    CreateWorldSprite(bg, $"RaidCyberTower_{i}", sq, new Vector3(tx, FloorTopY + th * 0.5f, 0f), 3.2f, th, new Color(0.05f, 0.08f, 0.14f, 0.88f), -13);
                    Color stripCol = (i % 2 == 0) ? floorTrim : accent;
                    CreateWorldSprite(bg, $"RaidCyberEdgeL_{i}", sq, new Vector3(tx - 1.45f, FloorTopY + th * 0.5f, 0f), 0.10f, th * 0.96f, new Color(stripCol.r, stripCol.g, stripCol.b, 0.50f), -12);
                    CreateWorldSprite(bg, $"RaidCyberEdgeR_{i}", sq, new Vector3(tx + 1.45f, FloorTopY + th * 0.5f, 0f), 0.10f, th * 0.96f, new Color(stripCol.r, stripCol.g, stripCol.b, 0.50f), -12);
                }

                // Central holographic Titan command reticle
                GameObject outerHud = CreateWorldSprite(bg, "RaidCyberReticleOuter", ProceduralSprites.GetRing(128, 0.07f),
                    new Vector3(0f, 4.2f, 0f), 11.0f, 11.0f, new Color(floorTrim.r, floorTrim.g, floorTrim.b, 0.28f), -11);
                RegisterRaidSpinningRing(outerHud.transform, -18f);

                GameObject innerHud = CreateWorldSprite(bg, "RaidCyberReticleInner", ProceduralSprites.GetRing(128, 0.09f),
                    new Vector3(0f, 4.2f, 0f), 6.4f, 6.4f, new Color(accent.r, accent.g, accent.b, 0.30f), -11);
                RegisterRaidSpinningRing(innerHud.transform, 28f);

                // Horizontal cyber grid lines spanning 50m
                CreateWorldSprite(bg, "RaidCyberGridLow", sq, new Vector3(0f, 1.8f, 0f), 54f, 0.08f, new Color(0f, 0.92f, 1f, 0.22f), -10);
                CreateWorldSprite(bg, "RaidCyberGridHigh", sq, new Vector3(0f, 6.6f, 0f), 54f, 0.08f, new Color(accent.r, accent.g, accent.b, 0.18f), -10);
            }
            else
            {
                // Elite 5: Tinh Không Vô Tận — Deep starfield, dual rotating astral seals & celestial obelisks
                Sprite star = ProceduralSprites.GetDiamondStar(64);
                for (int i = 0; i < 48; i++)
                {
                    float sx = -27f + ((i * 37) % 54);
                    float sy = -1.2f + ((i * 19) % 14);
                    float sz = 0.16f + (i % 4) * 0.09f;
                    CreateWorldSprite(bg, $"RaidStar_{i}", star, new Vector3(sx, sy, 0f), sz, sz,
                        new Color(0.85f, 0.92f, 1f, 0.42f + (i % 3) * 0.18f), -15);
                }

                GameObject astralOuter = CreateWorldSprite(bg, "RaidAstralOuterRing", ProceduralSprites.GetBaguaRing(128),
                    new Vector3(0f, 4.4f, 0f), 14.2f, 14.2f, new Color(floorTrim.r, floorTrim.g, floorTrim.b, 0.30f), -13);
                RegisterRaidSpinningRing(astralOuter.transform, 14f);

                GameObject astralInner = CreateWorldSprite(bg, "RaidAstralInnerRing", ProceduralSprites.GetRing(128, 0.09f),
                    new Vector3(0f, 4.4f, 0f), 8.6f, 8.6f, new Color(accent.r, accent.g, accent.b, 0.38f), -12);
                RegisterRaidSpinningRing(astralInner.transform, -26f);

                GameObject astralGlow = CreateWorldSprite(bg, "RaidAstralCoreGlow", halo,
                    new Vector3(0f, 4.4f, 0f), 18f, 18f, new Color(0.45f, 0.28f, 0.95f, 0.22f), -14);
                RegisterRaidPulsingGlow(astralGlow, 0.22f);

                // Floating astral obelisk silhouettes at outer quarters
                float[] obXs = { -19.5f, -11.5f, 11.5f, 19.5f };
                for (int i = 0; i < obXs.Length; i++)
                {
                    CreateWorldSprite(bg, $"RaidAstralObelisk_{i}", sq, new Vector3(obXs[i], 3.2f, 0f), 1.15f, 9.6f, new Color(0.11f, 0.08f, 0.22f, 0.82f), -11);
                    CreateWorldSprite(bg, $"RaidAstralObeliskRune_{i}", sq, new Vector3(obXs[i], 3.2f, 0f), 0.14f, 8.4f, new Color(accent.r, accent.g, accent.b, 0.50f), -10);
                }
            }

            // Soft low-lying atmospheric mist along the 50m horizon
            for (int i = -3; i <= 3; i++)
            {
                CreateWorldSprite(bg, $"RaidHorizonFog_{i + 3}", fog, new Vector3(i * 8.2f, FloorTopY + 0.9f, 0f), 12.5f, 3.0f, fogCol, -7);
            }
        }

        private void BuildRaidLanternRow(Transform bg, float[] xs, Color trimCol, Color accentCol)
        {
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite lantern = ProceduralSprites.GetLantern(48, 64);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);

            for (int i = 0; i < xs.Length; i++)
            {
                float lx = xs[i];
                CreateWorldSprite(bg, $"RaidPost_{i}", sq, new Vector3(lx, FloorTopY + 1.9f, 0f), 0.30f, 3.8f, new Color(0.14f, 0.14f, 0.16f, 0.88f), -10);

                GameObject pivot = new GameObject($"RaidLanternPivot_{i}");
                pivot.transform.SetParent(bg, false);
                pivot.transform.localPosition = new Vector3(lx, FloorTopY + 3.85f, 0f);
                CreateWorldSprite(pivot.transform, $"RaidLanternBody_{i}", lantern, new Vector3(0f, -0.35f, 0f), 0.78f, 1.0f, accentCol, -8);
                GameObject glow = CreateWorldSprite(pivot.transform, $"RaidLanternGlow_{i}", halo, new Vector3(0f, -0.35f, 0f), 3.0f, 3.0f, new Color(trimCol.r, trimCol.g, trimCol.b, 0.26f), -9);
                _raidSwayingDecor.Add(pivot.transform);
                RegisterRaidPulsingGlow(glow, 0.26f);
            }
        }

        private void RegisterRaidSpinningRing(Transform ring, float degreesPerSecond)
        {
            if (ring == null) return;
            _raidSpinningRings.Add(ring);
            _raidSpinSpeeds.Add(degreesPerSecond);
        }

        private void RegisterRaidPulsingGlow(GameObject glowObj, float baseAlpha)
        {
            if (glowObj == null) return;
            var sr = glowObj.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            _raidPulsingGlows.Add(sr);
            _raidPulseBaseAlphas.Add(baseAlpha);
        }
    }
}
