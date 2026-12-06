using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Arena
{
    public partial class ArenaBuilder
    {
        [Header("Story Hidden Arenas")]
        public int storyPathChapterIndex = 1;

        public bool IsChaosThroneMorphed { get; private set; } = false;

        // Optional runtime overrides used by Final Boss Phase 2 (Tri-Realm Overdrive)
        [HideInInspector] public float chaosGravityOverride = 1.0f;
        [HideInInspector] public bool chaosLaserWallsActive = false;
        [HideInInspector] public float chaosSafeHalfWidth = 16.0f;

        private GameObject _palaceIntactGroup;
        private GameObject _palaceRuinedGroup;
        private Transform _palaceThroneAura;
        private Transform _ruinedCoreRingInner;
        private Transform _ruinedCoreRingOuter;
        private readonly List<Transform> _ruinedFloatingDebris = new List<Transform>();
        private readonly List<Vector3> _ruinedDebrisBasePos = new List<Vector3>();
        private readonly List<SpriteRenderer> _ruinedLightningFlickers = new List<SpriteRenderer>();
        private readonly List<Transform> _palaceLanterns = new List<Transform>();
        private float _storyArenaAnimTimer = 0f;

        private void ResetStoryMapReferences()
        {
            _palaceIntactGroup = null;
            _palaceRuinedGroup = null;
            _palaceThroneAura = null;
            _ruinedCoreRingInner = null;
            _ruinedCoreRingOuter = null;
            _ruinedFloatingDebris.Clear();
            _ruinedDebrisBasePos.Clear();
            _ruinedLightningFlickers.Clear();
            _palaceLanterns.Clear();
            IsChaosThroneMorphed = false;
            chaosGravityOverride = 1.0f;
            chaosLaserWallsActive = false;
            chaosSafeHalfWidth = 16.0f;
            _storyArenaAnimTimer = 0f;
        }

        public void RebuildStoryPathArena(int chapterIndex)
        {
            storyPathChapterIndex = Mathf.Clamp(chapterIndex, 1, 5);
            currentArenaType = Core.ArenaType.StoryPath;
            BuildArena();
        }

        public void TriggerChaosThroneMorph()
        {
            if (currentArenaType != Core.ArenaType.ChaosThrone || IsChaosThroneMorphed)
                return;

            IsChaosThroneMorphed = true;

            if (_palaceIntactGroup != null) _palaceIntactGroup.SetActive(false);
            if (_palaceRuinedGroup != null) _palaceRuinedGroup.SetActive(true);

            // Dramatic palace destruction VFX bursts across the wide 50m hall
            if (ShadowVFXManager.Instance != null)
            {
                Color goldMarble = new Color(1.0f, 0.84f, 0.35f);
                Color voidCrimson = new Color(0.88f, 0.16f, 0.55f);

                ShadowVFXManager.Instance.SpawnShockwave(new Vector3(0f, groundY + 2.5f, 0f), voidCrimson, 14f, 0.55f);
                ShadowVFXManager.Instance.SpawnImpactFlash(new Vector3(0f, groundY + 3.2f, 0f), Color.white, 4.5f);

                float[] shatterXs = { -21.5f, -14.5f, -6.5f, 0f, 6.5f, 14.5f, 21.5f };
                for (int i = 0; i < shatterXs.Length; i++)
                {
                    Vector3 burstPos = new Vector3(shatterXs[i], groundY + 3.8f, 0f);
                    ShadowVFXManager.Instance.SpawnGroundDebris(burstPos, goldMarble, 10);
                    ShadowVFXManager.Instance.SpawnFireBurst(new Vector3(shatterXs[i], groundY + 1.4f, 0f), voidCrimson, 5, 1.1f);
                }
            }
        }

        public void ResetChaosThroneToPhase1()
        {
            if (currentArenaType != Core.ArenaType.ChaosThrone) return;

            IsChaosThroneMorphed = false;
            chaosGravityOverride = 1.0f;
            chaosLaserWallsActive = false;

            if (_palaceIntactGroup != null) _palaceIntactGroup.SetActive(true);
            if (_palaceRuinedGroup != null) _palaceRuinedGroup.SetActive(false);
        }

        private void UpdateStoryMapsVisuals()
        {
            if (currentArenaType != Core.ArenaType.ChaosThrone) return;

            _storyArenaAnimTimer += Time.deltaTime;

            if (!IsChaosThroneMorphed)
            {
                if (_palaceThroneAura != null)
                {
                    _palaceThroneAura.Rotate(0f, 0f, 14f * Time.deltaTime);
                }
                for (int i = 0; i < _palaceLanterns.Count; i++)
                {
                    if (_palaceLanterns[i] != null)
                    {
                        float sway = Mathf.Sin(_storyArenaAnimTimer * 1.9f + i * 1.1f) * 3.5f;
                        _palaceLanterns[i].localRotation = Quaternion.Euler(0f, 0f, sway);
                    }
                }
            }
            else
            {
                if (_ruinedCoreRingInner != null)
                    _ruinedCoreRingInner.Rotate(0f, 0f, 55f * Time.deltaTime);
                if (_ruinedCoreRingOuter != null)
                    _ruinedCoreRingOuter.Rotate(0f, 0f, -34f * Time.deltaTime);

                for (int i = 0; i < _ruinedFloatingDebris.Count; i++)
                {
                    Transform d = _ruinedFloatingDebris[i];
                    if (d != null && i < _ruinedDebrisBasePos.Count)
                    {
                        Vector3 baseP = _ruinedDebrisBasePos[i];
                        float bob = Mathf.Sin(_storyArenaAnimTimer * (1.25f + (i % 4) * 0.25f) + i * 1.7f) * 0.32f;
                        d.localPosition = new Vector3(baseP.x, baseP.y + bob, baseP.z);
                        d.Rotate(0f, 0f, ((i % 2 == 0) ? 7f : -7f) * Time.deltaTime);
                    }
                }

                for (int i = 0; i < _ruinedLightningFlickers.Count; i++)
                {
                    SpriteRenderer lr = _ruinedLightningFlickers[i];
                    if (lr != null)
                    {
                        float wave = Mathf.Sin(_storyArenaAnimTimer * (3.8f + i * 1.3f) + i * 2.1f);
                        float pulse = wave > 0.65f ? Mathf.Lerp(0.18f, 0.55f, (wave - 0.65f) / 0.35f) : 0.08f;
                        Color c = lr.color;
                        c.a = pulse;
                        lr.color = c;
                    }
                }
            }
        }

        private void ProcessStoryArenaZonesForFighter(FighterController f)
        {
            // Preserve custom Story enemy damageMultiplier (do NOT reset damageMultiplier to 1.0f)
            f.speedMultiplier = 1.0f;
            f.jumpMultiplier = 1.0f;

            if (currentArenaType == Core.ArenaType.ChaosThrone)
            {
                f.SetArenaGravityScale(chaosGravityOverride);
                if (IsChaosThroneMorphed && Mathf.Abs(chaosGravityOverride - 1.0f) > 0.05f)
                {
                    f.activeArenaBuffText = chaosGravityOverride < 1.0f
                        ? "TRỌNG LỰC TINH TÚ"
                        : "ÁP SUẤT CỔ VÕ";
                    f.activeArenaBuffColor = chaosGravityOverride < 1.0f
                        ? new Color(0.68f, 0.52f, 1f)
                        : new Color(1f, 0.32f, 0.42f);
                }
                else
                {
                    f.activeArenaBuffText = "";
                    f.activeArenaBuffColor = Color.white;
                }
            }
            else
            {
                f.SetArenaGravityScale(1.0f);
                f.activeArenaBuffText = "";
                f.activeArenaBuffColor = Color.white;
            }
        }

        // =========================================================================
        // HIDDEN MAP 1: ĐƯỜNG HUYẾT CHIẾN (STORY PATH — 34m, 5 CHAPTER TINTS)
        // =========================================================================
        private void BuildStoryPathArena(int chapter)
        {
            int ch = Mathf.Clamp(chapter, 1, 5);
            arenaWidth = 34f;

            Color skyBot, skyMid, skyTop, floorBase, floorTrim, accent, fogCol;
            switch (ch)
            {
                case 2: // Chương 2: Trăng Máu Huyết Nguyệt
                    skyBot = new Color(0.24f, 0.04f, 0.07f);
                    skyMid = new Color(0.13f, 0.02f, 0.05f);
                    skyTop = new Color(0.04f, 0.01f, 0.03f);
                    floorBase = new Color(0.10f, 0.05f, 0.06f);
                    floorTrim = new Color(0.78f, 0.12f, 0.18f);
                    accent = new Color(0.92f, 0.18f, 0.24f);
                    fogCol = new Color(0.55f, 0.05f, 0.10f, 0.22f);
                    break;
                case 3: // Chương 3: Tro Bụi Cổ Nham
                    skyBot = new Color(0.32f, 0.11f, 0.05f);
                    skyMid = new Color(0.17f, 0.07f, 0.04f);
                    skyTop = new Color(0.06f, 0.04f, 0.04f);
                    floorBase = new Color(0.11f, 0.08f, 0.07f);
                    floorTrim = new Color(1.0f, 0.42f, 0.12f);
                    accent = new Color(1.0f, 0.56f, 0.18f);
                    fogCol = new Color(0.65f, 0.24f, 0.08f, 0.20f);
                    break;
                case 4: // Chương 4: Hành Lang Hợp Kim Neon
                    skyBot = new Color(0.04f, 0.14f, 0.22f);
                    skyMid = new Color(0.05f, 0.08f, 0.15f);
                    skyTop = new Color(0.02f, 0.03f, 0.07f);
                    floorBase = new Color(0.07f, 0.10f, 0.14f);
                    floorTrim = new Color(0.0f, 0.88f, 1.0f);
                    accent = new Color(0.42f, 0.36f, 0.91f);
                    fogCol = new Color(0.0f, 0.65f, 0.85f, 0.16f);
                    break;
                case 5: // Chương 5: Rìa Tinh Vân Sâu Thẳm
                    skyBot = new Color(0.12f, 0.06f, 0.24f);
                    skyMid = new Color(0.05f, 0.03f, 0.14f);
                    skyTop = new Color(0.01f, 0.01f, 0.04f);
                    floorBase = new Color(0.06f, 0.05f, 0.11f);
                    floorTrim = new Color(0.68f, 0.45f, 1.0f);
                    accent = new Color(0.55f, 0.85f, 1.0f);
                    fogCol = new Color(0.45f, 0.25f, 0.85f, 0.18f);
                    break;
                default: // Chương 1: Sương Lam Núi Rừng
                    skyBot = new Color(0.08f, 0.22f, 0.28f);
                    skyMid = new Color(0.05f, 0.12f, 0.19f);
                    skyTop = new Color(0.02f, 0.04f, 0.09f);
                    floorBase = new Color(0.08f, 0.11f, 0.13f);
                    floorTrim = new Color(0.31f, 0.89f, 0.93f);
                    accent = new Color(0.42f, 0.95f, 0.96f);
                    fogCol = new Color(0.22f, 0.72f, 0.82f, 0.18f);
                    break;
            }

            BuildFullBleedSky($"StoryPathSky_Ch{ch}", skyBot, skyMid, skyTop, $"StoryPathCh{ch}");

            // Solid main floor (34f wide) with sculpted V2 architectural tiles + HDR rim trim
            BuildStoryGround(_arenaRoot, arenaWidth, floorBase, floorTrim, accent, ch);
            BuildSubtleEdgeMarker("StoryEdgeLeft", -arenaWidth * 0.5f + 0.35f, floorTrim);
            BuildSubtleEdgeMarker("StoryEdgeRight", arenaWidth * 0.5f - 0.35f, floorTrim);

            // 3 clean tactical one-way platforms (sculpted V2 decks, BoxCollider2D untouched)
            BuildStoryOneWayPlatform(_arenaRoot, "StoryPlat_Left", -8.6f, -1.6f, 5.4f, 0.40f, floorBase, floorTrim, ch);
            BuildStoryOneWayPlatform(_arenaRoot, "StoryPlat_Right", 8.6f, -1.6f, 5.4f, 0.40f, floorBase, floorTrim, ch);
            BuildStoryOneWayPlatform(_arenaRoot, "StoryPlat_Center", 0f, 0.7f, 6.2f, 0.40f, floorBase, accent, ch);

            // Atmospheric background per chapter (all sortingOrder <= -6) with V2 Parallax + Kenney HDR VFX + ParticleSystem
            GameObject bg = new GameObject($"StoryPathBackdrop_Ch{ch}");
            bg.transform.SetParent(_arenaRoot, false);
            bool hasFullArtBg = ArenaVisualCraft.TryMountPanoramicArtBackdrop(bg.transform, ch, arenaWidth, groundY, fogCol);
            ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(bg.transform, ch, arenaWidth, groundY, floorTrim, accent, fogCol);

            if (!hasFullArtBg)
            {

            if (ch == 1 || ch == 2 || ch == 3)
            {
                // Distant mountain ranges & silhouetted ruins/forests
                Sprite mt1 = ProceduralSprites.GetLayeredMountainRange(320, 128, ch);
                Sprite mt2 = ProceduralSprites.GetLayeredMountainRange(320, 128, ch + 10);
                CreateWorldSprite(bg.transform, "FarMountainL", mt1, new Vector3(-11f, -0.5f, 0f), 28f, 10.5f, Color.Lerp(skyMid, Color.black, 0.35f), -13);
                CreateWorldSprite(bg.transform, "FarMountainR", mt2, new Vector3(11f, -0.4f, 0f), 28f, 10.5f, Color.Lerp(skyMid, Color.black, 0.35f), -13);

                Sprite trees = ProceduralSprites.GetPineForestSilhouette(256, 96, ch);
                Color treeCol = Color.Lerp(floorBase, Color.black, 0.45f);
                CreateWorldSprite(bg.transform, "TreesL", trees, new Vector3(-13f, groundY + 2.8f, 0f), 16f, 5.2f, treeCol, -10);
                CreateWorldSprite(bg.transform, "TreesC", trees, new Vector3(0f, groundY + 2.5f, 0f), 17f, 4.6f, treeCol, -10);
                CreateWorldSprite(bg.transform, "TreesR", trees, new Vector3(13f, groundY + 2.8f, 0f), 16f, 5.2f, treeCol, -10);

                if (ch == 2)
                {
                    Sprite moon = ProceduralSprites.GetRealisticBloodMoon(256);
                    CreateWorldSprite(bg.transform, "StoryBloodMoon", moon, new Vector3(8.5f, 5.2f, 0f), 6.2f, 6.2f, new Color(1f, 0.85f, 0.85f, 0.78f), -14);
                }
                else if (ch == 3)
                {
                    Sprite peak = ProceduralSprites.GetVolcanoPeakWithCaldera(320, 224);
                    CreateWorldSprite(bg.transform, "DistantVolcano", peak, new Vector3(0f, 1.4f, 0f), 24f, 13.5f, new Color(0.85f, 0.55f, 0.45f, 0.55f), -14);
                }

                // Weathered waystone lanterns along the path
                float[] lanternXs = { -12.5f, -4.5f, 4.5f, 12.5f };
                for (int i = 0; i < lanternXs.Length; i++)
                {
                    CreateWorldSprite(bg.transform, $"PathPillar_{i}", ProceduralSprites.GetSolidSquare(32), new Vector3(lanternXs[i], groundY + 2.3f, 0f), 0.32f, 3.2f, new Color(0.14f, 0.14f, 0.16f, 0.85f), -9);
                    CreateWorldSprite(bg.transform, $"PathLantern_{i}", ProceduralSprites.GetLantern(48, 64), new Vector3(lanternXs[i], groundY + 4.0f, 0f), 0.72f, 0.92f, accent, -8);
                    CreateWorldSprite(bg.transform, $"PathGlow_{i}", ProceduralSprites.GetGlowHalo(128), new Vector3(lanternXs[i], groundY + 4.0f, 0f), 2.8f, 2.8f, new Color(accent.r, accent.g, accent.b, 0.25f), -9);
                }
            }
            else if (ch == 4)
            {
                // Underground industrial steel columns & vertical neon conduits
                float[] colXs = { -14f, -7f, 0f, 7f, 14f };
                for (int i = 0; i < colXs.Length; i++)
                {
                    CreateWorldSprite(bg.transform, $"CyberCol_{i}", ProceduralSprites.GetSolidSquare(32), new Vector3(colXs[i], 1.5f, 0f), 1.4f, 14f, new Color(0.07f, 0.10f, 0.15f, 0.88f), -12);
                    Color stripCol = (i % 2 == 0) ? floorTrim : accent;
                    CreateWorldSprite(bg.transform, $"CyberStrip_{i}", ProceduralSprites.GetSolidSquare(32), new Vector3(colXs[i], 1.5f, 0f), 0.12f, 13.5f, new Color(stripCol.r, stripCol.g, stripCol.b, 0.55f), -11);
                }
                CreateWorldSprite(bg.transform, "CyberHorizonGrid", ProceduralSprites.GetSolidSquare(32), new Vector3(0f, groundY + 5.8f, 0f), 38f, 0.08f, new Color(0f, 0.9f, 1f, 0.24f), -10);
            }
            else
            {
                // Chapter 5: Deep Astral Rift stars & distant orbital ring
                Sprite star = ProceduralSprites.GetDiamondStar(64);
                for (int i = 0; i < 28; i++)
                {
                    float sx = -20f + ((i * 37) % 40);
                    float sy = -1.5f + ((i * 19) % 12);
                    float sz = 0.18f + (i % 3) * 0.12f;
                    CreateWorldSprite(bg.transform, $"RiftStar_{i}", star, new Vector3(sx, sy, 0f), sz, sz, new Color(0.85f, 0.92f, 1f, 0.45f + (i % 3) * 0.16f), -14);
                }
                CreateWorldSprite(bg.transform, "RiftRing", ProceduralSprites.GetRing(128, 0.08f), new Vector3(0f, 3.2f, 0f), 11.5f, 11.5f, new Color(0.65f, 0.45f, 1f, 0.24f), -13);
                CreateWorldSprite(bg.transform, "RiftGlow", ProceduralSprites.GetGlowHalo(128), new Vector3(0f, 3.2f, 0f), 14f, 14f, new Color(0.45f, 0.25f, 0.9f, 0.18f), -14);
            }

            // Soft low-lying fog puffs along ground horizon
            Sprite fog = ProceduralSprites.GetSoftSmokePuff(128);
            for (int i = -2; i <= 2; i++)
            {
                CreateWorldSprite(bg.transform, $"PathFog_{i + 2}", fog, new Vector3(i * 8f, groundY + 1.4f, 0f), 11f, 3.2f, fogCol, -7);
            }
            } // end procedural fallback backdrop
        }

        // =========================================================================
        // HIDDEN MAP 2: NGAI VÀNG HỖN MANG (50m WIDE, DYNAMIC 2-PHASE PALACE)
        // =========================================================================
        private void BuildChaosThroneArena()
        {
            arenaWidth = 50f;
            IsChaosThroneMorphed = false;

            // Shared physical solid floor (50m wide) + 2 subtle wing platforms
            BuildChaosThronePhysicalFloor();
            BuildSubtleEdgeMarker("ThroneEdgeLeft", -arenaWidth * 0.5f + 0.4f, new Color(1f, 0.80f, 0.28f));
            BuildSubtleEdgeMarker("ThroneEdgeRight", arenaWidth * 0.5f - 0.4f, new Color(1f, 0.80f, 0.28f));

            // 3 symmetrical Imperial Golden Platforms (Left Wing, Right Wing, and Centered Golden Apex)
            // forming a balanced royal triangle while keeping a wide open 21m central floor lane!
            Color royalMarble = new Color(0.18f, 0.14f, 0.12f);
            Color royalGold = new Color(1.00f, 0.82f, 0.28f);
            BuildStoryOneWayPlatform(_arenaRoot, "ThroneWingPlat_Left", -13.2f, -1.55f, 5.4f, 0.44f,
                royalMarble, royalGold, 6);
            BuildStoryOneWayPlatform(_arenaRoot, "ThroneWingPlat_Right", 13.2f, -1.55f, 5.4f, 0.44f,
                royalMarble, royalGold, 6);
            BuildStoryOneWayPlatform(_arenaRoot, "ThroneCenterPlat_Apex", 0f, 1.05f, 6.2f, 0.44f,
                royalMarble, royalGold, 6);

            // Build BOTH visual states cleanly so Phase Transition swaps instantaneously
            _palaceIntactGroup = new GameObject("ChaosThrone_Phase1_GoldenPalace");
            _palaceIntactGroup.transform.SetParent(_arenaRoot, false);
            BuildPalaceIntactVisuals(_palaceIntactGroup.transform);

            _palaceRuinedGroup = new GameObject("ChaosThrone_Phase2_RuinedVoid");
            _palaceRuinedGroup.transform.SetParent(_arenaRoot, false);
            BuildPalaceRuinedVisuals(_palaceRuinedGroup.transform);
            _palaceRuinedGroup.SetActive(false);
        }

        private void BuildChaosThronePhysicalFloor()
        {
            GameObject ground = new GameObject("ChaosThroneFloorCollider");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0f, groundY, 0f);
            ground.transform.localScale = Vector3.one;

            var col = ground.AddComponent<BoxCollider2D>();
            col.size = new Vector2(arenaWidth, 1.4f);

            // Visual lives on child so BoxCollider2D world size stays exact (arenaWidth x 1.4m, top at groundY + 0.70m)
            CreateWorldSprite(ground.transform, "ChaosThroneFloorVisual", ProceduralSprites.GetSolidSquare(32), Vector3.zero, arenaWidth, 1.4f, new Color(0.08f, 0.06f, 0.08f), -3);
        }

        private void BuildPalaceIntactVisuals(Transform parent)
        {
            // 1. Warm opulent royal palace sky/ceiling gradient (full bleed for 50m width)
            GameObject sky = new GameObject("PalaceIntactSky");
            sky.transform.SetParent(parent, false);
            sky.transform.position = new Vector3(0f, 7.5f, 15f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            Sprite skySpr = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.28f, 0.15f, 0.06f),
                new Color(0.16f, 0.06f, 0.09f),
                new Color(0.06f, 0.02f, 0.05f),
                "GoldenPalaceIntactSky"
            );
            ssr.sprite = skySpr;
            ssr.sortingOrder = -16;
            SetSpriteWorldSize(sky, skySpr, 120f, 60f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            Sprite fadeUp = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            Sprite gradVert = ProceduralSprites.GetGradientVertical(32, 128);

            Color goldRich = new Color(1.0f, 0.82f, 0.26f);
            Color goldSoft = new Color(1.0f, 0.88f, 0.45f, 0.30f);
            Color marbleIvory = new Color(0.82f, 0.77f, 0.68f, 0.72f);
            Color crimsonSilk = new Color(0.58f, 0.07f, 0.13f, 0.85f);
            Color pillarDark = new Color(0.18f, 0.14f, 0.13f, 0.92f);

            // 2. Sculpted Golden Palace Marble Floor (swaps cleanly to Void Basalt on Phase 2 Morph!) + V2 HDR Atmosphere
            GameObject p1FloorRoot = new GameObject("PalaceIntactFloorTiles");
            p1FloorRoot.transform.SetParent(parent, false);
            p1FloorRoot.transform.position = new Vector3(0f, groundY, 0f);
            ArenaVisualCraft.BuildArchitecturalFloorVisuals(p1FloorRoot.transform, parent, arenaWidth, groundY, 6, new Color(0.15f, 0.12f, 0.11f), goldRich, goldRich);
            bool hasArtBg = ArenaVisualCraft.TryMountPanoramicArtBackdrop(parent, 6, arenaWidth, groundY, new Color(0.45f, 0.28f, 0.10f, 0.18f));
            ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(parent, 6, arenaWidth, groundY, goldRich, new Color(1.0f, 0.92f, 0.52f), new Color(0.45f, 0.28f, 0.10f, 0.18f));

            // Crimson royal carpet runner & floor glow
            CreateWorldSprite(parent, "PalaceCarpetStrip", sq, new Vector3(0f, groundY + 0.50f, 0f), arenaWidth * 0.76f, 0.20f, new Color(0.62f, 0.07f, 0.13f, 0.85f), -1);
            CreateWorldSprite(parent, "PalaceFloorGlow", halo, new Vector3(0f, groundY + 0.9f, 0f), 30f, 3.2f, new Color(1f, 0.82f, 0.30f, 0.16f), -4);

            // Rotating royal golden sun-halo behind center (subtle atmospheric accent when art backdrop is mounted)
            GameObject throneHaloObj = CreateWorldSprite(parent, "ImperialSunRing", ProceduralSprites.GetBaguaRing(128),
                new Vector3(0f, groundY + 5.2f, 0f), 8.8f, 8.8f, new Color(1f, 0.84f, 0.30f, hasArtBg ? 0.16f : 0.32f), -11);
            _palaceThroneAura = throneHaloObj.transform;

            if (!hasArtBg)
            {
                // 3. Diagonal royal light shafts streaming from high palace windows
                float[] beamXs = { -17f, -8.5f, 0f, 8.5f, 17f };
                for (int i = 0; i < beamXs.Length; i++)
                {
                    GameObject beam = CreateWorldSprite(parent, $"PalaceLightShaft_{i}", fadeUp,
                        new Vector3(beamXs[i], 3.8f, 0f), 4.2f, 17f, new Color(1f, 0.86f, 0.42f, 0.09f), -13);
                    beam.transform.rotation = Quaternion.Euler(0f, 0f, (i - 2) * -6f);
                }

                // 4. Grand Palace Upper Cornice & Vaulted Roof Trim
                CreateWorldSprite(parent, "PalaceCeilingBeam", sq, new Vector3(0f, 10.6f, 0f), 56f, 1.4f, new Color(0.14f, 0.09f, 0.08f, 0.92f), -10);
                CreateWorldSprite(parent, "PalaceCeilingGoldLine", sq, new Vector3(0f, 9.88f, 0f), 56f, 0.16f, goldRich, -9);

                // 5. Six towering golden-carved Imperial Pillars + crimson royal silk banners between them
                float[] pillarXs = { -21.5f, -14.5f, -6.5f, 6.5f, 14.5f, 21.5f };
                for (int i = 0; i < pillarXs.Length; i++)
                {
                    float px = pillarXs[i];
                    CreateWorldSprite(parent, $"PillarBase_{i}", sq, new Vector3(px, groundY + 1.2f, 0f), 2.3f, 1.2f, marbleIvory, -9);
                    CreateWorldSprite(parent, $"PillarShaft_{i}", sq, new Vector3(px, 3.0f, 0f), 1.65f, 14.2f, pillarDark, -10);
                    CreateWorldSprite(parent, $"PillarGoldFluteL_{i}", sq, new Vector3(px - 0.45f, 3.0f, 0f), 0.10f, 13.4f, new Color(1f, 0.82f, 0.28f, 0.65f), -9);
                    CreateWorldSprite(parent, $"PillarGoldFluteR_{i}", sq, new Vector3(px + 0.45f, 3.0f, 0f), 0.10f, 13.4f, new Color(1f, 0.82f, 0.28f, 0.65f), -9);
                    CreateWorldSprite(parent, $"PillarCapital_{i}", sq, new Vector3(px, 9.6f, 0f), 2.5f, 0.9f, goldRich, -9);

                    GameObject lanternPivot = new GameObject($"PalaceLanternPivot_{i}");
                    lanternPivot.transform.SetParent(parent, false);
                    lanternPivot.transform.position = new Vector3(px, 9.1f, 0f);
                    CreateWorldSprite(lanternPivot.transform, $"LanternCord_{i}", sq, new Vector3(0f, -0.7f, 0f), 0.06f, 1.4f, goldRich, -8);
                    CreateWorldSprite(lanternPivot.transform, $"LanternBody_{i}", ProceduralSprites.GetLantern(48, 64), new Vector3(0f, -1.65f, 0f), 0.95f, 1.25f, new Color(1f, 0.85f, 0.35f), -7);
                    CreateWorldSprite(lanternPivot.transform, $"LanternAura_{i}", halo, new Vector3(0f, -1.65f, 0f), 3.6f, 3.6f, goldSoft, -8);
                    _palaceLanterns.Add(lanternPivot.transform);
                }

                // Crimson royal silk banners draped between pillar bays
                float[] bannerXs = { -18f, -10.5f, 10.5f, 18f };
                for (int i = 0; i < bannerXs.Length; i++)
                {
                    float bx = bannerXs[i];
                    CreateWorldSprite(parent, $"SilkBanner_{i}", gradVert, new Vector3(bx, 5.2f, 0f), 2.1f, 7.6f, crimsonSilk, -11);
                    CreateWorldSprite(parent, $"SilkBorderL_{i}", sq, new Vector3(bx - 1.0f, 5.2f, 0f), 0.10f, 7.6f, goldRich, -10);
                    CreateWorldSprite(parent, $"SilkBorderR_{i}", sq, new Vector3(bx + 1.0f, 5.2f, 0f), 0.10f, 7.6f, goldRich, -10);
                    CreateWorldSprite(parent, $"SilkCrest_{i}", ProceduralSprites.GetCrown(96, 56), new Vector3(bx, 6.4f, 0f), 1.3f, 0.85f, goldRich, -10);
                }

                // 6. Central Stepped Dais & Grand Golden Imperial Throne (x = 0)
                CreateWorldSprite(parent, "ThroneStep1", sq, new Vector3(0f, groundY + 0.95f, 0f), 10.8f, 0.55f, marbleIvory, -8);
                CreateWorldSprite(parent, "ThroneStep2", sq, new Vector3(0f, groundY + 1.45f, 0f), 8.2f, 0.55f, marbleIvory, -8);
                CreateWorldSprite(parent, "ThroneStepCarpet", sq, new Vector3(0f, groundY + 1.20f, 0f), 4.6f, 1.15f, crimsonSilk, -7);

                CreateWorldSprite(parent, "ImperialBackGlow", halo, new Vector3(0f, groundY + 5.2f, 0f), 12f, 11f, new Color(1f, 0.78f, 0.22f, 0.22f), -12);

                // Intact Golden Throne silhouette
                CreateWorldSprite(parent, "ThroneBackPlate", ProceduralSprites.GetRoundedRect(128, 32, 8), new Vector3(0f, groundY + 4.4f, 0f), 3.8f, 5.6f, new Color(0.42f, 0.08f, 0.10f, 0.92f), -8);
                CreateWorldSprite(parent, "ThroneGoldFrame", ProceduralSprites.GetRoundedRect(128, 32, 8), new Vector3(0f, groundY + 4.4f, 0f), 4.25f, 6.0f, goldRich, -9);
                CreateWorldSprite(parent, "ThroneSeat", sq, new Vector3(0f, groundY + 2.3f, 0f), 4.8f, 1.2f, goldRich, -7);
                CreateWorldSprite(parent, "ThroneArmL", sq, new Vector3(-2.1f, groundY + 3.0f, 0f), 0.7f, 1.6f, goldRich, -7);
                CreateWorldSprite(parent, "ThroneArmR", sq, new Vector3(2.1f, groundY + 3.0f, 0f), 0.7f, 1.6f, goldRich, -7);
                CreateWorldSprite(parent, "ThroneCrownApex", ProceduralSprites.GetCrown(96, 56), new Vector3(0f, groundY + 7.7f, 0f), 3.4f, 1.9f, goldRich, -7);
                CreateWorldSprite(parent, "ThroneRoofOrnament", ProceduralSprites.GetCurvedTempleRoof(256, 96), new Vector3(0f, groundY + 9.8f, 0f), 11.5f, 3.0f, new Color(0.52f, 0.16f, 0.12f, 0.85f), -9);
            }
        }

        private void BuildPalaceRuinedVisuals(Transform parent)
        {
            // 1. Ruptured Cosmic-Chaos Sky (deep void black -> corrupted violet -> blood crimson horizon)
            GameObject sky = new GameObject("PalaceRuinedSky");
            sky.transform.SetParent(parent, false);
            sky.transform.position = new Vector3(0f, 7.5f, 15f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            Sprite skySpr = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.24f, 0.03f, 0.12f),
                new Color(0.08f, 0.02f, 0.16f),
                new Color(0.01f, 0.01f, 0.03f),
                "RuinedChaosThroneSky"
            );
            ssr.sprite = skySpr;
            ssr.sortingOrder = -16;
            SetSpriteWorldSize(sky, skySpr, 120f, 60f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            Sprite star = ProceduralSprites.GetDiamondStar(64);
            Sprite rock = ProceduralSprites.GetOrganicRockBoulder(192, 64, 7);

            Color voidPurple = new Color(0.58f, 0.18f, 0.96f);
            Color bloodCrimson = new Color(0.95f, 0.12f, 0.35f);
            Color cyberCyan = new Color(0.0f, 0.88f, 1.0f);
            Color charredStone = new Color(0.11f, 0.09f, 0.13f, 0.92f);

            // 2. Sculpted Void-Fractured Basalt Floor + V2 HDR Chaos Atmosphere & Reverse-Gravity ParticleSystem
            GameObject p2FloorRoot = new GameObject("PalaceRuinedFloorTiles");
            p2FloorRoot.transform.SetParent(parent, false);
            p2FloorRoot.transform.position = new Vector3(0f, groundY, 0f);
            ArenaVisualCraft.BuildArchitecturalFloorVisuals(p2FloorRoot.transform, parent, arenaWidth, groundY, 7, new Color(0.08f, 0.05f, 0.11f), bloodCrimson, voidPurple);
            bool hasArtBg = ArenaVisualCraft.TryMountPanoramicArtBackdrop(parent, 7, arenaWidth, groundY, new Color(0.42f, 0.06f, 0.32f, 0.24f));
            ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(parent, 7, arenaWidth, groundY, bloodCrimson, voidPurple, new Color(0.42f, 0.06f, 0.32f, 0.24f));

            CreateWorldSprite(parent, "RuinedFloorGlow", halo, new Vector3(0f, groundY + 1.0f, 0f), 38f, 3.6f, new Color(0.68f, 0.12f, 0.45f, 0.22f), -4);
            for (int i = -4; i <= 4; i++)
            {
                float vx = i * 5.2f;
                Color veinCol = (i % 2 == 0) ? new Color(0.95f, 0.16f, 0.40f, 0.65f) : new Color(0.0f, 0.85f, 1.0f, 0.45f);
                CreateWorldSprite(parent, $"FloorCrackVein_{i + 4}", sq, new Vector3(vx, groundY + 0.35f, 0f), 2.8f, 0.08f, veinCol, -1);
            }

            // Giant Chaos Astral Eclipse Vortex (Kenney 512x512 HDR Additive Bloom — kept transparent over art backdrop)
            Color outerCol = GraphicsPipelineBootstrap.ToHDRColor(voidPurple, hasArtBg ? 1.15f : 1.35f);
            outerCol.a = hasArtBg ? 0.34f : 1f;
            GameObject outerRing = CreateWorldSprite(parent, "RuinedCoreRingOuter", ArtAssetLoader.LoadKenneyVfxSprite("magic_04") ?? ProceduralSprites.GetBaguaRing(128),
                new Vector3(0f, groundY + 6.0f, 0f), 13.5f, 13.5f, outerCol, -12);
            outerRing.GetComponent<SpriteRenderer>().sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            _ruinedCoreRingOuter = outerRing.transform;

            Color innerCol = GraphicsPipelineBootstrap.ToHDRColor(bloodCrimson, hasArtBg ? 1.20f : 1.45f);
            innerCol.a = hasArtBg ? 0.36f : 1f;
            GameObject innerRing = CreateWorldSprite(parent, "RuinedCoreRingInner", ArtAssetLoader.LoadKenneyVfxSprite("twirl_03") ?? ProceduralSprites.GetRing(128, 0.12f),
                new Vector3(0f, groundY + 6.0f, 0f), 8.8f, 8.8f, innerCol, -11);
            innerRing.GetComponent<SpriteRenderer>().sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            _ruinedCoreRingInner = innerRing.transform;

            if (!hasArtBg)
            {
                // Procedural starfield, sky rifts, broken columns & split throne fallback when art backdrop is unavailable
                for (int i = 0; i < 44; i++)
                {
                    float sx = -27f + ((i * 41) % 54);
                    float sy = -1.2f + ((i * 17) % 14);
                    float sz = 0.16f + (i % 3) * 0.11f;
                    Color starCol = (i % 3 == 0) ? new Color(1f, 0.45f, 0.65f, 0.65f) : new Color(0.75f, 0.88f, 1f, 0.60f);
                    CreateWorldSprite(parent, $"VoidStar_{i}", star, new Vector3(sx, sy, 0f), sz, sz, starCol, -15);
                }

                float[] riftXs = { -19f, -10.5f, -3.5f, 4.5f, 12.5f, 20f };
                for (int i = 0; i < riftXs.Length; i++)
                {
                    GameObject rift = CreateWorldSprite(parent, $"SkyRift_{i}", ProceduralSprites.GetSlashCrescent(128),
                        new Vector3(riftXs[i], 5.8f + (i % 2) * 1.8f, 0f), 1.4f, 6.5f,
                        (i % 2 == 0) ? new Color(0.95f, 0.18f, 0.45f, 0.25f) : new Color(0.62f, 0.25f, 1f, 0.25f), -14);
                    rift.transform.rotation = Quaternion.Euler(0f, 0f, (i % 2 == 0) ? 18f : -22f);
                    _ruinedLightningFlickers.Add(rift.GetComponent<SpriteRenderer>());
                }

                float[] pillarXs = { -21.5f, -14.5f, -6.5f, 6.5f, 14.5f, 21.5f };
                float[] brokenHeights = { 8.4f, 6.2f, 5.0f, 5.4f, 7.0f, 8.0f };
                float[] tiltAngles = { 6f, -9f, 12f, -11f, 8f, -7f };
                for (int i = 0; i < pillarXs.Length; i++)
                {
                    float px = pillarXs[i];
                    float h = brokenHeights[i];
                    GameObject pBase = new GameObject($"RuinedPillar_{i}");
                    pBase.transform.SetParent(parent, false);
                    pBase.transform.position = new Vector3(px, groundY + 0.7f, 0f);
                    pBase.transform.rotation = Quaternion.Euler(0f, 0f, tiltAngles[i]);

                    CreateWorldSprite(pBase.transform, $"RPillarBody_{i}", sq, new Vector3(0f, h * 0.5f, 0f), 1.65f, h, charredStone, -10);
                    CreateWorldSprite(pBase.transform, $"RPillarCyberCore_{i}", sq, new Vector3(0f, h * 0.52f, 0f), 0.18f, h * 0.82f, new Color(cyberCyan.r, cyberCyan.g, cyberCyan.b, 0.58f), -9);
                    CreateWorldSprite(pBase.transform, $"RPillarVoidCrack_{i}", sq, new Vector3(0.32f, h * 0.65f, 0f), 0.10f, h * 0.55f, new Color(bloodCrimson.r, bloodCrimson.g, bloodCrimson.b, 0.70f), -9);
                    CreateWorldSprite(pBase.transform, $"RPillarTopSpark_{i}", halo, new Vector3(0f, h, 0f), 2.2f, 1.4f, new Color(0.85f, 0.25f, 0.95f, 0.35f), -9);
                }

                CreateWorldSprite(parent, "RuinedCoreBackdropGlow", ArtAssetLoader.LoadKenneyVfxSprite("flare_01") ?? halo, new Vector3(0f, groundY + 6.0f, 0f), 19f, 16f, new Color(0.65f, 0.14f, 0.88f, 0.42f), -13);
                CreateWorldSprite(parent, "RuinedEclipseCore", ProceduralSprites.GetCircle(128),
                    new Vector3(0f, groundY + 6.0f, 0f), 3.6f, 3.6f, new Color(0.03f, 0.01f, 0.06f, 0.95f), -10);

                GameObject throneLeft = CreateWorldSprite(parent, "SplitThroneLeft", ProceduralSprites.GetRoundedRect(128, 32, 8),
                    new Vector3(-2.3f, groundY + 3.4f, 0f), 2.1f, 4.8f, new Color(0.45f, 0.34f, 0.16f, 0.88f), -8);
                throneLeft.transform.rotation = Quaternion.Euler(0f, 0f, 16f);

                GameObject throneRight = CreateWorldSprite(parent, "SplitThroneRight", ProceduralSprites.GetRoundedRect(128, 32, 8),
                    new Vector3(2.4f, groundY + 3.3f, 0f), 2.1f, 4.6f, new Color(0.45f, 0.34f, 0.16f, 0.88f), -8);
                throneRight.transform.rotation = Quaternion.Euler(0f, 0f, -19f);

                Vector2[] debrisCoords = {
                    new Vector2(-18.5f, 4.6f), new Vector2(-12.2f, 6.2f), new Vector2(-8.0f, 3.8f),
                    new Vector2(-4.8f, 7.5f), new Vector2(4.8f, 7.3f), new Vector2(8.4f, 4.0f),
                    new Vector2(12.8f, 6.0f), new Vector2(18.8f, 4.8f), new Vector2(-16.0f, 1.8f), new Vector2(16.0f, 1.9f)
                };
                for (int i = 0; i < debrisCoords.Length; i++)
                {
                    float w = 1.6f + (i % 3) * 0.7f;
                    float h = 0.75f + (i % 2) * 0.45f;
                    Color dCol = (i % 3 == 0) ? new Color(0.55f, 0.42f, 0.18f, 0.78f) : new Color(0.16f, 0.12f, 0.22f, 0.85f);
                    GameObject slab = CreateWorldSprite(parent, $"FloatingDebris_{i}", rock,
                        new Vector3(debrisCoords[i].x, debrisCoords[i].y, 0f), w, h, dCol, -9);
                    _ruinedFloatingDebris.Add(slab.transform);
                    _ruinedDebrisBasePos.Add(slab.transform.localPosition);
                }
            }
        }

        private void BuildStoryGround(Transform parent, float width, Color baseCol, Color trimCol, Color accentCol, int themeId = 1)
        {
            GameObject ground = new GameObject("StoryMainGround");
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, groundY, 0f);
            ground.transform.localScale = Vector3.one;

            var col = ground.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, 1.4f);

            // Sculpted V2 architectural stone/metal/marble tiles + HDR rim trim on child objects (BoxCollider2D untouched!)
            ArenaVisualCraft.BuildArchitecturalFloorVisuals(ground.transform, parent, width, groundY, themeId, baseCol, trimCol, accentCol);
            CreateWorldSprite(parent, "StoryGroundGlow", ProceduralSprites.GetGlowHalo(128), new Vector3(0f, groundY + 0.72f, 0f), width * 0.7f, 1.4f, new Color(accentCol.r, accentCol.g, accentCol.b, 0.14f), -3);
        }

        private void BuildStoryOneWayPlatform(Transform parent, string name, float x, float y, float width, float height, Color bodyCol, Color trimCol, int themeId = 1)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(parent, false);
            plat.transform.position = new Vector3(x, y, 0f);
            plat.transform.localScale = Vector3.one;

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.usedByEffector = true;

            var eff = plat.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 165f;
            eff.useSideBounce = false;
            eff.useSideFriction = false;
            oneWayPlatforms.Add(col);

            // Sculpted V2 carved platform deck + HDR rim edge strictly on children while root keeps localScale = (1,1,1)
            ArenaVisualCraft.BuildArchitecturalPlatformVisuals(plat.transform, width, height, themeId, bodyCol, trimCol);
        }

        private GameObject CreateWorldSprite(Transform parent, string name, Sprite sprite, Vector3 localPos, float worldW, float worldH, Color color, int sortingOrder)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            SetSpriteWorldSize(obj, sprite, worldW, worldH);
            return obj;
        }
    }
}
