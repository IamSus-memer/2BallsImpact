#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.DemoMod;
using ShadowFight2D.Fighters;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;
using ShadowFight2D.UI;

namespace ShadowFight2D.Editor
{
    public static class DemoModAndMenuVerifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Menu Option A & Isolated DemoMod")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: MENU OPTION A & ISOLATED DEMO MOD ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempDemoModMenuHarness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;
            bool prevDemoUnlock = StoryProgressManager.DemoUnlockAll;

            try
            {
                DemoModConfig.ResetAllMods();

                // 1. Build isolated runtime harness
                GameObject arenaObj = new GameObject("TempArena");
                arenaObj.transform.SetParent(tempRoot.transform, false);
                ArenaBuilder arena = arenaObj.AddComponent<ArenaBuilder>();
                ArenaBuilder.Instance = arena;

                GameObject camObj = new GameObject("TempCamera");
                camObj.transform.SetParent(tempRoot.transform, false);
                Camera cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();

                GameObject p1Obj = new GameObject("TempP1");
                p1Obj.transform.SetParent(tempRoot.transform, false);
                FighterController p1 = p1Obj.AddComponent<FighterController>();
                p1.playerId = PlayerId.Player1;
                p1.maxHealth = 1000;
                p1.currentHealth = 1000;

                GameObject p2Obj = new GameObject("TempP2");
                p2Obj.transform.SetParent(tempRoot.transform, false);
                FighterController p2 = p2Obj.AddComponent<FighterController>();
                p2.playerId = PlayerId.Player2;
                p2.maxHealth = 1850;
                p2.currentHealth = 1850;
                BossMechanicController bmc = p2Obj.AddComponent<BossMechanicController>();
                p2.bossMechanic = bmc;

                GameObject hudObj = new GameObject("TempHUD");
                hudObj.transform.SetParent(tempRoot.transform, false);
                FightHUD hud = hudObj.AddComponent<FightHUD>();
                FightHUD.Instance = hud;
                hud.p1 = p1;
                hud.p2 = p2;
                hud.matchState = MatchState.Selection;

                GameObject gmObj = new GameObject("TempGM");
                gmObj.transform.SetParent(tempRoot.transform, false);
                GameManager gm = gmObj.AddComponent<GameManager>();
                GameManager.Instance = gm;
                gm.arena = arena;
                gm.gameCamera = camFollow;
                gm.player1 = p1;
                gm.player2 = p2;
                gm.hud = hud;
                camFollow.p1 = p1;
                camFollow.p2 = p2;

                // 2. Menu Option A contextual navigation (Offline Solo 1P vs Online Co-op 4P)
                hud.EnterBossRaidLobbyScreen(fromOnlineHub: false);
                Check(hud.currentMenuMode == GameMenuMode.BossRaidSetup && hud.matchState == MatchState.Selection,
                    "Menu Option A: Offline Hub Tab 3 enters BossRaidSetup cleanly");

                hud.EnterBossRaidLobbyScreen(fromOnlineHub: true);
                Check(hud.currentMenuMode == GameMenuMode.BossRaidSetup && hud.matchState == MatchState.Selection,
                    "Menu Option A: Online Hub Tab 2 enters BossRaidSetup cleanly");

                if (!DemoModConfig.IsDemoModeEnabled)
                {
                    // Official Public Release: verify Demo Mode is strictly locked OFF across all switches, hotkeys, and combat hooks!
                    DemoModConfig.ToggleMenu();
                    DemoModConfig.UnlockAllStoryAndBosses = true;
                    DemoModConfig.UnlockAllWeaponsAndSkills = true;
                    DemoModConfig.GodModePlayer = true;
                    DemoModConfig.InfiniteResourcesNoCd = true;
                    DemoModConfig.OneShotBoss = true;
                    DemoModConfig.OneShotSkipPhases = true;
                    DemoModConfig.CombatTimeScale = 0.5f;
                    StoryProgressManager.DemoUnlockAll = true;

                    Check(!DemoModConfig.IsMenuOpen && !DemoModConfig.HasAnyActiveMod && !DemoModConfig.IsCombatModAllowed,
                        "Official Public Release: Demo Mode menu, switches, and combat mods are strictly locked OFF");
                    Check(!StoryProgressManager.DemoUnlockAll && !DemoModConfig.UnlockAllStoryAndBosses && !DemoModConfig.UnlockAllWeaponsAndSkills,
                        "Official Public Release: DemoUnlockAll and Story/Kit unlock bypasses are strictly locked OFF");
                    Check(!DemoModConfig.GodModePlayer && !DemoModConfig.OneShotBoss && !DemoModConfig.InfiniteResourcesNoCd && Mathf.Approximately(DemoModConfig.CombatTimeScale, 1.0f),
                        "Official Public Release: GodMode, OneShot, InfiniteResources, and CombatTimeScale overrides remain locked OFF");

                    hud.matchState = MatchState.Fighting;
                    int rawBossHitOff = 500;
                    DemoModConfig.EvaluateBeforeTakeDamage(p1, p2, ref rawBossHitOff);
                    int rawPlayerHitOff = 35;
                    DemoModConfig.EvaluateBeforeTakeDamage(p2, p1, ref rawPlayerHitOff);
                    int worldEntDmgOff = DemoModConfig.ModifyWorldEntityDamage(25, p1);
                    Check(rawBossHitOff == 500 && rawPlayerHitOff == 35 && worldEntDmgOff == 25,
                        "Official Public Release: EvaluateBeforeTakeDamage & ModifyWorldEntityDamage leave all combat damage 100% untouched");
                }
                else
                {
                    // 3. Non-destructive Story & Kit Unlock + Real Save Protection + Temporary Final Boss Seal Verification
                    int realUnlockedBefore = StoryProgressManager.HighestUnlockedStage;
                    DemoModConfig.UnlockAllStoryAndBosses = true;
                    DemoModConfig.UnlockAllWeaponsAndSkills = true;
                    DemoModConfig.ProtectRealSaveWhenModActive = true;

                    if (StoryDatabase.IsFinalBossSealed)
                    {
                        Check(StoryProgressManager.IsStageUnlocked(20) && !StoryProgressManager.IsStageUnlocked(21) && !StoryProgressManager.IsChapterVisible(6),
                            "DemoMod respects Final Boss Seal: Stages 1..20 open, Stage 21 & Chapter 6 strictly sealed!");
                    }
                    else
                    {
                        Check(StoryProgressManager.IsStageUnlocked(21),
                            "DemoMod UnlockAllStoryAndBosses unlocks Final Boss Stage 21");
                    }
                    var storyWeapons = StoryProgressManager.GetAvailableWeapons(isStoryMode: true, isCoopBoss: false);
                    var storySkills = StoryProgressManager.GetAvailableSkills(isStoryMode: true, isCoopBoss: false);
                    Check(storyWeapons.Count == 9 && storySkills.Count == 11,
                        $"DemoMod unlocks full 9 playable weapons & 11 playable skills in Story Mode (actual={storyWeapons.Count}W/{storySkills.Count}S)");
                    Check(!storyWeapons.Contains(WeaponType.BossScepterBlade) && !storyWeapons.Contains(WeaponType.BossVoidScythe),
                        "DemoMod keeps Final Boss exclusive weapons safely locked");

                    // Also verify unsealed Stage 21 Ending cutscene hook works cleanly when unsealed on presentation day
                    StoryDatabase.IsFinalBossSealed = false;
                    try
                    {
                        StoryCompletionResult comp = StoryProgressManager.CompleteStage(StoryDatabase.GetStage(21));
                        Check(comp.completedEntireStory && comp.unlockedChapterLore,
                            "CompleteStage(21) under DemoMod fires full Ending & Chapter Lore Cutscene when unsealed");
                    }
                    finally
                    {
                        StoryDatabase.ResetFinalBossSealToDefault();
                    }

                    DemoModConfig.ResetAllMods();
                    Check(StoryProgressManager.HighestUnlockedStage == realUnlockedBefore,
                        $"Real PlayerPrefs Story progress untouched after disabling Mod ({StoryProgressManager.HighestUnlockedStage} == {realUnlockedBefore})");

                    // 4. God Mode Protection (damage clamped to 0, player never dies)
                    hud.matchState = MatchState.Fighting;
                    DemoModConfig.GodModePlayer = true;
                    int rawBossHit = 9999;
                    DemoModConfig.EvaluateBeforeTakeDamage(p1, p2, ref rawBossHit);
                    Check(rawBossHit == 0 && DemoModConfig.IsProtectedGodMode(p1),
                        "GodMode clamps lethal incoming damage on demo human player to 0");

                    // 5. Smart One-Shot Boss (Preserves Final Boss Phase 1 -> Phase 2 by default!)
                    bmc.isActive = true;
                    bmc.mechanicId = BossMechanicId.FinalBoss_TwoPhaseSovereign;
                    bmc.currentBossPhase = 1;
                    bmc.virtualShieldHp = 200;
                    DemoModConfig.OneShotBoss = true;
                    DemoModConfig.OneShotSkipPhases = false;

                    int rawPlayerHit = 35;
                    DemoModConfig.EvaluateBeforeTakeDamage(p2, p1, ref rawPlayerHit);
                    Check(bmc.virtualShieldHp == 0 && bmc.currentBossPhase == 1 && rawPlayerHit >= p2.maxHealth * 4,
                        "Smart One-Shot (SkipPhases=false): breaks Virtual Shield, deals lethal bar damage & preserves Phase 1 -> Phase 2 morph!");

                    // Optional SkipPhases=true jumps straight to lethal final phase
                    DemoModConfig.OneShotSkipPhases = true;
                    int rawSkipHit = 35;
                    DemoModConfig.EvaluateBeforeTakeDamage(p2, p1, ref rawSkipHit);
                    Check(bmc.currentBossPhase == 2 && rawSkipHit >= p2.maxHealth * 4,
                        "Smart One-Shot (SkipPhases=true): skips straight to final phase for instant Story Ending finish");

                    // World entity (Elite 5 Pillars / Astral Twin) 1-hit shatter
                    Check(DemoModConfig.ModifyWorldEntityDamage(25, p1) >= 9999,
                        "One-Shot shatters Elite 5 Ancient Pillars & Astral Twin in 1 hit");

                    // 6. Hard Safety Lock on Online Client / Network Session
                    GameObject raidObj = new GameObject("TempRaidMgr");
                    raidObj.transform.SetParent(tempRoot.transform, false);
                    BossRaidManager raid = raidObj.AddComponent<BossRaidManager>();
                    var soloLo = new[] { RaidPlayerLoadout.CreateDefault(0, "Client1") };
                    raid.StartRaidMatch(RaidBossId.Elite1_GrandBrother, soloLo, localSlotIndex: 0, isNetworkClient: true);
                    Check(!DemoModConfig.IsCombatModAllowed,
                        "Safety Lock: IsCombatModAllowed == false when IsNetworkClientMode is active");

                    int untouchedDmg = 50;
                    DemoModConfig.EvaluateBeforeTakeDamage(raid.RaidBoss, raid.RaidPlayers[0], ref untouchedDmg);
                    Check(untouchedDmg == 50,
                        "Safety Lock: Online Client cannot apply One-Shot or GodMode damage overrides");
                    raid.CleanupRaid(restorePvpDefaults: true);

                    // 7. ResetAllMods clean state
                    DemoModConfig.ResetAllMods();
                    Check(!DemoModConfig.HasAnyActiveMod && Mathf.Approximately(DemoModConfig.CombatTimeScale, 1.0f),
                        "ResetAllMods() disables every switch and restores CombatTimeScale to 1.0x");
                }
            }
            catch (Exception ex)
            {
                Check(false, $"Unhandled exception during DemoMod & Menu verification: {ex}");
            }
            finally
            {
                DemoModConfig.ResetAllMods();
                StoryProgressManager.DemoUnlockAll = prevDemoUnlock;
                if (BossRaidManager.IsRaidActiveGlobal)
                {
                    BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: true);
                }
                if (tempRoot != null) UnityEngine.Object.DestroyImmediate(tempRoot);
                GameManager.Instance = prevGm;
                ArenaBuilder.Instance = prevArena;
                FightHUD.Instance = prevHud;
            }

            _report.AppendLine();
            _report.AppendLine($"TOTAL: {_passed} PASSED, {_failed} FAILED");
            string reportPath = Path.Combine(Application.dataPath, "..", "demo_mod_menu_unity_report.txt");
            File.WriteAllText(reportPath, _report.ToString(), Encoding.UTF8);
            Debug.Log($"[DemoModAndMenuVerifier] Completed: {_passed} PASSED, {_failed} FAILED. Report: {reportPath}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
            }
        }

        private static void Check(bool condition, string message)
        {
            if (condition)
            {
                _passed++;
                _report.AppendLine($"  [PASS] {message}");
            }
            else
            {
                _failed++;
                _report.AppendLine($"  [FAIL] {message}");
                Debug.LogError($"[DemoModAndMenuVerifier] FAIL: {message}");
            }
        }
    }
}
#endif
