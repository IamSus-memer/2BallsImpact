#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;

namespace ShadowFight2D.Editor
{
    public static class BossRaidStep1Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 1")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 1 ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            try
            {
                VerifyEnumsAndLoadoutRules();
                VerifyCatalogAndScalingParity();
                VerifyAudioMapping();
                VerifyArenaBuilderPhysicsAndVisuals();
            }
            catch (Exception ex)
            {
                Fail("UnhandledException", ex.ToString());
            }

            _report.AppendLine();
            _report.AppendLine($"SUMMARY: PASSED={_passed}, FAILED={_failed}");

            string reportPath = GetReportOutputPath();
            try
            {
                string dir = Path.GetDirectoryName(reportPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(reportPath, _report.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BossRaidStep1Verifier] Could not write report file: {ex.Message}");
            }

            Debug.Log(_report.ToString());

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
            }
        }

        private static string GetReportOutputPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-raidReportPath")
                {
                    return args[i + 1];
                }
            }
            return Path.Combine(Application.dataPath, "..", "Temp", "unity_step1_report.txt");
        }

        private static void Check(bool condition, string name, string detail = "")
        {
            if (condition)
            {
                _passed++;
                _report.AppendLine($"[PASS] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}"));
            }
            else
            {
                Fail(name, detail);
            }
        }

        private static void Fail(string name, string detail)
        {
            _failed++;
            _report.AppendLine($"[FAIL] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}"));
            Debug.LogError($"[BossRaidStep1Verifier FAIL] {name}: {detail}");
        }

        private static void VerifyEnumsAndLoadoutRules()
        {
            _report.AppendLine("--- GROUP A: ENUMS & LOADOUT RULES ---");

            Check((int)GameMenuMode.BossRaidSetup == 4, "GameMenuMode.BossRaidSetup == 4");
            Check((int)ArenaType.RaidArena == 7, "ArenaType.RaidArena == 7");
            Check((int)PlayerId.Player3 == 3, "PlayerId.Player3 == 3");
            Check((int)PlayerId.BossRaidTarget == 4, "PlayerId.BossRaidTarget == 4");

            int arenaEnumCount = Enum.GetValues(typeof(ArenaType)).Length;
            Check(FighterCustomization.ArenaShortNames.Length == arenaEnumCount,
                "ArenaShortNames length matches ArenaType count",
                $"{FighterCustomization.ArenaShortNames.Length} == {arenaEnumCount}");
            Check(FighterCustomization.ArenaTitles.Length == arenaEnumCount,
                "ArenaTitles length matches ArenaType count",
                $"{FighterCustomization.ArenaTitles.Length} == {arenaEnumCount}");
            Check(FighterCustomization.ArenaDescriptions.Length == arenaEnumCount,
                "ArenaDescriptions length matches ArenaType count",
                $"{FighterCustomization.ArenaDescriptions.Length} == {arenaEnumCount}");

            Check(FighterCustomization.IsStoryOnlyArena(ArenaType.RaidArena), "IsStoryOnlyArena(RaidArena) == true");
            Check(!FighterCustomization.IsPlayablePvPArena(ArenaType.RaidArena), "IsPlayablePvPArena(RaidArena) == false");
            Check(FighterCustomization.GetPlayablePvPArenas().Length == 5, "Playable PvP Arenas remains 5");
            Check(FighterCustomization.GetArenaShortName(ArenaType.RaidArena).Contains("Raid"),
                "GetArenaShortName(RaidArena)", FighterCustomization.GetArenaShortName(ArenaType.RaidArena));

            // Co-op Boss Raid unlocks: full 9 weapons, full 11 skills, 0 Final Boss items
            List<WeaponType> raidWeapons = StoryProgressManager.GetAvailableWeapons(false, true);
            Check(raidWeapons.Count == 9, "Boss Raid weapons count == 9", $"actual={raidWeapons.Count}");
            Check(!raidWeapons.Contains(WeaponType.BossScepterBlade) && !raidWeapons.Contains(WeaponType.BossVoidScythe),
                "Boss Raid excludes Final Boss weapons");
            Check(raidWeapons.Contains(WeaponType.WindTome) && raidWeapons.Contains(WeaponType.CelestialRing),
                "Boss Raid includes all 5 Elite weapons");

            List<SkillId> raidSkills = StoryProgressManager.GetAvailableSkills(false, true);
            Check(raidSkills.Count == 11, "Boss Raid skills count == 11", $"actual={raidSkills.Count}");
            Check(!raidSkills.Contains(SkillId.ImperialSwordArray)
                  && !raidSkills.Contains(SkillId.VoidEclipseDomain)
                  && !raidSkills.Contains(SkillId.SovereignJudgmentBeam)
                  && !raidSkills.Contains(SkillId.ChaosRiftCataclysm),
                "Boss Raid excludes all 4 Final Boss skills");
            Check(raidSkills.Contains(SkillId.TempestWindCombo) && raidSkills.Contains(SkillId.WormholeShift),
                "Boss Raid includes all 5 Elite skills");

            // Loadout sanitization test (poisoned Final Boss payload)
            var hacked = new RaidPlayerLoadout
            {
                slotIndex = 99,
                playerName = "Hacker",
                skin = SkinType.BossVoidSovereign,
                colorIndex = -7,
                weapon = WeaponType.BossVoidScythe,
                skill1 = SkillId.ChaosRiftCataclysm,
                skill2 = SkillId.ImperialSwordArray,
                isReady = true
            };
            hacked.Sanitize();
            Check(hacked.slotIndex == 2, "Sanitize clamps slotIndex", $"slot={hacked.slotIndex}");
            Check(FighterCustomization.IsPlayablePlayerSkin(hacked.skin), "Sanitize rejects Boss skin", $"skin={hacked.skin}");
            Check(hacked.colorIndex >= 0 && hacked.colorIndex < FighterCustomization.ColorPalette.Length,
                "Sanitize wraps negative colorIndex", $"color={hacked.colorIndex}");
            Check(FighterCustomization.IsBossRaidAllowedWeapon(hacked.weapon), "Sanitize rejects Final Boss weapon", $"weapon={hacked.weapon}");
            Check(FighterCustomization.IsBossRaidAllowedSkill(hacked.skill1)
                  && FighterCustomization.IsBossRaidAllowedSkill(hacked.skill2)
                  && hacked.skill1 != hacked.skill2,
                "Sanitize rejects Final Boss skills & prevents duplicates", $"{hacked.skill1}/{hacked.skill2}");
        }

        private static void VerifyCatalogAndScalingParity()
        {
            _report.AppendLine();
            _report.AppendLine("--- GROUP B: BOSS RAID CATALOG & SCALING PARITY ---");

            Check(BossRaidCatalog.MAX_ROOM_PLAYERS == 4, "MAX_ROOM_PLAYERS == 4");
            Check(BossRaidCatalog.MAX_ACTIVE_FIGHTERS == 3, "MAX_ACTIVE_FIGHTERS == 3");
            Check(!BossRaidCatalog.ALLOW_ALLY_BOTS, "ALLOW_ALLY_BOTS == false (no AI ally bots)");
            Check(BossRaidCatalog.Bosses.Length == 6, "BossRaidCatalog has 6 Raid Bosses");

            int[] expectedStages = { 4, 8, 12, 16, 20, 21 };
            float[] expectedP1Scales = { 1.05f, 1.08f, 1.20f, 1.12f, 1.15f, 1.45f };
            int[] expectedHpPerBar = { 1200, 1350, 1550, 1650, 1750, 1750 };

            for (int i = 0; i < BossRaidCatalog.Bosses.Length; i++)
            {
                RaidBossEntry entry = BossRaidCatalog.Bosses[i];
                StoryStageDef src = entry.GetSourceStageDef();
                Check(src != null && src.stageNumber == expectedStages[i],
                    $"Boss[{i}] links to Story Stage {expectedStages[i]}", entry.raidDisplayName);
                if (src == null) continue;

                Check(Mathf.Approximately(src.enemyScale, expectedP1Scales[i]),
                    $"Boss[{i}] Story original scale matches spec", $"story={src.enemyScale}, spec={expectedP1Scales[i]}");
                Check(src.enemyMaxHp == expectedHpPerBar[i],
                    $"Boss[{i}] Story base HP matches spec", $"story={src.enemyMaxHp}, spec={expectedHpPerBar[i]}");

                ArenaType expectedArena = entry.isFinalBoss ? ArenaType.ChaosThrone : ArenaType.RaidArena;
                Check(entry.raidArenaType == expectedArena,
                    $"Boss[{i}] arena type == {expectedArena}");

                // 1P Solo: 100% Story scale, no bots, no revive
                RaidBossScaling s1 = BossRaidCatalog.ComputeScaling(entry.bossId, 1);
                Check(Mathf.Approximately(s1.resolvedPhase1Scale, src.enemyScale),
                    $"Boss[{i}] 1P Solo scale == 100% Story scale", $"{s1.resolvedPhase1Scale} == {src.enemyScale}");
                if (entry.isFinalBoss)
                {
                    Check(Mathf.Approximately(s1.resolvedPhase2Scale, src.phase2Scale),
                        "Final Boss 1P Phase 2 scale == 100% Story scale", $"{s1.resolvedPhase2Scale} == {src.phase2Scale}");
                    Check(s1.phase1HpBars == 1 && s1.phase2HpBars == 1 && Mathf.Approximately(s1.matchTimeSeconds, 240f),
                        "Final Boss 1P bars (1+1) & time (240s)");
                }
                else
                {
                    Check(s1.phase1HpBars == 1 && s1.phase2HpBars == 0 && Mathf.Approximately(s1.matchTimeSeconds, 150f),
                        $"Elite[{i}] 1P bars (1) & time (150s)");
                }
                Check(!s1.allowAllyBots && !s1.reviveEnabled && s1.sharedRevives == 0 && Mathf.Approximately(s1.stunImmunityDuration, 0f),
                    $"Boss[{i}] 1P flags (no bots, no revive, 0s stun immunity)");

                // 2P Co-op
                RaidBossScaling s2 = BossRaidCatalog.ComputeScaling(entry.bossId, 2);
                float exp2P1 = Mathf.Min(src.enemyScale * 1.10f, 1.92f);
                Check(Mathf.Approximately(s2.resolvedPhase1Scale, exp2P1),
                    $"Boss[{i}] 2P P1 scale == {exp2P1:F3}", $"actual={s2.resolvedPhase1Scale:F3}");
                if (entry.isFinalBoss)
                {
                    Check(Mathf.Approximately(s2.resolvedPhase2Scale, 1.92f),
                        "Final Boss 2P P2 scale capped at 1.92x", $"actual={s2.resolvedPhase2Scale:F3}");
                    Check(s2.phase1HpBars == 1 && s2.phase2HpBars == 2 && Mathf.Approximately(s2.matchTimeSeconds, 330f),
                        "Final Boss 2P bars (1+2) & time (330s)");
                }
                else
                {
                    Check(s2.phase1HpBars == 2 && s2.phase2HpBars == 0 && Mathf.Approximately(s2.matchTimeSeconds, 240f),
                        $"Elite[{i}] 2P bars (2) & time (240s)");
                }
                Check(!s2.allowAllyBots && s2.reviveEnabled && s2.sharedRevives == 3
                      && Mathf.Approximately(s2.damageMultiplier, 1.12f)
                      && Mathf.Approximately(s2.cooldownMultiplier, 0.85f)
                      && s2.maxMultiTargetHits == 5
                      && Mathf.Approximately(s2.stunImmunityDuration, 3.0f),
                    $"Boss[{i}] 2P combat parameters");

                // 3P Co-op
                RaidBossScaling s3 = BossRaidCatalog.ComputeScaling(entry.bossId, 3);
                float exp3P1 = Mathf.Min(src.enemyScale * 1.18f, 2.02f);
                Check(Mathf.Approximately(s3.resolvedPhase1Scale, exp3P1),
                    $"Boss[{i}] 3P P1 scale == {exp3P1:F3}", $"actual={s3.resolvedPhase1Scale:F3}");
                if (entry.isFinalBoss)
                {
                    Check(Mathf.Approximately(s3.resolvedPhase2Scale, 2.02f),
                        "Final Boss 3P P2 scale capped at 2.02x", $"actual={s3.resolvedPhase2Scale:F3}");
                    Check(s3.phase1HpBars == 2 && s3.phase2HpBars == 2 && Mathf.Approximately(s3.matchTimeSeconds, 420f),
                        "Final Boss 3P bars (2+2) & time (420s)");
                }
                else
                {
                    Check(s3.phase1HpBars == 3 && s3.phase2HpBars == 0 && Mathf.Approximately(s3.matchTimeSeconds, 300f),
                        $"Elite[{i}] 3P bars (3) & time (300s)");
                }
                Check(!s3.allowAllyBots && s3.reviveEnabled && s3.sharedRevives == 3
                      && Mathf.Approximately(s3.damageMultiplier, 1.22f)
                      && Mathf.Approximately(s3.cooldownMultiplier, 0.75f)
                      && s3.maxMultiTargetHits == 5
                      && Mathf.Approximately(s3.stunImmunityDuration, 3.8f),
                    $"Boss[{i}] 3P combat parameters");
            }

            // Clamp boundaries
            Check(BossRaidCatalog.ComputeScaling(RaidBossId.Elite1_GrandBrother, 0).activePlayerCount == 1,
                "ComputeScaling clamps 0 -> 1P");
            Check(BossRaidCatalog.ComputeScaling(RaidBossId.Elite1_GrandBrother, 9).activePlayerCount == 3,
                "ComputeScaling clamps 9 -> 3P");
        }

        private static void VerifyAudioMapping()
        {
            _report.AppendLine();
            _report.AppendLine("--- GROUP C: AUDIO THEME MAPPING ---");

            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 1, true, false, 1) == BgmTheme.EliteDuel,
                "RaidArena Elite duel -> BgmTheme.EliteDuel");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 1, false, false, 1) == BgmTheme.Waterfall,
                "RaidArena Ch1 fallback -> Waterfall");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 2, false, false, 1) == BgmTheme.Temple,
                "RaidArena Ch2 fallback -> Temple");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 3, false, false, 1) == BgmTheme.Volcano,
                "RaidArena Ch3 fallback -> Volcano");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 4, false, false, 1) == BgmTheme.Cyber,
                "RaidArena Ch4 fallback -> Cyber");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.RaidArena, 5, false, false, 1) == BgmTheme.Galaxy,
                "RaidArena Ch5 fallback -> Galaxy");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.ChaosThrone, 6, false, true, 1) == BgmTheme.FinalBossP1,
                "ChaosThrone P1 -> FinalBossP1");
            Check(ProceduralAudio.GetThemeForArena(ArenaType.ChaosThrone, 6, false, true, 2) == BgmTheme.FinalBossP2,
                "ChaosThrone P2 -> FinalBossP2");
        }

        private static void VerifyArenaBuilderPhysicsAndVisuals()
        {
            _report.AppendLine();
            _report.AppendLine("--- GROUP D: UNITY ENGINE ARENA PHYSICS2D & VISUAL VERIFICATION ---");

            GameObject host = new GameObject("__TempRaidArenaVerifier__");
            ArenaBuilder prevInstance = ArenaBuilder.Instance;
            try
            {
                ArenaBuilder builder = host.AddComponent<ArenaBuilder>();
                float[] expectedPlatXs = { -16f, -7f, 7f, 16f };

                for (int ch = 1; ch <= 5; ch++)
                {
                    builder.RebuildRaidArena(ch);
                    Physics2D.SyncTransforms();

                    Check(Mathf.Approximately(builder.arenaWidth, 50f),
                        $"RaidArena Ch{ch} arenaWidth == 50m", $"actual={builder.arenaWidth}");
                    Check(Mathf.Abs(builder.FloorTopY - (-3.80f)) < 0.001f,
                        $"RaidArena Ch{ch} FloorTopY == -3.80m", $"actual={builder.FloorTopY:F3}");

                    Transform root = host.transform.Find("ArenaRoot_RaidArena");
                    Check(root != null, $"RaidArena Ch{ch} created ArenaRoot_RaidArena");
                    if (root == null) continue;

                    // 1. Strict Invariant #1: EVERY BoxCollider2D in RaidArena has localScale == (1,1,1) and NO SpriteRenderer on same GO
                    BoxCollider2D[] allBoxes = root.GetComponentsInChildren<BoxCollider2D>(true);
                    int scaleViolations = 0;
                    int sharedSpriteViolations = 0;
                    for (int b = 0; b < allBoxes.Length; b++)
                    {
                        Transform bt = allBoxes[b].transform;
                        if (Vector3.Distance(bt.localScale, Vector3.one) > 0.0001f)
                        {
                            scaleViolations++;
                            Fail($"Invariant#1 Scale Violation Ch{ch}", $"{bt.name} localScale={bt.localScale}");
                        }
                        if (bt.GetComponent<SpriteRenderer>() != null)
                        {
                            sharedSpriteViolations++;
                            Fail($"Invariant#1 Shared SpriteRenderer Violation Ch{ch}", $"{bt.name} has both BoxCollider2D & SpriteRenderer");
                        }
                    }
                    Check(scaleViolations == 0 && sharedSpriteViolations == 0,
                        $"RaidArena Ch{ch} Invariant #1 clean across all {allBoxes.Length} BoxCollider2Ds");

                    // 2. Ground collider exact bounds
                    Transform groundTf = root.Find("RaidMainGround");
                    BoxCollider2D groundCol = groundTf != null ? groundTf.GetComponent<BoxCollider2D>() : null;
                    Check(groundCol != null
                          && Mathf.Abs(groundCol.bounds.size.x - 50f) < 0.01f
                          && Mathf.Abs(groundCol.bounds.size.y - 1.4f) < 0.01f
                          && Mathf.Abs(groundCol.bounds.max.y - builder.FloorTopY) < 0.01f,
                        $"RaidArena Ch{ch} Ground BoxCollider2D exact 50x1.4m & top at FloorTopY",
                        groundCol != null ? $"size={groundCol.bounds.size}, maxY={groundCol.bounds.max.y:F3}" : "null");

                    // 3. 4 symmetrical one-way platforms at x = -16, -7, +7, +16
                    Check(builder.oneWayPlatforms.Count == 4,
                        $"RaidArena Ch{ch} has 4 one-way platforms", $"actual={builder.oneWayPlatforms.Count}");
                    List<float> platXs = new List<float>();
                    bool allEffectorsValid = true;
                    bool allPlatVisualsMatched = true;
                    for (int p = 0; p < builder.oneWayPlatforms.Count; p++)
                    {
                        var pc = builder.oneWayPlatforms[p] as BoxCollider2D;
                        if (pc == null) { allEffectorsValid = false; continue; }
                        platXs.Add(pc.transform.position.x);
                        var eff = pc.GetComponent<PlatformEffector2D>();
                        if (!pc.usedByEffector || eff == null || !eff.useOneWay) allEffectorsValid = false;

                        Transform vis = pc.transform.Find("PlatformVisual");
                        var visSr = vis != null ? vis.GetComponent<SpriteRenderer>() : null;
                        if (visSr == null
                            || Mathf.Abs(visSr.bounds.size.x - pc.bounds.size.x) > 0.05f
                            || Mathf.Abs(visSr.bounds.size.y - pc.bounds.size.y) > 0.05f)
                        {
                            allPlatVisualsMatched = false;
                        }
                    }
                    platXs.Sort();
                    bool xsExact = platXs.Count == 4
                        && Mathf.Abs(platXs[0] - expectedPlatXs[0]) < 0.01f
                        && Mathf.Abs(platXs[1] - expectedPlatXs[1]) < 0.01f
                        && Mathf.Abs(platXs[2] - expectedPlatXs[2]) < 0.01f
                        && Mathf.Abs(platXs[3] - expectedPlatXs[3]) < 0.01f;
                    Check(xsExact && allEffectorsValid && allPlatVisualsMatched,
                        $"RaidArena Ch{ch} 4 platforms exact X=(-16,-7,+7,+16), OneWay & visual==collider bounds");

                    // 4. Sky full bleed & Backdrop sortingOrder <= -6
                    Transform skyTf = root.Find($"RaidArenaSky_Ch{ch}");
                    var skySr = skyTf != null ? skyTf.GetComponent<SpriteRenderer>() : null;
                    Check(skySr != null && skySr.bounds.size.x >= 120f && skySr.sortingOrder == -16,
                        $"RaidArena Ch{ch} Full-bleed sky >= 120m wide & sortingOrder -16",
                        skySr != null ? $"width={skySr.bounds.size.x:F1}, order={skySr.sortingOrder}" : "null");

                    Transform bgTf = root.Find($"RaidArenaBackdrop_Ch{ch}");
                    SpriteRenderer[] bgRenderers = bgTf != null ? bgTf.GetComponentsInChildren<SpriteRenderer>(true) : Array.Empty<SpriteRenderer>();
                    int highOrderCount = 0;
                    for (int r = 0; r < bgRenderers.Length; r++)
                    {
                        if (bgRenderers[r].sortingOrder > -6) highOrderCount++;
                    }
                    Check(bgRenderers.Length > 0 && highOrderCount == 0,
                        $"RaidArena Ch{ch} backdrop ({bgRenderers.Length} sprites) all sortingOrder <= -6");

                    // 5. Safety bounds & ambient drift coverage
                    Transform leftW = root.Find("SafetyWallLeft");
                    Transform rightW = root.Find("SafetyWallRight");
                    BoxCollider2D lwCol = leftW != null ? leftW.GetComponent<BoxCollider2D>() : null;
                    BoxCollider2D rwCol = rightW != null ? rightW.GetComponent<BoxCollider2D>() : null;
                    Check(lwCol != null && rwCol != null && lwCol.bounds.max.x <= -24.3f && rwCol.bounds.min.x >= 24.3f,
                        $"RaidArena Ch{ch} Safety walls frame 50m width");

                    CyberDataDrift drift = root.GetComponentInChildren<CyberDataDrift>(true);
                    Check(drift != null && Mathf.Approximately(drift.minX, -25f) && Mathf.Approximately(drift.maxX, 25f),
                        $"RaidArena Ch{ch} Ambient drift spans full [-25..+25]");
                }

                // 6. Zero Regression checks on existing Story & PvP arenas inside Unity Engine
                builder.RebuildArena(ArenaType.ChaosThrone);
                Physics2D.SyncTransforms();
                Check(Mathf.Approximately(builder.arenaWidth, 50f) && builder.oneWayPlatforms.Count == 3,
                    "Regression: ChaosThrone remains 50m with 3 symmetrical golden platforms");

                builder.RebuildStoryPathArena(1);
                Physics2D.SyncTransforms();
                Check(Mathf.Approximately(builder.arenaWidth, 34f) && builder.oneWayPlatforms.Count == 3,
                    "Regression: StoryPath remains 34m with 3 platforms");

                builder.RebuildArena(ArenaType.CyberCity);
                Physics2D.SyncTransforms();
                Check(Mathf.Approximately(builder.arenaWidth, 34f) && builder.oneWayPlatforms.Count == 6,
                    "Regression: CyberCity PvP map remains 34m with 6 platforms");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                ArenaBuilder.Instance = prevInstance;
            }
        }
    }
}
#endif
