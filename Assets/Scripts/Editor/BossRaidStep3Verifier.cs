#if UNITY_EDITOR
using System;
using System.IO;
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
    public static class BossRaidStep3Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 3 (4P Network Room)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 3 (4P MIRROR ROOM) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep3Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;

            try
            {
                Story.StoryDatabase.IsFinalBossSealed = false; // Verify full Final Boss Raid network engine even while public seal is active
                // 1. Test REAL Mirror IL Weaver serialization round-trip of all RaidNetworkMessages
                Test1_MirrorWeaverSerialization();

                // 2. Spin up isolated ShadowNetworkManager + GameManager + BossRaidManager
                GameObject netObj = new GameObject("TempShadowNetMgr");
                netObj.transform.SetParent(tempRoot.transform, false);
                ShadowNetworkManager net = netObj.AddComponent<ShadowNetworkManager>();
                net.ClearBossRaidRoomState();

                Test2_FourPlayerRoomLimitAndAutoSpectator(net);
                Test3_LobbyRoleSwitching(net);
                Test4_ZeroTrustLoadoutSanitizeAndOwnership(net);

                // 3. Spin up GameManager + BossRaidManager for mid-match disconnect & late-join tests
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

                Test5_MidMatchDisconnectAndLateJoin(net, raid);
                Test6_CleanupLeavesZeroStaleState(net);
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
                Debug.LogError($"[BossRaidStep3Verifier] Could not write report: {ex.Message}");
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
                if (args[i] == "-raidReportPath") return args[i + 1];
            }
            return Path.Combine(Application.dataPath, "..", "Temp", "unity_step3_report.txt");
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
            Debug.LogError($"[BossRaidStep3Verifier FAIL] {name}: {detail}");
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

        private static void Test1_MirrorWeaverSerialization()
        {
            _report.AppendLine("--- TEST 1: MIRROR IL WEAVER SERIALIZATION ROUND-TRIP ---");

            // In EditMode, [RuntimeInitializeOnLoadMethod] has not fired yet — invoke Mirror's woven InitReadWriters() explicitly
            Type genType = typeof(ShadowNetworkManager).Assembly.GetType("Mirror.GeneratedNetworkCode");
            System.Reflection.MethodInfo initMethod = genType != null
                ? genType.GetMethod("InitReadWriters", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                : null;
            Check(initMethod != null, "Mirror IL Weaver generated Mirror.GeneratedNetworkCode.InitReadWriters()");
            initMethod?.Invoke(null, null);

            var lobby = new RaidLobbyStateMsg
            {
                selectedBossId = (int)RaidBossId.FinalBoss_CorruptedKing,
                maxRoomMembers = 4,
                totalRoomMembers = 4,
                isMatchInProgress = false,
                slots = new RaidSlotStateNet[]
                {
                    new RaidSlotStateNet { slotIndex = 0, isOccupied = true, connectionId = 0, playerName = "HostA", skinType = (int)SkinType.Taiji, colorIndex = 0, weaponType = (int)WeaponType.WindTome, skill1 = (int)SkillId.TempestWindCombo, skill2 = (int)SkillId.DarkSurge, isReady = true },
                    new RaidSlotStateNet { slotIndex = 1, isOccupied = true, connectionId = 1, playerName = "AllyB", skinType = (int)SkinType.Cyber, colorIndex = 2, weaponType = (int)WeaponType.CyberLightblade, skill1 = (int)SkillId.CyberVanguard, skill2 = (int)SkillId.ShadowStep, isReady = false },
                    new RaidSlotStateNet { slotIndex = 2, isOccupied = true, connectionId = 2, playerName = "AllyC", skinType = (int)SkinType.Celestial, colorIndex = 3, weaponType = (int)WeaponType.CelestialRing, skill1 = (int)SkillId.WormholeShift, skill2 = (int)SkillId.ForgeQuake, isReady = true }
                },
                spectators = new RaidSpectatorInfoNet[]
                {
                    new RaidSpectatorInfoNet { connectionId = 3, playerName = "WatcherD" }
                },
                statusBanner = "Test Lobby Sync"
            };
            RaidLobbyStateMsg rtLobby = RoundTrip(lobby);
            Check(rtLobby.selectedBossId == (int)RaidBossId.FinalBoss_CorruptedKing
                  && rtLobby.totalRoomMembers == 4
                  && rtLobby.slots != null && rtLobby.slots.Length == 3
                  && rtLobby.slots[2].playerName == "AllyC"
                  && rtLobby.slots[2].weaponType == (int)WeaponType.CelestialRing
                  && rtLobby.spectators != null && rtLobby.spectators.Length == 1
                  && rtLobby.spectators[0].playerName == "WatcherD",
                "RaidLobbyStateMsg Mirror Weaver round-trip exact");

            RaidInputMsg rtIn = RoundTrip(new RaidInputMsg { slotIndex = 2, horizontal = -1f, vertical = 1f, jump = true, skill2 = true });
            Check(rtIn.slotIndex == 2 && Mathf.Approximately(rtIn.horizontal, -1f) && rtIn.jump && rtIn.skill2,
                "RaidInputMsg Mirror Weaver round-trip exact");

            RaidSlotConfigMsg rtCfg = RoundTrip(new RaidSlotConfigMsg { slotIndex = 1, weaponType = (int)WeaponType.ForgeHammer, skill1 = (int)SkillId.ForgeQuake, isReady = true });
            Check(rtCfg.slotIndex == 1 && rtCfg.weaponType == (int)WeaponType.ForgeHammer && rtCfg.isReady,
                "RaidSlotConfigMsg Mirror Weaver round-trip exact");

            RaidMatchControlMsg rtCtrl = RoundTrip(new RaidMatchControlMsg { command = 3, bossId = 5, partyWon = true, bannerText = "VICTORY" });
            Check(rtCtrl.command == 3 && rtCtrl.partyWon && rtCtrl.bannerText == "VICTORY",
                "RaidMatchControlMsg Mirror Weaver round-trip exact");
        }

        private static void Test2_FourPlayerRoomLimitAndAutoSpectator(ShadowNetworkManager net)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 2: UNIFIED 4-PERSON ROOM (3 FIGHTERS + 1 SPECTATOR, REJECT 5TH) ---");

            Check(net.ServerAssignRaidJoin(0, "Host", false, out int s0, out bool r0, out _) && !r0 && s0 == 0, "Conn 0 (Host) -> Fighter Slot 0");
            Check(net.ServerAssignRaidJoin(1, "Friend1", false, out int s1, out bool r1, out _) && !r1 && s1 == 1, "Conn 1 -> Fighter Slot 1");
            Check(net.ServerAssignRaidJoin(2, "Friend2", false, out int s2, out bool r2, out _) && !r2 && s2 == 2, "Conn 2 -> Fighter Slot 2");
            Check(net.RaidActiveFighterCount == 3 && net.RaidTotalRoomMembers == 3, "3 active fighters seated");

            // 4th member tries fighter -> automatically seated as Spectator (max 3 fighters!)
            Check(net.ServerAssignRaidJoin(3, "Friend3", false, out int s3, out bool r3, out _) && !r3 && s3 == -1,
                "4th member auto-assigned to Spectator when 3 fighter slots full");
            Check(net.RaidActiveFighterCount == 3 && net.RaidSpectatorCount == 1 && net.RaidTotalRoomMembers == 4,
                "Room state: 3 Fighters + 1 Spectator = 4/4");

            // 5th member MUST be rejected (strict 4-person cap!)
            bool fifthOk = net.ServerAssignRaidJoin(4, "FifthUser", true, out _, out bool r4, out string reason4);
            Check(!fifthOk && r4 && net.RaidTotalRoomMembers == 4,
                "5th connection strictly rejected at 4-person cap", reason4);

            // Non-duplicate default colors across all 3 fighter slots
            int c0 = net.raidSlotLoadouts[0].colorIndex;
            int c1 = net.raidSlotLoadouts[1].colorIndex;
            int c2 = net.raidSlotLoadouts[2].colorIndex;
            Check(c0 != c1 && c1 != c2 && c0 != c2, "All 3 fighter slots receive distinct default colors", $"{c0}/{c1}/{c2}");
        }

        private static void Test3_LobbyRoleSwitching(ShadowNetworkManager net)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 3: FIGHTER <-> SPECTATOR ROLE SWITCHING IN LOBBY ---");

            // Conn 1 (Slot 1) moves to Spectator
            bool toSpec = net.ServerSwitchRaidRole(1, wantSpectator: true, preferredSlot: -1, out int ns1, out _);
            Check(toSpec && ns1 == -1 && net.raidSlotConnIds[1] == -1 && net.RaidActiveFighterCount == 2 && net.RaidSpectatorCount == 2,
                "Conn 1 switches Fighter Slot 1 -> Spectator (2F + 2S)");

            // Conn 3 (Spectator) claims open Fighter Slot 1
            bool toFight = net.ServerSwitchRaidRole(3, wantSpectator: false, preferredSlot: -1, out int ns3, out _);
            Check(toFight && ns3 == 1 && net.raidSlotConnIds[1] == 3 && net.RaidActiveFighterCount == 3 && net.RaidSpectatorCount == 1,
                "Conn 3 switches Spectator -> Fighter Slot 1 (3F + 1S)");

            // Conn 1 (Spectator) tries to switch to Fighter while 3/3 full -> cleanly blocked
            bool blocked = net.ServerSwitchRaidRole(1, wantSpectator: false, preferredSlot: -1, out int nsBlocked, out _);
            Check(!blocked && nsBlocked == -1 && net.RaidActiveFighterCount == 3,
                "Spectator cannot exceed 3 active fighters when slots full");
        }

        private static void Test4_ZeroTrustLoadoutSanitizeAndOwnership(ShadowNetworkManager net)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 4: ZERO-TRUST SANITIZE, OWNERSHIP & BOSS SELECTION ---");

            // Conn 3 owns Slot 1, tries editing Slot 0 (owned by Host Conn 0) -> blocked!
            bool hijack = net.ServerApplyRaidSlotConfig(3, new RaidSlotConfigMsg
            {
                slotIndex = 0,
                weaponType = (int)WeaponType.Katana,
                skill1 = (int)SkillId.ShadowStep,
                skill2 = (int)SkillId.DarkSurge
            });
            Check(!hijack, "Ownership guard blocks Conn 3 from editing Host Slot 0");

            // Conn 3 sends poisoned Final Boss gear on their own Slot 1 -> sanitized!
            bool appliedPoison = net.ServerApplyRaidSlotConfig(3, new RaidSlotConfigMsg
            {
                slotIndex = 1,
                skinType = (int)SkinType.BossVoidSovereign,
                colorIndex = -9,
                weaponType = (int)WeaponType.BossVoidScythe,
                skill1 = (int)SkillId.ChaosRiftCataclysm,
                skill2 = (int)SkillId.ImperialSwordArray,
                isReady = true
            });
            Check(appliedPoison, "Slot 1 owner config accepted for sanitization");
            RaidPlayerLoadout s1 = net.raidSlotLoadouts[1];
            Check(FighterCustomization.IsBossRaidAllowedWeapon(s1.weapon)
                  && FighterCustomization.IsBossRaidAllowedSkill(s1.skill1)
                  && FighterCustomization.IsBossRaidAllowedSkill(s1.skill2)
                  && s1.skill1 != s1.skill2
                  && FighterCustomization.IsPlayablePlayerSkin(s1.skin),
                "Host sanitized poisoned Final Boss loadout on Slot 1", $"{s1.weapon} / {s1.skill1}+{s1.skill2} / {s1.skin}");

            // Conn 2 sends legitimate full Elite loadout -> accepted 100%
            bool appliedElite = net.ServerApplyRaidSlotConfig(2, new RaidSlotConfigMsg
            {
                slotIndex = 2,
                skinType = (int)SkinType.Celestial,
                colorIndex = 4,
                weaponType = (int)WeaponType.CelestialRing,
                skill1 = (int)SkillId.WormholeShift,
                skill2 = (int)SkillId.ForgeQuake,
                isReady = true
            });
            Check(appliedElite && net.raidSlotLoadouts[2].weapon == WeaponType.CelestialRing
                  && net.raidSlotLoadouts[2].skill1 == SkillId.WormholeShift
                  && net.raidSlotLoadouts[2].skill2 == SkillId.ForgeQuake
                  && net.raidSlotLoadouts[2].isReady,
                "All Elite weapons & skills accepted in Boss Raid Lobby");

            // Non-Host cannot select Raid Boss; Host can!
            Check(!net.ServerSelectRaidBoss(2, RaidBossId.FinalBoss_CorruptedKing), "Non-Host blocked from changing Raid Boss");
            Check(net.ServerSelectRaidBoss(0, RaidBossId.FinalBoss_CorruptedKing)
                  && net.BuildRaidLobbyStateMsg().selectedBossId == (int)RaidBossId.FinalBoss_CorruptedKing,
                "Host changes Raid Boss & snapshot reflects immediately");
        }

        private static void Test5_MidMatchDisconnectAndLateJoin(ShadowNetworkManager net, BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 5: MID-MATCH DISCONNECT & LATE JOIN AS SPECTATOR ---");

            // Leave Slot 1 empty (Host Slot 0 + Ally Slot 2) to test non-contiguous slots
            net.ServerRemoveRaidMember(3, out _, out _);
            net.ServerRemoveRaidMember(1, out _, out _);
            Check(net.RaidActiveFighterCount == 2 && net.raidSlotConnIds[0] == 0 && net.raidSlotConnIds[1] == -1 && net.raidSlotConnIds[2] == 2,
                "Non-contiguous 2P room setup (Slot 0 & Slot 2 occupied)");

            RaidPlayerLoadout[] compact = net.CollectOccupiedRaidLoadouts(out int localCompact);
            Check(compact.Length == 2 && localCompact == 0, "CollectOccupiedRaidLoadouts compacts 2 occupied slots cleanly");

            bool started = raid.StartRaidMatch(RaidBossId.Elite2_BloodmoonLeader, compact, localSlotIndex: localCompact);
            // Match lobby slot index onto spawned fighters
            raid.RaidPlayers[0].raidSlotIndex = 0;
            raid.RaidPlayers[1].raidSlotIndex = 2;
            Check(started && BossRaidManager.IsRaidActiveGlobal, "Live 2P Boss Raid started");

            // Late joiner during active match is automatically Spectator
            Check(net.ServerAssignRaidJoin(9, "LateWatcher", false, out int lateSlot, out bool lateRej, out _)
                  && !lateRej && lateSlot == -1,
                "Late joiner during active match forced to Spectator");

            // Role switch mid-match is blocked
            Check(!net.ServerSwitchRaidRole(9, false, 1, out _, out _), "Role switch blocked during active Raid match");

            // Aggro on Conn 2 (Slot 2), then Conn 2 disconnects mid-match!
            raid.SetAggroTarget(raid.RaidPlayers[1]);
            net.ServerRemoveRaidMember(2, out string leftName, out int vacatedSlot);
            Check(vacatedSlot == 2 && leftName == "Friend2", "ServerRemoveRaidMember cleanly vacated Slot 2");
            Check(raid.RaidPlayers[1].IsDead, "Disconnected Slot 2 fighter cleanly marked Dead (no frozen ghost, 0 AI bot)");
            Check(raid.ActiveAggroTarget == raid.RaidPlayers[0], "Boss Aggro immediately retargeted to surviving Host (Slot 0)");
        }

        private static void Test6_CleanupLeavesZeroStaleState(ShadowNetworkManager net)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 6: ROOM TEARDOWN & ZERO STALE STATE ---");

            net.ClearBossRaidRoomState();
            Check(!net.isBossRaidNetworkSession && !BossRaidManager.IsRaidActiveGlobal, "Session & Raid both inactive after ClearBossRaidRoomState");
            Check(net.RaidTotalRoomMembers == 0 && net.RaidActiveFighterCount == 0 && net.RaidSpectatorCount == 0,
                "All 3 slots & spectators cleared (0 members)");
            Check(net.raidLocalAssignedSlot == -1, "Local assigned slot reset to -1");
        }
    }
}
#endif
