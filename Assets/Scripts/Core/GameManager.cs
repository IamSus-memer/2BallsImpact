using System.Collections;
using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.Arena;
using ShadowFight2D.UI;
using ShadowFight2D.Audio;
using ShadowFight2D.VFX;
using ShadowFight2D.Network;
using ShadowFight2D.Story;

namespace ShadowFight2D.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance;

        public FighterController player1;
        public FighterController player2;
        public CameraFollow2D gameCamera;
        public ArenaBuilder arena;
        public FightHUD hud;

        private bool _roundEnding = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (FindAnyObjectByType<GameManager>() == null)
            {
                GameObject boot = new GameObject("ShadowFight_GameManager");
                boot.AddComponent<GameManager>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            // Essential for Online PvP & Co-op Boss Raid: prevents Alt-Tab from freezing Mirror heartbeat & dropping matches
            Application.runInBackground = true;

            InitializeGame();
        }

        public void InitializeGame()
        {
            // 1. Audio, VFX, Raid Coordinator & Mirror Networking
            _ = ProceduralAudio.Instance;
            _ = ShadowVFXManager.Instance;
            Raid.BossRaidManager.EnsureInitialized();
            ShadowNetworkManager.EnsureInitialized();
            if (GetComponent<ShadowNetworkController>() == null)
            {
                gameObject.AddComponent<ShadowNetworkController>();
            }

            // Clean up any legacy template placeholders
            GameObject oldP1 = GameObject.Find("Player1");
            if (oldP1 != null && oldP1.GetComponent<FighterController>() == null)
            {
                Destroy(oldP1);
            }
            GameObject oldGround = GameObject.Find("Ground");
            if (oldGround != null && oldGround.GetComponent<ArenaBuilder>() == null)
            {
                Destroy(oldGround);
            }

            // 2. Arena
            if (ArenaBuilder.Instance == null)
            {
                GameObject arenaObj = new GameObject("Arena");
                arena = arenaObj.AddComponent<ArenaBuilder>();
            }

            // 3. Camera Setup
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
                camObj.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.04f, 0.04f, 0.07f);
            cam.clearFlags = CameraClearFlags.SolidColor;

            gameCamera = cam.GetComponent<CameraFollow2D>();
            if (gameCamera == null)
            {
                gameCamera = cam.gameObject.AddComponent<CameraFollow2D>();
            }

            // 4. Spawn / Configure Player 1 (Cyan Shadow)
            if (player1 == null)
            {
                player1 = SpawnFighter(PlayerId.Player1, "Shadow Cyan", Color.cyan, new Vector3(-5.5f, -3.35f, 0), 1, ControlType.Human);
            }

            // 5. Spawn / Configure Player 2 (Crimson Shadow)
            if (player2 == null)
            {
                player2 = SpawnFighter(PlayerId.Player2, "Shadow Crimson", new Color(1f, 0.2f, 0.35f), new Vector3(5.5f, -3.35f, 0), -1, ControlType.AI_Medium);
            }

            // Link Opponents
            player1.opponent = player2;
            player2.opponent = player1;

            // Physical Pass-Through: Allow fighters to pass through each other without blocking
            Collider2D c1 = player1.GetComponent<Collider2D>();
            Collider2D c2 = player2.GetComponent<Collider2D>();
            if (c1 != null && c2 != null)
            {
                Physics2D.IgnoreCollision(c1, c2, true);
            }

            // Camera Links
            gameCamera.p1 = player1;
            gameCamera.p2 = player2;

            // 6. UI HUD
            if (hud == null)
            {
                GameObject hudObj = new GameObject("FightHUD");
                hud = hudObj.AddComponent<FightHUD>();
            }
            hud.p1 = player1;
            hud.p2 = player2;
        }

        private MatchState _stateBeforePause = MatchState.Fighting;
        private float _timeScaleBeforePause = 1f;
        private int _lastUrgentSecond = 11;

        public bool IsPaused => hud != null && hud.matchState == MatchState.Paused;
        public bool IsRoundEnding => _roundEnding;

        public void CancelPendingRoundEnd()
        {
            if (_roundEnding)
            {
                StopAllCoroutines();
                _roundEnding = false;
                Time.timeScale = 1f;
            }
        }

        public void TogglePause()
        {
            if (hud == null) return;
            if (ShadowNetworkManager.Instance != null && ShadowNetworkManager.Instance.isNetworkPausedForReplacement)
                return;
            if (hud.HasActiveStoryModal)
                return;
            if (player2 != null && player2.bossMechanic != null && player2.bossMechanic.isBloodmoonCutsceneActive)
                return;

            if (hud.matchState == MatchState.Paused)
            {
                ResumeGame();
            }
            else if (hud.matchState == MatchState.Fighting || hud.matchState == MatchState.RoundIntro)
            {
                PauseGame();
            }
        }

        public void PauseGame()
        {
            if (hud == null || hud.matchState == MatchState.Paused) return;

            _stateBeforePause = hud.matchState;
            _timeScaleBeforePause = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            hud.matchState = MatchState.Paused;

            if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.CancelHitStop();
            Time.timeScale = 0f;
            ProceduralAudio.SetPaused(true);

            if (player1 != null) player1.OnPauseStateChanged(true);
            if (player2 != null) player2.OnPauseStateChanged(true);
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var rPlayers = Raid.BossRaidManager.Instance.RaidPlayers;
                for (int i = 0; i < rPlayers.Count; i++)
                {
                    if (rPlayers[i] != null && rPlayers[i] != player1 && rPlayers[i] != player2)
                        rPlayers[i].OnPauseStateChanged(true);
                }
            }
        }

        public void ResumeGame()
        {
            if (hud == null || hud.matchState != MatchState.Paused) return;

            bool restoreSlowMo = _roundEnding || BossMechanicController.IsAnyBossOwningTimeScale();
            Time.timeScale = restoreSlowMo ? _timeScaleBeforePause : 1f;
            ProceduralAudio.SetPaused(false);

            if (player1 != null) player1.OnPauseStateChanged(false);
            if (player2 != null) player2.OnPauseStateChanged(false);
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var rPlayers = Raid.BossRaidManager.Instance.RaidPlayers;
                for (int i = 0; i < rPlayers.Count; i++)
                {
                    if (rPlayers[i] != null && rPlayers[i] != player1 && rPlayers[i] != player2)
                        rPlayers[i].OnPauseStateChanged(false);
                }
            }

            hud.matchState = _stateBeforePause;
        }

        private FighterController SpawnFighter(PlayerId pId, string name, Color color, Vector3 pos, int facing, ControlType ctrl)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;

            FighterController fighter = obj.AddComponent<FighterController>();
            fighter.playerId = pId;
            fighter.fighterName = name;
            fighter.themeColor = color;
            fighter.controlType = ctrl;
            fighter.facingDirection = facing;

            // Add AI component if Player 2
            if (pId == PlayerId.Player2)
            {
                var ai = obj.AddComponent<AI.FighterAI>();
                ai.difficulty = ctrl;
            }

            return fighter;
        }

        private void Update()
        {
            if (hud == null) return;

            if (hud.IsStoryPrologueActive)
            {
                ProceduralAudio.PlayBgm(BgmTheme.Prologue);
            }
            else if (hud.matchState == MatchState.Selection)
            {
                ProceduralAudio.PlayBgm(BgmTheme.Menu);
            }
            else if (ArenaBuilder.Instance != null)
            {
                int storyChapter;
                bool isEliteStage;
                bool isFinalBossStage;
                int bossPhase;

                if (Raid.BossRaidManager.IsRaidActiveGlobal && Raid.BossRaidManager.Instance.ActiveBossEntry != null)
                {
                    var raidBossEntry = Raid.BossRaidManager.Instance.ActiveBossEntry;
                    storyChapter = raidBossEntry.chapterThemeIndex;
                    isEliteStage = !raidBossEntry.isFinalBoss;
                    isFinalBossStage = raidBossEntry.isFinalBoss;
                    var rb = Raid.BossRaidManager.Instance.RaidBoss;
                    bossPhase = (rb != null && rb.bossMechanic != null && rb.bossMechanic.isActive)
                        ? rb.bossMechanic.currentBossPhase
                        : 1;
                }
                else
                {
                    storyChapter = (hud.isStoryModeMatch && hud.activeStoryStage != null) ? hud.activeStoryStage.chapterIndex : 0;
                    isEliteStage = hud.isStoryModeMatch && hud.activeStoryStage != null && hud.activeStoryStage.kind == StoryStageKind.Elite;
                    isFinalBossStage = hud.isStoryModeMatch && hud.activeStoryStage != null && hud.activeStoryStage.kind == StoryStageKind.FinalBoss;
                    bossPhase = (player2 != null && player2.bossMechanic != null && player2.bossMechanic.isActive)
                        ? player2.bossMechanic.currentBossPhase
                        : 1;
                }

                BgmTheme theme = ProceduralAudio.GetThemeForArena(
                    ArenaBuilder.Instance.currentArenaType,
                    storyChapter,
                    isEliteStage,
                    isFinalBossStage,
                    bossPhase
                );
                ProceduralAudio.PlayBgm(theme);
            }

            if (InputHelper.IsKeyDown(KeyCode.Escape) || InputHelper.IsKeyDown(KeyCode.P))
            {
                if (DemoMod.DemoModConfig.ShouldConsumeEscape) return;
                if (Story.BossMechanicController.IsAnyBossOwningTimeScale()) return;
                TogglePause();
                return;
            }

            if (hud.matchState != MatchState.Fighting || _roundEnding)
                return;

            if (hud.isTrainingMode)
                return;

            // Co-op Boss Raid manages its own timer, Downed/Revive, and party win/wipe conditions
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
                return;

            // Online PvP Clients & Spectators are purely visual receivers: Host/Server owns timer & round transitions
            if (Mirror.NetworkClient.active && !Mirror.NetworkServer.active)
                return;

            hud.matchTimer -= Time.deltaTime;

            if (hud.matchTimer > 10f)
            {
                _lastUrgentSecond = 11;
            }
            else if (hud.matchTimer > 0f)
            {
                int sec = Mathf.CeilToInt(hud.matchTimer);
                if (sec < _lastUrgentSecond)
                {
                    _lastUrgentSecond = sec;
                    ProceduralAudio.Play(SoundType.CountdownBeep, 0.55f, 1.35f);
                }
            }

            if (player1.IsDead || player2.IsDead || hud.matchTimer <= 0f)
            {
                StartCoroutine(EndRoundRoutine());
            }
        }

        private IEnumerator EndRoundRoutine()
        {
            _roundEnding = true;

            if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.CancelHitStop();
            Time.timeScale = 0.25f;
            ProceduralAudio.Play(SoundType.KO_Gong, 1f);

            // Story Mode: 1-round decisive match (no 2-round PvP loop, no PvP MatchOver screen)
            if (hud != null && hud.isStoryModeMatch && hud.activeStoryStage != null)
            {
                string enemyUpper = (player2 != null && !string.IsNullOrEmpty(player2.fighterName))
                    ? player2.fighterName.ToUpper()
                    : hud.activeStoryStage.enemyName.ToUpper();
                bool playerWon = false;
                string storyBanner;
                if (player1.IsDead && player2.IsDead)
                {
                    playerWon = false;
                    storyBanner = "LƯỠNG BẠI CÂU THƯƠNG — THẤT BẠI!";
                }
                else if (player2.IsDead)
                {
                    playerWon = true;
                    storyBanner = $"K.O.! ĐÃ ĐÁNH BẠI {enemyUpper}!";
                }
                else if (player1.IsDead)
                {
                    playerWon = false;
                    storyBanner = $"THẤT BẠI TRƯỚC {enemyUpper}!";
                }
                else if (hud.activeStoryStage.IsBossOrElite)
                {
                    // Boss/Elite stages require a full defeat (prevents timeout cheese skipping Phase 2 / 4 Pillars)
                    playerWon = false;
                    storyBanner = $"HẾT GIỜ — KHÔNG KỊP HẠ GỤC {enemyUpper}!";
                }
                else
                {
                    float p1Ratio = player1.maxHealth > 0 ? (float)player1.currentHealth / player1.maxHealth : 0f;
                    float p2Ratio = player2.maxHealth > 0 ? (float)player2.currentHealth / player2.maxHealth : 0f;
                    playerWon = p1Ratio > p2Ratio;
                    storyBanner = playerWon
                        ? $"HẾT GIỜ — CHIẾN THẮNG {enemyUpper}!"
                        : $"HẾT GIỜ — THẤT BẠI TRƯỚC {enemyUpper}!";
                }

                hud.ShowBanner(storyBanner, 2.2f);
                yield return new WaitForSecondsRealtime(1.6f);
                Time.timeScale = 1f;

                bool defeatedInPhase2 = player2 != null && player2.bossMechanic != null && player2.bossMechanic.currentBossPhase >= 2;
                hud.HandleStoryStageResult(playerWon, defeatedInPhase2: defeatedInPhase2);
                _roundEnding = false;
                yield break;
            }

            string winnerText = "";
            if (player1.IsDead && player2.IsDead)
            {
                winnerText = "DOUBLE K.O. - HÒA HIỆP!";
            }
            else if (player2.IsDead || (hud.matchTimer <= 0 && player1.currentHealth > player2.currentHealth))
            {
                winnerText = "K.O. - PLAYER 1 THẮNG HIỆP!";
                hud.p1RoundWins++;
            }
            else
            {
                winnerText = "K.O. - PLAYER 2 THẮNG HIỆP!";
                hud.p2RoundWins++;
            }

            hud.ShowBanner(winnerText, 2.5f);
            yield return new WaitForSecondsRealtime(1.8f);
            Time.timeScale = 1f;

            if (hud.p1RoundWins >= 2 || hud.p2RoundWins >= 2)
            {
                yield return new WaitForSeconds(0.9f);
                hud.matchState = MatchState.MatchOver;
                if (ShadowNetworkManager.Instance != null && Mirror.NetworkServer.active)
                {
                    ShadowNetworkManager.Instance.SendMatchStateToAll();
                }
            }
            else
            {
                hud.currentRound++;
                hud.StartDuel();
            }

            _roundEnding = false;
        }
    }
}
