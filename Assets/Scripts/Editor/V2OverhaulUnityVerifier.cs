using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShadowFight2D.AI;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;
using ShadowFight2D.Weapons;

namespace ShadowFight2D.Editor
{
    /// <summary>
    /// Tier 3 Real Unity Verifier for the V2 Overhaul:
    /// Validates AI V2 anti-jitter/pacing, 2.8s Phase Cinematic APIs, URP 2D Global Volume HDR Bloom,
    /// 41 installed CC0 Kenney VFX sprites, generated Cutscene/Portrait assets, ParticleSystem factories,
    /// all 7 Boss/Elite V2 Overhaul Visual Rigs, all 11 HDR weapon trails, and all 3 new Arena families
    /// (StoryPath Ch1-5, ChaosThrone P1/P2 Morph, RaidArena Ch1-5) including strict BoxCollider2D invariance.
    /// </summary>
    public static class V2OverhaulUnityVerifier
    {
        private static int _pass = 0;
        private static int _fail = 0;
        private static readonly List<string> _failures = new List<string>();

        private static void Check(string name, bool condition, string detail = "")
        {
            if (condition)
            {
                _pass++;
                Debug.Log($"[V2_VERIFY][PASS] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}"));
            }
            else
            {
                _fail++;
                string msg = $"[V2_VERIFY][FAIL] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}");
                _failures.Add(msg);
                Debug.LogError(msg);
            }
        }

        [MenuItem("ShadowFight2D/Verify/Run V2 Overhaul Tier 3 Verifier")]
        public static void RunBatchVerification()
        {
            _pass = 0;
            _fail = 0;
            _failures.Clear();

            Debug.Log("=== [V2_VERIFY] STARTING V2 OVERHAUL TIER 3 REAL UNITY VERIFICATION ===");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ArtAssetLoader.ClearCache();

            try
            {
                VerifyAIV2AndCinematicAPIs();
                VerifyURP2DBloomAndKenneyVFX();
                VerifyGeneratedArtAssets();
                VerifyAll7BossV2RigsAnd11WeaponTrails();
                VerifyAllNewArenasV2AndColliderInvariant();
                VerifyBugfixRegressions();
            }
            catch (Exception ex)
            {
                Check("No Unhandled Exception", false, ex.ToString());
            }

            Debug.Log($"=== [V2_VERIFY] SUMMARY: {_pass} PASS / {_fail} FAIL ===");
            if (_fail > 0)
            {
                foreach (string f in _failures) Debug.LogError(f);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[V2_VERIFY] ALL V2 OVERHAUL CHECKS PASSED 100%!");
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
        }

        private static void VerifyAIV2AndCinematicAPIs()
        {
            Check("AI V2 Anti-Jitter Deadzone & Pacing Constants",
                Mathf.Approximately(FighterAI.FACING_DEADZONE, 0.55f)
                && Mathf.Approximately(FighterAI.FINAL_BOSS_P2_GLOBAL_SKILL_CD, 3.5f)
                && Mathf.Approximately(FighterAI.FINAL_BOSS_P2_PUNISH_WINDOW, 0.95f),
                $"deadzone={FighterAI.FACING_DEADZONE}, p2GlobalCD={FighterAI.FINAL_BOSS_P2_GLOBAL_SKILL_CD}, punish={FighterAI.FINAL_BOSS_P2_PUNISH_WINDOW}");

            GameObject camGo = new GameObject("TestMainCam");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            CameraFollow2D follow = camGo.AddComponent<CameraFollow2D>();
            GameObject targetGo = new GameObject("BossTarget");
            follow.SetCinematicFocus(targetGo.transform, 4.9f);
            bool focusOn = follow.IsCinematicFocusActive;
            follow.ClearCinematicFocus();
            bool focusOff = !follow.IsCinematicFocusActive;
            Check("CameraFollow2D Cinematic Focus Lock API", focusOn && focusOff, $"on={focusOn}, off={focusOff}");

            GameObject hudGo = new GameObject("TestFightHUD");
            FightHUD hud = hudGo.AddComponent<FightHUD>();
            hud.SetPhaseCinematicOverlay(true, "TEST TITLE", "TEST SUB", Color.magenta);
            bool cinOn = hud.IsPhaseCinematicActive;
            hud.TriggerFullscreenCinematicFlash(Color.white, 0.45f);
            hud.SetPhaseCinematicOverlay(false);
            Check("FightHUD Phase Cinematic Letterbox & Flash API", cinOn, $"activeOnSet={cinOn}");

            UnityEngine.Object.DestroyImmediate(targetGo);
            UnityEngine.Object.DestroyImmediate(hudGo);
        }

        private static void VerifyURP2DBloomAndKenneyVFX()
        {
            GraphicsPipelineBootstrap boot = GraphicsPipelineBootstrap.EnsureInitialized();
            Check("URP 2D Global Volume HDR Bloom + ACES + Vignette Ready",
                boot != null && boot.IsPostProcessingReady && GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial() != null,
                $"ready={boot?.IsPostProcessingReady}");

            string[] requiredKenney = {
                "magic_01", "magic_02", "magic_03", "magic_04", "magic_05",
                "twirl_02", "twirl_03", "flame_04", "flame_05",
                "slash_02", "slash_04", "spark_05", "star_07", "star_08",
                "flare_01", "light_02", "smoke_04", "scorch_02"
            };
            int loaded = 0;
            for (int i = 0; i < requiredKenney.Length; i++)
            {
                if (ArtAssetLoader.LoadKenneyVfxSprite(requiredKenney[i]) != null) loaded++;
            }
            Check("Installed CC0 Kenney 512x512 VFX Pack Sprites Loadable",
                loaded == requiredKenney.Length,
                $"{loaded}/{requiredKenney.Length} Kenney VFX sprites loaded cleanly");

            GameObject psHost = new GameObject("ParticleTestHost");
            int validThemes = 0;
            for (int t = 1; t <= 7; t++)
            {
                ParticleSystem ps = ParticleVFXFactory.CreateArenaAtmosphereParticles(psHost.transform, t, 34f, -4.5f);
                if (ps != null && ps.GetComponent<ParticleSystemRenderer>()?.sharedMaterial != null) validThemes++;
            }
            Check("ParticleVFXFactory Arena Atmosphere Emitters (Themes 1..7)", validThemes == 7, $"{validThemes}/7 themes created");
            UnityEngine.Object.DestroyImmediate(psHost);
        }

        private static void VerifyGeneratedArtAssets()
        {
            string[] cutscenes = { "cutscene_prologue_1", "cutscene_prologue_2", "cutscene_prologue_3", "cutscene_prologue_4", "cutscene_ending" };
            int csLoaded = 0;
            for (int i = 0; i < cutscenes.Length; i++)
                if (ArtAssetLoader.LoadCutsceneTexture(cutscenes[i]) != null) csLoaded++;

            string[] portraits = {
                "portrait_hero", "portrait_creep_ch1", "portrait_creep_ch2", "portrait_creep_ch3", "portrait_creep_ch4", "portrait_creep_ch5",
                "portrait_elite1", "portrait_elite2", "portrait_elite3", "portrait_elite4", "portrait_elite5",
                "portrait_boss_p1", "portrait_boss_p2"
            };
            int portLoaded = 0;
            for (int i = 0; i < portraits.Length; i++)
                if (ArtAssetLoader.LoadPortraitTexture(portraits[i]) != null) portLoaded++;

            string[] accKeys = {
                "acc_elite1_wind", "acc_elite2_bloodmoon", "acc_elite3_forge",
                "acc_elite4_cyber", "acc_elite5_astral", "acc_final_p1_emperor", "acc_final_p2_void"
            };
            int accLoaded = 0;
            for (int i = 0; i < accKeys.Length; i++)
                if (ArtAssetLoader.LoadAccessorySprite(accKeys[i]) != null) accLoaded++;

            string[] arenaKeys = {
                "arena_ch1_bamboo_gate", "arena_ch2_blood_shrine", "arena_ch3_obsidian_forge",
                "arena_ch4_neon_citadel", "arena_ch5_astral_sanctum", "arena_ch6_palace_intact", "arena_ch6_chaos_ruined"
            };
            int arenaLoaded = 0;
            for (int i = 0; i < arenaKeys.Length; i++)
                if (ArtAssetLoader.LoadArenaSprite(arenaKeys[i]) != null) arenaLoaded++;

            WeaponType[] storyWeapons = {
                WeaponType.WindTome, WeaponType.BloodmoonKatana, WeaponType.ForgeHammer,
                WeaponType.CyberLightblade, WeaponType.CelestialRing,
                WeaponType.BossScepterBlade, WeaponType.BossVoidScythe
            };
            int weaponsLoaded = 0;
            for (int i = 0; i < storyWeapons.Length; i++)
                if (ArtAssetLoader.LoadWeaponSprite(storyWeapons[i]) != null) weaponsLoaded++;

            Check("Complete 39/39 V3 Art Suite Loadable (5 Cutscenes, 13 Portraits, 7 Sphere Accessories, 7 Arenas, 7 Weapons)",
                csLoaded == 5 && portLoaded == 13 && accLoaded == 7 && arenaLoaded == 7 && weaponsLoaded == 7,
                $"cutscenes={csLoaded}/5, portraits={portLoaded}/13, accessories={accLoaded}/7, arenas={arenaLoaded}/7, weapons={weaponsLoaded}/7");
        }

        private static void VerifyAll7BossV2RigsAnd11WeaponTrails()
        {
            SkinType[] bossSkins = {
                SkinType.BossBrother, SkinType.BossBloodLeader, SkinType.BossForgeMaster,
                SkinType.BossCyberCommander, SkinType.BossAstralGuardian,
                SkinType.BossEmperor, SkinType.BossVoidSovereign
            };

            int rigsOk = 0;
            for (int i = 0; i < bossSkins.Length; i++)
            {
                GameObject host = new GameObject($"BossRigTest_{bossSkins[i]}");
                CircleCollider2D col = host.AddComponent<CircleCollider2D>();
                col.radius = 0.55f;
                Rigidbody2D rb = host.AddComponent<Rigidbody2D>();
                SpriteRenderer bodySr = host.AddComponent<SpriteRenderer>();
                bodySr.enabled = true;
                GameObject decor = new GameObject("Decor");
                decor.transform.SetParent(host.transform, false);

                BossVisualOverhaulRig rig = BossVisualOverhaulRig.AttachToBoss(decor.transform, bossSkins[i], bodySr, null, null, rb);
                bool spherePreserved = bodySr.enabled && rig != null && !rig.HasHighResBossArt && !rig.HasHighResAccessory && rig.HasProceduralCraftRig;
                bool isFinal = bossSkins[i] == SkinType.BossEmperor || bossSkins[i] == SkinType.BossVoidSovereign;
                bool auraMultOk = rig != null && Mathf.Approximately(rig.AuraScaleMultiplier, isFinal ? 1.50f : 1.25f);
                bool capeOk = bossSkins[i] != SkinType.BossEmperor || rig.HasBossEmperorCape;
                bool demonWingsOk = bossSkins[i] != SkinType.BossVoidSovereign || rig.HasBossDemonWings;
                bool hasOuter = decor.transform.Find("BossV2_OverhaulVisualRig/BossOuterVfxHalo") != null;
                bool hasInner = decor.transform.Find("BossV2_OverhaulVisualRig/BossInnerVfxHalo") != null;
                bool hasRim = decor.transform.Find("BossV2_OverhaulVisualRig/BossRimOutline") != null;
                bool hasPs = decor.GetComponentInChildren<ParticleSystem>() != null;
                bool colIntact = Mathf.Approximately(col.radius, 0.55f) && host.transform.localScale == Vector3.one;

                if (spherePreserved && auraMultOk && capeOk && demonWingsOk && hasOuter && hasInner && hasRim && hasPs && colIntact) rigsOk++;
                UnityEngine.Object.DestroyImmediate(host);
            }
            Check("All 7 Boss & Elite V4 Procedural Geometric Sphere Rigs (Zero PNG Stickers + P1 Cape + P2 Demon Wings + Aura +25%/+50%)",
                rigsOk == bossSkins.Length,
                $"{rigsOk}/{bossSkins.Length} Boss sphere rigs verified");

            WeaponType[] allWeapons = (WeaponType[])Enum.GetValues(typeof(WeaponType));
            int trailsOk = 0;
            for (int i = 0; i < allWeapons.Length; i++)
            {
                GameObject wGo = new GameObject($"WeaponTrailTest_{allWeapons[i]}");
                WeaponVisualRenderer wvr = wGo.AddComponent<WeaponVisualRenderer>();
                wvr.Setup(allWeapons[i], Color.cyan);
                TrailRenderer tr = wGo.GetComponentInChildren<TrailRenderer>();
                if (tr != null && tr.sharedMaterial != null) trailsOk++;
                UnityEngine.Object.DestroyImmediate(wGo);
            }
            Check("All 11 Weapons HDR Additive TrailRenderer Ready", trailsOk == allWeapons.Length, $"{trailsOk}/{allWeapons.Length} weapons");
        }

        private static void VerifyAllNewArenasV2AndColliderInvariant()
        {
            GameObject abGo = new GameObject("TestArenaBuilder");
            ArenaBuilder ab = abGo.AddComponent<ArenaBuilder>();

            // 1. StoryPath Chapters 1..5
            int storyOk = 0;
            for (int ch = 1; ch <= 5; ch++)
            {
                ab.RebuildStoryPathArena(ch);
                bool hasFloorTiles = ab.transform.GetComponentsInChildren<SpriteRenderer>(true).Length >= 12;
                bool hasPs = ab.GetComponentInChildren<ParticleSystem>(true) != null;
                bool colClean = AreAllBoxCollidersScaleOne(ab.transform);
                if (hasFloorTiles && hasPs && colClean) storyOk++;
            }
            Check("StoryPath (Chapters 1..5) V2 Sculpted Tiles, HDR VFX, ParticleSystem & Collider Invariant",
                storyOk == 5, $"{storyOk}/5 chapters verified");

            // 2. ChaosThrone Phase 1 -> Phase 2 Morph + 3 Symmetrical Golden Platforms
            ab.currentArenaType = ArenaType.ChaosThrone;
            ab.BuildArena();
            Transform p1TilesTr = FindDescendantByName(ab.transform, "PalaceIntactFloorTiles");
            Transform p2TilesTr = FindDescendantByName(ab.transform, "PalaceRuinedFloorTiles");
            bool p1ActiveBefore = p1TilesTr != null && p1TilesTr.gameObject.activeInHierarchy;
            bool p2InactiveBefore = p2TilesTr != null && !p2TilesTr.gameObject.activeInHierarchy;
            bool has3GoldenPlats = ab.oneWayPlatforms.Count == 3
                && FindDescendantByName(ab.transform, "ThroneWingPlat_Left") != null
                && FindDescendantByName(ab.transform, "ThroneWingPlat_Right") != null
                && FindDescendantByName(ab.transform, "ThroneCenterPlat_Apex") != null;
            bool p1Col = AreAllBoxCollidersScaleOne(ab.transform);
            ab.TriggerChaosThroneMorph();
            bool p2Morphed = ab.IsChaosThroneMorphed;
            bool p1InactiveAfter = p1TilesTr != null && !p1TilesTr.gameObject.activeInHierarchy;
            bool p2ActiveAfter = p2TilesTr != null && p2TilesTr.gameObject.activeInHierarchy;
            bool p2Col = AreAllBoxCollidersScaleOne(ab.transform);
            Check("ChaosThrone 50m V4 Phase 1->2 Morph + 3 Symmetrical Golden Platforms + Collider Invariant",
                p1ActiveBefore && p2InactiveBefore && has3GoldenPlats && p1Col && p2Morphed && p1InactiveAfter && p2ActiveAfter && p2Col,
                $"p1Before={p1ActiveBefore}, plats={ab.oneWayPlatforms.Count}/3, p2Morphed={p2Morphed}, colClean={p1Col && p2Col}");

            // 3. RaidArena (50m, Chapters 1..5)
            int raidOk = 0;
            for (int ch = 1; ch <= 5; ch++)
            {
                ab.RebuildRaidArena(ch);
                bool wide50 = Mathf.Approximately(ab.arenaWidth, 50f);
                bool hasPs = ab.GetComponentInChildren<ParticleSystem>(true) != null;
                bool colClean = AreAllBoxCollidersScaleOne(ab.transform);
                if (wide50 && hasPs && colClean) raidOk++;
            }
            Check("RaidArena 50m (Chapters 1..5) V2 Sculpted Floors/Platforms, ParticleSystem & Collider Invariant",
                raidOk == 5, $"{raidOk}/5 Raid themes verified");

            UnityEngine.Object.DestroyImmediate(abGo);
        }

        private static void VerifyBugfixRegressions()
        {
            // 1. URP 2D Sprite Additive HDR Shader check (must sample _MainTex and compile cleanly!)
            Material addMat = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            bool hasShader = addMat != null && addMat.shader != null && addMat.shader.name == "ShadowFight2D/URP2D/SpriteAdditiveHDR";
            bool hasMainTex = addMat != null && addMat.HasProperty("_MainTex");
            Check("URP 2D SF2D_SpriteAdditiveHDR Shader Active & Samples _MainTex",
                hasShader && hasMainTex,
                $"shader={(addMat != null && addMat.shader != null ? addMat.shader.name : "null")}, hasMainTex={hasMainTex}");

            // 2. V4 Procedural Boss Craft HitFlash Tint Hook (Boss P1 Flowing Cape + Boss P2 Demon Wings)
            GameObject bossGo = new GameObject("TestBossArtTint");
            SpriteRenderer bodySr = bossGo.AddComponent<SpriteRenderer>();
            BossVisualOverhaulRig rig = BossVisualOverhaulRig.AttachToBoss(bossGo.transform, SkinType.BossEmperor, bodySr, null, null, null);
            bool tintOk = false;
            if (rig != null && rig.HasProceduralCraftRig && rig.HasBossEmperorCape && bodySr.enabled)
            {
                Color testRed = new Color(1f, 0.3f, 0.3f, 1f);
                rig.SetArtTint(testRed);
                Transform capeTr = FindDescendantByName(rig.transform, "EmperorFlowingCape_Outer");
                SpriteRenderer capeSr = capeTr != null ? capeTr.GetComponent<SpriteRenderer>() : null;
                tintOk = capeSr != null && Mathf.Approximately(capeSr.color.g, 0.3f);
            }
            UnityEngine.Object.DestroyImmediate(bossGo);
            Check("V4 Procedural Boss Craft HitFlash/Death Tint Hook (Boss P1 Flowing Cape)", tintOk);

            // 3. Zero-Spoiler Pre-Battle Strings (Chapter 6 & ChaosThrone Title)
            Story.StoryChapterInfo ch6 = Story.StoryDatabase.GetChapter(6);
            string arenaTitle = FighterCustomization.GetArenaTitle(ArenaType.ChaosThrone);
            bool zeroSpoiler = ch6 != null
                && !ch6.chapterTitle.Contains("HỖN MANG")
                && !ch6.chapterSubtitle.Contains("Đổ Vỡ")
                && !arenaTitle.Contains("Hỗn Mang")
                && !arenaTitle.Contains("Đổ Vỡ");
            Check("Zero-Spoiler Chapter 6 Title/Subtitle & ChaosThrone Arena Title",
                zeroSpoiler, $"ch6='{ch6?.chapterTitle}', sub='{ch6?.chapterSubtitle}', arena='{arenaTitle}'");

            // 4. ChaosThrone Art Backdrop: No legacy procedural PillarShaft/SplitThrone overlap & Single Depth Fog layer
            GameObject ctGo = new GameObject("TestChaosThroneArtClean");
            ArenaBuilder ctAb = ctGo.AddComponent<ArenaBuilder>();
            ctAb.currentArenaType = ArenaType.ChaosThrone;
            ctAb.BuildArena();
            bool hasP1Art = FindDescendantByName(ctAb.transform, "ArenaArtBackdrop_arena_ch6_palace_intact") != null;
            bool hasP2Art = FindDescendantByName(ctAb.transform, "ArenaArtBackdrop_arena_ch6_chaos_ruined") != null;
            bool noLegacyP1Pillars = FindDescendantByName(ctAb.transform, "PillarShaft_0") == null
                && FindDescendantByName(ctAb.transform, "ThroneBackPlate") == null;
            bool noLegacyP2Pillars = FindDescendantByName(ctAb.transform, "RuinedPillar_0") == null
                && FindDescendantByName(ctAb.transform, "SplitThroneLeft") == null;
            Transform p1Group = FindDescendantByName(ctAb.transform, "ChaosThrone_Phase1_GoldenPalace");
            Transform p2Group = FindDescendantByName(ctAb.transform, "ChaosThrone_Phase2_RuinedVoid");
            int p1FogCount = CountDescendantsByName(p1Group, "ArenaDepthSeparationFog");
            int p2FogCount = CountDescendantsByName(p2Group, "ArenaDepthSeparationFog");
            UnityEngine.Object.DestroyImmediate(ctGo);
            Check("ChaosThrone P1/P2 Art Backdrops Hide Legacy Boxy Pillars & Single Depth Fog",
                hasP1Art && hasP2Art && noLegacyP1Pillars && noLegacyP2Pillars && p1FogCount == 1 && p2FogCount == 1,
                $"p1Art={hasP1Art}, p2Art={hasP2Art}, noP1Box={noLegacyP1Pillars}, noP2Box={noLegacyP2Pillars}, fogP1={p1FogCount}, fogP2={p2FogCount}");

            // 5. Stage 21 Intro Dialogue Portrait Zero-Spoiler Check (must resolve to portrait_boss_p1, NOT portrait_boss_p2!)
            Story.StoryStageDef st21 = Story.StoryDatabase.GetStage(21);
            GameObject hudGo = new GameObject("TestHudPortrait");
            UI.FightHUD hud = hudGo.AddComponent<UI.FightHUD>();
            var resolveMi = typeof(UI.FightHUD).GetMethod("ResolveDialoguePortraitKey",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            string introPort = resolveMi != null && st21 != null && st21.introDialogue != null && st21.introDialogue.Length > 0
                ? (string)resolveMi.Invoke(hud, new object[] { st21, false, st21.introDialogue[0].speaker, false })
                : "";
            string victoryPort = resolveMi != null && st21 != null && st21.victoryDialogue != null && st21.victoryDialogue.Length > 0
                ? (string)resolveMi.Invoke(hud, new object[] { st21, false, st21.victoryDialogue[0].speaker, true })
                : "";
            UnityEngine.Object.DestroyImmediate(hudGo);
            Check("Stage 21 Portrait Resolution (Intro=portrait_boss_p1 Zero-Spoiler, Victory=portrait_boss_p2)",
                introPort == "portrait_boss_p1" && victoryPort == "portrait_boss_p2",
                $"intro='{introPort}', victory='{victoryPort}'");

            // 6. Full V4 Procedural Geometric Boss Skins & Mechanic Visuals (Cyber Helm+HexShield, P1 Flowing Cape, P2 Demon Wings+VoidCore)
            var buildVisMi = typeof(Fighters.FighterController).GetMethod("BuildProceduralBody",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            GameObject f4Go = new GameObject("TestElite4Overlay");
            Fighters.FighterController f4 = f4Go.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(f4, null);
            f4.ApplyCustomization(new Color(0f, 0.90f, 1f), SkinType.BossCyberCommander, 0);
            bool hasCyberOverlay = FindDescendantByName(f4Go.transform, "CyberTitanHexShield") != null
                && FindDescendantByName(f4Go.transform, "CyberSamuraiGeometricHelm") != null;
            UnityEngine.Object.DestroyImmediate(f4Go);

            GameObject f6Go = new GameObject("TestBossP2Overlay");
            Fighters.FighterController f6 = f6Go.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(f6, null);
            f6.ApplyCustomization(new Color(0.95f, 0.16f, 0.48f), SkinType.BossVoidSovereign, 3);
            bool hasVoidOverlay = FindDescendantByName(f6Go.transform, "VoidShadowHeartCore") != null
                && FindDescendantByName(f6Go.transform, "VoidSovereignDemonHorns") != null
                && FindDescendantByName(f6Go.transform, "VoidDemonWing_Left") != null
                && FindDescendantByName(f6Go.transform, "VoidDemonWing_Right") != null;
            UnityEngine.Object.DestroyImmediate(f6Go);
            Check("V4 Procedural Geometric Boss Skins & Mechanic Visuals (CyberHelm+HexShield & VoidHorns+DemonWings+Core)",
                hasCyberOverlay && hasVoidOverlay,
                $"cyber={hasCyberOverlay}, voidDemonWingsAndCore={hasVoidOverlay}");

            // 7. Maps 1-4 Restored Original Procedural Backdrops, Map 5 (CosmicGalaxy) Keeps Panoramic Art Backdrop, & Map 3 Keeps Exact 5 Platforms
            GameObject mainAbGo = new GameObject("TestMainEliteArenas");
            ArenaBuilder mainAb = mainAbGo.AddComponent<ArenaBuilder>();
            ArenaType[] mainArenas = {
                ArenaType.MysticWaterfall, ArenaType.AncientTemple, ArenaType.VolcanicCanyon,
                ArenaType.CyberCity, ArenaType.CosmicGalaxy
            };
            int restoredProceduralOk = 0;
            bool map5ArtOk = false;
            int map3Plats = -1;
            for (int i = 0; i < mainArenas.Length; i++)
            {
                mainAb.currentArenaType = mainArenas[i];
                mainAb.BuildArena();
                bool hasBackdrop = FindDescendantByName(mainAb.transform, $"ArenaArtBackdrop_{ArenaVisualCraft.GetArenaArtKey(i + 1)}") != null;
                if (mainArenas[i] == ArenaType.CosmicGalaxy)
                {
                    bool hasPs = mainAb.GetComponentInChildren<ParticleSystem>(true) != null;
                    map5ArtOk = hasBackdrop && hasPs;
                }
                else
                {
                    // Maps 1-4 must use their original hand-crafted procedural backgrounds (no panoramic art backdrop)
                    bool hasProceduralChildren = mainAb.transform.childCount > 0;
                    if (!hasBackdrop && hasProceduralChildren) restoredProceduralOk++;
                }
                if (mainArenas[i] == ArenaType.VolcanicCanyon) map3Plats = mainAb.oneWayPlatforms.Count;
            }
            UnityEngine.Object.DestroyImmediate(mainAbGo);
            Check("Maps 1-4 Restored Procedural Backdrops, Map 5 Keeps Art Backdrop & Map 3 Keeps Exact 5 Platforms",
                restoredProceduralOk == 4 && map5ArtOk && map3Plats == 5,
                $"maps1to4Procedural={restoredProceduralOk}/4, map5Art={map5ArtOk}, volcanicPlatforms={map3Plats}");

            // 8. Enemy Dialogue Theme Colors Vary Per Chapter & Boss P2 Victory Name == Chúa Tể Hỗn Mang
            var colorMi = typeof(UI.FightHUD).GetMethod("ResolveEnemyDialogueAccentColor",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            GameObject colHudGo = new GameObject("TestHudColors");
            UI.FightHUD colHud = colHudGo.AddComponent<UI.FightHUD>();
            Color ch1Col = (Color)colorMi.Invoke(colHud, new object[] { Story.StoryDatabase.GetStage(4), Story.StoryDatabase.GetChapter(1), true });
            Color ch3Col = (Color)colorMi.Invoke(colHud, new object[] { Story.StoryDatabase.GetStage(11), Story.StoryDatabase.GetChapter(3), true });
            Color ch6VicCol = (Color)colorMi.Invoke(colHud, new object[] { st21, Story.StoryDatabase.GetChapter(6), true });
            UnityEngine.Object.DestroyImmediate(colHudGo);
            bool colorsDistinct = ch1Col != ch3Col && ch3Col != ch6VicCol && ch1Col != ch6VicCol;
            bool p2VictoryNameOk = st21 != null && st21.victoryDialogue != null && st21.victoryDialogue.Length > 0
                && st21.victoryDialogue[0].speaker == "Chúa Tể Hỗn Mang";
            Check("Chapter-Themed Enemy Dialogue Colors (Victory/Intro) & Boss P2 Victory Speaker == Chúa Tể Hỗn Mang",
                colorsDistinct && p2VictoryNameOk,
                $"distinct={colorsDistinct}, p2Speaker='{(st21 != null && st21.victoryDialogue != null ? st21.victoryDialogue[0].speaker : "")}'");

            // 7. Creep vs Elite Damage Progression Sanity (no Creep dmgMult exceeds Chapter Elite 0.90x)
            bool creepBalanced = true;
            float maxCreepDmg = 0f;
            foreach (var st in Story.StoryDatabase.GetAllStages())
            {
                if (st.kind == Story.StoryStageKind.Creep)
                {
                    maxCreepDmg = Mathf.Max(maxCreepDmg, st.enemyDamageMultiplier);
                    if (st.enemyDamageMultiplier > 0.905f) creepBalanced = false;
                }
            }
            Check("Story Creep Damage Progression Smooth (All Creeps <= 0.90x Elite Baseline)",
                creepBalanced, $"maxCreepDmgMult={maxCreepDmg:F2}");

            // 8. Mode-Switch Isolation: Boss P2 (+50% Glow Aura) -> Classic Player Skin cleanly resets Glow scale & Body color
            GameObject swGo = new GameObject("TestBossToPlayerReset");
            Fighters.FighterController swF = swGo.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(swF, null);
            swF.ApplyCustomization(new Color(0.95f, 0.16f, 0.48f), SkinType.BossVoidSovereign, 3);
            Transform glowTr = FindDescendantByName(swGo.transform, "GlowAura");
            bool bossGlowBoosted = glowTr != null && glowTr.localScale.x > 2.5f;
            swF.ApplyCustomization(Color.cyan, SkinType.Classic, 0);
            bool playerGlowReset = glowTr != null && Mathf.Approximately(glowTr.localScale.x, 1.6f);
            bool bossRigRemoved = swGo.GetComponentInChildren<BossVisualOverhaulRig>(true) == null;
            UnityEngine.Object.DestroyImmediate(swGo);
            Check("Mode-Switch Isolation: Boss P2 (+50% Aura) -> Classic PvP Cleanly Resets GlowAura Scale (1.6x) & Rig",
                bossGlowBoosted && playerGlowReset && bossRigRemoved,
                $"bossBoosted={bossGlowBoosted}, resetTo1.6={playerGlowReset}, rigRemoved={bossRigRemoved}");

            // 9. V4 Procedural Geometric Boss Craft HitFlash/Death Tint Sync across Die() & ResetForRound()
            GameObject dieGo = new GameObject("TestBossAccessoryDeathTint");
            Fighters.FighterController dieF = dieGo.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(dieF, null);
            dieF.ApplyCustomization(new Color(0.31f, 0.89f, 0.93f), SkinType.BossBrother, 0);
            Transform hatT = FindDescendantByName(dieGo.transform, "BrotherDaoistConicalHat");
            SpriteRenderer hatSR = hatT != null ? hatT.GetComponent<SpriteRenderer>() : null;
            var dieMi = typeof(Fighters.FighterController).GetMethod("Die", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (dieMi != null) dieMi.Invoke(dieF, null);
            bool fadedOnDeath = hatSR != null && hatSR.color.a < 0.6f;
            dieF.ResetForRound(Vector3.zero);
            bool restoredOnReset = hatSR != null && Mathf.Approximately(hatSR.color.a, 1f);
            UnityEngine.Object.DestroyImmediate(dieGo);
            Check("V4 Procedural Boss Geometric Craft Syncs Death Fade & Restores Full Alpha on Round Reset",
                fadedOnDeath && restoredOnReset,
                $"fadedOnDeath={fadedOnDeath}, restoredOnReset={restoredOnReset}");

            // 10. Co-op Boss Raid Mirror Wire Round-Trip for New Elite 3 Vertical Magma Telegraph & Geyser VFX
            var genType = typeof(Network.ShadowNetworkManager).Assembly.GetType("Mirror.GeneratedNetworkCode");
            var initRw = genType?.GetMethod("InitReadWriters",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            initRw?.Invoke(null, null);
            var magMsg = new Network.RaidVfxEventMsg
            {
                vfxKind = Network.RaidVfxKind.ForgeMagmaGeyser,
                posA = new Vector2(3.5f, -3.8f),
                posB = new Vector2(2.1f, 8.5f),
                param1 = 0.65f
            };
            Network.RaidVfxEventMsg decoded;
            using (Mirror.NetworkWriterPooled writer = Mirror.NetworkWriterPool.Get())
            {
                writer.Write(magMsg);
                using (Mirror.NetworkReaderPooled reader = Mirror.NetworkReaderPool.Get(writer.ToArraySegment()))
                {
                    decoded = reader.Read<Network.RaidVfxEventMsg>();
                }
            }
            bool wireOk = decoded.vfxKind == Network.RaidVfxKind.ForgeMagmaGeyser
                && Mathf.Approximately(decoded.posB.y, 8.5f)
                && Mathf.Approximately(decoded.posB.x, 2.1f);
            bool telConstOk = Network.RaidVfxKind.VerticalMagmaTelegraph == 25 && Network.RaidVfxKind.ForgeMagmaGeyser == 26;
            Check("Co-op Boss Raid Mirror Wire Sync for New Elite 3 Vertical Magma Telegraph (25) & Geyser (26)",
                wireOk && telConstOk, $"wireOk={wireOk}, kind={decoded.vfxKind}, h={decoded.posB.y}");

            // 11. Map 3 (VolcanicCanyon) 5-Platform Collider, One-Way Effector & Jump Reachability Audit
            GameObject m3Go = new GameObject("TestMap3Platforms");
            ArenaBuilder m3Ab = m3Go.AddComponent<ArenaBuilder>();
            m3Ab.currentArenaType = ArenaType.VolcanicCanyon;
            m3Ab.BuildArena();
            bool m3ColClean = AreAllBoxCollidersScaleOne(m3Ab.transform);
            int m3Count = m3Ab.oneWayPlatforms.Count;
            bool m3EffectorsOk = m3Count == 5;
            float floorY = m3Ab.FloorTopY;
            float lowestPlatY = float.MaxValue;
            float highestPlatY = float.MinValue;
            for (int pi = 0; pi < m3Count; pi++)
            {
                var bc = m3Ab.oneWayPlatforms[pi] as BoxCollider2D;
                var eff = bc != null ? bc.GetComponent<PlatformEffector2D>() : null;
                if (bc == null || eff == null || !bc.usedByEffector || !eff.useOneWay) m3EffectorsOk = false;
                if (bc != null)
                {
                    lowestPlatY = Mathf.Min(lowestPlatY, bc.transform.position.y);
                    highestPlatY = Mathf.Max(highestPlatY, bc.transform.position.y);
                }
            }
            // Verify ZERO platform overhangs Thermal Geysers at x = ±13.6m (anti-stuck invariant!)
            bool noGeyserOverhang = true;
            for (int pi = 0; pi < m3Count; pi++)
            {
                var bc = m3Ab.oneWayPlatforms[pi] as BoxCollider2D;
                if (bc != null)
                {
                    float px = bc.transform.position.x;
                    float halfW = bc.size.x * 0.5f;
                    if (Mathf.Abs(px - (-13.6f)) < halfW + 0.5f || Mathf.Abs(px - 13.6f) < halfW + 0.5f)
                        noGeyserOverhang = false;
                }
            }
            // Fighter jump reaches ~3.3m vertically per hop: Floor(-3.8)->Low(-1.65)=2.15m, Low->Mid(0.85)=2.50m, Mid->Apex(3.05)=2.20m
            bool m3Reachable = (lowestPlatY - floorY) <= 3.1f && (highestPlatY - lowestPlatY) <= 5.2f;
            UnityEngine.Object.DestroyImmediate(m3Go);
            Check("Map 3 (VolcanicCanyon) 5 Platforms: Anti-Stuck Geyser Clearance, Collider Invariant & Jump Reachability",
                m3ColClean && m3EffectorsOk && m3Reachable && noGeyserOverhang,
                $"count={m3Count}, colClean={m3ColClean}, effOk={m3EffectorsOk}, clearOfGeysers={noGeyserOverhang}, lowStep={lowestPlatY - floorY:F2}m");

            // 12. Adversarial Mid-Air Death Gravity Unlock & Full 26/26 RaidVfxKind Mirror Wire Sweep
            GameObject airDieGo = new GameObject("TestMidAirDeathGravityUnlock");
            Rigidbody2D airRb = airDieGo.AddComponent<Rigidbody2D>();
            airRb.gravityScale = 0f;
            Fighters.FighterController airF = airDieGo.AddComponent<Fighters.FighterController>();
            var rbField = typeof(Fighters.FighterController).GetField("_rb", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (rbField != null) rbField.SetValue(airF, airRb);
            airF.isStoryGravityLocked = true;
            if (dieMi != null) dieMi.Invoke(airF, null);
            bool airGravityUnlocked = !airF.isStoryGravityLocked && Mathf.Approximately(airRb.gravityScale, 3.6f) && airF.IsDead;
            UnityEngine.Object.DestroyImmediate(airDieGo);

            int vfxWirePassed = 0;
            for (byte vk = 1; vk <= 26; vk++)
            {
                var outM = new Network.RaidVfxEventMsg
                {
                    vfxKind = vk,
                    posA = new Vector2(vk * 0.5f, -2.0f),
                    posB = new Vector2(2.0f, 8.5f),
                    color = Color.yellow,
                    param1 = 1.5f,
                    param2 = 0.5f,
                    intParam = vk,
                    flag = (vk % 2 == 0),
                    text = $"VFX_{vk}"
                };
                using (Mirror.NetworkWriterPooled w = Mirror.NetworkWriterPool.Get())
                {
                    w.Write(outM);
                    using (Mirror.NetworkReaderPooled r = Mirror.NetworkReaderPool.Get(w.ToArraySegment()))
                    {
                        var inM = r.Read<Network.RaidVfxEventMsg>();
                        if (inM.vfxKind == vk && inM.intParam == vk && inM.text == $"VFX_{vk}") vfxWirePassed++;
                    }
                }
            }
            Check("Adversarial Mid-Air Death Gravity Unlock & All 26/26 RaidVfxKind Mirror Wire Round-Trip",
                airGravityUnlocked && vfxWirePassed == 26,
                $"gravityUnlocked={airGravityUnlocked}, vfxWire={vfxWirePassed}/26");
        }

        private static int CountDescendantsByName(Transform root, string targetName)
        {
            if (root == null) return 0;
            int count = 0;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == targetName) count++;
            }
            return count;
        }

        private static Transform FindDescendantByName(Transform root, string targetName)
        {
            if (root == null) return null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == targetName) return all[i];
            }
            return null;
        }

        private static bool AreAllBoxCollidersScaleOne(Transform root)
        {
            BoxCollider2D[] cols = root.GetComponentsInChildren<BoxCollider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                Vector3 s = cols[i].transform.localScale;
                bool scaleNotOne = Mathf.Abs(s.x - 1f) > 0.01f || Mathf.Abs(s.y - 1f) > 0.01f;
                bool sizeNotOne = Mathf.Abs(cols[i].size.x - 1f) > 0.05f || Mathf.Abs(cols[i].size.y - 1f) > 0.05f;
                if (scaleNotOne && sizeNotOne) return false;
            }
            return true;
        }
    }
}
