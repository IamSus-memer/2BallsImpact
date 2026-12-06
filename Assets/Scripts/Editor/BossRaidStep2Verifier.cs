#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    public static class BossRaidStep2Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 2 (Milestone 1 Complete)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 2 (MILESTONE 1) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep2Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;
            BossRaidManager prevRaid = BossRaidManager.Instance;

            try
            {
                Story.StoryDatabase.IsFinalBossSealed = false; // Verify full Final Boss Raid engine even while public seal is active
                // Spin up a clean isolated runtime harness inside Unity Engine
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
                p1.controlType = ControlType.Human;

                GameObject p2Obj = new GameObject("TempP2");
                p2Obj.transform.SetParent(tempRoot.transform, false);
                FighterController p2 = p2Obj.AddComponent<FighterController>();
                p2.playerId = PlayerId.Player2;
                p2.controlType = ControlType.AI_Medium;

                GameObject hudObj = new GameObject("TempHUD");
                hudObj.transform.SetParent(tempRoot.transform, false);
                FightHUD hud = hudObj.AddComponent<FightHUD>();
                FightHUD.Instance = hud;
                hud.p1 = p1;
                hud.p2 = p2;
                hud.matchState = MatchState.Fighting;
                hud.isTrainingMode = false;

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

                // Execute all live Unity engine tests
                Test1_Solo1PAllSixBosses(raid);
                Test2_ThreePlayerCoopFriendlyFireAndCollisions(raid);
                Test3_DynamicAggroSwitching(raid);
                Test4_MultiBarHpEnrageBurstAndDeath(raid);
                Test5_DownedAndReviveMechanics(raid);
                Test6_StunLockImmunity(raid);
                Test7_FinalBoss3PScalingAndBars(raid);
                Test8_CleanupAnd1v1Regression(raid, gm);
            }
            catch (Exception ex)
            {
                Fail("UnhandledException", ex.ToString());
            }
            finally
            {
                Story.StoryDatabase.ResetFinalBossSealToDefault();
                if (BossRaidManager.Instance != null)
                {
                    BossRaidManager.Instance.CleanupRaid(false);
                }
                UnityEngine.Object.DestroyImmediate(tempRoot);
                GameManager.Instance = prevGm;
                ArenaBuilder.Instance = prevArena;
                FightHUD.Instance = prevHud;
                // BossRaidManager.Instance is cleared by OnDestroy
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
                Debug.LogError($"[BossRaidStep2Verifier] Could not write report: {ex.Message}");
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
            return Path.Combine(Application.dataPath, "..", "Temp", "unity_step2_report.txt");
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
            Debug.LogError($"[BossRaidStep2Verifier FAIL] {name}: {detail}");
        }

        private static void Test1_Solo1PAllSixBosses(BossRaidManager raid)
        {
            _report.AppendLine("--- TEST 1: SOLO 1P ACROSS ALL 6 BOSSES (100% STORY SCALE, 0 BOTS) ---");
            var loadouts = new RaidPlayerLoadout[] { RaidPlayerLoadout.CreateDefault(0, "SoloHero") };

            for (int i = 0; i < BossRaidCatalog.Bosses.Length; i++)
            {
                RaidBossEntry entry = BossRaidCatalog.Bosses[i];
                StoryStageDef src = entry.GetSourceStageDef();
                bool started = raid.StartRaidMatch(entry.bossId, loadouts, localSlotIndex: 0);
                Check(started && raid.IsRaidActive, $"1P StartRaidMatch({entry.bossId})");
                Check(raid.RaidPlayers.Count == 1, $"1P[{i}] exact 1 human player (0 AI ally bots)", $"count={raid.RaidPlayers.Count}");
                Check(raid.RaidPlayers[0].controlType == ControlType.Human, $"1P[{i}] player is Human");
                Check(Mathf.Approximately(raid.RaidBoss.transform.localScale.x, src.enemyScale),
                    $"1P[{i}] Boss scale == 100% Story original ({src.enemyScale})",
                    $"actual={raid.RaidBoss.transform.localScale.x:F3}");
                Check(Mathf.Approximately(ArenaBuilder.Instance.arenaWidth, 50f),
                    $"1P[{i}] arenaWidth == 50m", $"arena={ArenaBuilder.Instance.currentArenaType}");
                Check(!raid.ActiveScaling.reviveEnabled && raid.SharedRevivesRemaining == 0,
                    $"1P[{i}] Revive disabled in Solo");
                Check(raid.RaidBoss.bossMechanic != null && raid.RaidBoss.bossMechanic.raidHpBarsMax == 1,
                    $"1P[{i}] Phase 1 HP bars == 1");
            }
        }

        private static void Test2_ThreePlayerCoopFriendlyFireAndCollisions(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 2: 3P CO-OP, SANITIZE, COLLISION IGNORE & FRIENDLY FIRE OFF ---");

            var poisonedSlot2 = new RaidPlayerLoadout
            {
                slotIndex = 2,
                playerName = "Hero3",
                skin = SkinType.BossVoidSovereign,
                colorIndex = -3,
                weapon = WeaponType.BossVoidScythe,
                skill1 = SkillId.ChaosRiftCataclysm,
                skill2 = SkillId.ImperialSwordArray,
                isReady = true
            };
            var loadouts = new RaidPlayerLoadout[]
            {
                RaidPlayerLoadout.CreateDefault(0, "Hero1"),
                RaidPlayerLoadout.CreateDefault(1, "Hero2"),
                poisonedSlot2
            };

            bool ok = raid.StartRaidMatch(RaidBossId.Elite3_ForgeMaster, loadouts, localSlotIndex: 0);
            Check(ok && raid.RaidPlayers.Count == 3, "3P Raid started with 3 human players (0 AI bots)");

            FighterController p1 = raid.RaidPlayers[0];
            FighterController p2 = raid.RaidPlayers[1];
            FighterController p3 = raid.RaidPlayers[2];
            FighterController boss = raid.RaidBoss;

            // Loadout sanitization check on live fighter
            Check(FighterCustomization.IsBossRaidAllowedWeapon(p3.weaponType), "Live P3 weapon sanitized from BossVoidScythe", $"weapon={p3.weaponType}");
            Check(FighterCustomization.IsBossRaidAllowedSkill(p3.skill1) && FighterCustomization.IsBossRaidAllowedSkill(p3.skill2),
                "Live P3 skills sanitized from Final Boss skills", $"{p3.skill1}/{p3.skill2}");
            Check(FighterCustomization.IsPlayablePlayerSkin(p3.skinType), "Live P3 skin sanitized from BossVoidSovereign", $"skin={p3.skinType}");

            // Cross-player & boss collision ignore
            Collider2D c1 = p1.GetComponent<Collider2D>();
            Collider2D c2 = p2.GetComponent<Collider2D>();
            Collider2D c3 = p3.GetComponent<Collider2D>();
            Collider2D cb = boss.GetComponent<Collider2D>();
            Check(Physics2D.GetIgnoreCollision(c1, c2) && Physics2D.GetIgnoreCollision(c1, c3)
                  && Physics2D.GetIgnoreCollision(c2, c3) && Physics2D.GetIgnoreCollision(c1, cb)
                  && Physics2D.GetIgnoreCollision(c2, cb) && Physics2D.GetIgnoreCollision(c3, cb),
                "All 6 fighter collider pairs have IgnoreCollision == true");

            // Hostile checks & Friendly Fire OFF
            Check(!p1.IsHostileTo(p2) && !p2.IsHostileTo(p3) && !p3.IsHostileTo(p1), "Teammates are non-hostile");
            Check(p1.IsHostileTo(boss) && p2.IsHostileTo(boss) && p3.IsHostileTo(boss), "All 3 players are hostile to Boss");
            Check(boss.IsHostileTo(p1) && boss.IsHostileTo(p2) && boss.IsHostileTo(p3), "Boss is hostile to all 3 players");

            int hpBefore = p2.currentHealth;
            p2.TakeDamage(250, Vector2.right * 8f, p1, false);
            Check(p2.currentHealth == hpBefore, "Friendly Fire OFF: P1 attacking P2 deals 0 damage", $"{p2.currentHealth} == {hpBefore}");

            var buf = new List<FighterController>();
            p1.GetActiveHostileTargets(buf);
            Check(buf.Count == 1 && buf[0] == boss, "Player hostile target list == [Boss]");
            boss.GetActiveHostileTargets(buf);
            Check(buf.Count == 3, "Boss hostile target list == [P1, P2, P3]", $"count={buf.Count}");

            // 3P Scaling verification on live Boss
            Check(Mathf.Abs(boss.transform.localScale.x - (1.20f * 1.18f)) < 0.005f,
                "3P Elite 3 live scale == 1.416x", $"actual={boss.transform.localScale.x:F3}");
            Check(boss.bossMechanic.raidHpBarsMax == 3 && boss.bossMechanic.raidHpBarsRemaining == 3,
                "3P Elite 3 live HP bars == 3");
            Check(raid.SharedRevivesRemaining == 3 && Mathf.Approximately(raid.MatchTimeRemaining, 300f),
                "3P Elite 3 shared revives == 3 & timer == 300s");
        }

        private static void Test3_DynamicAggroSwitching(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 3: DYNAMIC AGGRO TARGETING ---");

            FighterController p2 = raid.RaidPlayers[1];
            FighterController p3 = raid.RaidPlayers[2];
            FighterController boss = raid.RaidBoss;

            BossRaidManager.NotifyDamageToBoss(p3, 700);
            raid.ReevaluateAggroTarget();
            Check(raid.ActiveAggroTarget == p3 && boss.opponent == p3 && boss.bossMechanic.player == p3,
                "Aggro switches to highest-threat P3");

            BossRaidManager.NotifyDamageToBoss(p2, 1600);
            raid.ReevaluateAggroTarget();
            Check(raid.ActiveAggroTarget == p2 && boss.opponent == p2 && boss.bossMechanic.player == p2,
                "Aggro dynamically switches to P2 after burst damage");
        }

        private static void Test4_MultiBarHpEnrageBurstAndDeath(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 4: MULTI-BAR HP STACK (x3 -> x2 -> x1) & ENRAGE BURST ---");

            FighterController p1 = raid.RaidPlayers[0];
            FighterController p2 = raid.RaidPlayers[1];
            FighterController boss = raid.RaidBoss;
            BossMechanicController mech = boss.bossMechanic;

            p1.currentHealth = 700;
            p2.currentHealth = 600;
            float speedBefore = boss.moveSpeed;

            // Break Bar 3 -> 2
            boss.TakeDamage(99999, Vector2.zero, p1, false);
            Check(!boss.IsDead && boss.currentHealth == boss.maxHealth, "Bar 3 break refills Boss HP to 100%");
            Check(mech.raidHpBarsRemaining == 2 && mech.raidBrokenBarsCount == 1, "Bars remaining 3 -> 2");
            Check(Mathf.Abs(boss.moveSpeed - speedBefore * 1.08f) < 0.01f, "Enrage Burst boosts Boss speed +8%",
                $"{speedBefore:F2} -> {boss.moveSpeed:F2}");
            Check(p1.currentHealth == 800 && p2.currentHealth == 700, "Enrage Burst heals alive party +100 HP",
                $"P1={p1.currentHealth}, P2={p2.currentHealth}");
            Check(boss.raidInvulnUntil > Time.time, "Enrage Burst grants brief invuln frames");

            // Break Bar 2 -> 1
            boss.raidInvulnUntil = -10f;
            boss.TakeDamage(99999, Vector2.zero, p1, false);
            Check(!boss.IsDead && mech.raidHpBarsRemaining == 1 && mech.raidBrokenBarsCount == 2, "Bars remaining 2 -> 1");
            Check(p1.currentHealth == 900, "Second Enrage Burst heals party +100 HP again", $"P1={p1.currentHealth}");

            // Break final bar -> true death
            boss.raidInvulnUntil = -10f;
            boss.TakeDamage(99999, Vector2.zero, p1, false);
            Check(boss.IsDead, "Final bar depletion kills Raid Boss cleanly");
        }

        private static void Test5_DownedAndReviveMechanics(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 5: DOWNED STATE & REVIVE (3.0s, 45% HP) ---");

            var loadouts = new RaidPlayerLoadout[]
            {
                RaidPlayerLoadout.CreateDefault(0, "Hero1"),
                RaidPlayerLoadout.CreateDefault(1, "Hero2")
            };
            raid.StartRaidMatch(RaidBossId.Elite1_GrandBrother, loadouts, localSlotIndex: 0);
            FighterController p1 = raid.RaidPlayers[0];
            FighterController p2 = raid.RaidPlayers[1];
            FighterController boss = raid.RaidBoss;

            // Boss knocks P2 to 0 HP -> P2 enters Downed state instead of Dead
            p2.TakeDamage(99999, Vector2.zero, boss, false);
            Check(!p2.IsDead && p2.isDowned && p2.currentHealth == 1, "Lethal hit puts P2 into Downed state (not Dead)");
            Check(p2.IsInvulnerable && !p2.CanAct, "Downed player is invulnerable & cannot act");

            var buf = new List<FighterController>();
            boss.GetActiveHostileTargets(buf);
            Check(buf.Count == 1 && buf[0] == p1, "Downed P2 excluded from Boss hostile target list");

            // Complete Revive -> 45% HP + invuln
            p2.CompleteRaidRevive(raid.ActiveScaling.reviveHealPercent);
            Check(!p2.isDowned && p2.currentHealth == 450 && p2.raidInvulnUntil > Time.time,
                "CompleteRaidRevive restores 45% HP (450) & clears Downed", $"hp={p2.currentHealth}");
        }

        private static void Test6_StunLockImmunity(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 6: BOSS RAID STUN-LOCK IMMUNITY ---");

            FighterController boss = raid.RaidBoss;
            BossMechanicController mech = boss.bossMechanic;
            Check(mech.raidStunImmunityDuration > 0f, "2P Boss has stun immunity duration", $"{mech.raidStunImmunityDuration}s");

            mech.NotifyRaidBossHitStunEnded();
            Check(mech.IsRaidStunImmune(), "Boss becomes stun-immune right after exiting HitStun");

            boss.state = FighterState.Idle;
            boss.ApplyHitStun(0.5f, Vector2.right * 10f);
            Check(boss.state != FighterState.HitStun, "ApplyHitStun blocked during stun-lock immunity window");
        }

        private static void Test7_FinalBoss3PScalingAndBars(BossRaidManager raid)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 7: FINAL BOSS 3P SCALING CAP (2.02x) & MULTI-BAR ---");

            var loadouts = new RaidPlayerLoadout[]
            {
                RaidPlayerLoadout.CreateDefault(0, "Hero1"),
                RaidPlayerLoadout.CreateDefault(1, "Hero2"),
                RaidPlayerLoadout.CreateDefault(2, "Hero3")
            };
            raid.StartRaidMatch(RaidBossId.FinalBoss_CorruptedKing, loadouts, localSlotIndex: 0);
            FighterController boss = raid.RaidBoss;
            BossMechanicController mech = boss.bossMechanic;

            Check(ArenaBuilder.Instance.currentArenaType == ArenaType.ChaosThrone && Mathf.Approximately(ArenaBuilder.Instance.arenaWidth, 50f),
                "Final Boss Raid uses 50m ChaosThrone");
            Check(mech.raidPhase1Bars == 2 && mech.raidPhase2Bars == 2 && mech.raidHpBarsRemaining == 2,
                "Final Boss 3P has Phase 1 x2 + Phase 2 x2 bars");
            Check(Mathf.Abs(mech.raidResolvedPhase1Scale - 1.711f) < 0.005f
                  && Mathf.Abs(mech.raidResolvedPhase2Scale - 2.02f) < 0.005f,
                "Final Boss 3P scale P1=1.711x, P2 capped at 2.02x",
                $"P1={mech.raidResolvedPhase1Scale:F3}, P2={mech.raidResolvedPhase2Scale:F3}");
            Check(Mathf.Approximately(raid.MatchTimeRemaining, 420f), "Final Boss 3P timer == 420s");
        }

        private static void Test8_CleanupAnd1v1Regression(BossRaidManager raid, GameManager gm)
        {
            _report.AppendLine();
            _report.AppendLine("--- TEST 8: CLEANUP & 1v1 REGRESSION VERIFICATION ---");

            raid.CleanupRaid(restorePvpDefaults: true);

            Check(!raid.IsRaidActive && !BossRaidManager.IsRaidActiveGlobal, "Raid inactive after CleanupRaid");
            Check(raid.RaidPlayers.Count == 0 && raid.RaidBoss == null, "RaidPlayers & RaidBoss cleared");
            Check(!gm.player1.isRaidPlayer && !gm.player2.isRaidBoss && gm.player2.playerId == PlayerId.Player2,
                "GameManager P1/P2 flags & PlayerId restored to 1v1 defaults");
            Check(gm.player1.opponent == gm.player2 && gm.player2.opponent == gm.player1,
                "1v1 opponent links restored");
            Check(gm.player2.bossMechanic == null || (!gm.player2.bossMechanic.isActive && !gm.player2.bossMechanic.isRaidMode),
                "BossMechanicController deactivated & isRaidMode reset");
            Check(Mathf.Approximately(gm.player2.transform.localScale.x, 1.0f), "P2 scale restored to 1.0x");
            Check(StoryHealOrb.ActiveCount == 0, "All StoryHealOrbs cleared");

            var buf = new List<FighterController>();
            gm.player1.GetActiveHostileTargets(buf);
            Check(buf.Count == 1 && buf[0] == gm.player2, "1v1 GetActiveHostileTargets still returns [player2]");
            Check(gm.player1.IsHostileTo(gm.player2) && gm.player2.IsHostileTo(gm.player1), "1v1 hostility intact");
        }
    }
}
#endif
