#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;
using ShadowFight2D.UI;

namespace ShadowFight2D.Editor
{
    public static class BossRaidStep7Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 7 (HUD, Spectator & Scoreboard)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 7 (HUD, SPECTATOR & SCOREBOARD) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep7Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;

            try
            {
                Story.StoryDatabase.IsFinalBossSealed = false; // Verify full Final Boss Raid multi-bar engine even while public seal is active
                // 1. Multi-bar color hierarchy verification (Bar 3 Violet != Bar 2 Amber != Bar 1 Crimson)
                Color bar3 = FightHUD.GetRaidBossMultiBarColor(3, false);
                Color bar2 = FightHUD.GetRaidBossMultiBarColor(2, false);
                Color bar1 = FightHUD.GetRaidBossMultiBarColor(1, false);
                Color bar2Chaos = FightHUD.GetRaidBossMultiBarColor(2, true);
                Check(bar3 != bar2 && bar2 != bar1 && bar3 != bar1,
                    "Multi-bar Boss HP layers have 3 distinct tier colors (×3 Violet, ×2 Amber, ×1 Crimson)");
                Check(bar2Chaos != bar2,
                    "Chaos Phase 2 shifts multi-bar palette dynamically");

                // 2. Clear time formatting verification
                Check(FightHUD.FormatRaidTime(0f) == "00:00.0" && FightHUD.FormatRaidTime(125.4f) == "02:05.4",
                    $"FormatRaidTime formats mm:ss.f accurately ({FightHUD.FormatRaidTime(125.4f)})");

                // 3. Build isolated runtime harness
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

                GameObject p2Obj = new GameObject("TempP2");
                p2Obj.transform.SetParent(tempRoot.transform, false);
                FighterController p2 = p2Obj.AddComponent<FighterController>();
                p2.playerId = PlayerId.Player2;

                GameObject hudObj = new GameObject("TempHUD");
                hudObj.transform.SetParent(tempRoot.transform, false);
                FightHUD hud = hudObj.AddComponent<FightHUD>();
                FightHUD.Instance = hud;
                hud.p1 = p1;
                hud.p2 = p2;
                hud.matchState = MatchState.Fighting;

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

                GameObject raidObj = new GameObject("TempRaidMgr");
                raidObj.transform.SetParent(tempRoot.transform, false);
                BossRaidManager raid = raidObj.AddComponent<BossRaidManager>();

                // 4. Start 3P Final Boss Raid as Active Fighter (Slot 0)
                var loadouts = new[]
                {
                    RaidPlayerLoadout.CreateDefault(0, "KiemKhach"),
                    RaidPlayerLoadout.CreateDefault(1, "SatThu"),
                    RaidPlayerLoadout.CreateDefault(2, "PhapSu")
                };
                bool started3P = raid.StartRaidMatch(RaidBossId.FinalBoss_CorruptedKing, loadouts, localSlotIndex: 0);
                Check(started3P && BossRaidManager.IsRaidActiveGlobal, "3P Final Boss Raid started for HUD verification");

                BossMechanicController bmc = raid.RaidBoss.bossMechanic;
                string titleP1 = FightHUD.GetRaidBossRuntimeTitle(raid, bmc);
                Check(!titleP1.Contains("PHASE") && titleP1.Contains("VỊ VUA HẮC HÓA"),
                    $"Final Boss Phase 1 runtime title hides Phase 2 spoiler: '{titleP1}'");

                // Switch to Phase 2 and verify live title auto-updates to CHÚA TỂ HỖN MANG
                bmc.currentBossPhase = 2;
                string titleP2 = FightHUD.GetRaidBossRuntimeTitle(raid, bmc);
                Check(titleP2.Contains("CHÚA TỂ HỖN MANG") && titleP2.Contains("PHASE 2"),
                    $"Final Boss Phase 2 auto-switches title to: '{titleP2}'");

                // 5. Active Fighter vs Downed vs Spectator state checks
                Check(!hud.IsLocalRaidSpectator() && !hud.IsLocalRaidSpectatorOrDowned(),
                    "Alive local fighter: IsLocalRaidSpectator=false, IsLocalRaidSpectatorOrDowned=false");

                raid.RaidPlayers[0].isDowned = true;
                Check(!hud.IsLocalRaidSpectator() && hud.IsLocalRaidSpectatorOrDowned(),
                    "Downed local fighter: still Fighter (not pure Spectator), spectator camera switcher enabled");
                raid.RaidPlayers[0].isDowned = false;

                // 6. Spectator Mode (localSlotIndex = -1) + Camera Cycle Verification
                bool startedSpec = raid.StartRaidMatch(RaidBossId.Elite5_AstralGuardian, loadouts, localSlotIndex: -1);
                Check(startedSpec && hud.IsLocalRaidSpectator() && hud.IsLocalRaidSpectatorOrDowned(),
                    "Spectator (slot -1): IsLocalRaidSpectator=true (Action Dock hidden, Spectator Banner active)");

                string e5Title = FightHUD.GetRaidBossRuntimeTitle(raid, raid.RaidBoss.bossMechanic);
                Check(e5Title.Contains("TINH TÚ"), $"Elite 5 runtime title correct: '{e5Title}'");

                camFollow.raidSpectatorFocusMode = -1;
                Check(camFollow.GetRaidSpectatorCameraLabel().Contains("TOÀN CẢNH"), "Spectator default camera = Toàn cảnh Đội & Boss");
                camFollow.CycleRaidSpectatorCamera(); // -> 0
                Check(camFollow.raidSpectatorFocusMode == 0 && camFollow.GetRaidSpectatorCameraLabel().Contains("KiemKhach"),
                    "Spectator camera cycle 1 -> Slot 1 (KiemKhach)");
                camFollow.CycleRaidSpectatorCamera(); // -> 1
                Check(camFollow.raidSpectatorFocusMode == 1, "Spectator camera cycle 2 -> Slot 2");
                camFollow.CycleRaidSpectatorCamera(); // -> 2
                Check(camFollow.raidSpectatorFocusMode == 2, "Spectator camera cycle 3 -> Slot 3");
                camFollow.CycleRaidSpectatorCamera(); // -> 3 (Boss)
                Check(camFollow.raidSpectatorFocusMode == 3 && camFollow.GetRaidSpectatorCameraLabel().Contains("BOSS"),
                    "Spectator camera cycle 4 -> Boss Close-up");
                camFollow.CycleRaidSpectatorCamera(); // -> -1 (wrap)
                Check(camFollow.raidSpectatorFocusMode == -1, "Spectator camera wraps back to Auto (-1)");

                // 7. Party Scoreboard Live Stats & MVP Verification
                raid.RaidPlayers[0].matchTotalDamageDealt = 4800;
                raid.RaidPlayers[0].matchMaxCombo = 14;
                raid.RaidPlayers[0].matchParryCount = 5;
                raid.RaidPlayers[1].matchTotalDamageDealt = 7250;
                raid.RaidPlayers[1].matchMaxCombo = 22;
                raid.RaidPlayers[1].matchParryCount = 9;
                raid.RaidPlayers[2].matchTotalDamageDealt = 3100;
                raid.RaidPlayers[2].matchMaxCombo = 9;
                raid.RaidPlayers[2].matchParryCount = 3;
                raid.MatchStats[2].revivesPerformed = 2;

                raid.SyncLivePlayerStats();
                Check(raid.MatchStats[0].totalDamageDealt == 4800
                    && raid.MatchStats[1].totalDamageDealt == 7250
                    && raid.MatchStats[1].highestCombo == 22
                    && raid.MatchStats[1].parryCount == 9
                    && raid.MatchStats[2].revivesPerformed == 2,
                    "Party Scoreboard MatchStats synced accurately for all 3 players (Damage, Combo, Parry, Revives)");

                // 8. Navigation Flows: Return to Raid Lobby, Restart Solo Raid, Return to Main Menu (Zero Leaks)
                hud.ReturnFromBossRaidToLobby();
                Check(!BossRaidManager.IsRaidActiveGlobal
                    && hud.matchState == MatchState.Selection
                    && hud.currentMenuMode == GameMenuMode.BossRaidSetup,
                    "ReturnFromBossRaidToLobby() cleans Raid and returns cleanly to BossRaidSetup");

                bool restartedSolo = hud.RestartBossRaidMatch();
                Check(restartedSolo && BossRaidManager.IsRaidActiveGlobal
                    && hud.matchState == MatchState.Fighting
                    && raid.RaidPlayers.Count == 1,
                    "RestartBossRaidMatch() launches clean 1P Solo Raid (0 AI bots)");

                // Out-of-bounds spectator slot in 1P safely clamps to -1
                camFollow.SetRaidSpectatorCameraMode(2);
                Check(camFollow.raidSpectatorFocusMode == -1,
                    "SetRaidSpectatorCameraMode(2) in 1P safely falls back to -1 (Auto)");

                // Generic ReturnToMainMenu() during Raid also cleans up Raid safely
                hud.ReturnToMainMenu();
                Check(!BossRaidManager.IsRaidActiveGlobal
                    && hud.matchState == MatchState.Selection
                    && hud.currentMenuMode == GameMenuMode.MainMenu,
                    "ReturnToMainMenu() during Raid cleans up BossRaidManager and restores MainMenu cleanly");
            }
            catch (Exception ex)
            {
                Check(false, $"Unhandled exception during Step 7 verification: {ex}");
            }
            finally
            {
                Story.StoryDatabase.ResetFinalBossSealToDefault();
                if (BossRaidManager.IsRaidActiveGlobal)
                {
                    BossRaidManager.Instance.CleanupRaid(restorePvpDefaults: false);
                }
                if (tempRoot != null) UnityEngine.Object.DestroyImmediate(tempRoot);
                GameManager.Instance = prevGm;
                ArenaBuilder.Instance = prevArena;
                FightHUD.Instance = prevHud;
            }

            _report.AppendLine();
            _report.AppendLine($"TOTAL: {_passed} PASSED, {_failed} FAILED");
            string reportPath = Path.Combine(Application.dataPath, "..", "boss_raid_step7_unity_report.txt");
            File.WriteAllText(reportPath, _report.ToString(), Encoding.UTF8);
            Debug.Log($"[BossRaidStep7Verifier] Completed: {_passed} PASSED, {_failed} FAILED. Report: {reportPath}");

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
                Debug.LogError($"[BossRaidStep7Verifier] FAIL: {message}");
            }
        }
    }
}
#endif
