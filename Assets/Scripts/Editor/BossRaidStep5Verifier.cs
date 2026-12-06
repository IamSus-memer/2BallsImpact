#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using Mirror;
using UnityEditor;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Raid;
using ShadowFight2D.UI;

namespace ShadowFight2D.Editor
{
    public static class BossRaidStep5Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 5 (30Hz/15Hz Combat Sync)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 5 (30Hz/15Hz SYNC) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep5Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;

            try
            {
                Story.StoryDatabase.IsFinalBossSealed = false; // Verify full Final Boss Raid sync engine even while public seal is active
                // Initialize Mirror IL Weaver generated read/writers in EditMode
                Type genType = typeof(ShadowNetworkManager).Assembly.GetType("Mirror.GeneratedNetworkCode");
                MethodInfo initMethod = genType?.GetMethod("InitReadWriters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                Check(initMethod != null, "Mirror IL Weaver GeneratedNetworkCode.InitReadWriters() present");
                initMethod?.Invoke(null, null);

                // Isolated runtime harness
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

                GameObject netObj = new GameObject("TempShadowNetMgr");
                netObj.transform.SetParent(tempRoot.transform, false);
                ShadowNetworkManager net = netObj.AddComponent<ShadowNetworkManager>();
                net.ClearBossRaidRoomState();

                // Start a 3P Final Boss Raid
                var loadouts = new RaidPlayerLoadout[]
                {
                    RaidPlayerLoadout.CreateDefault(0, "Host1"),
                    RaidPlayerLoadout.CreateDefault(1, "Client2"),
                    RaidPlayerLoadout.CreateDefault(2, "Client3")
                };
                bool started = raid.StartRaidMatch(RaidBossId.FinalBoss_CorruptedKing, loadouts, localSlotIndex: 0);
                Check(started && BossRaidManager.IsRaidActiveGlobal, "3P Final Boss Raid started on ChaosThrone");
                Check(!arena.IsChaosThroneMorphed, "ChaosThrone starts in intact Phase 1 Golden Palace");

                // TEST 1: Build ~30Hz RaidFighterSyncMsg -> Mirror Binary Wire -> Apply on Client!
                FighterController f0 = raid.RaidPlayers[0];
                FighterController f1 = raid.RaidPlayers[1];
                FighterController f2 = raid.RaidPlayers[2];
                FighterController boss = raid.RaidBoss;

                f0.transform.position = new Vector3(-14.2f, -1.3f, 0f);
                f0.currentHealth = 820;
                f0.matchTotalDamageDealt = 4500;
                f0.matchMaxCombo = 19;
                f0.matchParryCount = 7;

                f1.transform.position = new Vector3(-4.5f, -3.3f, 0f);
                f1.isDowned = true;
                f1.reviveProgress = 0.65f;
                f1.currentHealth = 1;

                f2.transform.position = new Vector3(11.4f, 0.8f, 0f);
                f2.currentHealth = 910;

                boss.transform.position = new Vector3(3.2f, -2.5f, 0f);
                boss.transform.localScale = Vector3.one * 2.02f;
                boss.currentHealth = 1880;
                boss.maxHealth = 2350;
                boss.skinType = SkinType.BossVoidSovereign;
                boss.weaponType = WeaponType.BossVoidScythe;

                RaidFighterSyncMsg hostFighterMsg = net.BuildRaidFighterSyncMsg();
                Check(hostFighterMsg.fighters != null && hostFighterMsg.fighters.Length == 4,
                    "BuildRaidFighterSyncMsg batches all 4 combatants (3P + 1 Boss)");

                RaidFighterSyncMsg wireFighterMsg = RoundTrip(hostFighterMsg);
                Check(wireFighterMsg.fighters != null && wireFighterMsg.fighters.Length == 4,
                    "RaidFighterSyncMsg Mirror IL Weaver binary round-trip exact");

                // Simulate Client having stale values, then apply deserialized wire packet
                f0.transform.position = Vector3.zero;
                f0.currentHealth = 1000;
                f0.matchTotalDamageDealt = 0;
                f1.isDowned = false;
                f1.reviveProgress = 0f;
                boss.transform.localScale = Vector3.one * 1.45f;
                boss.skinType = SkinType.BossEmperor;
                boss.weaponType = WeaponType.BossScepterBlade;

                raid.ApplyNetworkFighterSync(wireFighterMsg);

                Check(Mathf.Abs(f0.transform.position.x - (-14.2f)) < 0.01f && f0.currentHealth == 820,
                    "Client P1 position & HP synced from 30Hz snapshot");
                Check(raid.MatchStats[0].totalDamageDealt == 4500 && raid.MatchStats[0].highestCombo == 19 && raid.MatchStats[0].parryCount == 7,
                    "Client scoreboard stats (DPS/Combo/Parry) synced live");
                Check(f1.isDowned && Mathf.Abs(f1.reviveProgress - 0.65f) < 0.001f && f1.currentHealth == 1,
                    "Client P2 Downed & 65% Revive progress synced accurately");
                Check(Mathf.Abs(boss.transform.localScale.x - 2.02f) < 0.005f
                      && boss.skinType == SkinType.BossVoidSovereign
                      && boss.weaponType == WeaponType.BossVoidScythe
                      && boss.currentHealth == 1880 && boss.maxHealth == 2350,
                    "Client Boss Phase 2 scale (2.02x), BossVoidSovereign skin & BossVoidScythe weapon synced");

                // TEST 2: Build ~15Hz RaidBossStateMsg -> Mirror Wire -> Apply + ChaosThrone Morph!
                RaidBossStateMsg hostBossState = net.BuildRaidBossStateMsg();
                hostBossState.bossDisplayName = "Chúa Tể Hỗn Mang";
                hostBossState.bossPhase = 2;
                hostBossState.barsRemaining = 2;
                hostBossState.barsMax = 2;
                hostBossState.virtualShieldHp = 140;
                hostBossState.virtualShieldMaxHp = 200;
                hostBossState.spaceShatterCrackPercent = 42.5f;
                hostBossState.remainingAstralPillars = 3;
                hostBossState.aggroSlotIndex = 2;
                hostBossState.matchTimeRemaining = 295.5f;
                hostBossState.sharedRevivesRemaining = 1;
                hostBossState.chaosGravityOverride = 0.72f;
                hostBossState.isChaosThroneMorphed = true;

                RaidBossStateMsg wireBossState = RoundTrip(hostBossState);
                Check(wireBossState.bossDisplayName == "Chúa Tể Hỗn Mang" && wireBossState.isChaosThroneMorphed
                      && Mathf.Approximately(wireBossState.chaosGravityOverride, 0.72f),
                    "RaidBossStateMsg Mirror IL Weaver binary round-trip exact");

                raid.ApplyNetworkBossState(wireBossState);

                Check(arena.IsChaosThroneMorphed, "Client automatically triggered ChaosThrone Phase 2 Palace Collapse!");
                Check(Mathf.Approximately(arena.chaosGravityOverride, 0.72f), "Client synced chaosGravityOverride (0.72x)");
                Check(boss.fighterName == "Chúa Tể Hỗn Mang" && boss.bossMechanic.currentBossPhase == 2
                      && boss.bossMechanic.raidHpBarsRemaining == 2 && boss.bossMechanic.raidHpBarsMax == 2,
                    "Client Boss Phase 2 name & Multi-Bar stack (2/2) synced");
                Check(boss.bossMechanic.virtualShieldHp == 140 && boss.bossMechanic.remainingAstralPillars == 3,
                    "Client Boss Virtual Shield & Astral Pillar counters synced");
                Check(raid.ActiveAggroTarget == f2 && raid.SharedRevivesRemaining == 1 && Mathf.Approximately(raid.MatchTimeRemaining, 295.5f),
                    "Client Aggro Target (Slot 3), Shared Revives (1), and Match Timer synced");

                // TEST 3: Authoritative Match End Sync
                wireBossState.isRaidFinished = true;
                wireBossState.didPartyWin = true;
                wireBossState.resultReason = "ĐÃ HẠ GỤC VỊ VUA HẮC HÓA!";
                raid.ApplyNetworkBossState(wireBossState);
                Check(raid.IsRaidFinished && raid.DidPartyWin && hud.matchState == MatchState.MatchOver,
                    "Client cleanly enters Victory MatchOver state upon Host completion sync");
            }
            catch (Exception ex)
            {
                Fail("UnhandledException", ex.ToString());
            }
            finally
            {
                Story.StoryDatabase.ResetFinalBossSealToDefault();
                if (BossRaidManager.Instance != null) BossRaidManager.Instance.CleanupRaid(false);
                UnityEngine.Object.DestroyImmediate(tempRoot);
                GameManager.Instance = prevGm;
                ArenaBuilder.Instance = prevArena;
                FightHUD.Instance = prevHud;
            }

            _report.AppendLine();
            _report.AppendLine($"SUMMARY: PASSED={_passed}, FAILED={_failed}");

            string reportPath = GetReportOutputPath();
            try
            {
                string dir = Path.GetDirectoryName(reportPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(reportPath, _report.ToString(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[BossRaidStep5Verifier] Could not write report: {ex.Message}");
            }

            Debug.Log(_report.ToString());
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
            }
        }

        private static T RoundTrip<T>(T msg) where T : struct, NetworkMessage
        {
            using (NetworkWriterPooled writer = NetworkWriterPool.Get())
            {
                writer.Write(msg);
                using (NetworkReaderPooled reader = NetworkReaderPool.Get(writer.ToArraySegment()))
                {
                    return reader.Read<T>();
                }
            }
        }

        private static string GetReportOutputPath()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-raidReportPath") return args[i + 1];
            }
            return Path.Combine(Application.dataPath, "..", "Temp", "unity_step5_report.txt");
        }

        private static void Check(bool cond, string name, string detail = "")
        {
            if (cond)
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
            Debug.LogError($"[BossRaidStep5Verifier FAIL] {name}: {detail}");
        }
    }
}
#endif
