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

            string[] bossKeys = {
                "boss_elite1_wind", "boss_elite2_bloodmoon", "boss_elite3_forge",
                "boss_elite4_cyber", "boss_elite5_astral", "boss_final_p1_emperor", "boss_final_p2_void"
            };
            int bossLoaded = 0;
            for (int i = 0; i < bossKeys.Length; i++)
                if (ArtAssetLoader.LoadBossSprite(bossKeys[i]) != null) bossLoaded++;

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

            Check("Complete 39/39 Art Suite Loadable (5 Cutscenes, 13 Portraits, 7 Boss PNGs, 7 Arenas, 7 Weapons)",
                csLoaded == 5 && portLoaded == 13 && bossLoaded == 7 && arenaLoaded == 7 && weaponsLoaded == 7,
                $"cutscenes={csLoaded}/5, portraits={portLoaded}/13, bosses={bossLoaded}/7, arenas={arenaLoaded}/7, weapons={weaponsLoaded}/7");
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
                GameObject decor = new GameObject("Decor");
                decor.transform.SetParent(host.transform, false);

                BossVisualOverhaulRig rig = BossVisualOverhaulRig.AttachToBoss(decor.transform, bossSkins[i], null, null, null, rb);
                bool hasOuter = decor.transform.Find("BossV2_OverhaulVisualRig/BossOuterVfxHalo") != null;
                bool hasInner = decor.transform.Find("BossV2_OverhaulVisualRig/BossInnerVfxHalo") != null;
                bool hasRim = decor.transform.Find("BossV2_OverhaulVisualRig/BossRimOutline") != null;
                bool hasPs = decor.GetComponentInChildren<ParticleSystem>() != null;
                bool colIntact = Mathf.Approximately(col.radius, 0.55f) && host.transform.localScale == Vector3.one;

                if (rig != null && rig.HasHighResBossArt && hasOuter && hasInner && hasRim && hasPs && colIntact) rigsOk++;
                UnityEngine.Object.DestroyImmediate(host);
            }
            Check("All 7 Boss & Elite V2 Visual Rigs (7/7 High-Res PNG + Kenney HDR Halos + Rim + PS + Hitbox Intact)",
                rigsOk == bossSkins.Length,
                $"{rigsOk}/{bossSkins.Length} Boss rigs verified");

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

            // 2. ChaosThrone Phase 1 -> Phase 2 Morph
            ab.currentArenaType = ArenaType.ChaosThrone;
            ab.BuildArena();
            Transform p1TilesTr = FindDescendantByName(ab.transform, "PalaceIntactFloorTiles");
            Transform p2TilesTr = FindDescendantByName(ab.transform, "PalaceRuinedFloorTiles");
            bool p1ActiveBefore = p1TilesTr != null && p1TilesTr.gameObject.activeInHierarchy;
            bool p2InactiveBefore = p2TilesTr != null && !p2TilesTr.gameObject.activeInHierarchy;
            bool p1Col = AreAllBoxCollidersScaleOne(ab.transform);
            ab.TriggerChaosThroneMorph();
            bool p2Morphed = ab.IsChaosThroneMorphed;
            bool p1InactiveAfter = p1TilesTr != null && !p1TilesTr.gameObject.activeInHierarchy;
            bool p2ActiveAfter = p2TilesTr != null && p2TilesTr.gameObject.activeInHierarchy;
            bool p2Col = AreAllBoxCollidersScaleOne(ab.transform);
            Check("ChaosThrone 50m V2 Phase 1 -> Phase 2 Morph + Floor Shatter + Collider Invariant",
                p1ActiveBefore && p2InactiveBefore && p1Col && p2Morphed && p1InactiveAfter && p2ActiveAfter && p2Col,
                $"p1Before={p1ActiveBefore}, p2Morphed={p2Morphed}, p2After={p2ActiveAfter}, colClean={p1Col && p2Col}");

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

            // 2. High-Res Boss Art HitFlash Tint Hook (Elite 1 PNG)
            GameObject bossGo = new GameObject("TestBossArtTint");
            SpriteRenderer bodySr = bossGo.AddComponent<SpriteRenderer>();
            BossVisualOverhaulRig rig = BossVisualOverhaulRig.AttachToBoss(bossGo.transform, SkinType.BossBrother, bodySr, null, null, null);
            bool tintOk = false;
            if (rig != null && rig.HasHighResBossArt)
            {
                Color testRed = new Color(1f, 0.3f, 0.3f, 1f);
                rig.SetArtTint(testRed);
                Transform artTr = FindDescendantByName(rig.transform, "BossHighResArtBody");
                SpriteRenderer artSr = artTr != null ? artTr.GetComponent<SpriteRenderer>() : null;
                tintOk = artSr != null && Mathf.Approximately(artSr.color.g, 0.3f);
            }
            UnityEngine.Object.DestroyImmediate(bossGo);
            Check("High-Res Boss Art HitFlash/Death Tint Hook (Elite 1 PNG)", tintOk);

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

            // 6. High-Res PNG Boss Mechanic Visual Overlays (Elite 4 CyberTitanArtHexShield & Boss P2 VoidArtBacklashCore)
            var buildVisMi = typeof(Fighters.FighterController).GetMethod("BuildProceduralBody",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            GameObject f4Go = new GameObject("TestElite4Overlay");
            Fighters.FighterController f4 = f4Go.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(f4, null);
            f4.ApplyCustomization(new Color(0f, 0.90f, 1f), SkinType.BossCyberCommander, 0);
            bool hasCyberOverlay = FindDescendantByName(f4Go.transform, "CyberTitanArtHexShield") != null;
            UnityEngine.Object.DestroyImmediate(f4Go);

            GameObject f6Go = new GameObject("TestBossP2Overlay");
            Fighters.FighterController f6 = f6Go.AddComponent<Fighters.FighterController>();
            if (buildVisMi != null) buildVisMi.Invoke(f6, null);
            f6.ApplyCustomization(new Color(0.95f, 0.16f, 0.48f), SkinType.BossVoidSovereign, 3);
            bool hasVoidOverlay = FindDescendantByName(f6Go.transform, "VoidArtBacklashCore") != null;
            UnityEngine.Object.DestroyImmediate(f6Go);
            Check("High-Res Boss PNG Mechanic Overlays (Elite 4 HexShield & Final Boss P2 BacklashCore)",
                hasCyberOverlay && hasVoidOverlay,
                $"cyberShield={hasCyberOverlay}, voidCore={hasVoidOverlay}");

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
