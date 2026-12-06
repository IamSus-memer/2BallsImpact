using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.AI;
using ShadowFight2D.Arena;
using ShadowFight2D.Audio;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Story;
using ShadowFight2D.UI;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Raid
{
    /// <summary>
    /// Authoritative coordinator for Co-op Boss Raid (1–3 Human Players + 1 Raid Boss, 0 AI ally bots).
    /// Handles multi-fighter spawning, cross-player collision ignore, Friendly Fire OFF,
    /// Dynamic Aggro (2.8s cycle + floating reticle), Downed/Revive circles (3.0s, 45% HP, 3 shared revives),
    /// match timer, win/defeat resolution, and full cleanup with zero impact on 1v1 PvP / Story / Training.
    /// </summary>
    public class BossRaidManager : MonoBehaviour
    {
        public static BossRaidManager Instance { get; private set; }
        public static bool IsRaidActiveGlobal => Instance != null && Instance.IsRaidActive;

        public const float AGGRO_REEVAL_INTERVAL = 2.8f;
        public const float REVIVE_RADIUS = 2.6f;

        public bool IsRaidActive { get; private set; } = false;
        public bool IsRaidFinished { get; private set; } = false;
        public bool DidPartyWin { get; private set; } = false;
        public string RaidResultReason { get; private set; } = "";
        public bool IsNetworkClientMode { get; private set; } = false;

        public RaidBossEntry ActiveBossEntry { get; private set; }
        public RaidBossScaling ActiveScaling { get; private set; }

        public readonly List<FighterController> RaidPlayers = new List<FighterController>();
        public FighterController RaidBoss { get; private set; }
        public FighterController ActiveAggroTarget { get; private set; }

        // Local player's slot (0..2) or -1 if Spectator
        public int LocalControlledSlotIndex { get; private set; } = 0;

        public float MatchTimeRemaining { get; private set; } = 150f;
        public float ElapsedRaidTime { get; private set; } = 0f;
        public int SharedRevivesRemaining { get; private set; } = 0;
        public int SharedRevivesMax { get; private set; } = 0;

        public RaidPlayerMatchStats[] MatchStats { get; private set; } = new RaidPlayerMatchStats[BossRaidCatalog.MAX_ACTIVE_FIGHTERS];

        public event Action<bool, string> OnRaidMatchEnded;

        private readonly List<FighterController> _spawnedExtraPlayers = new List<FighterController>();
        private readonly float[] _threatScores = new float[BossRaidCatalog.MAX_ACTIVE_FIGHTERS];
        private float _aggroTimer = 0f;
        private int _lastUrgentSecond = 11;

        // Visual indicators (purely cosmetic, destroyed on CleanupRaid)
        private GameObject _aggroIndicatorRoot;
        private Transform _aggroRingTransform;
        private readonly Dictionary<FighterController, GameObject> _reviveCircles = new Dictionary<FighterController, GameObject>();

        // Snapshot of original GameManager P1/P2 bindings so CleanupRaid restores 1v1 cleanly
        private PlayerId _savedBossOriginalId = PlayerId.Player2;

        public static BossRaidManager EnsureInitialized()
        {
            if (Instance != null) return Instance;
            BossRaidManager existing = FindAnyObjectByType<BossRaidManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("ShadowFight_BossRaidManager");
            Instance = go.AddComponent<BossRaidManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                CleanupRaid(restorePvpDefaults: false);
                Instance = null;
            }
        }

        /// <summary>
        /// Starts a Boss Raid match with 1..3 human loadouts (zero AI ally bots).
        /// Reuses GameManager.player1 as Slot 0 and GameManager.player2 as RaidBoss so existing
        /// AI/BossMechanic/Audio/Camera pipelines integrate seamlessly.
        /// </summary>
        public bool StartRaidMatch(
            RaidBossId bossId,
            RaidPlayerLoadout[] playerLoadouts,
            int localSlotIndex = 0,
            bool isNetworkClient = false)
        {
            if (BossRaidCatalog.IsBossSealed(bossId))
            {
                Debug.LogWarning("[BossRaidManager] Final Boss Raid is temporarily sealed until presentation event.");
                return false;
            }

            if (playerLoadouts == null || playerLoadouts.Length == 0)
            {
                Debug.LogError("[BossRaidManager] Cannot start Raid with 0 human players (AI ally bots are disabled).");
                return false;
            }

            if (GameManager.Instance == null || GameManager.Instance.player1 == null || GameManager.Instance.player2 == null)
            {
                Debug.LogError("[BossRaidManager] GameManager player1/player2 not initialized.");
                return false;
            }

            Instance = this;
            CleanupRaid(restorePvpDefaults: false);
            GameManager.Instance.CancelPendingRoundEnd();

            int fighterCount = Mathf.Clamp(playerLoadouts.Length, 1, BossRaidCatalog.MAX_ACTIVE_FIGHTERS);
            RaidBossEntry entry = BossRaidCatalog.GetBoss(bossId);
            StoryStageDef srcStage = entry.GetSourceStageDef();
            if (srcStage == null)
            {
                Debug.LogError($"[BossRaidManager] Missing StoryStageDef for stage {entry.storyStageNumber}.");
                return false;
            }

            RaidBossScaling scaling = BossRaidCatalog.ComputeScaling(bossId, fighterCount);
            ActiveBossEntry = entry;
            ActiveScaling = scaling;
            IsNetworkClientMode = isNetworkClient;
            LocalControlledSlotIndex = (localSlotIndex >= 0 && localSlotIndex < fighterCount) ? localSlotIndex : -1;

            MatchTimeRemaining = scaling.matchTimeSeconds;
            ElapsedRaidTime = 0f;
            SharedRevivesMax = scaling.sharedRevives;
            SharedRevivesRemaining = scaling.sharedRevives;
            IsRaidFinished = false;
            DidPartyWin = false;
            RaidResultReason = "";
            _aggroTimer = 0f;
            _lastUrgentSecond = 11;
            Array.Clear(_threatScores, 0, _threatScores.Length);

            // 1. Build 50m RaidArena (Elites 1-5) or 50m ChaosThrone (Final Boss)
            if (ArenaBuilder.Instance != null)
            {
                if (entry.raidArenaType == ArenaType.RaidArena)
                {
                    ArenaBuilder.Instance.RebuildRaidArena(entry.chapterThemeIndex);
                }
                else
                {
                    ArenaBuilder.Instance.RebuildArena(ArenaType.ChaosThrone);
                    ArenaBuilder.Instance.ResetChaosThroneToPhase1();
                }
            }

            float floorSpawnY = (ArenaBuilder.Instance != null ? ArenaBuilder.Instance.FloorTopY : -3.80f) + 0.50f;

            // 2. Configure Raid Boss on GameManager.player2
            RaidBoss = GameManager.Instance.player2;
            _savedBossOriginalId = RaidBoss.playerId;
            RaidBoss.playerId = PlayerId.BossRaidTarget;
            RaidBoss.isRaidBoss = true;
            RaidBoss.isRaidPlayer = false;
            RaidBoss.raidSlotIndex = -1;
            RaidBoss.isDowned = false;
            RaidBoss.reviveProgress = 0f;
            RaidBoss.fighterName = srcStage.enemyName;
            RaidBoss.maxHealth = scaling.hpPerBarPhase1;
            RaidBoss.maxHpCapOverride = -1;
            RaidBoss.baseDamageMultiplier = scaling.effectiveDamageMultiplier;
            RaidBoss.moveSpeed = Mathf.Max(4.5f, srcStage.enemyMoveSpeed);
            RaidBoss.jumpForce = Mathf.Max(12f, srcStage.enemyJumpForce);
            RaidBoss.controlType = isNetworkClient ? ControlType.NetworkRemote : srcStage.aiDifficulty;

            Color bossCol = srcStage.useCustomThemeColor
                ? srcStage.enemyThemeColor
                : FighterCustomization.GetColor(srcStage.enemyColorIndex);
            RaidBoss.ApplyCustomization(bossCol, srcStage.enemySkin, srcStage.enemyColorIndex);
            RaidBoss.ApplyLoadout(srcStage.enemyWeapon, srcStage.enemySkill1, srcStage.enemySkill2);

            FighterAI bossAi = RaidBoss.GetComponent<FighterAI>();
            if (bossAi == null) bossAi = RaidBoss.gameObject.AddComponent<FighterAI>();
            bossAi.difficulty = srcStage.aiDifficulty;
            bossAi.ConfigureDifficulty();
            bossAi.ResetAIState();
            bossAi.enabled = !isNetworkClient;

            float bossSpawnX = fighterCount == 1 ? 7.5f : (fighterCount == 2 ? 8.0f : 8.5f);
            RaidBoss.ResetForRound(new Vector3(bossSpawnX, floorSpawnY, 0f));
            RaidBoss.SetFacing(-1);
            // 1P Solo scale is guaranteed 100% identical to Story Mode original scale
            RaidBoss.transform.localScale = Vector3.one * scaling.resolvedPhase1Scale;

            // 3. Configure 1..3 Human Raid Players (NEVER spawn AI ally bots!)
            float[] spawnXs = GetPlayerSpawnXs(fighterCount);
            PlayerId[] slotIds = { PlayerId.Player1, PlayerId.Player2, PlayerId.Player3 };

            for (int i = 0; i < fighterCount; i++)
            {
                RaidPlayerLoadout lo = playerLoadouts[i];
                lo.slotIndex = i;
                lo.Sanitize();

                FighterController fp;
                if (i == 0)
                {
                    fp = GameManager.Instance.player1;
                }
                else
                {
                    fp = SpawnExtraRaidFighter(slotIds[i], lo.playerName, new Vector3(spawnXs[i], floorSpawnY, 0f));
                    _spawnedExtraPlayers.Add(fp);
                }

                fp.playerId = slotIds[i];
                fp.isRaidPlayer = true;
                fp.isRaidBoss = false;
                fp.raidSlotIndex = i;
                fp.isDowned = false;
                fp.reviveProgress = 0f;
                fp.fighterName = string.IsNullOrEmpty(lo.playerName) ? $"Chiến Binh {i + 1}" : lo.playerName;
                fp.maxHealth = 1000;
                fp.maxHpCapOverride = -1;
                fp.baseDamageMultiplier = 1.0f;
                fp.moveSpeed = 8.5f;
                fp.jumpForce = 15.5f;
                fp.transform.localScale = Vector3.one;

                // Strictly Human or NetworkRemote — never AI
                bool isLocallyControlled = (i == LocalControlledSlotIndex);
                fp.controlType = isLocallyControlled ? ControlType.Human : ControlType.NetworkRemote;

                Color pCol = FighterCustomization.GetColor(lo.colorIndex);
                fp.ApplyCustomization(pCol, lo.skin, lo.colorIndex);
                fp.ApplyLoadout(lo.weapon, lo.skill1, lo.skill2);
                fp.opponent = RaidBoss;
                fp.ResetMatchStats();
                fp.ResetForRound(new Vector3(spawnXs[i], floorSpawnY, 0f));
                fp.SetFacing(1);

                RaidPlayers.Add(fp);

                MatchStats[i] = new RaidPlayerMatchStats
                {
                    slotIndex = i,
                    playerName = fp.fighterName,
                    totalDamageDealt = 0,
                    highestCombo = 0,
                    parryCount = 0,
                    revivesPerformed = 0,
                    timesDowned = 0
                };
            }

            // 4. Ignore physical collisions among ALL Raid combatants (1-3 players + Boss)
            ApplyRaidCollisionIgnores();

            // 5. Activate BossMechanicController with Raid Multi-Bar, Enrage, Cooldown & Stun Immunity scaling
            BossMechanicController mech = RaidBoss.bossMechanic;
            if (mech == null) mech = RaidBoss.GetComponent<BossMechanicController>();
            if (mech == null) mech = RaidBoss.gameObject.AddComponent<BossMechanicController>();
            RaidBoss.bossMechanic = mech;

            ActiveAggroTarget = RaidPlayers[0];
            RaidBoss.opponent = ActiveAggroTarget;
            mech.ConfigureForStage(srcStage, RaidBoss, ActiveAggroTarget);
            mech.ConfigureRaidScaling(scaling);

            // 6. Build visual Aggro reticle indicator
            BuildAggroIndicator();
            UpdateAggroIndicatorVisual();

            // 7. Mark Raid active & reset Camera
            IsRaidActive = true;
            if (GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ResetCamera();
            }

            return true;
        }

        private static float[] GetPlayerSpawnXs(int fighterCount)
        {
            if (fighterCount <= 1) return new float[] { -7.5f };
            if (fighterCount == 2) return new float[] { -9.5f, -5.5f };
            return new float[] { -11.5f, -7.5f, -3.5f };
        }

        private FighterController SpawnExtraRaidFighter(PlayerId pId, string name, Vector3 pos)
        {
            GameObject obj = new GameObject($"RaidFighter_{(int)pId}_{name}");
            obj.transform.position = pos;
            FighterController fighter = obj.AddComponent<FighterController>();
            fighter.playerId = pId;
            fighter.fighterName = name;
            fighter.facingDirection = 1;
            return fighter;
        }

        private void ApplyRaidCollisionIgnores()
        {
            List<Collider2D> cols = new List<Collider2D>(RaidPlayers.Count + 1);
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                if (RaidPlayers[i] != null)
                {
                    Collider2D c = RaidPlayers[i].GetComponent<Collider2D>();
                    if (c != null) cols.Add(c);
                }
            }
            if (RaidBoss != null)
            {
                Collider2D bc = RaidBoss.GetComponent<Collider2D>();
                if (bc != null) cols.Add(bc);
            }

            for (int i = 0; i < cols.Count; i++)
            {
                for (int j = i + 1; j < cols.Count; j++)
                {
                    Physics2D.IgnoreCollision(cols[i], cols[j], true);
                }
            }
        }

        private void Update()
        {
            if (!IsRaidActive) return;
            if (Time.timeScale == 0f) return;

            UpdateAggroIndicatorVisual();
            UpdateReviveCircleVisuals();

            if (IsRaidFinished) return;
            if (FightHUD.Instance != null && FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            ElapsedRaidTime += dt;

            // Sync live combat stats for scoreboard
            SyncLivePlayerStats();

            if (IsNetworkClientMode)
            {
                // Clients receive authoritative timer/revive/aggro from Host in Milestone 3
                return;
            }

            // 1. Match countdown timer
            MatchTimeRemaining = Mathf.Max(0f, MatchTimeRemaining - dt);
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.matchTimer = MatchTimeRemaining;
            }

            if (MatchTimeRemaining > 10f)
            {
                _lastUrgentSecond = 11;
            }
            else if (MatchTimeRemaining > 0f)
            {
                int sec = Mathf.CeilToInt(MatchTimeRemaining);
                if (sec < _lastUrgentSecond)
                {
                    _lastUrgentSecond = sec;
                    ProceduralAudio.Play(SoundType.CountdownBeep, 0.55f, 1.35f);
                }
            }

            // 2. Dynamic Aggro evaluation every 2.8s (or immediately when target becomes Downed/Dead)
            _aggroTimer += dt;
            for (int i = 0; i < _threatScores.Length; i++)
            {
                _threatScores[i] = Mathf.Max(0f, _threatScores[i] - dt * 18f);
            }

            bool needImmediateRetarget = ActiveAggroTarget == null || ActiveAggroTarget.IsDead || ActiveAggroTarget.isDowned;
            if (needImmediateRetarget || _aggroTimer >= AGGRO_REEVAL_INTERVAL)
            {
                _aggroTimer = 0f;
                ReevaluateAggroTarget();
            }

            // 3. Downed & Revive channeling (2P/3P Co-op)
            if (ActiveScaling.reviveEnabled)
            {
                UpdateDownedReviveLogic(dt);
            }

            // 4. Win / Defeat condition checks
            EvaluateMatchEndConditions();
        }

        public void ReevaluateAggroTarget()
        {
            if (RaidBoss == null || RaidPlayers.Count == 0) return;

            FighterController best = null;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p == null || p.IsDead || p.isDowned) continue;

                float dist = Vector2.Distance(RaidBoss.transform.position, p.transform.position);
                // Threat from recent damage + proximity weight (closer fighters pull natural aggro)
                float proximityScore = Mathf.Max(0f, 160f - dist * 9f);
                float score = _threatScores[i] + proximityScore;
                if (p == ActiveAggroTarget) score += 25f; // mild hysteresis to avoid flickering

                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            if (best != null)
            {
                SetAggroTarget(best);
            }
        }

        public void SetAggroTarget(FighterController target)
        {
            ActiveAggroTarget = target;
            if (RaidBoss != null)
            {
                RaidBoss.opponent = target;
                if (RaidBoss.bossMechanic != null)
                {
                    RaidBoss.bossMechanic.player = target;
                }
            }
        }

        public static void NotifyDamageToBoss(FighterController attacker, int damage)
        {
            if (!IsRaidActiveGlobal || attacker == null || !attacker.isRaidPlayer || damage <= 0) return;
            int slot = attacker.raidSlotIndex;
            if (slot >= 0 && slot < Instance._threatScores.Length)
            {
                Instance._threatScores[slot] += damage;
            }
        }

        public static bool TryInterceptPlayerDeathToDowned(FighterController player)
        {
            if (!IsRaidActiveGlobal || player == null || !player.isRaidPlayer) return false;
            if (!Instance.CanEnterDownedState(player)) return false;

            player.EnterRaidDownedState();
            int slot = player.raidSlotIndex;
            if (slot >= 0 && slot < Instance.MatchStats.Length)
            {
                Instance.MatchStats[slot].timesDowned++;
            }

            if (Instance.ActiveAggroTarget == player)
            {
                Instance.ReevaluateAggroTarget();
            }
            return true;
        }

        public bool CanEnterDownedState(FighterController player)
        {
            if (!IsRaidActive || !ActiveScaling.reviveEnabled || SharedRevivesRemaining <= 0)
                return false;

            return CountAliveNonDownedPlayersExcluding(player) >= 1;
        }

        private void UpdateDownedReviveLogic(float dt)
        {
            float duration = Mathf.Max(0.5f, ActiveScaling.reviveDurationSeconds);

            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController downed = RaidPlayers[i];
                if (downed == null || !downed.isDowned || downed.IsDead) continue;

                FighterController rescuer = FindNearestRescuer(downed);
                if (rescuer != null && SharedRevivesRemaining > 0)
                {
                    downed.reviveProgress = Mathf.Clamp01(downed.reviveProgress + dt / duration);
                    if (downed.reviveProgress >= 1f)
                    {
                        SharedRevivesRemaining = Mathf.Max(0, SharedRevivesRemaining - 1);
                        downed.CompleteRaidRevive(ActiveScaling.reviveHealPercent);

                        int rSlot = rescuer.raidSlotIndex;
                        if (rSlot >= 0 && rSlot < MatchStats.Length)
                        {
                            MatchStats[rSlot].revivesPerformed++;
                        }
                    }
                }
                else
                {
                    downed.reviveProgress = Mathf.Max(0f, downed.reviveProgress - dt * 0.25f);
                }
            }
        }

        private FighterController FindNearestRescuer(FighterController downed)
        {
            FighterController best = null;
            float bestDist = REVIVE_RADIUS;
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController candidate = RaidPlayers[i];
                if (candidate == null || candidate == downed || candidate.IsDead || candidate.isDowned) continue;

                float dist = Vector2.Distance(candidate.transform.position, downed.transform.position);
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    best = candidate;
                }
            }
            return best;
        }

        private void EvaluateMatchEndConditions()
        {
            if (RaidBoss != null && RaidBoss.IsDead)
            {
                FinalizeRaidMatch(partyWon: true, reason: $"ĐÃ HẠ GỤC {ActiveBossEntry.raidDisplayName.ToUpper()}!");
                return;
            }

            int aliveStanding = CountAliveNonDownedPlayers();
            if (aliveStanding <= 0)
            {
                // Party wipe: convert any remaining downed teammates to Dead
                for (int i = 0; i < RaidPlayers.Count; i++)
                {
                    if (RaidPlayers[i] != null && RaidPlayers[i].isDowned)
                    {
                        RaidPlayers[i].ForceKillFromRaidWipe();
                    }
                }
                FinalizeRaidMatch(partyWon: false, reason: "TOÀN ĐỘI ĐÃ GỤC NGÃ!");
                return;
            }

            if (MatchTimeRemaining <= 0f)
            {
                FinalizeRaidMatch(partyWon: false, reason: "HẾT THỜI GIAN CHIẾN ĐẤU!");
            }
        }

        private void FinalizeRaidMatch(bool partyWon, string reason)
        {
            if (IsRaidFinished) return;
            IsRaidFinished = true;
            DidPartyWin = partyWon;
            RaidResultReason = reason;
            SyncLivePlayerStats();

            ProceduralAudio.Play(SoundType.KO_Gong, 1.0f, partyWon ? 1.05f : 0.72f);
            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.matchState = MatchState.MatchOver;
                FightHUD.Instance.ShowBanner(reason, 3.0f);
            }

            OnRaidMatchEnded?.Invoke(partyWon, reason);
        }

        public void SyncLivePlayerStats()
        {
            for (int i = 0; i < RaidPlayers.Count && i < MatchStats.Length; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p == null) continue;
                MatchStats[i].playerName = p.fighterName;
                MatchStats[i].totalDamageDealt = p.matchTotalDamageDealt;
                MatchStats[i].highestCombo = p.matchMaxCombo;
                MatchStats[i].parryCount = p.matchParryCount;
            }
        }

        /// <summary>
        /// Applies authoritative ~30Hz Host fighter snapshots on Clients & Spectators
        /// (position, velocity, HP/Mana/Stamina, state, scale, Skin/Weapon, Downed/Revive, and live scoreboard stats).
        /// </summary>
        public void ApplyNetworkFighterSync(Network.RaidFighterSyncMsg msg)
        {
            if (!IsRaidActive || msg.fighters == null) return;

            for (int i = 0; i < msg.fighters.Length; i++)
            {
                Network.RaidFighterSnapshotNet snap = msg.fighters[i];
                FighterController target = null;

                if (snap.entitySlot == 3)
                {
                    target = RaidBoss;
                }
                else
                {
                    for (int p = 0; p < RaidPlayers.Count; p++)
                    {
                        if (RaidPlayers[p] != null && RaidPlayers[p].raidSlotIndex == snap.entitySlot)
                        {
                            target = RaidPlayers[p];
                            break;
                        }
                    }
                    if (target == null && snap.entitySlot >= 0 && snap.entitySlot < RaidPlayers.Count)
                    {
                        target = RaidPlayers[snap.entitySlot];
                    }
                }

                if (target == null) continue;

                target.SyncRaidNetworkState(
                    snap.position, snap.velocity, snap.facing,
                    snap.health, snap.maxHealth, snap.mana, snap.stamina,
                    (FighterState)snap.state, snap.combo, snap.scale,
                    snap.isDowned, snap.reviveProgress,
                    (WeaponType)snap.weaponType, (SkillId)snap.skill1, (SkillId)snap.skill2,
                    snap.colorIndex, (SkinType)snap.skinType
                );

                if (snap.entitySlot >= 0 && snap.entitySlot < MatchStats.Length)
                {
                    target.matchTotalDamageDealt = snap.totalDamageDealt;
                    target.matchMaxCombo = snap.highestCombo;
                    target.matchParryCount = snap.parryCount;
                    MatchStats[snap.entitySlot].playerName = target.fighterName;
                    MatchStats[snap.entitySlot].totalDamageDealt = snap.totalDamageDealt;
                    MatchStats[snap.entitySlot].highestCombo = snap.highestCombo;
                    MatchStats[snap.entitySlot].parryCount = snap.parryCount;
                    MatchStats[snap.entitySlot].revivesPerformed = snap.revivesPerformed;
                }
            }
        }

        /// <summary>
        /// Applies authoritative ~15Hz Host Boss & Raid Match state on Clients & Spectators,
        /// including Phase, Multi-Bar HP Stack, Virtual Shield, Space Crack, Aggro Target,
        /// Gravity override, and simultaneous ChaosThrone Phase 2 Palace Collapse morph.
        /// </summary>
        public void ApplyNetworkBossState(Network.RaidBossStateMsg msg)
        {
            if (!IsRaidActive) return;

            MatchTimeRemaining = msg.matchTimeRemaining;
            ElapsedRaidTime = msg.elapsedRaidTime;
            SharedRevivesRemaining = msg.sharedRevivesRemaining;
            SharedRevivesMax = msg.sharedRevivesMax;

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.matchTimer = MatchTimeRemaining;
            }

            // Update Boss display name & BossMechanicController HUD state
            if (RaidBoss != null)
            {
                if (!string.IsNullOrEmpty(msg.bossDisplayName))
                {
                    RaidBoss.fighterName = msg.bossDisplayName;
                }

                BossMechanicController mech = RaidBoss.bossMechanic;
                if (mech != null)
                {
                    mech.currentBossPhase = Mathf.Max(1, msg.bossPhase);
                    mech.raidHpBarsRemaining = Mathf.Max(1, msg.barsRemaining);
                    mech.raidHpBarsMax = Mathf.Max(1, msg.barsMax);
                    mech.virtualShieldHp = msg.virtualShieldHp;
                    mech.virtualShieldMaxHp = msg.virtualShieldMaxHp;
                    mech.spaceShatterCrackPercent = msg.spaceShatterCrackPercent;
                    mech.remainingAstralPillars = msg.remainingAstralPillars;
                    mech.isOverheated = msg.isOverheated;
                    mech.isFlying = msg.isFlying;
                    mech.isTransitioningPhase = msg.isTransitioningPhase;
                    mech.activeMechanicStatusText = msg.mechanicStatusText ?? "";
                }
            }

            // Sync Aggro Target indicator
            if (msg.aggroSlotIndex >= 0)
            {
                for (int i = 0; i < RaidPlayers.Count; i++)
                {
                    if (RaidPlayers[i] != null && RaidPlayers[i].raidSlotIndex == msg.aggroSlotIndex)
                    {
                        SetAggroTarget(RaidPlayers[i]);
                        break;
                    }
                }
            }

            // Sync ChaosThrone gravity override & simultaneous Phase 2 Palace Collapse morph!
            if (ArenaBuilder.Instance != null)
            {
                ArenaBuilder.Instance.chaosGravityOverride = msg.chaosGravityOverride > 0.05f ? msg.chaosGravityOverride : 1.0f;
                if (msg.isChaosThroneMorphed && !ArenaBuilder.Instance.IsChaosThroneMorphed)
                {
                    ArenaBuilder.Instance.TriggerChaosThroneMorph();
                }
            }

            // Sync Match End
            if (msg.isRaidFinished && !IsRaidFinished)
            {
                FinalizeRaidMatch(msg.didPartyWin, string.IsNullOrEmpty(msg.resultReason) ? (msg.didPartyWin ? "CHIẾN THẮNG!" : "THẤT BẠI!") : msg.resultReason);
            }
        }

        public int CountAliveNonDownedPlayers()
        {
            int count = 0;
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p != null && !p.IsDead && !p.isDowned) count++;
            }
            return count;
        }

        public int CountAliveNonDownedPlayersExcluding(FighterController excluded)
        {
            int count = 0;
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p != null && p != excluded && !p.IsDead && !p.isDowned) count++;
            }
            return count;
        }

        public FighterController GetLocalControlledPlayer()
        {
            if (LocalControlledSlotIndex >= 0 && LocalControlledSlotIndex < RaidPlayers.Count)
            {
                return RaidPlayers[LocalControlledSlotIndex];
            }
            return null;
        }

        public Vector3 GetAlivePartyCentroid()
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p != null && !p.IsDead && !p.isDowned)
                {
                    sum += p.transform.position;
                    count++;
                }
            }
            if (count > 0) return sum / count;

            // Fallback: average of all players if everyone is downed/dead
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                if (RaidPlayers[i] != null)
                {
                    sum += RaidPlayers[i].transform.position;
                    count++;
                }
            }
            return count > 0 ? (sum / count) : Vector3.zero;
        }

        public void HealAllAlivePlayers(int amount, string label = null)
        {
            if (amount <= 0) return;
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p != null && !p.IsDead && !p.isDowned)
                {
                    p.HealHealth(amount, true, label);
                }
            }
        }

        /// <summary>
        /// Unified multi-target hostile lookup used by Melee, Skills, Projectiles, and Boss World Entities.
        /// In 1v1 / Story / PvP / Training (!IsRaidActiveGlobal), returns [fallbackOpponent] — zero regression.
        /// In Boss Raid, returns [RaidBoss] for human players (Friendly Fire OFF) and all alive non-downed
        /// human players for the Raid Boss.
        /// </summary>
        public static int PopulateHostileTargets(
            FighterController attacker,
            FighterController fallbackOpponent,
            List<FighterController> buffer)
        {
            if (buffer == null) return 0;
            buffer.Clear();

            if (!IsRaidActiveGlobal)
            {
                if (fallbackOpponent != null && !fallbackOpponent.IsDead)
                {
                    buffer.Add(fallbackOpponent);
                }
                return buffer.Count;
            }

            if (attacker != null && attacker.isRaidPlayer)
            {
                if (Instance.RaidBoss != null && !Instance.RaidBoss.IsDead)
                {
                    buffer.Add(Instance.RaidBoss);
                }
                return buffer.Count;
            }

            // Boss or Boss-owned entity: all alive, non-downed human Raid players
            for (int i = 0; i < Instance.RaidPlayers.Count; i++)
            {
                FighterController p = Instance.RaidPlayers[i];
                if (p != null && !p.IsDead && !p.isDowned)
                {
                    buffer.Add(p);
                }
            }
            return buffer.Count;
        }

        public static bool AreHostile(FighterController attacker, FighterController target)
        {
            if (attacker == null || target == null || attacker == target) return false;
            if (!IsRaidActiveGlobal) return true;

            // Friendly Fire OFF: Raid players never hurt each other; Boss never hurts Boss
            if (attacker.isRaidPlayer && target.isRaidPlayer) return false;
            if (attacker.isRaidBoss && target.isRaidBoss) return false;
            if (target.isDowned) return false;
            return true;
        }

        private void BuildAggroIndicator()
        {
            DestroyAggroIndicator();
            _aggroIndicatorRoot = new GameObject("RaidAggroIndicator");
            _aggroIndicatorRoot.transform.SetParent(transform, false);

            GameObject ring = new GameObject("AggroFootRing");
            ring.transform.SetParent(_aggroIndicatorRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, -0.58f, 0f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.14f);
            rsr.color = new Color(1.0f, 0.25f, 0.22f, 0.80f);
            rsr.sortingOrder = 14;
            ProceduralSprites.SetWorldSize(ring.transform, rsr.sprite, 2.0f, 0.62f);
            _aggroRingTransform = ring.transform;

            GameObject crest = new GameObject("AggroOverheadMark");
            crest.transform.SetParent(_aggroIndicatorRoot.transform, false);
            crest.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            var csr = crest.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetDiamondStar(64);
            csr.color = new Color(1.0f, 0.82f, 0.22f, 0.92f);
            csr.sortingOrder = 16;
            ProceduralSprites.SetWorldSize(crest.transform, csr.sprite, 0.44f, 0.44f);
        }

        private void DestroyAggroIndicator()
        {
            if (_aggroIndicatorRoot != null)
            {
                if (Application.isPlaying) Destroy(_aggroIndicatorRoot);
                else DestroyImmediate(_aggroIndicatorRoot);
                _aggroIndicatorRoot = null;
                _aggroRingTransform = null;
            }
        }

        private void UpdateAggroIndicatorVisual()
        {
            if (_aggroIndicatorRoot == null) return;
            bool show = ActiveAggroTarget != null && !ActiveAggroTarget.IsDead && !ActiveAggroTarget.isDowned && RaidPlayers.Count >= 1;
            _aggroIndicatorRoot.SetActive(show);
            if (!show) return;

            _aggroIndicatorRoot.transform.position = ActiveAggroTarget.transform.position;
            if (_aggroRingTransform != null)
            {
                float pulse = 1.0f + 0.10f * Mathf.Sin(Time.time * 6.5f);
                _aggroRingTransform.localScale = new Vector3(
                    _aggroRingTransform.localScale.x > 0 ? Mathf.Abs(_aggroRingTransform.localScale.x) : 1f,
                    _aggroRingTransform.localScale.y > 0 ? Mathf.Abs(_aggroRingTransform.localScale.y) : 1f,
                    1f);
                ProceduralSprites.SetWorldSize(_aggroRingTransform, _aggroRingTransform.GetComponent<SpriteRenderer>().sprite, 2.0f * pulse, 0.62f * pulse);
            }
        }

        private void UpdateReviveCircleVisuals()
        {
            for (int i = 0; i < RaidPlayers.Count; i++)
            {
                FighterController p = RaidPlayers[i];
                if (p == null) continue;

                bool show = p.isDowned && !p.IsDead;
                if (show)
                {
                    if (!_reviveCircles.TryGetValue(p, out GameObject circle) || circle == null)
                    {
                        circle = new GameObject($"RaidReviveCircle_{p.raidSlotIndex}");
                        circle.transform.SetParent(transform, false);
                        var sr = circle.AddComponent<SpriteRenderer>();
                        sr.sprite = ProceduralSprites.GetRing(128, 0.08f);
                        sr.color = new Color(0.22f, 0.96f, 0.68f, 0.75f);
                        sr.sortingOrder = 13;
                        ProceduralSprites.SetWorldSize(circle.transform, sr.sprite, REVIVE_RADIUS * 2f, REVIVE_RADIUS * 2f);
                        _reviveCircles[p] = circle;
                    }
                    circle.SetActive(true);
                    circle.transform.position = p.transform.position;
                    var csr = circle.GetComponent<SpriteRenderer>();
                    if (csr != null)
                    {
                        Color col = Color.Lerp(new Color(0.22f, 0.96f, 0.68f, 0.72f), new Color(1f, 0.92f, 0.30f, 0.95f), p.reviveProgress);
                        csr.color = col;
                    }
                }
                else if (_reviveCircles.TryGetValue(p, out GameObject existing) && existing != null)
                {
                    existing.SetActive(false);
                }
            }
        }

        private void ClearReviveCircles()
        {
            foreach (var kv in _reviveCircles)
            {
                if (kv.Value != null)
                {
                    if (Application.isPlaying) Destroy(kv.Value);
                    else DestroyImmediate(kv.Value);
                }
            }
            _reviveCircles.Clear();
        }

        /// <summary>
        /// Completely tears down active Boss Raid entities, extra spawned players, indicators,
        /// stray projectiles, orbs, and restores GameManager 1v1 bindings cleanly.
        /// </summary>
        public void CleanupRaid(bool restorePvpDefaults = true)
        {
            IsRaidActive = false;
            IsRaidFinished = false;
            DidPartyWin = false;
            RaidResultReason = "";
            IsNetworkClientMode = false;
            ActiveAggroTarget = null;
            LocalControlledSlotIndex = 0;

            DestroyAggroIndicator();
            ClearReviveCircles();
            Network.BossRaidNetworkBridge.ClearAllClientProxies();

            StoryHealOrb.ClearAllOrbs();
            StoryTargetRegistry.ClearAllElite5Entities();
            StoryTargetRegistry.ClearAllFinalBossEntities();
            ForgeLavaZone.ClearAllZones();
            BloodmoonHomingSword.ClearAllSwords();
            CyberWaveProjectile.ClearAll();
            CyberVanguardController.ClearAll();

            if (FightHUD.Instance != null)
            {
                FightHUD.Instance.ClearStrayProjectiles();
            }

            // Destroy spawned extra Raid fighters (Slots 1 & 2)
            for (int i = _spawnedExtraPlayers.Count - 1; i >= 0; i--)
            {
                if (_spawnedExtraPlayers[i] != null && _spawnedExtraPlayers[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_spawnedExtraPlayers[i].gameObject);
                    else DestroyImmediate(_spawnedExtraPlayers[i].gameObject);
                }
            }
            _spawnedExtraPlayers.Clear();
            RaidPlayers.Clear();

            // Clean Raid flags on GameManager.player1 & player2
            if (GameManager.Instance != null)
            {
                FighterController p1 = GameManager.Instance.player1;
                FighterController p2 = GameManager.Instance.player2;

                if (p1 != null)
                {
                    p1.isRaidPlayer = false;
                    p1.isRaidBoss = false;
                    p1.raidSlotIndex = -1;
                    p1.isDowned = false;
                    p1.reviveProgress = 0f;
                    p1.raidInvulnUntil = -10f;
                    p1.raidStunImmunityUntil = -10f;
                    p1.maxHpCapOverride = -1;
                    p1.transform.localScale = Vector3.one;
                }

                if (p2 != null)
                {
                    if (p2.bossMechanic != null)
                    {
                        p2.bossMechanic.Deactivate();
                    }
                    p2.playerId = _savedBossOriginalId;
                    p2.isRaidPlayer = false;
                    p2.isRaidBoss = false;
                    p2.raidSlotIndex = -1;
                    p2.isDowned = false;
                    p2.reviveProgress = 0f;
                    p2.raidInvulnUntil = -10f;
                    p2.raidStunImmunityUntil = -10f;
                    p2.maxHpCapOverride = -1;
                    p2.baseDamageMultiplier = 1.0f;
                    p2.transform.localScale = Vector3.one;
                }

                if (restorePvpDefaults && p1 != null && p2 != null)
                {
                    p1.opponent = p2;
                    p2.opponent = p1;
                }
            }

            RaidBoss = null;
        }
    }
}
