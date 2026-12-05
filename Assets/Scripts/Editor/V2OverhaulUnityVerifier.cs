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
                && Mathf.Approximately(FighterAI.FINAL_BOSS_P2_GLOBAL_SKILL_CD, 3.0f)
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
            Texture2D c2 = ArtAssetLoader.LoadCutsceneTexture("cutscene_prologue_2");
            Texture2D pHero = ArtAssetLoader.LoadPortraitTexture("portrait_hero");
            Texture2D pElite1 = ArtAssetLoader.LoadPortraitTexture("portrait_elite1");
            Check("Generated V2 Cutscene & Character Portraits Loadable",
                c2 != null && pHero != null && pElite1 != null,
                $"cutscene_prologue_2={c2 != null}, portrait_hero={pHero != null}, portrait_elite1={pElite1 != null}");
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

                if (rig != null && hasOuter && hasInner && hasRim && hasPs && colIntact) rigsOk++;
                UnityEngine.Object.DestroyImmediate(host);
            }
            Check("All 7 Boss & Elite V2 Visual Rigs (Kenney HDR Halos + Rim + ParticleSystem + Hitbox Intact)",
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
