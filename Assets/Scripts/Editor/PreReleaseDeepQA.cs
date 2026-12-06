#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShadowFight2D.Arena;
using ShadowFight2D.Core;
using ShadowFight2D.DemoMod;
using ShadowFight2D.Fighters;
using ShadowFight2D.Network;
using ShadowFight2D.Skills;
using ShadowFight2D.Story;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;
using ShadowFight2D.Weapons;

namespace ShadowFight2D.Editor
{
    /// <summary>
    /// Production-grade Pre-Release Deep QA & Real StandaloneWindows64 Build Smoke Test.
    /// Executes every release-critical invariant before publishing:
    /// - Production PlayerSettings / BuildSettings / Shader inclusion
    /// - All 21 Story stages complete integrity + Arena collider invariants
    /// - All 11 Weapons & All Skills data + visuals
    /// - All 9 V4 procedural Boss/Elite craft sprites + 10x mode-switch leak stress
    /// - Clean-install fresh player progression (non-destructive)
    /// - Online disconnect mid-pause soft-lock recovery
    /// - REAL StandaloneWindows64 .exe build compilation + SteamBuildPostProcessor verification!
    /// </summary>
    public static class PreReleaseDeepQA
    {
        private static int _pass;
        private static int _fail;
        private static readonly StringBuilder _log = new StringBuilder();

        private static void Check(string name, bool cond, string detail = "")
        {
            if (cond)
            {
                _pass++;
                string line = $"[PRE_RELEASE][PASS] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}");
                _log.AppendLine(line);
                Debug.Log(line);
            }
            else
            {
                _fail++;
                string line = $"[PRE_RELEASE][FAIL] {name}" + (string.IsNullOrEmpty(detail) ? "" : $" — {detail}");
                _log.AppendLine(line);
                Debug.LogError(line);
            }
        }

        public static void RunFullPreReleaseCertification()
        {
            _pass = 0;
            _fail = 0;
            _log.Clear();
            Debug.Log("=== [PRE_RELEASE] STARTING DEEP PRE-RELEASE CERTIFICATION & WIN64 BUILD TEST ===");

            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                VerifyReleaseSettingsAndShaders();
                VerifyAll21StoryStagesIntegrity();
                VerifyAllWeaponsAndSkillsIntegrity();
                VerifyAll9BossCraftSpritesAndModeSwitchStress();
                VerifyCleanInstallProgressionSafe();
                VerifyTemporaryFinalBossSealAndOneLineReenable();
                VerifyOnlineDisconnectRecoveryAndNoSoftLock();
                VerifyRealStandaloneWindows64Build();
            }
            catch (Exception ex)
            {
                _fail++;
                Debug.LogError($"[PRE_RELEASE][EXCEPTION] {ex}");
            }

            string summary = $"=== [PRE_RELEASE] SUMMARY: {_pass} PASS / {_fail} FAIL ===";
            Debug.Log(summary);
            if (_fail > 0)
            {
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("[PRE_RELEASE] ALL PRE-RELEASE CHECKS & REAL WIN64 BUILD PASSED 100%!");
                EditorApplication.Exit(0);
            }
        }

        private static void VerifyReleaseSettingsAndShaders()
        {
            Check("PlayerSettings.runInBackground == true (Alt-Tab Multiplayer Safety)",
                PlayerSettings.runInBackground, $"runInBackground={PlayerSettings.runInBackground}");

            var scenes = EditorBuildSettings.scenes;
            bool scene0Ok = scenes != null && scenes.Length >= 1 && scenes[0].enabled && File.Exists(scenes[0].path);
            Check("BuildSettings Entry Scene[0] Enabled & Exists on Disk",
                scene0Ok, scene0Ok ? scenes[0].path : "missing");

            Shader addShader = Resources.Load<Shader>("Shaders/SF2D_SpriteAdditiveHDR");
            Material addMat = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Material partAdd = GraphicsPipelineBootstrap.CreateParticleMaterial(null, true);
            Material partAlpha = GraphicsPipelineBootstrap.CreateParticleMaterial(null, false);
            bool shadersOk = addShader != null && addMat != null && addMat.shader != null
                && partAdd != null && partAdd.shader != null
                && partAlpha != null && partAlpha.shader != null;
            Check("Bundled HDR Additive & Particle Shaders Valid (Zero Pink/Null Risk)",
                shadersOk, $"add={addMat?.shader?.name}, partAdd={partAdd?.shader?.name}, partAlpha={partAlpha?.shader?.name}");
            if (partAdd != null) UnityEngine.Object.DestroyImmediate(partAdd);
            if (partAlpha != null) UnityEngine.Object.DestroyImmediate(partAlpha);

            bool demoClean = !DemoModConfig.IsMenuOpen && !DemoModConfig.GodModePlayer
                && !DemoModConfig.OneShotBoss && !DemoModConfig.UnlockAllStoryAndBosses
                && Mathf.Approximately(DemoModConfig.CombatTimeScale, 1.0f);
            Check("DemoModConfig Clean Default State on Fresh Boot (All Cheats OFF)",
                demoClean, $"menu={DemoModConfig.IsMenuOpen}, god={DemoModConfig.GodModePlayer}, oneshot={DemoModConfig.OneShotBoss}");
        }

        private static void VerifyAll21StoryStagesIntegrity()
        {
            int validStages = 0;
            int validArenas = 0;
            GameObject abGo = new GameObject("PreReleaseArenaAudit");
            ArenaBuilder ab = abGo.AddComponent<ArenaBuilder>();

            for (int st = 1; st <= StoryDatabase.TOTAL_STAGES; st++)
            {
                StoryStageDef def = StoryDatabase.GetStage(st);
                if (def == null) continue;
                bool dataOk = !string.IsNullOrEmpty(def.stageTitle)
                    && !string.IsNullOrEmpty(def.enemyName)
                    && def.enemyMaxHp >= 500
                    && def.enemyScale >= 0.9f && def.enemyScale <= 2.2f
                    && def.introDialogue != null && def.introDialogue.Length > 0
                    && def.victoryDialogue != null && def.victoryDialogue.Length > 0;
                if (dataOk) validStages++;

                if (def.arenaType == ArenaType.StoryPath) ab.RebuildStoryPathArena(def.chapterIndex);
                else ab.RebuildArena(def.arenaType);

                BoxCollider2D[] cols = ab.GetComponentsInChildren<BoxCollider2D>(true);
                bool colOk = true;
                for (int c = 0; c < cols.Length; c++)
                {
                    Vector3 s = cols[c].transform.localScale;
                    if ((Mathf.Abs(s.x - 1f) > 0.01f || Mathf.Abs(s.y - 1f) > 0.01f)
                        && (Mathf.Abs(cols[c].size.x - 1f) > 0.05f || Mathf.Abs(cols[c].size.y - 1f) > 0.05f))
                    {
                        colOk = false;
                        break;
                    }
                }
                if (colOk) validArenas++;
            }
            UnityEngine.Object.DestroyImmediate(abGo);

            Check("All 21/21 Story Stages Metadata, HP, Dialogue & Arena Collider Invariant",
                validStages == 21 && validArenas == 21,
                $"stages={validStages}/21, arenasClean={validArenas}/21");
        }

        private static void VerifyAllWeaponsAndSkillsIntegrity()
        {
            WeaponType[] allW = (WeaponType[])Enum.GetValues(typeof(WeaponType));
            int wOk = 0;
            for (int i = 0; i < allW.Length; i++)
            {
                WeaponData wd = WeaponData.GetDefault(allW[i]);
                if (wd != null && wd.comboHits > 0 && wd.heavyDamage > 0 && wd.attackRange > 0.5f && wd.attackSpeed > 0.05f)
                    wOk++;
            }

            SkillId[] allS = (SkillId[])Enum.GetValues(typeof(SkillId));
            int sOk = 0;
            for (int i = 0; i < allS.Length; i++)
            {
                SkillData sd = SkillData.GetDefault(allS[i]);
                if (sd != null && !string.IsNullOrEmpty(sd.skillName) && sd.cooldown > 0f && sd.manaCost >= 0)
                    sOk++;
            }

            Check("All 11 Weapons & All Skills Database Parameters Valid",
                wOk == allW.Length && sOk == allS.Length,
                $"weapons={wOk}/{allW.Length}, skills={sOk}/{allS.Length}");
        }

        private static void VerifyAll9BossCraftSpritesAndModeSwitchStress()
        {
            Sprite[] craftSprites = {
                ProceduralSprites.GetDaoistConicalHat(),
                ProceduralSprites.GetOniWarMask(),
                ProceduralSprites.GetForgeWarHelm(),
                ProceduralSprites.GetCyberSamuraiHelm(),
                ProceduralSprites.GetAstralVeilCrown(),
                ProceduralSprites.GetImperialDragonCrown(),
                ProceduralSprites.GetImperialCape(),
                ProceduralSprites.GetVoidSovereignHorns(),
                ProceduralSprites.GetDemonWing()
            };
            int sprOk = 0;
            for (int i = 0; i < craftSprites.Length; i++)
                if (craftSprites[i] != null && craftSprites[i].texture != null && craftSprites[i].texture.width >= 192)
                    sprOk++;

            // 10x rapid mode-switch stress test (Zero duplicate rigs, zero glow scale leak!)
            GameObject fGo = new GameObject("StressFighter");
            FighterController fc = fGo.AddComponent<FighterController>();
            var buildBodyMi = typeof(FighterController).GetMethod("BuildProceduralBody", BindingFlags.Instance | BindingFlags.NonPublic);
            if (buildBodyMi != null) buildBodyMi.Invoke(fc, null);

            SkinType[] cycle = {
                SkinType.BossBrother, SkinType.BossBloodLeader, SkinType.BossForgeMaster,
                SkinType.BossCyberCommander, SkinType.BossAstralGuardian,
                SkinType.BossEmperor, SkinType.BossVoidSovereign, SkinType.Classic
            };
            bool stressClean = true;
            for (int iter = 0; iter < 10; iter++)
            {
                for (int s = 0; s < cycle.Length; s++)
                {
                    fc.ApplyCustomization(Color.cyan, cycle[s], 0);
                    int rigCount = fGo.GetComponentsInChildren<BossVisualOverhaulRig>(true).Length;
                    int expectedRigs = cycle[s] == SkinType.Classic ? 0 : 1;
                    if (rigCount != expectedRigs) stressClean = false;
                }
            }
            Transform glow = null;
            foreach (Transform t in fGo.GetComponentsInChildren<Transform>(true))
                if (t.name == "GlowAura") { glow = t; break; }
            bool glowReset = glow != null && Mathf.Approximately(glow.localScale.x, 1.6f);
            UnityEngine.Object.DestroyImmediate(fGo);

            Check("All 9/9 V4 Boss Craft Sprites + 10x Rapid Mode-Switch Stress (Zero Rig/Glow Leaks)",
                sprOk == 9 && stressClean && glowReset,
                $"sprites={sprOk}/9, stressClean={stressClean}, glowReset={glowReset}");
        }

        private static void VerifyCleanInstallProgressionSafe()
        {
            // Snapshot existing PlayerPrefs keys so real user progress is 100% preserved!
            string[] keys = {
                "SF2D_Story_HighestUnlockedStage", "SF2D_Story_HighestClearedStage",
                "SF2D_Story_CompletedChaptersMask", "SF2D_Story_UnlockedWeaponsMask",
                "SF2D_Story_UnlockedSkillsMask", "SF2D_Story_HasSeenPrologue"
            };
            bool[] hadKey = new bool[keys.Length];
            int[] savedVals = new int[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                hadKey[i] = PlayerPrefs.HasKey(keys[i]);
                savedVals[i] = PlayerPrefs.GetInt(keys[i], 0);
            }

            bool freshOk = false;
            try
            {
                StoryProgressManager.ResetProgress();
                freshOk = StoryProgressManager.HighestUnlockedStage == 1
                    && StoryProgressManager.HighestClearedStage == 0
                    && StoryProgressManager.IsStageUnlocked(1)
                    && !StoryProgressManager.IsStageUnlocked(2)
                    && StoryProgressManager.IsChapterVisible(1)
                    && !StoryProgressManager.IsChapterVisible(2)
                    && StoryProgressManager.IsWeaponUnlockedInStory(WeaponType.Katana)
                    && !StoryProgressManager.IsWeaponUnlockedInStory(WeaponType.WindTome);
            }
            finally
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    if (hadKey[i]) PlayerPrefs.SetInt(keys[i], savedVals[i]);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
                PlayerPrefs.Save();
                // Force reload from restored PlayerPrefs
                var loadedField = typeof(StoryProgressManager).GetField("_loaded", BindingFlags.Static | BindingFlags.NonPublic);
                if (loadedField != null) loadedField.SetValue(null, false);
            }

            Check("Fresh Clean-Install Player Progression Invariants (Non-Destructive)", freshOk);
        }

        private static void VerifyTemporaryFinalBossSealAndOneLineReenable()
        {
            StoryDatabase.ResetFinalBossSealToDefault();
            bool prevDemo = DemoModConfig.UnlockAllStoryAndBosses;
            try
            {
                // 1. Default shipped state: Final Boss strictly SEALED even with Demo Mod ON!
                DemoModConfig.UnlockAllStoryAndBosses = true;
                bool sealedStoryOk = StoryDatabase.SEAL_FINAL_BOSS_FOR_PUBLIC_RELEASE
                    && StoryDatabase.IsFinalBossSealed
                    && StoryDatabase.EffectivePlayableStages == 20
                    && StoryProgressManager.HighestUnlockedStage == 20
                    && StoryProgressManager.IsStageUnlocked(20)
                    && !StoryProgressManager.IsStageUnlocked(21)
                    && StoryProgressManager.IsChapterVisible(5)
                    && !StoryProgressManager.IsChapterVisible(6)
                    && !StoryProgressManager.IsStoryCompleted;

                // 2. Boss Raid Solo & Online Server strictly block Final Boss while sealed!
                bool sealedRaidCatalog = Raid.BossRaidCatalog.IsBossSealed(Raid.RaidBossId.FinalBoss_CorruptedKing)
                    && !Raid.BossRaidCatalog.IsBossSealed(Raid.RaidBossId.Elite5_AstralGuardian);

                GameObject netGo = new GameObject("SealTestNet");
                ShadowNetworkManager net = netGo.AddComponent<ShadowNetworkManager>();
                bool serverBlockedFinal = !net.ServerSelectRaidBoss(0, Raid.RaidBossId.FinalBoss_CorruptedKing);
                bool serverAllowsElite5 = net.ServerSelectRaidBoss(0, Raid.RaidBossId.Elite5_AstralGuardian);
                UnityEngine.Object.DestroyImmediate(netGo);

                GameObject raidGo = new GameObject("SealTestRaidMgr");
                Raid.BossRaidManager raidMgr = raidGo.AddComponent<Raid.BossRaidManager>();
                bool raidStartBlocked = !raidMgr.StartRaidMatch(
                    Raid.RaidBossId.FinalBoss_CorruptedKing,
                    new[] { Raid.RaidPlayerLoadout.CreateDefault(0, "Test") });
                UnityEngine.Object.DestroyImmediate(raidGo);

                // 3. Verify 1-line unseal (IsFinalBossSealed = false) restores Stage 21, Chapter 6 & Boss Raid instantaneously!
                StoryDatabase.IsFinalBossSealed = false;
                bool unsealedOk = !StoryDatabase.IsFinalBossSealed
                    && StoryDatabase.EffectivePlayableStages == 21
                    && StoryProgressManager.HighestUnlockedStage == 21
                    && StoryProgressManager.IsStageUnlocked(21)
                    && StoryProgressManager.IsChapterVisible(6)
                    && !Raid.BossRaidCatalog.IsBossSealed(Raid.RaidBossId.FinalBoss_CorruptedKing);

                Check("Temporary Final Boss Seal (Story + DemoMod + Boss Raid) & 1-Line Instant Re-Enable",
                    sealedStoryOk && sealedRaidCatalog && serverBlockedFinal && serverAllowsElite5 && raidStartBlocked && unsealedOk,
                    $"storySealed={sealedStoryOk}, raidBlocked={sealedRaidCatalog && serverBlockedFinal && raidStartBlocked}, elite5Open={serverAllowsElite5}, unsealRestores100%={unsealedOk}");
            }
            finally
            {
                DemoModConfig.UnlockAllStoryAndBosses = prevDemo;
                StoryDatabase.ResetFinalBossSealToDefault();
            }
        }

        private static void VerifyOnlineDisconnectRecoveryAndNoSoftLock()
        {
            GameObject gmGo = new GameObject("DisconnectTestGM");
            GameManager gm = gmGo.AddComponent<GameManager>();
            GameObject hudGo = new GameObject("DisconnectTestHUD");
            FightHUD hud = hudGo.AddComponent<FightHUD>();
            gm.hud = hud;
            FightHUD.Instance = hud;
            GameManager.Instance = gm;

            GameObject netGo = new GameObject("DisconnectTestNet");
            ShadowNetworkManager net = netGo.AddComponent<ShadowNetworkManager>();
            var netType = typeof(ShadowNetworkManager);
            netType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, net);

            // Simulate mid-match spectator-replacement pause + sudden host disconnect!
            hud.matchState = MatchState.Fighting;
            gm.PauseGame();
            netType.GetProperty("isNetworkPausedForReplacement", BindingFlags.Instance | BindingFlags.Public)?.SetValue(net, true);
            netType.GetProperty("networkPauseReason", BindingFlags.Instance | BindingFlags.Public)?.SetValue(net, "TEST_PAUSE");
            net.OnClientDisconnect();

            bool noSoftLock = !net.isNetworkPausedForReplacement
                && Mathf.Approximately(Time.timeScale, 1f)
                && !gm.IsPaused
                && hud.matchState == MatchState.Selection;

            Time.timeScale = 1f;
            netType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            UnityEngine.Object.DestroyImmediate(netGo);
            UnityEngine.Object.DestroyImmediate(hudGo);
            UnityEngine.Object.DestroyImmediate(gmGo);

            Check("Online PvP Mid-Pause Sudden Disconnect Recovery (Zero Soft-Lock / TimeScale=1)",
                noSoftLock, $"recovered={noSoftLock}");
        }

        private static void VerifyRealStandaloneWindows64Build()
        {
            string tempBuildDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                @".gemini\antigravity\brain\e5923725-7cd5-4757-ac06-eb37f0e75212\scratch\Win64SmokeBuild");

            if (Directory.Exists(tempBuildDir))
            {
                try { Directory.Delete(tempBuildDir, true); } catch { }
            }
            Directory.CreateDirectory(tempBuildDir);
            string exePath = Path.Combine(tempBuildDir, "2BallsImpact.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            bool exeExists = File.Exists(exePath);
            bool steamAppIdCopied = File.Exists(Path.Combine(tempBuildDir, "steam_appid.txt"));

            // LIVE STANDALONE RUNTIME BOOT SMOKE TEST: Launch real built 2BallsImpact.exe for 5s and audit Player log!
            bool liveBootClean = false;
            string bootDetail = "skipped";
            if (sum.result == BuildResult.Succeeded && exeExists)
            {
                string liveLog = Path.Combine(tempBuildDir, "live_runtime_boot.log");
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = exePath,
                        Arguments = $"-batchmode -nographics -logFile \"{liveLog}\"",
                        WorkingDirectory = tempBuildDir,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (var proc = System.Diagnostics.Process.Start(psi))
                    {
                        System.Threading.Thread.Sleep(5500);
                        if (proc != null && !proc.HasExited)
                        {
                            proc.Kill();
                            proc.WaitForExit(3000);
                        }
                    }

                    if (File.Exists(liveLog))
                    {
                        string content = File.ReadAllText(liveLog);
                        bool hasUnhandledEx = content.Contains("NullReferenceException")
                            || content.Contains("MissingReferenceException")
                            || content.Contains("IndexOutOfRangeException")
                            || content.Contains("ArgumentNullException")
                            || content.Contains("Shader error in 'ShadowFight2D");
                        bool hasEngineInit = content.Contains("Initialize engine version");
                        liveBootClean = hasEngineInit && !hasUnhandledEx;
                        bootDetail = $"engineInit={hasEngineInit}, zeroRuntimeExceptions={!hasUnhandledEx}, logBytes={content.Length}";
                    }
                    else
                    {
                        bootDetail = "live_log_missing";
                    }
                }
                catch (Exception ex)
                {
                    bootDetail = $"bootEx={ex.Message}";
                }
            }

            string detail = $"result={sum.result}, errors={sum.totalErrors}, warnings={sum.totalWarnings}, sizeMB={sum.totalSize / (1024f * 1024f):F1}, exe={exeExists}, steamAppId={steamAppIdCopied}, liveBoot=({bootDetail}), time={sum.totalTime.TotalSeconds:F1}s";

            // Clean up temporary smoke build artifacts to save disk space
            try { if (Directory.Exists(tempBuildDir)) Directory.Delete(tempBuildDir, true); } catch { }

            Check("REAL StandaloneWindows64 (.exe) Build + Live Runtime Boot Smoke Test (Zero Exceptions)",
                sum.result == BuildResult.Succeeded && sum.totalErrors == 0 && exeExists && steamAppIdCopied && liveBootClean,
                detail);
        }
    }
}
#endif
