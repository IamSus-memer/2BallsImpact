using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;

namespace ShadowFight2D.Story
{
    /// <summary>
    /// Attached to player2 during Story Mode Elite & Final Boss stages.
    /// Coordinates Active Healing rewards (Parry +25 HP, Mechanic Break +40 HP,
    /// StoryHealOrb +75 HP every 450 damage, Phase Transition +150 HP)
    /// and provides unified event hooks for Elite 1..5 and Final Boss 2-Phase mechanics.
    /// Completely inactive in PvP, Training, and Creep stages.
    /// </summary>
    public class BossMechanicController : MonoBehaviour
    {
        // Active Healing constants (balanced per COT_TRUYEN_STORY_MODE.md — no passive HP regen)
        public const int PARRY_HEAL_AMOUNT = 25;
        public const float PARRY_HEAL_COOLDOWN = 1.5f;

        public const int MECHANIC_BREAK_HEAL_AMOUNT = 40;
        public const float MECHANIC_BREAK_HEAL_COOLDOWN = 3.0f;

        public const int ORB_DAMAGE_THRESHOLD = 450;
        public const int ORB_HEAL_AMOUNT = 75;
        public const float ORB_LIFETIME = 5.0f;

        public const int PHASE_TRANSITION_HEAL_AMOUNT = 150;

        public bool isActive = false;
        public StoryStageDef stageDef;
        public BossMechanicId mechanicId = BossMechanicId.None;
        public FighterController boss;
        public FighterController player;

        public bool IsBossAIControlSuspended =>
            isTransitioningPhase || isOriginalIncapacitated || isSpaceShatterRitualActive || _elite5RitualPending || isBloodmoonCutsceneActive;

        // Active Healing runtime tracking
        private float _lastParryHealTime = -10f;
        private float _lastMechanicBreakHealTime = -10f;
        private int _cumulativeDamageForOrb = 0;

        // Shared Boss Mechanic state flags (used by Steps 7..12)
        public int currentBossPhase = 1;
        public bool isTransitioningPhase = false;
        public bool hasSuperArmor = false;
        public bool isOverheated = false;
        public float overheatRemaining = 0f;
        public int virtualShieldHp = 0;
        public int virtualShieldMaxHp = 0;
        public bool isFlying = false;
        public bool bloodmoonDomainActive = false;
        public string activeMechanicStatusText = "";
        public Color activeMechanicStatusColor = new Color(1f, 0.84f, 0.32f);

        // Co-op Boss Raid Multi-Bar HP Stack, Enrage Burst & Stun-Lock Immunity
        public bool isRaidMode = false;
        public int raidHpBarsRemaining = 1;
        public int raidHpBarsMax = 1;
        public int raidPhase1Bars = 1;
        public int raidPhase2Bars = 0;
        public int raidBrokenBarsCount = 0;
        public float raidResolvedPhase1Scale = 1.0f;
        public float raidResolvedPhase2Scale = 0f;
        public float raidCooldownMultiplier = 1.0f;
        public float raidStunImmunityDuration = 0f;
        public float raidStunImmunityUntil = -10f;
        public int raidEnragePartyHeal = 100;
        public float raidEnrageSpeedBonus = 0.08f;
        public int raidMaxMultiTargetHits = 3;
        private float _raidDamageScaleMult = 1.0f;

        public void ConfigureRaidScaling(Raid.RaidBossScaling scaling)
        {
            isRaidMode = true;
            raidPhase1Bars = Mathf.Max(1, scaling.phase1HpBars);
            raidPhase2Bars = Mathf.Max(0, scaling.phase2HpBars);
            raidHpBarsMax = raidPhase1Bars;
            raidHpBarsRemaining = raidPhase1Bars;
            raidBrokenBarsCount = 0;
            raidResolvedPhase1Scale = scaling.resolvedPhase1Scale;
            raidResolvedPhase2Scale = scaling.resolvedPhase2Scale;
            raidCooldownMultiplier = Mathf.Clamp(scaling.cooldownMultiplier, 0.5f, 1.0f);
            raidStunImmunityDuration = Mathf.Max(0f, scaling.stunImmunityDuration);
            raidStunImmunityUntil = -10f;
            raidEnragePartyHeal = Mathf.Max(0, Mathf.RoundToInt(scaling.enrageBurstPartyHeal));
            raidEnrageSpeedBonus = Mathf.Max(0f, scaling.enrageBossSpeedBonusPerBar);
            raidMaxMultiTargetHits = Mathf.Max(1, scaling.maxMultiTargetHits);
            _raidDamageScaleMult = Mathf.Max(0.5f, scaling.damageMultiplier);

            if (boss != null)
            {
                _elite4BaseScale = raidResolvedPhase1Scale;
                boss.transform.localScale = Vector3.one * raidResolvedPhase1Scale;
            }
        }

        public bool IsRaidStunImmune()
        {
            return isRaidMode && raidStunImmunityDuration > 0f && Time.time < raidStunImmunityUntil;
        }

        public void NotifyRaidBossHitStunEnded()
        {
            if (isRaidMode && raidStunImmunityDuration > 0f)
            {
                raidStunImmunityUntil = Time.time + raidStunImmunityDuration;
                if (boss != null) boss.raidStunImmunityUntil = raidStunImmunityUntil;
            }
        }

        private bool IsValidFriendlyHero(FighterController hero)
        {
            if (hero == null || hero.IsDead || hero.isDowned) return false;
            if (isRaidMode && Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                return hero.isRaidPlayer;
            }
            return hero == player;
        }

        private void ForEachActiveHero(System.Action<FighterController> action)
        {
            if (action == null) return;
            if (isRaidMode && Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var list = Raid.BossRaidManager.Instance.RaidPlayers;
                for (int i = 0; i < list.Count; i++)
                {
                    FighterController rp = list[i];
                    if (rp != null && !rp.IsDead && !rp.isDowned)
                    {
                        action(rp);
                    }
                }
                return;
            }
            if (player != null && !player.IsDead)
            {
                action(player);
            }
        }

        // Elite 1 (Ngự Phong Phi Hành) runtime timers
        private const float ELITE1_FLY_DURATION = 3.0f;
        private const float ELITE1_FLY_COOLDOWN = 7.0f;
        private const float ELITE1_FLY_TELEGRAPH = 0.40f;
        private const float ELITE1_FLY_SPEED_MULT = 1.30f;
        private const float ELITE1_LANDING_RECOVERY = 0.35f;

        private float _elite1FlyCooldownTimer = 3.2f;
        private float _elite1FlyTimer = 0f;
        private float _elite1TelegraphTimer = 0f;
        private bool _elite1PreparingFlight = false;
        private float _elite1TrailTimer = 0f;
        private float _elite1FlightPhase = 0f;

        // Elite 2 (Huyết Nguyệt Thực Mệnh & Bloodmoon Step) constants & runtime state
        private const float ELITE2_DOMAIN_HP_THRESHOLD = 0.50f;
        private const float ELITE2_PLAYER_MAX_HP_CAP = 0.80f;
        private const float ELITE2_DRAIN_INTERVAL = 6.0f;
        private const float ELITE2_DRAIN_RATIO = 0.06f;
        private const float ELITE2_BOSS_HEAL_FROM_DRAIN = 0.50f;
        private const float ELITE2_FEAR_NORMAL_MISS_CHANCE = 0.15f;
        private const float ELITE2_PLAYER_HIT_HEAL_RATIO = 0.02f;
        private const float ELITE2_PLAYER_HIT_HEAL_CD = 0.60f;
        private const float ELITE2_BOSS_STUN_ON_HIT = 0.30f;
        private const float ELITE2_BOSS_STUN_IMMUNITY = 5.0f;

        private const float ELITE2_STEP_COOLDOWN = 8.5f;
        private const float ELITE2_STEP_MIN_DIST = 9.6f; // 3.2f * 3.0f
        private const float ELITE2_STEP_TELEGRAPH = 0.25f;
        private const float ELITE2_STEP_DURATION = 0.20f;
        private const float ELITE2_STEP_COLLISION_STUN = 0.35f;

        private const float ELITE2_BLIND_FOG_INTERVAL = 5.0f;
        private const float ELITE2_BLIND_FOG_DURATION = 1.0f;
        private const float ELITE2_BLIND_FOG_FADE = 0.12f;

        public bool isBloodmoonBlindFogActive = false;
        public float bloodmoonBlindFogAlpha = 0f;
        private float _elite2BlindFogCooldownTimer = ELITE2_BLIND_FOG_INTERVAL;
        private float _elite2BlindFogActiveTimer = 0f;

        private static readonly string[] ELITE2_CUTSCENE_LINES =
        {
            "...",
            "Thân là Thủ Lĩnh Huyết Nguyệt...",
            "Ta không thể để mọi thứ kết thúc dễ dàng đến thế...",
            "TUYỆT ĐỐI KHÔNG THỂ!"
        };

        public bool isBloodmoonCutsceneActive = false;
        private int _bloodmoonCutsceneIndex = 0;
        private float _bloodmoonCutsceneLineTimer = 0f;
        private bool _bloodmoonCutsceneTriggered = false;

        private float _elite2DrainTimer = ELITE2_DRAIN_INTERVAL;
        private float _elite2LastPlayerHitHealTime = -10f;
        private float _elite2StunImmunityUntil = -10f;

        private float _elite2StepCooldownTimer = 3.5f;
        private bool _elite2StepPreparing = false;
        private bool _elite2StepMoving = false;
        private float _elite2StepTimer = 0f;
        private Vector3 _elite2StepStartPos;
        private Vector3 _elite2StepEndPos;

        public string CurrentBloodmoonCutsceneLine =>
            (isBloodmoonCutsceneActive && _bloodmoonCutsceneIndex >= 0 && _bloodmoonCutsceneIndex < ELITE2_CUTSCENE_LINES.Length)
                ? ELITE2_CUTSCENE_LINES[_bloodmoonCutsceneIndex]
                : "";

        public int CurrentBloodmoonCutsceneLineNumber => _bloodmoonCutsceneIndex + 1;
        public int TotalBloodmoonCutsceneLines => ELITE2_CUTSCENE_LINES.Length;

        public void AdvanceBloodmoonCutscene()
        {
            if (!isBloodmoonCutsceneActive) return;
            _bloodmoonCutsceneIndex++;
            _bloodmoonCutsceneLineTimer = 0f;
            ProceduralAudio.Play(SoundType.MenuClick, 0.7f, 0.75f);

            if (_bloodmoonCutsceneIndex >= ELITE2_CUTSCENE_LINES.Length)
            {
                FinishBloodmoonCutsceneAndOpenDomain();
            }
        }

        private void StartBloodmoonCutscene()
        {
            _bloodmoonCutsceneTriggered = true;
            isBloodmoonCutsceneActive = true;
            _bloodmoonCutsceneIndex = 0;
            _bloodmoonCutsceneLineTimer = 0f;
            if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.CancelHitStop();
            Time.timeScale = 0f;
            ProceduralAudio.Play(SoundType.BloodmoonPulse, 0.95f, 0.90f);
            ProceduralAudio.Play(SoundType.KO_Gong, 0.72f, 0.68f);
        }

        private void FinishBloodmoonCutsceneAndOpenDomain()
        {
            isBloodmoonCutsceneActive = false;
            Time.timeScale = 1f;
            bloodmoonDomainActive = true;
            isBloodmoonBlindFogActive = false;
            bloodmoonBlindFogAlpha = 0f;
            _elite2BlindFogCooldownTimer = ELITE2_BLIND_FOG_INTERVAL;
            _elite2BlindFogActiveTimer = 0f;
            _elite2DrainTimer = ELITE2_DRAIN_INTERVAL;
            activeMechanicStatusText = "🩸 KẾT GIỚI HUYẾT NGUYỆT (80% MAX HP)";
            activeMechanicStatusColor = new Color(0.95f, 0.16f, 0.22f);

            ForEachActiveHero(h =>
            {
                int cappedMax = Mathf.RoundToInt(h.maxHealth * ELITE2_PLAYER_MAX_HP_CAP);
                h.maxHpCapOverride = cappedMax;
                if (h.currentHealth > cappedMax)
                {
                    h.currentHealth = cappedMax;
                }
            });

            if (ShadowVFXManager.Instance != null && boss != null)
            {
                ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(boss.transform.position, 2.8f);
                ShadowVFXManager.Instance.SpawnBossAuraPulse(boss.transform.position, new Color(0.82f, 0.04f, 0.08f), 6.5f, 0.55f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.9f, "KẾT GIỚI HUYẾT NGUYỆT!", new Color(0.95f, 0.15f, 0.20f));
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(0.85f, 0.05f, 0.10f), 0.34f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.55f, 0.38f);
            }
            ProceduralAudio.Play(SoundType.BloodmoonPulse, 1.0f, 0.85f);
            ProceduralAudio.Play(SoundType.EnergyBlast, 0.90f, 0.70f);
        }

        // Elite 3 (Giáp Tinh Kim Tôi Luyện) constants & runtime state
        private const float ELITE3_DEFLECT_CHANCE = 0.22f;
        private const float ELITE3_DEFLECT_DAMAGE_MULT = 0.60f; // 40% reduction
        private const int ELITE3_MAX_CONSECUTIVE_PROCS = 2;
        private const float ELITE3_DEFLECT_ICD = 0.45f;
        private const float ELITE3_OVERHEAT_WINDOW = 2.5f;
        private const float ELITE3_KNOCKBACK_RESIST = 0.35f;

        private int _elite3ConsecutiveDeflects = 0;
        private float _elite3LastDeflectTime = -10f;
        private int _elite3OverheatPunishDamage = 0;
        private bool _elite3OverheatRewarded = false;
        private float _elite3SteamTimer = 0f;

        // Elite 4 (Skill Mimicry & Cyber Titan Morph) constants & runtime state
        private const float ELITE4_SCAN_RANGE = 14.0f;
        private const float ELITE4_MIMIC_COOLDOWN = 8.0f;
        private const float ELITE4_MIMIC_DAMAGE_MULT = 0.80f;
        private const float ELITE4_MORPH_FIRST_HP_RATIO = 0.75f;
        private const float ELITE4_MORPH_TELEGRAPH = 0.55f;
        private const float ELITE4_MORPH_DURATION = 5.5f;
        private const float ELITE4_MORPH_COOLDOWN = 11.0f;
        private const float ELITE4_MORPH_SCALE_MULT = 1.22f;
        private const float ELITE4_MORPH_SPEED_MULT = 0.85f;
        private const int ELITE4_ARMOR_SHIELD_MAX = 150;
        private const float ELITE4_ARMOR_HP_DMG_MULT = 0.60f; // 40% direct HP damage reduction while shield holds
        private const float ELITE4_ARMOR_KB_RESIST = 0.80f;
        private const float ELITE4_ARMOR_BREAK_STUN = 1.10f;
        private const float ELITE4_OVERHEAT_DURATION = 2.5f;
        private const float ELITE4_OVERHEAT_DMG_MULT = 1.25f;

        public bool hasMimickedSkill = false;
        public SkillId mimickedSkillId = SkillId.ShadowStep;
        public bool isCyberTitanMorphed = false;
        public bool isCyberScanningVisual = false;

        private float _elite4ScanFlashTimer = 0f;
        private float _elite4MimicCooldownTimer = 2.0f;
        private float _elite4MorphCooldownTimer = 0f;
        private bool _elite4FirstMorphDone = false;
        private bool _elite4MorphPreparing = false;
        private float _elite4MorphTimer = 0f;
        private float _elite4BaseScale = 1.10f;
        private float _elite4BaseMoveSpeed = 8.8f;

        // Elite 5 (Hộ Vệ Tinh Tú: Zero-G/Super-G, Astral Twin, Event Horizon & 4-Pillar Space Shatter Ritual)
        private const float ELITE5_GRAVITY_HP_THRESHOLD = 0.60f;
        private const float ELITE5_GRAVITY_DURATION = 3.5f;
        private const float ELITE5_GRAVITY_COOLDOWN = 9.0f;
        private const float ELITE5_GRAVITY_RADIUS = 5.0f;
        private const float ELITE5_GRAVITY_TELEGRAPH = 0.55f;

        private const float ELITE5_TWIN_HP_THRESHOLD = 0.30f;
        private const float ELITE5_EVENT_HORIZON_COOLDOWN = 12.0f;
        private const float ELITE5_EVENT_HORIZON_TELEGRAPH = 0.50f;

        private const float ELITE5_RITUAL_DELAY = 1.5f;
        private const float ELITE5_CRACK_INTERVAL = 2.0f;
        private const float ELITE5_CRACK_GROWTH = 12.0f;
        private const int ELITE5_PILLAR_HP = 60;

        public bool isAstralTwinSpawned = false;
        public bool isOriginalIncapacitated = false;
        public bool isSpaceShatterRitualActive = false;
        public float spaceShatterCrackPercent = 0f;
        public int remainingAstralPillars = 0;

        private float _elite5GravityCooldown = 3.5f;
        private bool _elite5GravityPreparing = false;
        private float _elite5GravityTelegraphTimer = 0f;
        private bool _elite5NextGravityIsSuper = false;
        private Vector3 _elite5GravityCenter;

        private float _elite5EventHorizonCooldown = 4.0f;
        private bool _elite5EventHorizonPreparing = false;
        private float _elite5EventHorizonTelegraphTimer = 0f;

        private AstralTwinEntity _astralTwin;
        private bool _elite5RitualPending = false;
        private float _elite5RitualDelayTimer = 0f;
        private float _elite5CrackTimer = 0f;

        public AstralTwinEntity ActiveAstralTwin => _astralTwin;

        // Final Boss (Màn 21: Vị Vua Hắc Hóa — 2 Phase: Hoàng Đế Phán Quyết -> Chúa Tể Hỗn Mang)
        private const float FINAL_DECREE_DURATION = 4.0f;
        private const float FINAL_DECREE_COOLDOWN = 7.5f;
        private const float FINAL_SKY_LOCK_HEIGHT = 2.5f;
        private const int FINAL_SKY_LOCK_DAMAGE = 42;
        private const float FINAL_SKY_LOCK_STRIKE_CD = 1.0f;

        private const float FINAL_TRIREALM_TELEGRAPH = 0.65f;
        private const float FINAL_TRIREALM_DURATION = 5.0f;
        private const float FINAL_TRIREALM_COOLDOWN = 8.0f;
        private const float FINAL_BACKLASH_DURATION = 1.4f;

        public bool isRoyalSkyLockActive = false;
        public bool isRoyalGuardBreakerActive = false;
        public bool isTriRealmOverdriveActive = false;
        public bool isTriRealmHighGravityPhase = false;
        public bool isVoidBacklashVulnerable = false;

        private float _finalDecreeCooldown = 4.2f;
        private float _finalDecreeTimer = 0f;
        private bool _finalNextDecreeIsGuardBreaker = false;
        private float _finalLastSkyLightningTime = -10f;

        private float _finalTriRealmCooldown = 4.5f;
        private bool _finalTriRealmPreparing = false;
        private float _finalTriRealmTimer = 0f;
        private float _finalBacklashTimer = 0f;
        private bool _finalBacklashOrbSpawned = false;
        private float _finalBaseMoveSpeedP2 = 9.5f;

        public void ConfigureForStage(StoryStageDef stage, FighterController bossFighter, FighterController playerFighter)
        {
            ResetMechanicState();

            stageDef = stage;
            boss = bossFighter;
            player = playerFighter;

            if (stage == null || !stage.IsBossOrElite || bossFighter == null || playerFighter == null)
            {
                isActive = false;
                mechanicId = BossMechanicId.None;
                return;
            }

            isActive = true;
            mechanicId = stage.bossMechanicId;
            currentBossPhase = 1;
        }

        public void Deactivate()
        {
            ResetMechanicState();
            isActive = false;
            stageDef = null;
            mechanicId = BossMechanicId.None;
            boss = null;
            player = null;
        }

        public void ResetMechanicState()
        {
            StopAllCoroutines();

            _lastParryHealTime = -10f;
            _lastMechanicBreakHealTime = -10f;
            _cumulativeDamageForOrb = 0;

            currentBossPhase = 1;
            isTransitioningPhase = false;
            hasSuperArmor = false;
            isOverheated = false;
            overheatRemaining = 0f;
            virtualShieldHp = 0;
            virtualShieldMaxHp = 0;
            isFlying = false;
            bloodmoonDomainActive = false;
            isBloodmoonBlindFogActive = false;
            bloodmoonBlindFogAlpha = 0f;
            _elite2BlindFogCooldownTimer = ELITE2_BLIND_FOG_INTERVAL;
            _elite2BlindFogActiveTimer = 0f;
            activeMechanicStatusText = "";

            isRaidMode = false;
            raidHpBarsRemaining = 1;
            raidHpBarsMax = 1;
            raidPhase1Bars = 1;
            raidPhase2Bars = 0;
            raidBrokenBarsCount = 0;
            raidResolvedPhase1Scale = 1.0f;
            raidResolvedPhase2Scale = 0f;
            raidCooldownMultiplier = 1.0f;
            raidStunImmunityDuration = 0f;
            raidStunImmunityUntil = -10f;
            raidEnragePartyHeal = 100;
            raidEnrageSpeedBonus = 0.08f;
            raidMaxMultiTargetHits = 3;
            _raidDamageScaleMult = 1.0f;

            _elite1FlyCooldownTimer = 3.2f;
            _elite1FlyTimer = 0f;
            _elite1TelegraphTimer = 0f;
            _elite1PreparingFlight = false;
            _elite1TrailTimer = 0f;
            _elite1FlightPhase = 0f;

            if (isBloodmoonCutsceneActive)
            {
                isBloodmoonCutsceneActive = false;
                Time.timeScale = 1f;
            }
            EndPhaseCinematicCleanup();
            _bloodmoonCutsceneIndex = 0;
            _bloodmoonCutsceneLineTimer = 0f;
            _bloodmoonCutsceneTriggered = false;
            _elite2DrainTimer = ELITE2_DRAIN_INTERVAL;
            _elite2LastPlayerHitHealTime = -10f;
            _elite2StunImmunityUntil = -10f;
            _elite2StepCooldownTimer = 3.5f;
            _elite2StepPreparing = false;
            _elite2StepMoving = false;
            _elite2StepTimer = 0f;

            _elite3ConsecutiveDeflects = 0;
            _elite3LastDeflectTime = -10f;
            _elite3OverheatPunishDamage = 0;
            _elite3OverheatRewarded = false;
            _elite3SteamTimer = 0f;

            hasMimickedSkill = false;
            mimickedSkillId = SkillId.ShadowStep;
            isCyberTitanMorphed = false;
            isCyberScanningVisual = false;
            _elite4ScanFlashTimer = 0f;
            _elite4MimicCooldownTimer = 2.0f;
            _elite4MorphCooldownTimer = 0f;
            _elite4FirstMorphDone = false;
            _elite4MorphPreparing = false;
            _elite4MorphTimer = 0f;

            isAstralTwinSpawned = false;
            isOriginalIncapacitated = false;
            isSpaceShatterRitualActive = false;
            spaceShatterCrackPercent = 0f;
            remainingAstralPillars = 0;
            _elite5GravityCooldown = 3.5f;
            _elite5GravityPreparing = false;
            _elite5GravityTelegraphTimer = 0f;
            _elite5NextGravityIsSuper = false;
            _elite5EventHorizonCooldown = 4.0f;
            _elite5EventHorizonPreparing = false;
            _elite5EventHorizonTelegraphTimer = 0f;
            _astralTwin = null;
            _elite5RitualPending = false;
            _elite5RitualDelayTimer = 0f;
            _elite5CrackTimer = 0f;
            StoryTargetRegistry.ClearAllElite5Entities();
            StoryTargetRegistry.ClearAllFinalBossEntities();

            isRoyalSkyLockActive = false;
            isRoyalGuardBreakerActive = false;
            isTriRealmOverdriveActive = false;
            isTriRealmHighGravityPhase = false;
            isVoidBacklashVulnerable = false;
            _finalDecreeCooldown = 4.2f;
            _finalDecreeTimer = 0f;
            _finalNextDecreeIsGuardBreaker = false;
            _finalLastSkyLightningTime = -10f;
            _finalTriRealmCooldown = 4.5f;
            _finalTriRealmPreparing = false;
            _finalTriRealmTimer = 0f;
            _finalBacklashTimer = 0f;
            _finalBacklashOrbSpawned = false;

            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.chaosGravityOverride = 1.0f;
            }
            if (boss != null)
            {
                _elite4BaseScale = stageDef != null ? Mathf.Clamp(stageDef.enemyScale, 0.8f, 2.2f) : 1.10f;
                _elite4BaseMoveSpeed = stageDef != null ? Mathf.Max(4.5f, stageDef.enemyMoveSpeed) : 8.8f;
                boss.transform.localScale = Vector3.one * _elite4BaseScale;
                boss.moveSpeed = _elite4BaseMoveSpeed;
                boss.SetBossFlightPhysics(false, Vector2.zero);
                boss.SetArenaGravityScale(1.0f);
            }
            if (player != null)
            {
                player.maxHpCapOverride = -1;
                player.SetArenaGravityScale(1.0f);
            }
            StoryHealOrb.ClearAllOrbs();
        }

        private void Update()
        {
            if (!isActive || boss == null || player == null) return;
            // In Co-op Boss Raid on Clients, Host runs all authoritative boss mechanics and syncs state + VFX + world proxies
            if (isRaidMode && Raid.BossRaidManager.IsRaidActiveGlobal && Raid.BossRaidManager.Instance.IsNetworkClientMode) return;

            // Unscaled cutscene timer for Elite 2 Bloodmoon Domain activation
            if (isBloodmoonCutsceneActive)
            {
                _bloodmoonCutsceneLineTimer += Time.unscaledDeltaTime;
                if (InputHelper.IsKeyDown(KeyCode.Space) || InputHelper.IsKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0) || _bloodmoonCutsceneLineTimer >= 1.45f)
                {
                    AdvanceBloodmoonCutscene();
                }
                return;
            }

            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            if (overheatRemaining > 0f)
            {
                overheatRemaining -= Time.deltaTime;
                if (overheatRemaining <= 0f)
                {
                    overheatRemaining = 0f;
                    isOverheated = false;
                }
            }

            // Steps 7..12 will plug per-Boss update ticks here via dispatch
            float scaledDt = isRaidMode ? (Time.deltaTime / Mathf.Clamp(raidCooldownMultiplier, 0.5f, 1.0f)) : Time.deltaTime;
            UpdateBossMechanicTick(scaledDt);
        }

        private void UpdateBossMechanicTick(float dt)
        {
            switch (mechanicId)
            {
                case BossMechanicId.Elite1_WindFlight:
                    UpdateElite1WindFlight(dt);
                    break;
                case BossMechanicId.Elite2_BloodmoonDomain:
                    UpdateElite2Bloodmoon(dt);
                    break;
                case BossMechanicId.Elite3_TemperedArmor:
                    UpdateElite3TemperedArmor(dt);
                    break;
                case BossMechanicId.Elite4_CyberMimicTitan:
                    UpdateElite4CyberCommander(dt);
                    break;
                case BossMechanicId.Elite5_AstralAnomaly:
                    UpdateElite5AstralGuardian(dt);
                    break;
                case BossMechanicId.FinalBoss_TwoPhaseSovereign:
                    UpdateFinalBossTwoPhase(dt);
                    break;
            }
        }

        private void UpdateFinalBossTwoPhase(float dt)
        {
            if (boss == null || player == null || boss.IsDead || isTransitioningPhase) return;

            if (currentBossPhase == 1)
            {
                UpdateFinalBossPhase1Decrees(dt);
            }
            else
            {
                UpdateFinalBossPhase2TriRealm(dt);
            }
        }

        private void UpdateFinalBossPhase1Decrees(float dt)
        {
            if (isRoyalSkyLockActive || isRoyalGuardBreakerActive)
            {
                _finalDecreeTimer -= dt;

                if (isRoyalSkyLockActive)
                {
                    activeMechanicStatusText = $"👑 HOÀNG LỆNH: CẤM KHÔNG ({_finalDecreeTimer:F1}s)";
                    activeMechanicStatusColor = new Color(1.00f, 0.84f, 0.24f);

                    float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
                    if (Time.time - _finalLastSkyLightningTime >= FINAL_SKY_LOCK_STRIKE_CD)
                    {
                        bool struckAny = false;
                        ForEachActiveHero(h =>
                        {
                            float heroHeight = h.transform.position.y - (groundY + 1.0f);
                            if (heroHeight > FINAL_SKY_LOCK_HEIGHT && !h.IsInvulnerable)
                            {
                                struckAny = true;
                                h.TakeDamage(FINAL_SKY_LOCK_DAMAGE, new Vector2(0f, -14.0f), boss, false);
                                if (ShadowVFXManager.Instance != null)
                                {
                                    ShadowVFXManager.Instance.SpawnLightningStrike(h.transform.position, new Color(1.00f, 0.84f, 0.24f), 0.26f);
                                    ShadowVFXManager.Instance.SpawnStatusText(h.transform.position + Vector3.up * 0.7f, "PHẠM LỆNH CẤM KHÔNG!", new Color(1f, 0.84f, 0.24f));
                                }
                            }
                        });
                        if (struckAny)
                        {
                            _finalLastSkyLightningTime = Time.time;
                            ProceduralAudio.Play(SoundType.RoyalThunder, 0.95f, 1.05f);
                        }
                    }
                }
                else if (isRoyalGuardBreakerActive)
                {
                    activeMechanicStatusText = $"👑 HOÀNG LỆNH: PHÁ THỦ ({_finalDecreeTimer:F1}s • PARRY ĐỂ PHÁ!)";
                    activeMechanicStatusColor = new Color(1.00f, 0.45f, 0.22f);
                }

                if (_finalDecreeTimer <= 0f)
                {
                    isRoyalSkyLockActive = false;
                    isRoyalGuardBreakerActive = false;
                    _finalDecreeCooldown = FINAL_DECREE_COOLDOWN;
                    activeMechanicStatusText = "";

                    // Natural Decree expiry unleashes Tàn Khí Giá Họa (4.2m crimson slash, 45 dmg)
                    ExecuteFinalBossCrimsonDecreeSlash();
                }
                return;
            }

            _finalDecreeCooldown -= dt;
            if (_finalDecreeCooldown <= 0f && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
            {
                _finalDecreeTimer = FINAL_DECREE_DURATION;
                if (_finalNextDecreeIsGuardBreaker)
                {
                    isRoyalGuardBreakerActive = true;
                    isRoyalSkyLockActive = false;
                }
                else
                {
                    isRoyalSkyLockActive = true;
                    isRoyalGuardBreakerActive = false;
                }
                _finalNextDecreeIsGuardBreaker = !_finalNextDecreeIsGuardBreaker;

                Color decreeCol = isRoyalSkyLockActive ? new Color(1.00f, 0.84f, 0.24f) : new Color(1.00f, 0.42f, 0.20f);
                string label = isRoyalSkyLockActive ? "HOÀNG LỆNH: CẤM KHÔNG!" : "HOÀNG LỆNH: TRỌNG QUYỀN PHÁ THỦ!";
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnRoyalDecreePulse(boss.transform.position, decreeCol, 4.8f);
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.1f, label, decreeCol);
                }
                ProceduralAudio.Play(SoundType.KO_Gong, 0.8f, 1.35f);
            }
        }

        private void ExecuteFinalBossCrimsonDecreeSlash()
        {
            if (boss == null || player == null || boss.IsDead) return;
            int dir = player.transform.position.x >= boss.transform.position.x ? 1 : -1;
            boss.SetFacing(dir);

            Vector3 slashPos = boss.transform.position + new Vector3(dir * 2.1f, 0.1f, 0f);
            Color darkCrimson = new Color(0.75f, 0.04f, 0.10f);
            ProceduralAudio.Play(SoundType.SwingHeavy, 1.0f, 0.78f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCrossSlash(slashPos, dir, darkCrimson, 3.6f, 0.32f);
                ShadowVFXManager.Instance.SpawnLightningStrike(slashPos, darkCrimson, 0.22f);
                ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(slashPos, 1.8f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(slashPos, isVoidPhase: false, count: 6, spreadForce: 6.5f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.95f, "TÀN KHÍ GIÁ HỌA!", new Color(0.95f, 0.14f, 0.22f));
            }

            ForEachActiveHero(h =>
            {
                float dist = Vector2.Distance(boss.transform.position, h.transform.position);
                float dx = (h.transform.position.x - boss.transform.position.x) * dir;
                if (dist <= 4.5f && dx >= -0.6f && !h.IsInvulnerable)
                {
                    h.TakeDamage(64, new Vector2(dir * 10.5f, 4.5f), boss, true);
                }
            });
        }

        public void TriggerVoidBacklashWindow()
        {
            if (!isActive || mechanicId != BossMechanicId.FinalBoss_TwoPhaseSovereign || currentBossPhase < 2) return;
            isVoidBacklashVulnerable = true;
            _finalBacklashTimer = FINAL_BACKLASH_DURATION;
            _finalBacklashOrbSpawned = false;
            activeMechanicStatusText = "⚡ PHẢN PHỆ ẢNH TÂM NGỌC (CHÍ MẠNG +35%!)";
            activeMechanicStatusColor = new Color(1.00f, 0.95f, 0.55f);

            if (ShadowVFXManager.Instance != null && boss != null)
            {
                ShadowVFXManager.Instance.SpawnImpactFlash(boss.transform.position, Color.white, 2.8f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.1f, "PHẢN PHỆ 1.4s — ĐÁNH CHÍ MẠNG!", Color.white);
            }
        }

        private void UpdateFinalBossPhase2TriRealm(float dt)
        {
            // Backlash vulnerability countdown (1.4s crit window)
            if (isVoidBacklashVulnerable)
            {
                _finalBacklashTimer -= dt;
                activeMechanicStatusText = $"⚡ PHẢN PHỆ ({_finalBacklashTimer:F1}s — CHÍ MẠNG +35%!)";
                activeMechanicStatusColor = new Color(1.00f, 0.95f, 0.55f);
                if (_finalBacklashTimer <= 0f)
                {
                    isVoidBacklashVulnerable = false;
                    activeMechanicStatusText = "";
                }
            }

            // Preparing Tri-Realm telegraph (0.65s)
            if (_finalTriRealmPreparing)
            {
                _finalTriRealmTimer -= dt;
                if (_finalTriRealmTimer <= 0f)
                {
                    _finalTriRealmPreparing = false;
                    isTriRealmOverdriveActive = true;
                    isTriRealmHighGravityPhase = false;
                    _finalTriRealmTimer = FINAL_TRIREALM_DURATION;

                    // Spawn 2 Cyber Laser Walls at x = ±16.0f (narrowing 50m ChaosThrone to 32m core)
                    ChaosLaserWall.SpawnPair(16.0f, FINAL_TRIREALM_DURATION * 0.5f, boss, player);
                    ProceduralAudio.Play(SoundType.VoidCataclysm, 0.92f, 1.08f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnBossAuraPulse(boss.transform.position, new Color(0.95f, 0.12f, 0.45f), 5.5f, 0.45f);
                    }
                }
                return;
            }

            // Active Tri-Realm Overdrive (5.0s: 2.5s Low-G + Laser Walls -> 2.5s High-G Melee Pressure)
            if (isTriRealmOverdriveActive)
            {
                _finalTriRealmTimer -= dt;
                bool secondHalf = _finalTriRealmTimer <= (FINAL_TRIREALM_DURATION * 0.5f);
                isTriRealmHighGravityPhase = secondHalf;

                if (!secondHalf)
                {
                    if (Arena.ArenaBuilder.Instance != null) Arena.ArenaBuilder.Instance.chaosGravityOverride = 0.72f;
                    boss.SetArenaGravityScale(0.72f);
                    ForEachActiveHero(h => h.SetArenaGravityScale(0.72f));
                    boss.moveSpeed = _finalBaseMoveSpeedP2 * 1.15f;
                    activeMechanicStatusText = $"🌀 HỖN MANG TAM GIỚI: TINH TÚ & LASER ({_finalTriRealmTimer:F1}s)";
                    activeMechanicStatusColor = new Color(0.00f, 0.90f, 1.00f);
                }
                else
                {
                    if (Arena.ArenaBuilder.Instance != null) Arena.ArenaBuilder.Instance.chaosGravityOverride = 1.55f;
                    boss.SetArenaGravityScale(1.55f);
                    ForEachActiveHero(h => h.SetArenaGravityScale(1.55f));
                    boss.moveSpeed = _finalBaseMoveSpeedP2;
                    activeMechanicStatusText = $"🌀 HỖN MANG TAM GIỚI: ÁP SUẤT CỔ VÕ ({_finalTriRealmTimer:F1}s)";
                    activeMechanicStatusColor = new Color(0.95f, 0.16f, 0.42f);
                }

                if (_finalTriRealmTimer <= 0f)
                {
                    isTriRealmOverdriveActive = false;
                    isTriRealmHighGravityPhase = false;
                    _finalTriRealmCooldown = FINAL_TRIREALM_COOLDOWN;
                    if (Arena.ArenaBuilder.Instance != null) Arena.ArenaBuilder.Instance.chaosGravityOverride = 1.0f;
                    boss.SetArenaGravityScale(1.0f);
                    ForEachActiveHero(h => h.SetArenaGravityScale(1.0f));
                    boss.moveSpeed = _finalBaseMoveSpeedP2;
                    TriggerVoidBacklashWindow();
                }
                return;
            }

            _finalTriRealmCooldown -= dt;
            if (_finalTriRealmCooldown <= 0f && !isVoidBacklashVulnerable && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
            {
                _finalTriRealmPreparing = true;
                _finalTriRealmTimer = FINAL_TRIREALM_TELEGRAPH;
                activeMechanicStatusText = "🌀 ẢNH TÂM NGỌC QUÁ TẢI — HỖN MANG TAM GIỚI!";
                activeMechanicStatusColor = new Color(0.86f, 0.22f, 0.96f);

                if (ShadowVFXManager.Instance != null)
                {
                    float wallCenterY = (Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : -3.80f) + 7.5f;
                    ShadowVFXManager.Instance.SpawnEnergyConvergence(boss.transform.position, new Color(0.95f, 0.12f, 0.45f), 16);
                    ShadowVFXManager.Instance.SpawnTelegraphZone(new Vector3(-16.0f, wallCenterY, 0f), new Vector2(0.75f, 15.0f), new Color(0.00f, 0.90f, 1.00f), FINAL_TRIREALM_TELEGRAPH);
                    ShadowVFXManager.Instance.SpawnTelegraphZone(new Vector3(16.0f, wallCenterY, 0f), new Vector2(0.75f, 15.0f), new Color(0.00f, 0.90f, 1.00f), FINAL_TRIREALM_TELEGRAPH);
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.15f, "HỖN MANG TAM GIỚI!", new Color(0.95f, 0.14f, 0.45f));
                }
                ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 0.72f);
            }
        }

        private bool _phaseCinematicOwnsTimeScale = false;

        public bool OwnsTimeScale => isActive && (isBloodmoonCutsceneActive || _phaseCinematicOwnsTimeScale);

        /// <summary>
        /// Zero-allocation check used by HitStop, Pause/Resume, and DemoMod so none of them
        /// ever overwrite Time.timeScale while Bloodmoon Cutscene (0x) or Final Boss Phase Transition (0.30x/0.55x) is active.
        /// </summary>
        public static bool IsAnyBossOwningTimeScale()
        {
            if (GameManager.Instance != null && GameManager.Instance.player2 != null && GameManager.Instance.player2.bossMechanic != null)
            {
                if (GameManager.Instance.player2.bossMechanic.OwnsTimeScale) return true;
            }
            if (Raid.BossRaidManager.IsRaidActiveGlobal && Raid.BossRaidManager.Instance.RaidBoss != null && Raid.BossRaidManager.Instance.RaidBoss.bossMechanic != null)
            {
                if (Raid.BossRaidManager.Instance.RaidBoss.bossMechanic.OwnsTimeScale) return true;
            }
            return false;
        }

        private void OnDisable()
        {
            EndPhaseCinematicCleanup();
        }

        private void EndPhaseCinematicCleanup()
        {
            if (_phaseCinematicOwnsTimeScale)
            {
                _phaseCinematicOwnsTimeScale = false;
                bool isPaused = UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused;
                if (!isPaused)
                {
                    Time.timeScale = 1f;
                }
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.ClearCinematicFocus();
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.SetPhaseCinematicOverlay(false);
            }
        }

        private System.Collections.IEnumerator FinalBossPhaseTransitionRoutine()
        {
            isTransitioningPhase = true;
            isRoyalSkyLockActive = false;
            isRoyalGuardBreakerActive = false;
            StoryTargetRegistry.ClearAllFinalBossEntities();

            boss.currentHealth = 1;
            boss.SetBossFlightPhysics(false, Vector2.zero);
            activeMechanicStatusText = "⚡ CHUYỂN GIAI ĐOẠN — PHÁ VỠ HOÀNG QUYỀN!";
            activeMechanicStatusColor = new Color(0.95f, 0.16f, 0.45f);

            Color royalGold = new Color(1.00f, 0.82f, 0.24f);
            Color voidCrimson = new Color(0.95f, 0.14f, 0.48f);
            Color voidPurple = new Color(0.62f, 0.16f, 0.98f);

            // =========================================================================
            // BEAT 1 (0.00s -> 0.55s real time): SLOW-MOTION 0.30x + LETTERBOX + CAMERA ZOOM LOCK ON BOSS
            // =========================================================================
            _phaseCinematicOwnsTimeScale = true;
            if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.CancelHitStop();
            Time.timeScale = 0.30f;

            ProceduralAudio.Play(SoundType.KO_Gong, 1.0f, 0.58f);
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.SetPhaseCinematicOverlay(
                    true,
                    "⚡ PHÁ VỠ HOÀNG QUYỀN — ẢNH TÂM NGỌC QUÁ TẢI!",
                    "« Đủ rồi! Ngươi dám dồn ta đến bước đường này... Hãy chứng kiến sức mạnh thật sự của Tam Giới! »",
                    royalGold
                );
                UI.FightHUD.Instance.TriggerBossImpactFlash(royalGold, 0.45f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.SetCinematicFocus(boss.transform, 4.9f);
                GameManager.Instance.gameCamera.Shake(0.42f, 0.40f);
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnGroundDebris(boss.transform.position, royalGold, 16);
                ShadowVFXManager.Instance.SpawnShockwave(boss.transform.position, royalGold, 7.5f, 0.45f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.35f, "ĐỦ RỒI! SỨC MẠNH THẬT SỰ...", royalGold);
            }

            int p2MaxHp = (stageDef != null && stageDef.phase2MaxHp > 0) ? stageDef.phase2MaxHp : 2100;
            boss.maxHealth = p2MaxHp;
            Vector3 originPos = boss.transform.position;

            float realElapsed = 0f;
            float convAcc = 0f;
            float stormPulseAcc = 0f;
            bool enteredBeat2 = false;

            // =========================================================================
            // BEAT 1 & BEAT 2 (0.00s -> 1.70s real time): STORM BUILDUP + LEVITATION + HP SURGE
            // =========================================================================
            while (realElapsed < 1.70f)
            {
                if (!isActive || boss == null)
                {
                    isTransitioningPhase = false;
                    EndPhaseCinematicCleanup();
                    yield break;
                }
                while (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused)
                {
                    yield return null;
                }
                if (!isActive || boss == null)
                {
                    isTransitioningPhase = false;
                    EndPhaseCinematicCleanup();
                    yield break;
                }

                float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                realElapsed += udt;
                convAcc += udt;
                stormPulseAcc += udt;

                if (!enteredBeat2 && realElapsed >= 0.55f)
                {
                    enteredBeat2 = true;
                    Time.timeScale = 0.55f;
                    ProceduralAudio.Play(SoundType.EnergyCharge, 1.0f, 0.68f);
                    if (UI.FightHUD.Instance != null)
                    {
                        UI.FightHUD.Instance.SetPhaseCinematicOverlay(
                            true,
                            "🌀 BẦU TRỜI NỨT TOÁC — HỖN MANG GIÁNG LÂM!",
                            "« Tam Giới hợp nhất... Cung điện giả tạo này sẽ hóa tro bụi cùng ngươi! »",
                            voidCrimson
                        );
                    }
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSkillChargingSigil(boss.transform.position + Vector3.down * 0.6f, voidCrimson, 1.25f);
                    }
                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.SetCinematicFocus(boss.transform, 4.45f);
                    }
                }

                float fillT = Mathf.Clamp01((realElapsed - 0.15f) / 1.45f);
                boss.currentHealth = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, p2MaxHp, fillT)));

                float lift = Mathf.SmoothStep(0f, 0.90f, Mathf.Clamp01((realElapsed - 0.35f) / 1.25f));
                float shakeAmp = Mathf.Lerp(0.06f, 0.16f, fillT);
                boss.transform.position = originPos + new Vector3(
                    Random.Range(-shakeAmp, shakeAmp),
                    lift + Random.Range(-0.04f, 0.04f),
                    0f
                );

                if (convAcc >= 0.22f)
                {
                    convAcc = 0f;
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnEnergyConvergence(boss.transform.position, voidCrimson, 12);
                        ShadowVFXManager.Instance.SpawnBossAuraPulse(boss.transform.position, voidPurple, 4.8f + fillT * 3.0f, 0.32f);
                    }
                }
                if (stormPulseAcc >= 0.34f && realElapsed >= 0.50f)
                {
                    stormPulseAcc = 0f;
                    ProceduralAudio.Play(SoundType.Teleport, 0.72f, 0.75f + fillT * 0.35f);
                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.Shake(0.25f + fillT * 0.25f, 0.18f);
                    }
                    if (ShadowVFXManager.Instance != null)
                    {
                        Vector3 strikeFrom = boss.transform.position + new Vector3(Random.Range(-4.5f, 4.5f), 7.5f, 0f);
                        ShadowVFXManager.Instance.SpawnChaosRiftSlashLine(strikeFrom, boss.transform.position, 0.32f);
                    }
                }
                yield return null;
            }

            if (!isActive || boss == null)
            {
                isTransitioningPhase = false;
                EndPhaseCinematicCleanup();
                yield break;
            }

            // =========================================================================
            // BEAT 3 (1.70s CLIMAX): FULL-TIME RESTORE + BLINDING FLASH + PALACE SHATTERS INTO CHAOS THRONE
            // =========================================================================
            _phaseCinematicOwnsTimeScale = false;
            if (UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState != MatchState.Paused)
            {
                Time.timeScale = 1.0f;
            }
            boss.transform.position = originPos;
            boss.currentHealth = p2MaxHp;

            ProceduralAudio.Play(SoundType.VoidCataclysm, 1.0f, 0.88f);
            ProceduralAudio.Play(SoundType.GroundSlam, 1.0f, 0.60f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnChaosVoidExplosion(boss.transform.position, 13.0f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(boss.transform.position, isVoidPhase: false, count: 16, spreadForce: 12.5f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(boss.transform.position, isVoidPhase: true, count: 12, spreadForce: 11.0f);
                ShadowVFXManager.Instance.SpawnFloorCrater(boss.transform.position + Vector3.left * 3.0f, isVoidPhase: true, width: 4.6f, duration: 6.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(boss.transform.position + Vector3.right * 3.0f, isVoidPhase: true, width: 4.6f, duration: 6.5f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerFullscreenCinematicFlash(new Color(1.00f, 0.72f, 0.86f), 0.52f);
                UI.FightHUD.Instance.TriggerBossImpactFlash(voidCrimson, 0.55f);
                UI.FightHUD.Instance.SetPhaseCinematicOverlay(
                    true,
                    "👑 PHASE 2 — CHÚA TỂ HỖN MANG!",
                    "« Đại Điện đã sụp đổ... Hãy quỳ xuống trước Hư Không Vô Tận! »",
                    voidCrimson
                );
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.SetCinematicFocus(boss.transform, 7.6f);
                GameManager.Instance.gameCamera.PunchZoom(1.55f);
                GameManager.Instance.gameCamera.Shake(0.78f, 0.55f);
            }

            // Safely push all active heroes out of 7.0m blast radius (zero damage!)
            ForEachActiveHero(h =>
            {
                float dist = Vector2.Distance(boss.transform.position, h.transform.position);
                if (dist <= 7.0f)
                {
                    float pushDir = h.transform.position.x >= boss.transform.position.x ? 1f : -1f;
                    Rigidbody2D prb = h.GetComponent<Rigidbody2D>();
                    if (prb != null) prb.linearVelocity = new Vector2(pushDir * 16.5f, 5.5f);
                }
            });

            // Morph the 50m ChaosThrone arena from Intact Golden Palace -> Ruined Void Throne right behind the flash
            if (Arena.ArenaBuilder.Instance != null)
            {
                Arena.ArenaBuilder.Instance.TriggerChaosThroneMorph();
            }

            // Swap Boss to Phase 2: BossVoidSovereign + BossVoidScythe + Balanced Mana/Stamina Pacing (V2)
            currentBossPhase = 2;
            boss.fighterName = "Chúa Tể Hỗn Mang";
            boss.baseDamageMultiplier = 1.06f * (isRaidMode ? _raidDamageScaleMult : 1.0f);
            boss.moveSpeed = 9.5f * (isRaidMode ? (1f + raidBrokenBarsCount * raidEnrageSpeedBonus) : 1.0f);
            boss.jumpForce = 16.5f;
            boss.maxMana = 120f;
            boss.manaRegenRate = 5.5f;
            boss.maxStamina = 135f;
            boss.staminaRegenRate = 30f;
            boss.ApplyCustomization(new Color(0.95f, 0.12f, 0.45f), SkinType.BossVoidSovereign, 0);
            boss.ApplyLoadout(WeaponType.BossVoidScythe, SkillId.VoidEclipseDomain, SkillId.ChaosRiftCataclysm);

            // Load Phase 2 Multi-Bar HP Stack in Co-op Boss Raid (1P: x1, 2P: x2, 3P: x2)
            if (isRaidMode)
            {
                raidHpBarsMax = Mathf.Max(1, raidPhase2Bars);
                raidHpBarsRemaining = raidHpBarsMax;
            }

            // Smoothly enlarge Boss scale (Story: 1.45x -> 1.75x; Raid: 1P 1.45->1.75, 2P 1.595->1.92, 3P 1.711->2.02)
            float p1Scale = isRaidMode && raidResolvedPhase1Scale > 0f
                ? raidResolvedPhase1Scale
                : (stageDef != null ? stageDef.enemyScale : 1.45f);
            float p2Scale = isRaidMode && raidResolvedPhase2Scale > 0f
                ? raidResolvedPhase2Scale
                : ((stageDef != null && stageDef.phase2Scale > 0f) ? stageDef.phase2Scale : 1.75f);
            float scT = 0f;
            while (scT < 0.50f)
            {
                if (!isActive || boss == null)
                {
                    isTransitioningPhase = false;
                    EndPhaseCinematicCleanup();
                    yield break;
                }
                while (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused) yield return null;
                if (!isActive || boss == null)
                {
                    isTransitioningPhase = false;
                    EndPhaseCinematicCleanup();
                    yield break;
                }
                scT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float sc = Mathf.Lerp(p1Scale, p2Scale, Mathf.Clamp01(scT / 0.50f));
                boss.transform.localScale = Vector3.one * sc;
                yield return null;
            }
            if (!isActive || boss == null)
            {
                isTransitioningPhase = false;
                EndPhaseCinematicCleanup();
                yield break;
            }
            boss.transform.localScale = Vector3.one * p2Scale;

            // =========================================================================
            // BEAT 4 (2.20s -> 2.85s real time): ROAR + RELEASE CAMERA + RETRACT LETTERBOX + RESUME COMBAT
            // =========================================================================
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnDustCloud(boss.transform.position + Vector3.down * 0.6f, new Color(0.55f, 0.12f, 0.85f), 12);
                ShadowVFXManager.Instance.SpawnBossAuraPulse(boss.transform.position, voidCrimson, 8.5f, 0.45f);
            }
            HealPlayerForPhaseTransition();

            float roarT = 0f;
            while (roarT < 0.65f)
            {
                if (!isActive || boss == null)
                {
                    isTransitioningPhase = false;
                    EndPhaseCinematicCleanup();
                    yield break;
                }
                while (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused) yield return null;
                roarT += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                yield return null;
            }

            EndPhaseCinematicCleanup();
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.ShowBanner("PHASE 2 — CHÚA TỂ HỖN MANG!", 2.4f);
            }

            // Reset Boss AI state so Phase 2 starts with clean neutral pressure (no frame-0 instant teleport spam)
            AI.FighterAI bossAI = boss.GetComponent<AI.FighterAI>();
            if (bossAI != null)
            {
                bossAI.ResetAIState();
            }

            _finalTriRealmCooldown = 8.5f;
            activeMechanicStatusText = "";
            isTransitioningPhase = false;
        }

        private void UpdateElite5AstralGuardian(float dt)
        {
            if (boss == null || player == null || boss.IsDead) return;

            // --- MILESTONE 3: SPACE SHATTER RITUAL & 4 ANCIENT PILLARS ---
            if (_elite5RitualPending)
            {
                _elite5RitualDelayTimer -= dt;
                boss.SetBossFlightPhysics(true, Vector2.zero);
                if (_elite5RitualDelayTimer <= 0f)
                {
                    _elite5RitualPending = false;
                    BeginSpaceShatterRitual();
                }
                return;
            }

            if (isSpaceShatterRitualActive)
            {
                // Keep both bodies levitating aloft chanting while player races to break 4 pillars
                float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
                Vector3 chantL = new Vector3(-3.2f, groundY + 6.0f, 0f);
                Vector3 chantR = new Vector3(3.2f, groundY + 6.0f, 0f);
                boss.SetBossFlightPhysics(true, (chantL - boss.transform.position) * 4f);
                if (_astralTwin != null) _astralTwin.HoldChantPosition(chantR);

                remainingAstralPillars = AstralAncientPillar.ActiveCount;
                activeMechanicStatusText = $"🌌 VẾT NỨT: {Mathf.RoundToInt(spaceShatterCrackPercent)}%  |  CỘT ĐÁ CỔ CÒN: {remainingAstralPillars}/4";
                activeMechanicStatusColor = spaceShatterCrackPercent >= 70f ? new Color(1f, 0.25f, 0.35f) : new Color(0.75f, 0.52f, 1f);

                if (remainingAstralPillars <= 0)
                {
                    CompleteSpaceShatterVictory();
                    return;
                }

                _elite5CrackTimer += dt;
                if (_elite5CrackTimer >= ELITE5_CRACK_INTERVAL)
                {
                    _elite5CrackTimer -= ELITE5_CRACK_INTERVAL;
                    spaceShatterCrackPercent += ELITE5_CRACK_GROWTH;
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSpaceCrackPulse(new Vector3(0f, groundY + 3.2f, 0f), spaceShatterCrackPercent);
                    }
                    ProceduralAudio.Play(SoundType.HitBlunt, 0.85f, 0.58f);

                    if (spaceShatterCrackPercent > 100f)
                    {
                        // Lethal 1,000 unmitigated cosmic shatter damage to all active heroes!
                        ProceduralAudio.Play(SoundType.KO_Gong, 1.0f, 0.65f);
                        ForEachActiveHero(h =>
                        {
                            if (ShadowVFXManager.Instance != null)
                            {
                                ShadowVFXManager.Instance.SpawnStatusText(h.transform.position + Vector3.up * 0.9f, "KHÔNG GIAN VỠ NÁT!", new Color(1f, 0.2f, 0.3f));
                            }
                            h.currentHealth = 0;
                            h.TakeDamage(1000, Vector2.zero, boss, false);
                        });
                    }
                }
                return;
            }

            // If original Boss is incapacitated waiting on Astral Twin to fall
            if (isOriginalIncapacitated)
            {
                boss.SetBossFlightPhysics(false, Vector2.zero);
                boss.state = FighterState.KnockedDown;
                activeMechanicStatusText = "✨ BẢN THỂ GỐC ĐÃ GỤC — HẠ SONG THỂ TINH TÚ!";
                activeMechanicStatusColor = new Color(0.65f, 0.88f, 1f);

                if (_astralTwin == null || _astralTwin.isIncapacitated)
                {
                    TriggerSpaceShatterPending();
                }
                return;
            }

            float hpRatio = (float)boss.currentHealth / Mathf.Max(1, boss.maxHealth);

            // --- MILESTONE 2: ASTRAL TWIN SPLIT AT <= 25% HP ---
            if (!isAstralTwinSpawned && hpRatio <= ELITE5_TWIN_HP_THRESHOLD)
            {
                SpawnAstralTwin();
            }

            // --- MILESTONE 1: ZERO-G / SUPER-G ANOMALY AT <= 60% HP ---
            if (hpRatio <= ELITE5_GRAVITY_HP_THRESHOLD)
            {
                if (_elite5GravityPreparing)
                {
                    _elite5GravityTelegraphTimer -= dt;
                    if (_elite5GravityTelegraphTimer <= 0f)
                    {
                        _elite5GravityPreparing = false;
                        _elite5GravityCooldown = ELITE5_GRAVITY_COOLDOWN;
                        AstralAnomalyField.Spawn(_elite5GravityCenter, ELITE5_GRAVITY_RADIUS, ELITE5_GRAVITY_DURATION, _elite5NextGravityIsSuper, boss, player);
                        _elite5NextGravityIsSuper = !_elite5NextGravityIsSuper;
                    }
                }
                else
                {
                    _elite5GravityCooldown -= dt;
                    if (_elite5GravityCooldown <= 0f && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
                    {
                        _elite5GravityPreparing = true;
                        _elite5GravityTelegraphTimer = ELITE5_GRAVITY_TELEGRAPH;
                        _elite5GravityCenter = player.transform.position;
                        Color teleCol = _elite5NextGravityIsSuper ? new Color(0.58f, 0.28f, 0.96f) : new Color(0.60f, 0.88f, 1.00f);
                        string teleText = _elite5NextGravityIsSuper ? "VÙNG SIÊU TRỌNG LỰC!" : "VÙNG KHÔNG TRỌNG LỰC!";

                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnTelegraphCircle(_elite5GravityCenter, ELITE5_GRAVITY_RADIUS, teleCol, ELITE5_GRAVITY_TELEGRAPH);
                            ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.85f, teleText, teleCol);
                        }
                        ProceduralAudio.Play(SoundType.EnergyCharge, 0.85f, _elite5NextGravityIsSuper ? 0.65f : 1.35f);
                    }
                }
            }

            // --- MILESTONE 2 SKILL: EVENT HORIZON (<= 25% HP, 12s CD) ---
            if (isAstralTwinSpawned)
            {
                if (_elite5EventHorizonPreparing)
                {
                    _elite5EventHorizonTelegraphTimer -= dt;
                    if (_elite5EventHorizonTelegraphTimer <= 0f)
                    {
                        _elite5EventHorizonPreparing = false;
                        _elite5EventHorizonCooldown = ELITE5_EVENT_HORIZON_COOLDOWN;
                        Vector2 dir = ((Vector2)(player.transform.position - boss.transform.position)).normalized;
                        if (dir.sqrMagnitude < 0.01f) dir = new Vector2(boss.facingDirection, 0f);
                        EventHorizonProjectile.Spawn(boss.transform.position + (Vector3)(dir * 0.9f), dir, boss, player);
                        ProceduralAudio.Play(SoundType.EnergyBlast, 0.95f, 0.72f);
                    }
                }
                else
                {
                    _elite5EventHorizonCooldown -= dt;
                    if (_elite5EventHorizonCooldown <= 0f && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
                    {
                        _elite5EventHorizonPreparing = true;
                        _elite5EventHorizonTelegraphTimer = ELITE5_EVENT_HORIZON_TELEGRAPH;
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnCosmicStarBurst(boss.transform.position, new Color(0.96f, 0.72f, 0.25f), 8, 1.8f);
                            ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.9f, "CHÂN TRỜI SỰ KIỆN!", new Color(0.96f, 0.72f, 0.25f));
                        }
                        ProceduralAudio.Play(SoundType.EnergyCharge, 0.9f, 0.82f);
                    }
                }
            }
        }

        private void SpawnAstralTwin()
        {
            isAstralTwinSpawned = true;
            int twinHp = Mathf.Max(220, boss.currentHealth);
            float halfW = Arena.ArenaBuilder.Instance != null ? (Arena.ArenaBuilder.Instance.arenaWidth * 0.5f - 2.5f) : 13.5f;
            float twinX = Mathf.Clamp(-boss.transform.position.x, -halfW, halfW);
            if (Mathf.Abs(twinX - boss.transform.position.x) < 4.0f)
            {
                twinX = Mathf.Clamp(boss.transform.position.x + (boss.transform.position.x > 0 ? -5.5f : 5.5f), -halfW, halfW);
            }
            Vector3 twinPos = new Vector3(twinX, boss.transform.position.y, 0f);

            _astralTwin = AstralTwinEntity.Spawn(twinPos, twinHp, boss, player, this);
            activeMechanicStatusText = "✨ SONG THỂ TINH TÚ (LỖ SÂU 4.5s)";
            activeMechanicStatusColor = new Color(0.96f, 0.78f, 0.30f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCosmicStarBurst(boss.transform.position, new Color(0.65f, 0.88f, 1f), 14, 3.0f);
                ShadowVFXManager.Instance.SpawnCosmicStarBurst(twinPos, new Color(0.96f, 0.72f, 0.25f), 14, 3.0f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.95f, "SONG THỂ TINH TÚ!", new Color(0.96f, 0.78f, 0.30f));
            }
            ProceduralAudio.Play(SoundType.Teleport, 1.0f, 0.75f);
        }

        public void OnAstralTwinDefeated()
        {
            if (!isActive || mechanicId != BossMechanicId.Elite5_AstralAnomaly) return;
            NotifyMechanicBroken(player, "HẠ SONG THỂ");
            if (isOriginalIncapacitated)
            {
                TriggerSpaceShatterPending();
            }
        }

        private void TriggerSpaceShatterPending()
        {
            if (_elite5RitualPending || isSpaceShatterRitualActive) return;
            _elite5RitualPending = true;
            _elite5RitualDelayTimer = ELITE5_RITUAL_DELAY;
            activeMechanicStatusText = "🌌 CẢ 2 BẢN THỂ ĐANG TỤ NGHI LỄ VẾT NỨT...";
            activeMechanicStatusColor = new Color(0.96f, 0.72f, 0.25f);

            if (ShadowVFXManager.Instance != null && boss != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.0f, "NGHI LỄ VẾT NỨT KHÔNG GIAN!", new Color(0.96f, 0.72f, 0.25f));
            }
            ProceduralAudio.Play(SoundType.EnergyCharge, 1.0f, 0.65f);
        }

        private void BeginSpaceShatterRitual()
        {
            isSpaceShatterRitualActive = true;
            spaceShatterCrackPercent = 0f;
            _elite5CrackTimer = 0f;

            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            float[] pillarXs = { -9.5f, -3.6f, 3.6f, 9.5f };
            for (int i = 0; i < pillarXs.Length; i++)
            {
                AstralAncientPillar.Spawn(new Vector3(pillarXs[i], groundY + 1.15f, 0f), ELITE5_PILLAR_HP, this, player);
            }
            remainingAstralPillars = AstralAncientPillar.ActiveCount;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnSpaceCrackPulse(new Vector3(0f, groundY + 3.2f, 0f), 10f);
                ShadowVFXManager.Instance.SpawnStatusText(new Vector3(0f, groundY + 4.5f, 0f), "PHÁ 4 CỘT ĐÁ CỔ TRƯỚC KHI VẾT NỨT ĐẠT 100%!", new Color(1f, 0.82f, 0.30f));
            }
            ProceduralAudio.Play(SoundType.WormholeWarp, 0.95f, 0.92f);
        }

        public void OnAstralPillarDestroyed(Vector3 pos)
        {
            remainingAstralPillars = AstralAncientPillar.ActiveCount;
            ProceduralAudio.Play(SoundType.PillarShatter, 0.95f, 1.0f);
            NotifyMechanicBroken(player, "PHÁ CỘT ĐÁ CỔ");
            if (remainingAstralPillars <= 0 && isSpaceShatterRitualActive)
            {
                CompleteSpaceShatterVictory();
            }
        }

        private void CompleteSpaceShatterVictory()
        {
            isSpaceShatterRitualActive = false;
            isOriginalIncapacitated = false;
            activeMechanicStatusText = "";

            if (_astralTwin != null)
            {
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnCosmicStarBurst(_astralTwin.transform.position, new Color(0.96f, 0.72f, 0.25f), 16, 3.5f);
                }
                Destroy(_astralTwin.gameObject);
                _astralTwin = null;
            }

            if (boss != null)
            {
                boss.SetBossFlightPhysics(false, Vector2.zero);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnCosmicStarBurst(boss.transform.position, new Color(0.60f, 0.88f, 1f), 20, 4.2f);
                }
                boss.currentHealth = 0;
                boss.ForceDieBypassIntercept();
            }
        }

        private void UpdateElite4CyberCommander(float dt)
        {
            if (boss == null || player == null || boss.IsDead) return;

            if (_elite4ScanFlashTimer > 0f)
            {
                _elite4ScanFlashTimer -= dt;
                isCyberScanningVisual = _elite4ScanFlashTimer > 0f;
            }

            if (_elite4MimicCooldownTimer > 0f) _elite4MimicCooldownTimer -= dt;
            if (_elite4MorphCooldownTimer > 0f && !isCyberTitanMorphed && !_elite4MorphPreparing)
            {
                _elite4MorphCooldownTimer -= dt;
            }

            // Overheat status banner after Armor Break
            if (isOverheated)
            {
                activeMechanicStatusText = $"⚡ QUÁ NHIỆT HỆ THỐNG ({overheatRemaining:F1}s — +25% ST!)";
                activeMechanicStatusColor = new Color(1f, 0.72f, 0.22f);
                return;
            }

            // Phase A: Preparing Cyber Titan Morph (0.55s telegraph)
            if (_elite4MorphPreparing)
            {
                _elite4MorphTimer -= dt;
                if (_elite4MorphTimer <= 0f)
                {
                    _elite4MorphPreparing = false;
                    ActivateCyberTitanMorph();
                }
                return;
            }

            // Phase B: Active Cyber Titan Morph (5.5s max, 200 virtual shield, Super Armor)
            if (isCyberTitanMorphed)
            {
                _elite4MorphTimer -= dt;
                activeMechanicStatusText = $"🛡️ GIÁP TITAN CYBER ({virtualShieldHp}/{virtualShieldMaxHp} • {_elite4MorphTimer:F1}s)";
                activeMechanicStatusColor = new Color(0.48f, 0.42f, 1.00f);

                if (_elite4MorphTimer <= 0f)
                {
                    EndCyberTitanMorph(armorBroken: false);
                }
            }
            else
            {
                if (hasMimickedSkill)
                {
                    activeMechanicStatusText = $"📡 ĐÃ SAO CHÉP: {Skills.SkillData.GetDefault(mimickedSkillId).vietnameseTitle}";
                    activeMechanicStatusColor = new Color(0.00f, 0.90f, 1.00f);
                }
                else
                {
                    activeMechanicStatusText = "";
                }

                // Trigger Cyber Titan Morph (first time at <= 75% HP, then every 11s)
                bool hpTrigger = !_elite4FirstMorphDone && boss.currentHealth <= boss.maxHealth * ELITE4_MORPH_FIRST_HP_RATIO;
                bool cdTrigger = _elite4FirstMorphDone && _elite4MorphCooldownTimer <= 0f;
                if ((hpTrigger || cdTrigger) && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
                {
                    _elite4FirstMorphDone = true;
                    _elite4MorphPreparing = true;
                    _elite4MorphTimer = ELITE4_MORPH_TELEGRAPH;
                    activeMechanicStatusText = "⚡ ĐANG HÓA HÌNH GIÁP TITAN...";
                    activeMechanicStatusColor = new Color(0.56f, 0.42f, 1f);

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCyberTitanMorphBurst(boss.transform.position, ELITE4_MORPH_TELEGRAPH);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.85f, "HÓA HÌNH GIÁP TITAN!", new Color(0.62f, 0.48f, 1f));
                    }
                    ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 0.78f);
                    return;
                }
            }

            // Try casting mimicked skill when off cooldown and not overheated
            if (hasMimickedSkill && _elite4MimicCooldownTimer <= 0f && !isOverheated
                && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
            {
                float dist = Vector2.Distance(boss.transform.position, player.transform.position);
                if (dist <= 9.5f && Random.value < 0.08f)
                {
                    if (boss.TryCastMimickedSkill(mimickedSkillId, ELITE4_MIMIC_DAMAGE_MULT))
                    {
                        _elite4MimicCooldownTimer = ELITE4_MIMIC_COOLDOWN;
                    }
                }
            }
        }

        private void ActivateCyberTitanMorph()
        {
            if (boss == null) return;
            isCyberTitanMorphed = true;
            hasSuperArmor = true;
            virtualShieldMaxHp = ELITE4_ARMOR_SHIELD_MAX;
            virtualShieldHp = ELITE4_ARMOR_SHIELD_MAX;
            _elite4MorphTimer = ELITE4_MORPH_DURATION;

            boss.transform.localScale = Vector3.one * (_elite4BaseScale * ELITE4_MORPH_SCALE_MULT);
            boss.moveSpeed = _elite4BaseMoveSpeed * ELITE4_MORPH_SPEED_MULT;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCyberLaserGridBlast(boss.transform.position, 2.6f);
            }
            ProceduralAudio.Play(SoundType.GroundSlam, 0.9f, 0.75f);
        }

        private void EndCyberTitanMorph(bool armorBroken)
        {
            isCyberTitanMorphed = false;
            hasSuperArmor = false;
            virtualShieldHp = 0;
            virtualShieldMaxHp = 0;
            _elite4MorphCooldownTimer = ELITE4_MORPH_COOLDOWN;

            if (boss != null)
            {
                boss.transform.localScale = Vector3.one * _elite4BaseScale;
                boss.moveSpeed = _elite4BaseMoveSpeed;

                if (armorBroken)
                {
                    isOverheated = true;
                    overheatRemaining = ELITE4_OVERHEAT_DURATION;
                    NotifyMechanicBroken(player, "PHÁ GIÁP TITAN");
                    boss.ApplyHitStun(ELITE4_ARMOR_BREAK_STUN, new Vector2(-boss.facingDirection * 6.5f, 3.0f));
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnDigitalShards(boss.transform.position, new Color(0.00f, 0.90f, 1.00f), 20);
                        ShadowVFXManager.Instance.SpawnBattleDebrisBurst(boss.transform.position, BattleDebrisTheme.CyberAlloy, count: 9, spreadForce: 8.5f);
                        ShadowVFXManager.Instance.TriggerHitStop(0.07f);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.9f, "QUÁ TẢI HỆ THỐNG (+25% ST)!", new Color(1f, 0.78f, 0.22f));
                    }
                    if (UI.FightHUD.Instance != null)
                    {
                        UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(0.00f, 0.90f, 1.00f), 0.24f);
                    }
                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.Shake(0.42f, 0.26f);
                    }
                    ProceduralAudio.Play(SoundType.ArmorBreak, 1.0f, 0.95f);
                }
                else
                {
                    boss.ApplyStoryLandingRecovery(0.50f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.75f, "THU GIÁP HẠ NHIỆT", new Color(0.56f, 0.85f, 1f));
                    }
                }
            }
        }

        private void UpdateElite3TemperedArmor(float dt)
        {
            if (boss == null || boss.IsDead) return;

            if (isOverheated)
            {
                activeMechanicStatusText = $"🔥 HỞ NHIỆT GIÁP ({overheatRemaining:F1}s — 0% LỆCH!)";
                activeMechanicStatusColor = new Color(1f, 0.56f, 0.18f);

                _elite3SteamTimer += dt;
                if (_elite3SteamTimer >= 0.25f)
                {
                    _elite3SteamTimer = 0f;
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnForgeSteamPuff(boss.transform.position);
                    }
                }
            }
            else if (activeMechanicStatusText.StartsWith("🔥 HỞ NHIỆT"))
            {
                activeMechanicStatusText = "";
            }
        }

        private void UpdateElite2Bloodmoon(float dt)
        {
            if (boss == null || player == null || boss.IsDead || player.IsDead) return;

            // 1. Trigger permanent Bloodmoon Domain Cutscene once when HP < 50%
            if (!_bloodmoonCutsceneTriggered && boss.currentHealth < boss.maxHealth * ELITE2_DOMAIN_HP_THRESHOLD)
            {
                StartBloodmoonCutscene();
                return;
            }

            // 2. Permanent Bloodmoon Domain periodic life drain (6% current HP every 6.0s -> Boss heals 50%)
            if (bloodmoonDomainActive)
            {
                int cappedMax = Mathf.RoundToInt(player.maxHealth * ELITE2_PLAYER_MAX_HP_CAP);
                player.maxHpCapOverride = cappedMax;
                if (player.currentHealth > cappedMax)
                {
                    player.currentHealth = cappedMax;
                }

                _elite2DrainTimer -= dt;
                if (_elite2DrainTimer <= 0f)
                {
                    _elite2DrainTimer = ELITE2_DRAIN_INTERVAL;
                    int drainAmt = Mathf.Max(1, Mathf.RoundToInt(player.currentHealth * ELITE2_DRAIN_RATIO));
                    player.currentHealth = Mathf.Max(1, player.currentHealth - drainAmt);

                    int bossHeal = Mathf.Max(1, Mathf.RoundToInt(drainAmt * ELITE2_BOSS_HEAL_FROM_DRAIN));
                    boss.currentHealth = Mathf.Min(boss.maxHealth, boss.currentHealth + bossHeal);

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnBloodSiphonStream(player.transform.position, boss.transform.position);
                        ShadowVFXManager.Instance.SpawnStatusText(player.transform.position + Vector3.up * 0.55f, $"-{drainAmt} HUYẾT KHÍ", new Color(0.95f, 0.14f, 0.20f));
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.55f, $"+{bossHeal} HP", new Color(0.86f, 0.16f, 0.24f));
                    }
                    ProceduralAudio.Play(SoundType.EnergyCharge, 0.65f, 0.72f);
                }

                // 2b. Periodic full-screen blinding fog (every ~5s, lasts 1.0s then vanishes)
                if (isBloodmoonBlindFogActive)
                {
                    _elite2BlindFogActiveTimer -= dt;
                    if (_elite2BlindFogActiveTimer <= 0f)
                    {
                        isBloodmoonBlindFogActive = false;
                        bloodmoonBlindFogAlpha = 0f;
                        _elite2BlindFogActiveTimer = 0f;
                        _elite2BlindFogCooldownTimer = ELITE2_BLIND_FOG_INTERVAL;
                    }
                    else
                    {
                        float elapsed = ELITE2_BLIND_FOG_DURATION - _elite2BlindFogActiveTimer;
                        float fadeIn = Mathf.Clamp01(elapsed / ELITE2_BLIND_FOG_FADE);
                        float fadeOut = Mathf.Clamp01(_elite2BlindFogActiveTimer / ELITE2_BLIND_FOG_FADE);
                        bloodmoonBlindFogAlpha = Mathf.Min(fadeIn, fadeOut);
                    }
                }
                else
                {
                    _elite2BlindFogCooldownTimer -= dt;
                    if (_elite2BlindFogCooldownTimer <= 0f)
                    {
                        isBloodmoonBlindFogActive = true;
                        _elite2BlindFogActiveTimer = ELITE2_BLIND_FOG_DURATION;
                        bloodmoonBlindFogAlpha = 0f;
                    }
                }
            }

            // 3. Bloodmoon Step (Gap-closer when player is >= 9.6m away, 8.5s cooldown)
            if (_elite2StepPreparing)
            {
                _elite2StepTimer -= dt;
                if (boss.state == FighterState.HitStun)
                {
                    _elite2StepPreparing = false;
                    _elite2StepCooldownTimer = 3.0f;
                    return;
                }
                if (_elite2StepTimer <= 0f)
                {
                    _elite2StepPreparing = false;
                    _elite2StepMoving = true;
                    _elite2StepTimer = 0f;
                    ProceduralAudio.Play(SoundType.Teleport, 0.9f, 0.85f);
                }
                return;
            }

            if (_elite2StepMoving)
            {
                _elite2StepTimer += dt;
                float t = Mathf.Clamp01(_elite2StepTimer / ELITE2_STEP_DURATION);
                boss.transform.position = Vector3.Lerp(_elite2StepStartPos, _elite2StepEndPos, t);

                if (ShadowVFXManager.Instance != null && Random.value < 0.5f)
                {
                    ShadowVFXManager.Instance.SpawnAfterimage(boss.transform.position, boss.transform.rotation, Vector3.one * boss.transform.localScale.x, new Color(0.54f, 0.012f, 0.012f), 0.18f);
                }

                // Collision check: stun player 0.35s and stop immediately
                if (Vector2.Distance(boss.transform.position, player.transform.position) <= 1.30f && !player.IsInvulnerable)
                {
                    player.ApplyHitStun(ELITE2_STEP_COLLISION_STUN, new Vector2(boss.facingDirection * 4f, 1.5f));
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(player.transform.position, 1.4f);
                        ShadowVFXManager.Instance.SpawnStatusText(player.transform.position + Vector3.up * 0.6f, "CHOÁNG HUYẾT BỘ!", new Color(0.95f, 0.16f, 0.22f));
                    }
                    ProceduralAudio.Play(SoundType.HitBlunt, 0.85f, 0.85f);
                    _elite2StepMoving = false;
                    _elite2StepCooldownTimer = ELITE2_STEP_COOLDOWN;
                    return;
                }

                if (t >= 1f)
                {
                    _elite2StepMoving = false;
                    _elite2StepCooldownTimer = ELITE2_STEP_COOLDOWN;
                }
                return;
            }

            if (_elite2StepCooldownTimer > 0f)
            {
                _elite2StepCooldownTimer -= dt;
                return;
            }

            float distToPlayer = Vector2.Distance(boss.transform.position, player.transform.position);
            if (distToPlayer >= ELITE2_STEP_MIN_DIST && (boss.state == FighterState.Idle || boss.state == FighterState.Move))
            {
                // Lock player's current position (never updates mid-dash) and cover exact 1/4 distance
                Vector3 lockedPos = player.transform.position;
                Vector3 startPos = boss.transform.position;
                Vector3 dir = (lockedPos - startPos);
                float initialDist = dir.magnitude;
                float travelDist = initialDist * 0.25f;

                _elite2StepStartPos = startPos;
                _elite2StepEndPos = startPos + dir.normalized * travelDist;
                _elite2StepEndPos.y = Mathf.Max(_elite2StepEndPos.y, (Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY + 1.05f : -3.45f));
                _elite2StepPreparing = true;
                _elite2StepTimer = ELITE2_STEP_TELEGRAPH;

                boss.SetFacing(lockedPos.x >= startPos.x ? 1 : -1);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(startPos, 1.65f);
                    ShadowVFXManager.Instance.SpawnStatusText(startPos + Vector3.up * 0.7f, "HUYẾT BỘ ÁP SÁT!", new Color(0.92f, 0.12f, 0.18f));
                }
                ProceduralAudio.Play(SoundType.Dash, 0.75f, 0.72f);
            }
        }

        private void UpdateElite1WindFlight(float dt)
        {
            if (boss == null || player == null || boss.IsDead) return;

            // Phase A: Preparing takeoff telegraph (0.4s rotating jade circle + wind chime)
            if (_elite1PreparingFlight)
            {
                _elite1TelegraphTimer -= dt;
                if (boss.state == FighterState.HitStun)
                {
                    // Interrupted during takeoff telegraph
                    _elite1PreparingFlight = false;
                    _elite1FlyCooldownTimer = 3.0f;
                    return;
                }
                if (_elite1TelegraphTimer <= 0f)
                {
                    _elite1PreparingFlight = false;
                    isFlying = true;
                    _elite1FlyTimer = ELITE1_FLY_DURATION;
                    _elite1FlightPhase = Random.Range(0f, Mathf.PI * 2f);
                    activeMechanicStatusText = "🍃 NGỰ PHONG PHI HÀNH";
                    activeMechanicStatusColor = new Color(0.31f, 0.92f, 0.95f);

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnWindLandingRing(boss.transform.position, 2.8f);
                    }
                    ProceduralAudio.Play(SoundType.WindCyclone, 0.85f, 1.15f);
                }
                return;
            }

            // Phase B: Actively flying with gravityScale = 0f at 1.30x speed
            if (isFlying)
            {
                _elite1FlyTimer -= dt;
                _elite1FlightPhase += dt * 2.6f;

                if (boss.state != FighterState.Attack && boss.state != FighterState.HeavyAttack && boss.state != FighterState.SkillCast && boss.state != FighterState.HitStun)
                {
                    float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
                    float halfW = Arena.ArenaBuilder.Instance != null ? (Arena.ArenaBuilder.Instance.arenaWidth * 0.5f - 2.2f) : 14.5f;

                    float dirToPlayer = player.transform.position.x >= boss.transform.position.x ? 1f : -1f;
                    boss.SetFacing(dirToPlayer > 0f ? 1 : -1);

                    // Target an elevated aerial vantage ~5.2m horizontally away from player
                    float desiredX = Mathf.Clamp(player.transform.position.x - dirToPlayer * 5.2f + Mathf.Sin(_elite1FlightPhase) * 1.4f, -halfW, halfW);
                    float desiredY = groundY + 4.3f + Mathf.Cos(_elite1FlightPhase * 1.25f) * 1.05f;

                    Vector2 toTarget = new Vector2(desiredX - boss.transform.position.x, desiredY - boss.transform.position.y);
                    float flySpeed = boss.moveSpeed * ELITE1_FLY_SPEED_MULT;
                    Vector2 vel = toTarget.magnitude > 0.35f ? toTarget.normalized * Mathf.Min(flySpeed, toTarget.magnitude * 3.8f) : Vector2.zero;
                    boss.SetBossFlightPhysics(true, vel);
                }
                else
                {
                    // Maintain zero gravity even while firing WindTome mid-air
                    boss.SetBossFlightPhysics(true, Vector2.zero);
                }

                // Subtle wind & leaf trail beneath Boss
                _elite1TrailTimer += dt;
                if (_elite1TrailTimer >= 0.22f)
                {
                    _elite1TrailTimer = 0f;
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnWindLeavesBurst(boss.transform.position + Vector3.down * 0.3f, 2);
                    }
                }

                if (_elite1FlyTimer <= 0f)
                {
                    EndElite1WindFlight(shotDown: false);
                }
                return;
            }

            // Phase C: Cooldown ticking on ground
            if (_elite1FlyCooldownTimer > 0f)
            {
                _elite1FlyCooldownTimer -= dt;
                return;
            }

            // Ready to initiate Ngự Phong Phi Hành when idle/moving
            if (boss.state == FighterState.Idle || boss.state == FighterState.Move || boss.state == FighterState.Jump || boss.state == FighterState.Fall)
            {
                _elite1PreparingFlight = true;
                _elite1TelegraphTimer = ELITE1_FLY_TELEGRAPH;
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnWindFlightTelegraph(boss.transform, ELITE1_FLY_TELEGRAPH);
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.7f, "NGỰ PHONG PHI HÀNH!", new Color(0.31f, 0.92f, 0.95f));
                }
                ProceduralAudio.Play(SoundType.Parry, 0.45f, 1.85f);
            }
        }

        private void EndElite1WindFlight(bool shotDown, FighterController shotDownBy = null)
        {
            if (!isFlying) return;
            isFlying = false;
            _elite1FlyTimer = 0f;
            _elite1FlyCooldownTimer = ELITE1_FLY_COOLDOWN;
            activeMechanicStatusText = "";

            if (boss != null)
            {
                boss.SetBossFlightPhysics(false, new Vector2(0f, shotDown ? -9.5f : -4.5f));
                if (shotDown)
                {
                    NotifyMechanicBroken(shotDownBy != null ? shotDownBy : player, "HẠ CẢNH NGỰ PHONG");
                    boss.ApplyStoryLandingRecovery(0.55f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnImpactFlash(boss.transform.position, new Color(0.31f, 0.92f, 0.95f), 2.6f);
                    }
                }
                else
                {
                    boss.ApplyStoryLandingRecovery(ELITE1_LANDING_RECOVERY);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnWindLandingRing(boss.transform.position, 2.5f);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.6f, "HẠ CÁNH!", new Color(0.75f, 0.98f, 1f));
                    }
                }
            }
        }

        // ============================================================
        // ACTIVE HEALING SYSTEM (ONLY FOR ELITE & FINAL BOSS FIGHTS)
        // ============================================================

        /// <summary>
        /// Grants +25 HP (1.5s internal cooldown) when the player lands a Perfect Parry against an Elite/Boss.
        /// </summary>
        public void TryHealPlayerOnParry(FighterController defender)
        {
            if (!isActive || !IsValidFriendlyHero(defender)) return;

            // Final Boss Phase 1 Counter-Play: Perfect Parry breaks Decree B (Guard Breaker) immediately!
            if (mechanicId == BossMechanicId.FinalBoss_TwoPhaseSovereign && currentBossPhase == 1 && isRoyalGuardBreakerActive)
            {
                isRoyalGuardBreakerActive = false;
                _finalDecreeTimer = 0f;
                _finalDecreeCooldown = FINAL_DECREE_COOLDOWN;
                activeMechanicStatusText = "";
                if (boss != null)
                {
                    boss.ApplyHitStun(0.75f, new Vector2(-boss.facingDirection * 6f, 2f));
                    StoryHealOrb.SpawnNearBoss(boss.transform.position, defender, ORB_HEAL_AMOUNT, ORB_LIFETIME);
                }
                NotifyMechanicBroken(defender, "PHÁ HOÀNG LỆNH");
            }

            if (Time.time - _lastParryHealTime < PARRY_HEAL_COOLDOWN) return;

            _lastParryHealTime = Time.time;
            defender.HealHealth(PARRY_HEAL_AMOUNT, true, $"+{PARRY_HEAL_AMOUNT} HP (PARRY)");
        }

        /// <summary>
        /// Grants +40 HP (3.0s internal cooldown) when the player breaks a Boss special mechanic
        /// (e.g., breaking Cyber Titan shield, destroying an Astral Pillar, or punishing Overheat).
        /// </summary>
        public void NotifyMechanicBroken(FighterController hero, string reasonLabel = "PHÁ CƠ CHẾ")
        {
            if (!isActive || !IsValidFriendlyHero(hero)) return;
            if (Time.time - _lastMechanicBreakHealTime < MECHANIC_BREAK_HEAL_COOLDOWN) return;

            _lastMechanicBreakHealTime = Time.time;
            hero.HealHealth(MECHANIC_BREAK_HEAL_AMOUNT, true, $"+{MECHANIC_BREAK_HEAL_AMOUNT} HP ({reasonLabel})");
            ProceduralAudio.Play(SoundType.Parry, 0.85f, 1.25f);
        }

        /// <summary>
        /// Restores +150 HP to the player (or entire alive Raid party) during the Final Boss Phase 1 -> Phase 2 transition.
        /// </summary>
        public void HealPlayerForPhaseTransition()
        {
            if (!isActive) return;
            ForEachActiveHero(h => h.HealHealth(PHASE_TRANSITION_HEAL_AMOUNT, true, $"+{PHASE_TRANSITION_HEAL_AMOUNT} HP (CHUYỂN PHASE)"));
        }

        /// <summary>
        /// Tracks cumulative damage dealt to the Boss; every 450 damage spawns a StoryHealOrb (+75 HP, 5.0s) near the Boss.
        /// </summary>
        public void OnBossTookDamage(int finalDamage, FighterController attacker, bool canBeParried)
        {
            if (!isActive || finalDamage <= 0 || boss == null) return;
            if (!IsValidFriendlyHero(attacker)) return;

            // Elite 1 counter-play: anti-air heavy / high-damage strike knocks Boss out of Ngự Phong Phi Hành
            if (mechanicId == BossMechanicId.Elite1_WindFlight && isFlying && finalDamage >= 45)
            {
                EndElite1WindFlight(shotDown: true, shotDownBy: attacker);
            }

            // Elite 2 Bloodmoon Domain aggressive counter-reward: hitting Boss heals Attacker 2% maxHP (0.60s CD) + 0.30s Root/Stun (5.0s immunity)
            if (mechanicId == BossMechanicId.Elite2_BloodmoonDomain && bloodmoonDomainActive)
            {
                if (Time.time - _elite2LastPlayerHitHealTime >= ELITE2_PLAYER_HIT_HEAL_CD)
                {
                    _elite2LastPlayerHitHealTime = Time.time;
                    int hitHeal = Mathf.Max(1, Mathf.RoundToInt(attacker.maxHealth * ELITE2_PLAYER_HIT_HEAL_RATIO));
                    attacker.HealHealth(hitHeal, true, $"+{hitHeal} HP");
                }

                if (Time.time >= _elite2StunImmunityUntil)
                {
                    _elite2StunImmunityUntil = Time.time + ELITE2_BOSS_STUN_IMMUNITY;
                    boss.ApplyHitStun(ELITE2_BOSS_STUN_ON_HIT, Vector2.zero);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.75f, "KHỐNG CHẾ 0.3s!", new Color(1f, 0.85f, 0.32f));
                    }
                }
            }

            // Elite 3 Overheat punish tracking: dealing >= 120 dmg during 2.5s Overheat window rewards +40 HP Active Healing
            if (mechanicId == BossMechanicId.Elite3_TemperedArmor && isOverheated && !_elite3OverheatRewarded)
            {
                _elite3OverheatPunishDamage += finalDamage;
                if (_elite3OverheatPunishDamage >= 120)
                {
                    _elite3OverheatRewarded = true;
                    NotifyMechanicBroken(attacker, "PHÁ HỞ NHIỆT");
                }
            }

            _cumulativeDamageForOrb += finalDamage;
            while (_cumulativeDamageForOrb >= ORB_DAMAGE_THRESHOLD)
            {
                _cumulativeDamageForOrb -= ORB_DAMAGE_THRESHOLD;
                StoryHealOrb.SpawnNearBoss(boss.transform.position, attacker, ORB_HEAL_AMOUNT, ORB_LIFETIME);
            }
        }

        /// <summary>
        /// Hook called before the Boss receives damage (allows dodge, tempered armor deflection,
        /// virtual shield absorption, or invulnerability during phase transition).
        /// Return true to cancel the hit completely.
        /// </summary>
        public bool OnBeforeBossTakeDamage(ref int rawDamage, ref Vector2 knockback, FighterController attacker, bool canBeParried)
        {
            if (!isActive) return false;

            if (isTransitioningPhase || isSpaceShatterRitualActive || _elite5RitualPending || isOriginalIncapacitated)
            {
                return true;
            }

            // Elite 2: Fear 15% miss chance applies ONLY to Hero's Normal Attacks (never Heavy or Skill)
            if (mechanicId == BossMechanicId.Elite2_BloodmoonDomain && bloodmoonDomainActive && IsValidFriendlyHero(attacker))
            {
                if (attacker.state == FighterState.Attack && Random.value < ELITE2_FEAR_NORMAL_MISS_CHANCE)
                {
                    if (ShadowVFXManager.Instance != null && boss != null)
                    {
                        ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(boss.transform.position, 1.0f);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.65f, "SỢ HÃI - HỤT!", new Color(0.88f, 0.10f, 0.16f));
                    }
                    ProceduralAudio.Play(SoundType.SwingLight, 0.55f, 0.65f);
                    return true;
                }
            }

            // Final Boss Phase 2 Backlash vulnerability: guaranteed Crit (+35% damage) + spawns StoryHealOrb on first punish!
            if (mechanicId == BossMechanicId.FinalBoss_TwoPhaseSovereign && isVoidBacklashVulnerable && rawDamage > 0)
            {
                rawDamage = Mathf.RoundToInt(rawDamage * 1.35f);
                if (!_finalBacklashOrbSpawned && boss != null)
                {
                    _finalBacklashOrbSpawned = true;
                    FighterController punisher = attacker != null ? attacker : player;
                    StoryHealOrb.SpawnNearBoss(boss.transform.position, punisher, ORB_HEAL_AMOUNT, ORB_LIFETIME);
                    NotifyMechanicBroken(punisher, "PHẢN PHỆ HỖN MANG");
                }
                if (ShadowVFXManager.Instance != null && boss != null)
                {
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.7f, "CHÍ MẠNG +35%!", Color.yellow);
                }
            }

            // Elite 3: Tempered Armor (35% knockback resist + 30% weapon-only 40% damage deflect,
            // max 2 consecutive procs, 0.45s ICD, disabled completely during 2.5s Overheat window & bypassed by Skills)
            if (mechanicId == BossMechanicId.Elite3_TemperedArmor)
            {
                knockback *= (1f - ELITE3_KNOCKBACK_RESIST);

                bool isWeaponAttack = attacker != null && (attacker.state == FighterState.Attack || attacker.state == FighterState.HeavyAttack);
                if (isWeaponAttack && !isOverheated && rawDamage > 0)
                {
                    bool canProc = _elite3ConsecutiveDeflects < ELITE3_MAX_CONSECUTIVE_PROCS
                        && (Time.time - _elite3LastDeflectTime >= ELITE3_DEFLECT_ICD);

                    if (canProc && Random.value < ELITE3_DEFLECT_CHANCE)
                    {
                        _elite3ConsecutiveDeflects++;
                        _elite3LastDeflectTime = Time.time;
                        rawDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * ELITE3_DEFLECT_DAMAGE_MULT));

                        if (ShadowVFXManager.Instance != null && boss != null)
                        {
                            ShadowVFXManager.Instance.SpawnArmorDeflectSparks(boss.transform.position);
                            ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.65f, "LỆCH (-40%)", new Color(0.88f, 0.68f, 0.42f));
                        }
                        ProceduralAudio.Play(SoundType.ForgeAnvil, 0.80f, 1.08f);
                    }
                    else
                    {
                        _elite3ConsecutiveDeflects = 0;
                    }
                }
            }

            // Elite 4: Cyber Titan Morph Shield (full pre-reduction dmg drains 200 virtual shield;
            // direct HP takes 60% damage while shield holds; 80% knockback resist; Overheat takes 1.25x dmg!)
            if (mechanicId == BossMechanicId.Elite4_CyberMimicTitan)
            {
                if (isOverheated && rawDamage > 0)
                {
                    rawDamage = Mathf.RoundToInt(rawDamage * ELITE4_OVERHEAT_DMG_MULT);
                }
                else if (isCyberTitanMorphed && virtualShieldHp > 0 && rawDamage > 0)
                {
                    int shieldDrain = rawDamage;
                    virtualShieldHp = Mathf.Max(0, virtualShieldHp - shieldDrain);
                    knockback *= (1f - ELITE4_ARMOR_KB_RESIST);
                    rawDamage = Mathf.Max(1, Mathf.RoundToInt(rawDamage * ELITE4_ARMOR_HP_DMG_MULT));

                    if (ShadowVFXManager.Instance != null && boss != null)
                    {
                        ShadowVFXManager.Instance.SpawnDigitalShards(boss.transform.position, new Color(0.48f, 0.42f, 1.00f), 6);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.55f, $"GIÁP -{shieldDrain}", new Color(0.32f, 0.92f, 1f));
                    }

                    if (virtualShieldHp <= 0)
                    {
                        EndCyberTitanMorph(armorBroken: true);
                    }
                }
                return false;
            }

            // Generic Virtual shield absorption fallback
            if (virtualShieldHp > 0 && rawDamage > 0)
            {
                int absorbed = Mathf.Min(virtualShieldHp, rawDamage);
                virtualShieldHp -= absorbed;
                rawDamage -= absorbed;

                if (ShadowVFXManager.Instance != null && boss != null)
                {
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.55f, $"GIÁP -{absorbed}", new Color(0.25f, 0.92f, 1f));
                }

                if (virtualShieldHp <= 0)
                {
                    hasSuperArmor = false;
                    isOverheated = true;
                    overheatRemaining = 2.5f;
                    NotifyMechanicBroken(attacker != null ? attacker : player, "PHÁ GIÁP");
                    if (boss != null)
                    {
                        boss.ApplyHitStun(1.2f, new Vector2(-boss.facingDirection * 6f, 2f));
                    }
                }

                if (rawDamage <= 0)
                {
                    return true;
                }
            }

            if (hasSuperArmor)
            {
                knockback = Vector2.zero;
            }

            return false;
        }

        /// <summary>
        /// Hook called when Boss HP hits 0. Returns true to intercept death (e.g., Final Boss Phase 1 -> 2 in Step 12).
        /// </summary>
        public bool OnBossInterceptDeath()
        {
            if (!isActive) return false;

            // Boss Raid Multi-Bar HP Stack: Breaking a stacked HP bar triggers Enrage Burst
            // (+100 HP party heal, +8% Boss speed, brief 0.85s burst invuln, 100% refill of next bar)
            if (isRaidMode && raidHpBarsRemaining > 1 && boss != null)
            {
                TriggerRaidBarBreakEnrage();
                return true;
            }

            // Final Boss 2-Phase: Intercept Phase 1 death to launch 2.6s Palace Collapse & Phase 2 Sovereign transition!
            if (mechanicId == BossMechanicId.FinalBoss_TwoPhaseSovereign)
            {
                if (currentBossPhase == 1 && !isTransitioningPhase)
                {
                    StartCoroutine(FinalBossPhaseTransitionRoutine());
                    return true;
                }
                if (isTransitioningPhase)
                {
                    return true;
                }
            }

            // Elite 5: Must defeat both Original & Astral Twin, then destroy all 4 Ancient Pillars!
            if (mechanicId == BossMechanicId.Elite5_AstralAnomaly)
            {
                if (!isAstralTwinSpawned)
                {
                    SpawnAstralTwin();
                }

                if (_astralTwin != null && !_astralTwin.isIncapacitated)
                {
                    // Spawned twin inherits and becomes the new Original Boss with identical stats & cooldowns
                    isOriginalIncapacitated = false;
                    boss.transform.position = _astralTwin.transform.position;
                    boss.currentHealth = Mathf.Clamp(_astralTwin.currentHp, 1, boss.maxHealth);
                    boss.state = FighterState.Idle;

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCosmicStarBurst(boss.transform.position, new Color(0.96f, 0.78f, 0.30f), 16, 3.2f);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.95f, "SONG THỂ KẾ THỪA BẢN THỂ GỐC!", new Color(0.96f, 0.78f, 0.30f));
                    }
                    ProceduralAudio.Play(SoundType.Teleport, 1.0f, 0.85f);

                    Destroy(_astralTwin.gameObject);
                    _astralTwin = null;
                    return true;
                }

                if (!isSpaceShatterRitualActive && !_elite5RitualPending)
                {
                    isOriginalIncapacitated = true;
                    boss.currentHealth = 1;
                    TriggerSpaceShatterPending();
                    return true;
                }

                return isSpaceShatterRitualActive || _elite5RitualPending;
            }

            return false;
        }

        private void TriggerRaidBarBreakEnrage()
        {
            raidHpBarsRemaining = Mathf.Max(1, raidHpBarsRemaining - 1);
            raidBrokenBarsCount++;

            if (boss != null)
            {
                boss.currentHealth = boss.maxHealth;
                boss.moveSpeed *= (1f + raidEnrageSpeedBonus);
                boss.raidInvulnUntil = Time.time + 0.85f;
                boss.SetBossFlightPhysics(false, Vector2.zero);
            }

            // Push nearby heroes slightly out (0 damage) & grant +100 HP party sustain burst
            ForEachActiveHero(h =>
            {
                if (boss != null)
                {
                    float dist = Vector2.Distance(boss.transform.position, h.transform.position);
                    if (dist <= 5.5f)
                    {
                        float pushDir = h.transform.position.x >= boss.transform.position.x ? 1f : -1f;
                        Rigidbody2D prb = h.GetComponent<Rigidbody2D>();
                        if (prb != null) prb.linearVelocity = new Vector2(pushDir * 12f, 4.5f);
                    }
                }
                if (raidEnragePartyHeal > 0)
                {
                    h.HealHealth(raidEnragePartyHeal, true, $"+{raidEnragePartyHeal} HP (PHÁ TẦNG MÁU!)");
                }
            });

            ProceduralAudio.Play(SoundType.ArmorBreak, 1.0f, 0.82f);
            ProceduralAudio.Play(SoundType.VoidCataclysm, 0.88f, 1.08f);
            if (ShadowVFXManager.Instance != null && boss != null)
            {
                Color enrageCol = new Color(1.0f, 0.32f, 0.22f);
                ShadowVFXManager.Instance.SpawnShockwave(boss.transform.position, enrageCol, 7.5f, 0.42f);
                ShadowVFXManager.Instance.SpawnBossAuraPulse(boss.transform.position, enrageCol, 6.2f, 0.45f);
                ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 1.15f,
                    $"⚡ CUỒNG NỘ! CÒN ×{raidHpBarsRemaining} THANH MÁU!", enrageCol);
                ShadowVFXManager.Instance.TriggerHitStop(0.08f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.52f, 0.34f);
                GameManager.Instance.gameCamera.PunchZoom(1.25f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(1.0f, 0.25f, 0.18f), 0.30f);
            }
        }

        public void OnBossSkillUsed(SkillId skill)
        {
            if (!isActive) return;

            if (mechanicId == BossMechanicId.Elite3_TemperedArmor && skill == SkillId.ForgeQuake)
            {
                isOverheated = true;
                overheatRemaining = ELITE3_OVERHEAT_WINDOW;
                _elite3OverheatPunishDamage = 0;
                _elite3OverheatRewarded = false;
                _elite3SteamTimer = 0f;
                if (ShadowVFXManager.Instance != null && boss != null)
                {
                    ShadowVFXManager.Instance.SpawnForgeSteamPuff(boss.transform.position);
                    ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.8f, "HỞ NHIỆT 2.5s!", new Color(1f, 0.65f, 0.22f));
                }
            }
        }

        public void OnPlayerSkillUsed(SkillId skill, FighterController caster = null)
        {
            FighterController sourceHero = caster != null ? caster : player;
            if (!isActive || boss == null || sourceHero == null || boss.IsDead) return;

            if (mechanicId == BossMechanicId.Elite4_CyberMimicTitan && !isOverheated)
            {
                float dist = Vector2.Distance(boss.transform.position, sourceHero.transform.position);
                if (dist <= ELITE4_SCAN_RANGE)
                {
                    hasMimickedSkill = true;
                    mimickedSkillId = skill;
                    _elite4ScanFlashTimer = 0.55f;
                    isCyberScanningVisual = true;

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCyberScanBeam(boss.transform.position + Vector3.up * 0.2f, sourceHero.transform.position, 0.35f);
                        ShadowVFXManager.Instance.SpawnStatusText(boss.transform.position + Vector3.up * 0.9f, $"ĐÃ SAO CHÉP: {Skills.SkillData.GetDefault(skill).vietnameseTitle}!", new Color(1.00f, 0.82f, 0.40f));
                    }
                    ProceduralAudio.Play(SoundType.CyberScan, 0.88f, 1.05f);
                }
            }
        }
    }
}
