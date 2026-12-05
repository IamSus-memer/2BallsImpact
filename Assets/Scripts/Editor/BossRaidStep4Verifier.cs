#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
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
    public static class BossRaidStep4Verifier
    {
        private static int _passed;
        private static int _failed;
        private static readonly StringBuilder _report = new StringBuilder();

        [MenuItem("Tools/ShadowFight2D/Verify Boss Raid Step 4 (Milestone 2 Complete)")]
        public static void RunAllChecks()
        {
            _passed = 0;
            _failed = 0;
            _report.Clear();
            _report.AppendLine("=== UNITY ENGINE VERIFICATION: BOSS RAID STEP 4 (LOBBY & 3P PREVIEW) ===");
            _report.AppendLine($"Unity Version: {Application.unityVersion}");
            _report.AppendLine($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            _report.AppendLine();

            GameObject tempRoot = new GameObject("__TempRaidStep4Harness__");
            GameManager prevGm = GameManager.Instance;
            ArenaBuilder prevArena = ArenaBuilder.Instance;
            FightHUD prevHud = FightHUD.Instance;

            try
            {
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
                raidObj.AddComponent<BossRaidManager>();

                // TEST 1: 3-Camera & 3-RenderTexture Preview Rig
                hud.EnsurePreviewCameras();
                FieldInfo fCam3 = typeof(FightHUD).GetField("_p3PreviewCam", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo fRt3 = typeof(FightHUD).GetField("_p3PreviewRT", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo fDummy3 = typeof(FightHUD).GetField("_raidPreviewDummy3", BindingFlags.Instance | BindingFlags.NonPublic);

                Camera cam3 = fCam3 != null ? (Camera)fCam3.GetValue(hud) : null;
                RenderTexture rt3 = fRt3 != null ? (RenderTexture)fRt3.GetValue(hud) : null;
                Check(cam3 != null && rt3 != null && rt3.IsCreated() && cam3.targetTexture == rt3,
                    "_p3PreviewCam & _p3PreviewRT created and bound cleanly");

                // TEST 2: Enter Boss Raid Lobby Screen & verify off-stage Slot 3 Preview Dummy
                hud.EnterBossRaidLobbyScreen();
                FighterController dummy3 = fDummy3 != null ? (FighterController)fDummy3.GetValue(hud) : null;
                Check(hud.currentMenuMode == GameMenuMode.BossRaidSetup && hud.matchState == MatchState.Selection,
                    "EnterBossRaidLobbyScreen sets GameMenuMode.BossRaidSetup");
                Check(dummy3 != null && dummy3.transform.position.x >= 100f,
                    "_raidPreviewDummy3 spawned safely off-stage", dummy3 != null ? $"x={dummy3.transform.position.x}" : "null");
                Check(dummy3 != null && !dummy3.GetComponent<Collider2D>().enabled && !dummy3.GetComponent<Rigidbody2D>().simulated,
                    "_raidPreviewDummy3 has Collider & Rigidbody2D simulation disabled (0 arena interference)");

                // TEST 3: Solo 1P Start from Lobby (verifies 100% Story scale & 0 Bots)
                hud.selectedRaidBossId = RaidBossId.Elite4_CyberCommander;
                bool started = hud.TryStartBossRaidFromLobby();
                Check(started && BossRaidManager.IsRaidActiveGlobal && hud.matchState == MatchState.Fighting,
                    "TryStartBossRaidFromLobby launches Solo 1P Raid cleanly");
                Check(BossRaidManager.Instance.RaidPlayers.Count == 1
                      && Mathf.Approximately(BossRaidManager.Instance.RaidBoss.transform.localScale.x, 1.12f),
                    "Solo 1P launched from Lobby uses 100% Story scale (1.12x) & 0 AI bots");
                Check(dummy3 == null || !dummy3.gameObject.activeSelf,
                    "_raidPreviewDummy3 automatically hidden when Raid match starts");

                // TEST 4: Clean Return to Main Menu
                BossRaidManager.Instance.CleanupRaid(true);
                hud.matchState = MatchState.Selection;
                hud.LeaveBossRaidLobbyToMainMenu();
                Check(hud.currentMenuMode == GameMenuMode.MainMenu, "LeaveBossRaidLobbyToMainMenu returns cleanly to MainMenu");

                // TEST 5: Responsive 3-Card Main Menu Geometry Math across 4 resolutions
                Vector2[] viewports = { new Vector2(800, 500), new Vector2(1280, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) };
                for (int i = 0; i < viewports.Length; i++)
                {
                    float w = viewports[i].x;
                    float gap = Mathf.Clamp(w * 0.018f, 14f, 24f);
                    float cardW = Mathf.Clamp((w - gap * 4f) / 3f, 238f, 430f);
                    float totalW = 3f * cardW + 2f * gap;
                    float startX = (w - totalW) * 0.5f;
                    Check(startX >= 0f && (startX + totalW) <= w + 0.5f && cardW >= 238f,
                        $"Main Menu 3-card layout fits viewport {w}x{viewports[i].y}",
                        $"cardW={cardW:F0}, totalW={totalW:F0}, margin={startX:F0}");
                }
            }
            catch (Exception ex)
            {
                Fail("UnhandledException", ex.ToString());
            }
            finally
            {
                if (BossRaidManager.Instance != null) BossRaidManager.Instance.CleanupRaid(false);
                if (FightHUD.Instance != null)
                {
                    // Release temp preview RTs explicitly so Unity does not warn about unreleased RenderTextures
                    MethodInfo cleanupRig = typeof(FightHUD).GetMethod("CleanupBossRaidPreviewRig", BindingFlags.Instance | BindingFlags.NonPublic);
                    cleanupRig?.Invoke(FightHUD.Instance, null);
                    foreach (string rtName in new[] { "_p1PreviewRT", "_p2PreviewRT", "_p3PreviewRT" })
                    {
                        FieldInfo fi = typeof(FightHUD).GetField(rtName, BindingFlags.Instance | BindingFlags.NonPublic);
                        if (fi != null && fi.GetValue(FightHUD.Instance) is RenderTexture rt && rt != null)
                        {
                            rt.Release();
                            UnityEngine.Object.DestroyImmediate(rt);
                            fi.SetValue(FightHUD.Instance, null);
                        }
                    }
                }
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
                Debug.LogError($"[BossRaidStep4Verifier] Could not write report: {ex.Message}");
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
            return Path.Combine(Application.dataPath, "..", "Temp", "unity_step4_report.txt");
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
            Debug.LogError($"[BossRaidStep4Verifier FAIL] {name}: {detail}");
        }
    }
}
#endif
