#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using Mirror;
using UnityEditor;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Editor
{
    public static class BossRaidStep6Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 6 (VFX, SFX & Entity Proxies)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 6 (VFX, SFX & WORLD ENTITY PROXIES) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep6Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;
            ShadowVFXManager vfxCreated = null;

            try
            {
                // 1. Initialize Mirror IL Weaver generated Read/Writers in EditMode
                Type genType = typeof(ShadowNetworkManager).Assembly.GetType("Mirror.GeneratedNetworkCode");
                MethodInfo initMethod = genType?.GetMethod("InitReadWriters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                Check(initMethod != null, "Mirror IL Weaver GeneratedNetworkCode.InitReadWriters() present");
                initMethod?.Invoke(null, null);

                // 2. Mirror IL Weaver Binary Round-Trip: RaidVfxEventMsg
                var vfxOut = new RaidVfxEventMsg
                {
                    vfxKind = RaidVfxKind.ImperialJudgmentBeam,
                    posA = new Vector2(-12.5f, 1.8f),
                    posB = new Vector2(8.4f, -2.1f),
                    color = new Color(1f, 0.84f, 0.24f, 0.92f),
                    param1 = 14.5f,
                    param2 = 0.42f,
                    intParam = -1,
                    flag = true,
                    text = "QUANG TRAM!"
                };
                RaidVfxEventMsg vfxIn = RoundTrip(vfxOut);
                Check(vfxIn.vfxKind == RaidVfxKind.ImperialJudgmentBeam
                    && Mathf.Approximately(vfxIn.posA.x, -12.5f)
                    && Mathf.Approximately(vfxIn.posB.y, -2.1f)
                    && Mathf.Approximately(vfxIn.param1, 14.5f)
                    && vfxIn.intParam == -1
                    && vfxIn.flag
                    && vfxIn.text == "QUANG TRAM!",
                    "Mirror Weaver binary round-trip: RaidVfxEventMsg preserves all fields");

                // 3. Mirror IL Weaver Binary Round-Trip: RaidSoundEventMsg
                var sfxOut = new RaidSoundEventMsg
                {
                    soundType = (int)SoundType.Parry,
                    volume = 0.88f,
                    pitch = 1.15f
                };
                RaidSoundEventMsg sfxIn = RoundTrip(sfxOut);
                Check(sfxIn.soundType == (int)SoundType.Parry
                    && Mathf.Approximately(sfxIn.volume, 0.88f)
                    && Mathf.Approximately(sfxIn.pitch, 1.15f),
                    "Mirror Weaver binary round-trip: RaidSoundEventMsg preserves all fields");

                // 4. Mirror IL Weaver Binary Round-Trip: RaidWorldEntitySyncMsg
                var entMsgOut = new RaidWorldEntitySyncMsg
                {
                    entities = new[]
                    {
                        new RaidWorldEntityNet
                        {
                            entityId = 101,
                            kind = RaidWorldEntityKind.AstralPillar,
                            position = new Vector2(-8.0f, -2.5f),
                            rotZ = 15f,
                            radius = 0.85f,
                            hp = 240,
                            maxHp = 300,
                            flags = 0
                        },
                        new RaidWorldEntityNet
                        {
                            entityId = 202,
                            kind = RaidWorldEntityKind.AstralTwin,
                            position = new Vector2(6.5f, -1.2f),
                            rotZ = 0f,
                            radius = 1.25f,
                            hp = 0,
                            maxHp = 420,
                            flags = 1
                        }
                    }
                };
                RaidWorldEntitySyncMsg entMsgIn = RoundTrip(entMsgOut);
                Check(entMsgIn.entities != null && entMsgIn.entities.Length == 2
                    && entMsgIn.entities[0].entityId == 101
                    && entMsgIn.entities[0].kind == RaidWorldEntityKind.AstralPillar
                    && entMsgIn.entities[0].hp == 240
                    && entMsgIn.entities[1].entityId == 202
                    && entMsgIn.entities[1].kind == RaidWorldEntityKind.AstralTwin
                    && entMsgIn.entities[1].flags == 1,
                    "Mirror Weaver binary round-trip: RaidWorldEntitySyncMsg preserves array & struct fields");

                // 5. Build isolated Raid + VFX harness
                GameObject arenaObj = new GameObject("TempArena");
                arenaObj.transform.SetParent(tempRoot.transform, false);
                ArenaBuilder arena = arenaObj.AddComponent<ArenaBuilder>();
                ArenaBuilder.Instance = arena;

                GameObject camObj = new GameObject("TempCamera");
                camObj.transform.SetParent(tempRoot.transform, false);
                Camera cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                CameraFollow2D camFollow = camObj.AddComponent<CameraFollow2D>();

                vfxCreated = ShadowVFXManager.Instance;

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

                var loadouts = new[]
                {
                    RaidPlayerLoadout.CreateDefault(0, "Host1"),
                    RaidPlayerLoadout.CreateDefault(1, "Client2")
                };
                bool started = raid.StartRaidMatch(RaidBossId.Elite5_AstralGuardian, loadouts, localSlotIndex: 0);
                Check(started && BossRaidManager.IsRaidActiveGlobal, "2P Elite5 Raid started cleanly for entity proxy test");

                FighterController hero = raid.RaidPlayers[0];
                FighterController boss = raid.RaidBoss;
                BossMechanicController bossCtrl = boss != null ? boss.GetComponent<BossMechanicController>() : null;

                // Clean slate before entity spawn
                ClearAllTestWorldEntities();
                BossRaidNetworkBridge.ClearAllClientProxies();

                // 6. Spawn live Host persistent world entities (8 total across 6 types)
                AstralAncientPillar pillar = AstralAncientPillar.Spawn(new Vector3(-10f, -2.8f, 0f), 300, bossCtrl, hero);
                AstralTwinEntity twin = AstralTwinEntity.Spawn(new Vector3(9f, -2.8f, 0f), 420, boss, hero, bossCtrl);
                ForgeLavaZone.SpawnOrReplace(new Vector3(0f, -3.7f, 0f), 3.4f, 6.0f, 0.5f, 18, boss, hero);
                ChaosLaserWall.SpawnPair(20f, 5.0f, boss, hero); // spawns 2 walls
                StoryHealOrb orb = StoryHealOrb.SpawnNearBoss(new Vector3(4f, -2.5f, 0f), hero, 75, 5.0f);
                CosmicWormholePair.SpawnOrReplace(new Vector3(-14f, -1.5f, 0f), new Vector3(14f, -1.5f, 0f), 6.0f, boss); // spawns 2 portals

                Check(pillar != null && twin != null && orb != null, "Live Host entities spawned (Pillar, Twin, Lava, 2x LaserWall, HealOrb, 2x Wormhole)");

                // 7. Host builds snapshot -> Mirror Wire -> Client creates cosmetic proxies
                RaidWorldEntitySyncMsg liveSnapshot = BossRaidNetworkBridge.BuildWorldEntitySyncMsg();
                RaidWorldEntitySyncMsg wireLive = RoundTrip(liveSnapshot);
                Check(wireLive.entities != null && wireLive.entities.Length == 8,
                    $"Host snapshot -> Mirror wire captured exact 8 entities (actual={wireLive.entities?.Length ?? 0})");

                BossRaidNetworkBridge.ApplyWorldEntitySync(wireLive);
                Check(BossRaidNetworkBridge.ActiveClientProxyCount == 8,
                    $"Client created exact 8 cosmetic proxies (actual={BossRaidNetworkBridge.ActiveClientProxyCount})");

                // 8. Verify ZERO physics colliders or rigidbodies on ALL Client Proxies
                int proxyObjectsFound = 0;
                int colliderViolations = 0;
                int rbViolations = 0;
                GameObject pillarProxyGo = null;
                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (go != null && go.name.StartsWith("RaidClientProxy_", StringComparison.Ordinal))
                    {
                        proxyObjectsFound++;
                        colliderViolations += go.GetComponentsInChildren<Collider2D>(true).Length;
                        rbViolations += go.GetComponentsInChildren<Rigidbody2D>(true).Length;
                        if (go.name.StartsWith($"RaidClientProxy_{RaidWorldEntityKind.AstralPillar}_", StringComparison.Ordinal))
                        {
                            pillarProxyGo = go;
                        }
                    }
                }
                Check(proxyObjectsFound == 8, $"Scene contains 8 RaidClientProxy roots (actual={proxyObjectsFound})");
                Check(colliderViolations == 0 && rbViolations == 0,
                    $"Client proxies are 100% cosmetic (Collider2D={colliderViolations}, Rigidbody2D={rbViolations})");
                Check(pillarProxyGo != null, "Found AstralPillar Client Visual Proxy root");

                // 9. Verify Pillar HP bar updates live on Client when Host Pillar takes 50% damage
                Transform hpFillBefore = pillarProxyGo != null ? pillarProxyGo.transform.Find("HpBarFill") : null;
                float scaleBefore = hpFillBefore != null ? hpFillBefore.localScale.x : 0f;
                pillar.ApplyStoryDamage(150, hero); // 300 -> 150 (50% HP)
                RaidWorldEntitySyncMsg dmgWire = RoundTrip(BossRaidNetworkBridge.BuildWorldEntitySyncMsg());
                BossRaidNetworkBridge.ApplyWorldEntitySync(dmgWire);
                float scaleAfter = hpFillBefore != null ? hpFillBefore.localScale.x : 0f;
                Check(scaleBefore > 0.01f && scaleAfter > 0.01f && scaleAfter < scaleBefore * 0.65f,
                    $"Client Pillar HP bar shrunk accurately after 50% damage (before={scaleBefore:F3}, after={scaleAfter:F3})");

                // 10. Verify stale Client proxy auto-cleanup when Host entities are destroyed
                ClearAllTestWorldEntities();
                RaidWorldEntitySyncMsg emptyWire = RoundTrip(BossRaidNetworkBridge.BuildWorldEntitySyncMsg());
                Check(emptyWire.entities != null && emptyWire.entities.Length == 0,
                    $"Host snapshot empty after entity clear (actual={emptyWire.entities?.Length ?? -1})");
                BossRaidNetworkBridge.ApplyWorldEntitySync(emptyWire);
                Check(BossRaidNetworkBridge.ActiveClientProxyCount == 0,
                    $"Client auto-destroyed all stale proxies (remaining={BossRaidNetworkBridge.ActiveClientProxyCount})");

                // 11. Explicit ClearAllClientProxies verification
                BossRaidNetworkBridge.ApplyWorldEntitySync(entMsgIn);
                Check(BossRaidNetworkBridge.ActiveClientProxyCount == 2, "Re-populated 2 proxies for explicit clear test");
                BossRaidNetworkBridge.ClearAllClientProxies();
                Check(BossRaidNetworkBridge.ActiveClientProxyCount == 0, "ClearAllClientProxies() leaves 0 active proxies");

                // 12. Client Replay of ALL 25 RaidVfxKind values + Sound Event with 0 exceptions & no stuck suppression
                int vfxReplayed = 0;
                for (byte k = 0; k <= RaidVfxKind.WindFlightTelegraph; k++)
                {
                    var m = new RaidVfxEventMsg
                    {
                        vfxKind = k,
                        posA = new Vector2(-2f + k * 0.2f, -1f),
                        posB = new Vector2(3f, 2f),
                        color = new Color(0.96f, 0.72f, 0.25f, 1f),
                        param1 = (k == RaidVfxKind.BattleDebrisBurst) ? 4f : 2.5f,
                        param2 = 0.35f,
                        intParam = (k == RaidVfxKind.DamageNumber) ? 120 : 1,
                        flag = true,
                        text = "PHASE 2!"
                    };
                    BossRaidNetworkBridge.ApplyVfxEvent(RoundTrip(m));
                    if (!BossRaidNetworkBridge.IsSuppressingBroadcast) vfxReplayed++;
                }
                Check(vfxReplayed == 25, $"All 25 RaidVfxKind events replayed cleanly with IsSuppressingBroadcast restored ({vfxReplayed}/25)");

                BossRaidNetworkBridge.ApplySoundEvent(sfxIn);
                Check(!BossRaidNetworkBridge.IsSuppressingBroadcast, "ApplySoundEvent completes with IsSuppressingBroadcast == false");

                // 13. Cleanup Raid & verify 0 leaked proxies
                raid.CleanupRaid();
                Check(BossRaidNetworkBridge.ActiveClientProxyCount == 0 && !BossRaidManager.IsRaidActiveGlobal,
                    "CleanupRaid() leaves Raid inactive and 0 client proxies");
            }
            catch (Exception ex)
            {
                Check(false, $"Unhandled exception during Step 6 verification: {ex}");
            }
            finally
            {
                ClearAllTestWorldEntities();
                BossRaidNetworkBridge.ClearAllClientProxies();
                ShadowVFXManager.ClearAllBattleDebris();

                // Clean up temporary spawned VFX GameObjects created by ApplyVfxEvent in EditMode
                string[] tempVfxPrefixes =
                {
                    "BossTelegraph", "CyberVisorScanBeam", "CyberLaserLine_", "ImperialJudgmentBeam",
                    "ChaosRift", "VoidEclipseHalo", "EmeraldWindTornado", "WindBambooLeaf",
                    "WindFinisherGust", "BloodSmokeSwirlPuff", "SpaceCrackRay_", "RoyalGoldDust",
                    "ShockwaveRing", "ImpactFlash", "HitSpark", "DmgShadow", "DamageText", "StatusText",
                    "ExecutionMultiBeam", "HealMote", "SkillSigil", "EnergyPillar", "LightningBolt",
                    "CosmicStarSpark", "CyberDigitalShard", "SlashArc", "FireParticle", "FireBurst"
                };
                foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>())
                {
                    if (go == null) continue;
                    for (int i = 0; i < tempVfxPrefixes.Length; i++)
                    {
                        if (go.name.StartsWith(tempVfxPrefixes[i], StringComparison.Ordinal))
                        {
                            UnityEngine.Object.DestroyImmediate(go);
                            break;
                        }
                    }
                }

                if (vfxCreated != null) UnityEngine.Object.DestroyImmediate(vfxCreated.gameObject);
                if (tempRoot != null) UnityEngine.Object.DestroyImmediate(tempRoot);
                GameManager.Instance = prevGm;
                ArenaBuilder.Instance = prevArena;
                FightHUD.Instance = prevHud;
            }

            _report.AppendLine();
            _report.AppendLine($"TOTAL: {_passed} PASSED, {_failed} FAILED");
            string reportPath = Path.Combine(Application.dataPath, "..", "boss_raid_step6_unity_report.txt");
            File.WriteAllText(reportPath, _report.ToString(), Encoding.UTF8);
            Debug.Log($"[BossRaidStep6Verifier] Completed: {_passed} PASSED, {_failed} FAILED. Report: {reportPath}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(_failed == 0 ? 0 : 1);
            }
        }

        private static void ClearAllTestWorldEntities()
        {
            StoryTargetRegistry.ClearAllElite5Entities();
            StoryTargetRegistry.ClearAllFinalBossEntities();
            ForgeLavaZone.ClearAllZones();
            BloodmoonHomingSword.ClearAllSwords();
            StoryHealOrb.ClearAllOrbs();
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
                Debug.LogError($"[BossRaidStep6Verifier] FAIL: {message}");
            }
        }
    }
}
#endif
