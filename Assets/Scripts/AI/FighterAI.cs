using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.Weapons;

namespace ShadowFight2D.AI
{
    [RequireComponent(typeof(FighterController))]
    public class FighterAI : MonoBehaviour
    {
        public ControlType difficulty = ControlType.AI_Medium;

        // Anti-jitter locomotion & skill pacing constants (V2 Overhaul)
        public const float FACING_DEADZONE = 0.55f;
        public const float FACING_LOCK_DURATION = 0.18f;
        public const float FINAL_BOSS_P2_GLOBAL_SKILL_CD = 3.5f;
        public const float BOSS_GLOBAL_SKILL_CD = 3.2f;
        public const float NORMAL_GLOBAL_SKILL_CD = 1.8f;
        public const float FINAL_BOSS_P2_PUNISH_WINDOW = 0.95f;
        public const float BOSS_POST_SKILL_RECOVERY = 0.75f;

        private FighterController _self;
        private FighterController _target;
        private float _decisionTimer = 0f;
        private float _decisionInterval = 0.15f;

        // Continuous per-frame locomotion state (prevents tick-by-tick stop/start & spin jitter)
        private float _desiredMoveX = 0f;
        private float _desiredMoveY = 0f;
        private bool _queuedJump = false;
        private float _moveCommitTimer = 0f;
        private float _facingLockTimer = 0f;
        private int _committedFacing = 1;

        // Skill pacing & punish-window tracking
        private float _globalSkillCooldownTimer = 0f;
        private float _postSkillRecoveryTimer = 0f;
        private FighterState _lastSelfState = FighterState.Idle;

        public float GlobalSkillCooldownRemaining => _globalSkillCooldownTimer;
        public float PostSkillRecoveryRemaining => _postSkillRecoveryTimer;

        private void Awake()
        {
            _self = GetComponent<FighterController>();
        }

        private void Start()
        {
            _target = _self.opponent;
            _committedFacing = _self != null ? _self.facingDirection : 1;
            ConfigureDifficulty();
        }

        public void ResetAIState()
        {
            if (_self == null) _self = GetComponent<FighterController>();
            _decisionTimer = 0f;
            _desiredMoveX = 0f;
            _desiredMoveY = 0f;
            _queuedJump = false;
            _moveCommitTimer = 0f;
            _facingLockTimer = 0f;
            _globalSkillCooldownTimer = 0.8f;
            _postSkillRecoveryTimer = 0f;
            _lastSelfState = _self != null ? _self.state : FighterState.Idle;
            if (_self != null)
            {
                _committedFacing = _self.facingDirection;
                _target = _self.opponent;
            }
        }

        public void ConfigureDifficulty()
        {
            switch (difficulty)
            {
                case ControlType.AI_Easy:
                    _decisionInterval = 0.26f;
                    break;
                case ControlType.AI_Medium:
                    _decisionInterval = 0.15f;
                    break;
                case ControlType.AI_Hard:
                    _decisionInterval = 0.09f;
                    break;
            }
        }

        private void Update()
        {
            if (_self == null) _self = GetComponent<FighterController>();
            if (_self == null || _self.controlType == ControlType.NetworkRemote || _self.IsDead) return;
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            bool isTraining = UI.FightHUD.Instance != null && UI.FightHUD.Instance.isTrainingMode;
            if (!isTraining && _self.controlType == ControlType.Human) return;

            // Keep target synced dynamically (essential for Co-op Boss Raid aggro switches)
            if (_self.opponent != null && (_target == null || _target != _self.opponent || _target.IsDead))
            {
                _target = _self.opponent;
            }
            if (_target == null) return;

            if (isTraining)
            {
                TrainingBotMode botMode = UI.FightHUD.Instance.trainingBotMode;
                if (botMode == TrainingBotMode.Dummy)
                {
                    _self.SetBlocking(false);
                    _self.ExecuteMovement(0f, 0f, false);
                    return;
                }
                if (botMode == TrainingBotMode.AutoBlock)
                {
                    float d = Vector2.Distance(transform.position, _target.transform.position);
                    bool shouldGuard = d < 4.2f || _target.state == FighterState.Attack || _target.state == FighterState.HeavyAttack || _target.state == FighterState.SkillCast;
                    _self.SetBlocking(shouldGuard);
                    if (!shouldGuard)
                    {
                        _self.ExecuteMovement(0f, 0f, false);
                    }
                    return;
                }
            }

            float dt = Time.deltaTime;

            // Detect exact frame a SkillCast finishes -> open clear punish recovery window
            if (_lastSelfState == FighterState.SkillCast && _self.state != FighterState.SkillCast)
            {
                _postSkillRecoveryTimer = Mathf.Max(_postSkillRecoveryTimer, GetPostSkillRecoveryDuration());
                _desiredMoveX = 0f;
                _moveCommitTimer = 0f;
            }
            _lastSelfState = _self.state;

            if (_globalSkillCooldownTimer > 0f) _globalSkillCooldownTimer = Mathf.Max(0f, _globalSkillCooldownTimer - dt);
            if (_postSkillRecoveryTimer > 0f) _postSkillRecoveryTimer = Mathf.Max(0f, _postSkillRecoveryTimer - dt);
            if (_moveCommitTimer > 0f) _moveCommitTimer = Mathf.Max(0f, _moveCommitTimer - dt);
            if (_facingLockTimer > 0f) _facingLockTimer = Mathf.Max(0f, _facingLockTimer - dt);

            bool bossSuspended = _self.bossMechanic != null && _self.bossMechanic.IsBossAIControlSuspended;
            if (bossSuspended)
            {
                _desiredMoveX = 0f;
                _desiredMoveY = 0f;
                _queuedJump = false;
                _self.SetBlocking(false);
                return;
            }

            // Smooth facing update with anti-jitter deadzone
            UpdateCommittedFacing();

            _decisionTimer += dt;
            if (_decisionTimer >= _decisionInterval)
            {
                _decisionTimer = 0f;
                MakeDecision();
            }

            ApplyContinuousLocomotion();
        }

        private bool IsBossOrElite()
        {
            return _self.bossMechanic != null && _self.bossMechanic.isActive;
        }

        private bool IsFinalBossPhase2()
        {
            return _self.bossMechanic != null
                && _self.bossMechanic.isActive
                && _self.bossMechanic.mechanicId == Story.BossMechanicId.FinalBoss_TwoPhaseSovereign
                && _self.bossMechanic.currentBossPhase >= 2;
        }

        private float GetGlobalSkillCooldownDuration()
        {
            if (IsFinalBossPhase2())
            {
                float mult = _self.bossMechanic.isRaidMode ? _self.bossMechanic.raidCooldownMultiplier : 1.0f;
                return Mathf.Max(2.4f, FINAL_BOSS_P2_GLOBAL_SKILL_CD * mult);
            }
            if (IsBossOrElite())
            {
                float mult = _self.bossMechanic.isRaidMode ? _self.bossMechanic.raidCooldownMultiplier : 1.0f;
                return Mathf.Max(2.0f, BOSS_GLOBAL_SKILL_CD * mult);
            }
            return NORMAL_GLOBAL_SKILL_CD;
        }

        private float GetPostSkillRecoveryDuration()
        {
            if (IsFinalBossPhase2()) return FINAL_BOSS_P2_PUNISH_WINDOW;
            if (IsBossOrElite()) return BOSS_POST_SKILL_RECOVERY;
            return 0.30f;
        }

        private void UpdateCommittedFacing()
        {
            if (_target == null) return;
            float diffX = _target.transform.position.x - transform.position.x;
            if (Mathf.Abs(diffX) >= FACING_DEADZONE && _facingLockTimer <= 0f)
            {
                int newDir = diffX > 0f ? 1 : -1;
                if (newDir != _committedFacing)
                {
                    _committedFacing = newDir;
                    _facingLockTimer = FACING_LOCK_DURATION;
                }
            }
        }

        private void ApplyContinuousLocomotion()
        {
            if (_self.state == FighterState.HitStun || _self.state == FighterState.KnockedDown || _self.IsDashing)
                return;
            if (_self.state == FighterState.Attack || _self.state == FighterState.HeavyAttack || _self.state == FighterState.SkillCast)
                return;
            if (_self.bossMechanic != null && _self.bossMechanic.isFlying)
                return;

            // During post-ultimate recovery or Void Backlash, stand steady facing target so player can punish cleanly
            bool inPunishWindow = _postSkillRecoveryTimer > 0f
                || (_self.bossMechanic != null && _self.bossMechanic.isVoidBacklashVulnerable);
            if (inPunishWindow)
            {
                _self.SetBlocking(false);
                _self.ExecuteMovement(0f, 0f, false);
                _self.SetFacing(_committedFacing);
                return;
            }

            float moveX = _desiredMoveX;
            float moveY = _desiredMoveY;
            bool jump = _queuedJump;
            _queuedJump = false;
            _desiredMoveY = 0f;

            _self.ExecuteMovement(moveX, moveY, jump);

            // When holding position in melee range, always face target cleanly without oscillating
            if (Mathf.Abs(moveX) < 0.05f)
            {
                _self.SetFacing(_committedFacing);
            }
        }

        private float GetPreferredWeaponRange()
        {
            float baseRange = 1.6f;
            switch (_self.weaponType)
            {
                case WeaponType.Spear: baseRange = 4.2f; break;
                case WeaponType.Ranged: baseRange = 7.0f; break;
                case WeaponType.WindTome: baseRange = 5.4f; break;
                case WeaponType.BloodmoonKatana: baseRange = 3.1f; break;
                case WeaponType.ForgeHammer: baseRange = 3.4f; break;
                case WeaponType.CyberLightblade: baseRange = 3.6f; break;
                case WeaponType.CelestialRing: baseRange = 4.1f; break;
                case WeaponType.BossScepterBlade: baseRange = 3.9f; break;
                case WeaponType.BossVoidScythe: baseRange = 4.6f; break;
                case WeaponType.Unarmed: baseRange = 1.4f; break;
                case WeaponType.Katana: baseRange = 2.9f; break;
            }

            // Scale-aware reach bonus so large Bosses (1.35x - 2.02x) swing naturally without walking inside player
            float scaleX = Mathf.Max(1f, Mathf.Abs(transform.localScale.x));
            return baseRange + (scaleX - 1f) * 0.90f;
        }

        private void MakeDecision()
        {
            if (_self == null) _self = GetComponent<FighterController>();
            if (_self == null) return;
            if (_target == null) _target = _self.opponent;
            if (_target == null) return;
            if (_self.state == FighterState.HitStun || _self.state == FighterState.KnockedDown || _self.IsDashing)
                return;
            if (_self.state == FighterState.Attack || _self.state == FighterState.HeavyAttack || _self.state == FighterState.SkillCast)
                return;
            if (_self.bossMechanic != null && _self.bossMechanic.IsBossAIControlSuspended)
                return;

            // Respect punish window after ultimates or Void Backlash (no instant skill chains or reactive dodges)
            bool inPunishWindow = _postSkillRecoveryTimer > 0f
                || (_self.bossMechanic != null && _self.bossMechanic.isVoidBacklashVulnerable);
            if (inPunishWindow)
            {
                _self.SetBlocking(false);
                _desiredMoveX = 0f;
                return;
            }

            float dist = Vector2.Distance(transform.position, _target.transform.position);
            float diffX = _target.transform.position.x - transform.position.x;
            float diffY = _target.transform.position.y - transform.position.y;
            float absDiffX = Mathf.Abs(diffX);
            int dirToTarget = _committedFacing;

            float preferredRange = GetPreferredWeaponRange();
            float scaleY = Mathf.Max(1f, Mathf.Abs(transform.localScale.y));
            bool isFlying = _self.bossMechanic != null && _self.bossMechanic.isFlying;
            float maxVertAttackDiff = (_self.weaponType == WeaponType.WindTome || isFlying)
                ? 6.2f
                : (1.85f + (scaleY - 1f) * 1.20f);

            // 1. REACTIVE DEFENSE (SHADOW COUNTER, DODGE OR PARRY)
            if (_target.state == FighterState.Attack || _target.state == FighterState.HeavyAttack || _target.state == FighterState.SkillCast)
            {
                float counterChance = difficulty == ControlType.AI_Hard ? 0.55f : (difficulty == ControlType.AI_Medium ? 0.30f : 0.12f);
                if (dist < 4.2f && _globalSkillCooldownTimer <= 0f && Random.value < counterChance)
                {
                    if (_self.skill1 == SkillId.ShadowCounter && _self.TryCastSkill(1))
                    {
                        _globalSkillCooldownTimer = GetGlobalSkillCooldownDuration();
                        return;
                    }
                    if (_self.skill2 == SkillId.ShadowCounter && _self.TryCastSkill(2))
                    {
                        _globalSkillCooldownTimer = GetGlobalSkillCooldownDuration();
                        return;
                    }
                }

                if (_target.state == FighterState.SkillCast && Mathf.Abs(diffY) < maxVertAttackDiff)
                {
                    float skillEvadeChance = IsFinalBossPhase2() ? 0.32f : 0.62f;
                    if (_self.DashCooldownProgress >= 1f && _self.HasStamina(18f) && Random.value < skillEvadeChance)
                    {
                        _self.TryDash(new Vector2(-dirToTarget * 0.35f, 0.92f).normalized);
                        return;
                    }
                    _desiredMoveX = -dirToTarget;
                    _queuedJump = true;
                    _moveCommitTimer = 0.22f;
                    return;
                }

                float parryChance = difficulty == ControlType.AI_Hard ? 0.65f : (difficulty == ControlType.AI_Medium ? 0.40f : 0.15f);
                float dodgeChance = difficulty == ControlType.AI_Hard ? 0.62f : 0.42f;
                if (_self.bossMechanic != null && _self.bossMechanic.isTriRealmOverdriveActive)
                {
                    // Final Boss Phase 2 NEVER blocks/parries during Hỗn Mang Tam Giới and stays hittable
                    parryChance = 0f;
                    dodgeChance = 0.22f;
                }
                else if (_self.bossMechanic != null && _self.bossMechanic.mechanicId == Story.BossMechanicId.FinalBoss_TwoPhaseSovereign)
                {
                    // Balanced Boss defense so players can land combos cleanly
                    parryChance = _self.bossMechanic.currentBossPhase == 1 ? 0.22f : 0.12f;
                    dodgeChance = _self.bossMechanic.currentBossPhase == 1 ? 0.20f : 0.24f;
                }
                else if (IsBossOrElite())
                {
                    // Ease Elite reactive block/dodge slightly for smoother player combo flow
                    parryChance *= 0.80f;
                    dodgeChance *= 0.82f;
                }

                if (dist < preferredRange + 0.6f && _self.ParryCooldownProgress >= 1f && _self.HasStamina(12f) && Random.value < parryChance)
                {
                    _desiredMoveX = 0f;
                    _self.SetFacing(dirToTarget);
                    _self.SetBlocking(true);
                    return;
                }
                else if (dist < preferredRange + 1.0f && Random.value < dodgeChance && _self.DashCooldownProgress >= 1f && _self.HasStamina(18f))
                {
                    Vector2 evadeDir = new Vector2(-dirToTarget, Random.value > 0.5f ? 0.72f : -0.15f).normalized;
                    _self.TryDash(evadeDir);
                    return;
                }
            }
            else
            {
                _self.SetBlocking(false);
            }

            // 2. OFFENSIVE SKILL CASTING (gated by Global Skill Cooldown to prevent Phase 2 non-stop spam!)
            float skillRollChance = IsBossOrElite() ? 0.30f : (difficulty == ControlType.AI_Hard ? 0.24f : 0.16f);
            if (_globalSkillCooldownTimer <= 0f && _self.currentMana >= 35f && Random.value < skillRollChance)
            {
                int firstSlot = Random.value > 0.5f ? 1 : 2;
                int[] slotsToTry = { firstSlot, firstSlot == 1 ? 2 : 1 };

                for (int s = 0; s < slotsToTry.Length; s++)
                {
                    int slot = slotsToTry[s];
                    SkillId chosenSkill = slot == 1 ? _self.skill1 : _self.skill2;
                    if (s == 1 && _self.skill1 == _self.skill2) break;

                    if (chosenSkill != SkillId.ShadowCounter)
                    {
                        bool goodRange = true;
                        if (chosenSkill == SkillId.CycloneSpin && dist > 3.6f) goodRange = false;
                        if (chosenSkill == SkillId.ExecutionLaser && Mathf.Abs(diffY) > maxVertAttackDiff) goodRange = false;
                        if (chosenSkill == SkillId.TempestWindCombo && (dist > 5.8f || Mathf.Abs(diffY) > maxVertAttackDiff + 0.6f)) goodRange = false;
                        if (chosenSkill == SkillId.BloodmoonSwords && dist > 12.5f) goodRange = false;
                        if (chosenSkill == SkillId.ForgeQuake && (dist > 3.8f || Mathf.Abs(diffY) > maxVertAttackDiff)) goodRange = false;
                        if (chosenSkill == SkillId.CyberVanguard && dist > 9.5f) goodRange = false;
                        if (chosenSkill == SkillId.WormholeShift && dist > 15.0f) goodRange = false;
                        if (chosenSkill == SkillId.ImperialSwordArray && dist > 18.0f) goodRange = false;
                        if (chosenSkill == SkillId.SovereignJudgmentBeam && (dist > 14.5f || Mathf.Abs(diffY) > maxVertAttackDiff + 0.8f)) goodRange = false;
                        if (chosenSkill == SkillId.VoidEclipseDomain && dist > 15.0f) goodRange = false;
                        if (chosenSkill == SkillId.ChaosRiftCataclysm && dist > 13.5f) goodRange = false;

                        if (goodRange)
                        {
                            _self.SetFacing(dirToTarget);
                            if (_self.TryCastSkill(slot))
                            {
                                _globalSkillCooldownTimer = GetGlobalSkillCooldownDuration();
                                _desiredMoveX = 0f;
                                _moveCommitTimer = 0f;
                                return;
                            }
                        }
                    }
                }
            }

            // 3. MELEE / PRIMARY ATTACK IN EFFECTIVE RANGE
            if (dist <= preferredRange + 0.65f && Mathf.Abs(diffY) < maxVertAttackDiff)
            {
                _self.SetFacing(dirToTarget);

                // NEVER walk backwards on low stamina (eliminates the back-and-forth spin jitter loop!)
                if (_self.WeaponData != null && !_self.HasStamina(_self.WeaponData.normalStaminaCost))
                {
                    _desiredMoveX = 0f;
                    _moveCommitTimer = 0.16f;
                    return;
                }

                float heavyChance = 0.25f;
                if (_self.bossMechanic != null && _self.bossMechanic.bloodmoonDomainActive) heavyChance = 0.38f;
                else if (_self.bossMechanic != null && _self.bossMechanic.isCyberTitanMorphed) heavyChance = 0.48f;
                else if (_self.bossMechanic != null && _self.bossMechanic.mechanicId == Story.BossMechanicId.Elite5_AstralAnomaly)
                {
                    float hpR = (float)_self.currentHealth / Mathf.Max(1, _self.maxHealth);
                    heavyChance = hpR <= 0.60f ? 0.42f : 0.30f;
                }
                else if (_self.bossMechanic != null && _self.bossMechanic.mechanicId == Story.BossMechanicId.FinalBoss_TwoPhaseSovereign)
                {
                    heavyChance = _self.bossMechanic.currentBossPhase >= 2 ? 0.42f : 0.36f;
                }

                _desiredMoveX = 0f;
                if (_self.WeaponData != null && _self.HasStamina(_self.WeaponData.heavyStaminaCost) && _self.HeavyCooldownProgress >= 1f && Random.value < heavyChance)
                {
                    _self.PerformHeavyAttack();
                }
                else if (_self.WeaponData == null || _self.HasStamina(_self.WeaponData.normalStaminaCost))
                {
                    _self.PerformNormalAttack();
                }
                return;
            }

            if (isFlying)
            {
                _desiredMoveX = 0f;
                return;
            }

            // 4. ARENA TACTICAL NAVIGATION (PvP hazards & Mana Shrine)
            if (difficulty != ControlType.AI_Easy && Arena.ArenaBuilder.Instance != null)
            {
                ArenaType mapType = Arena.ArenaBuilder.Instance.currentArenaType;
                float hpRatio = (float)_self.currentHealth / Mathf.Max(1, _self.maxHealth);
                float absX = Mathf.Abs(transform.position.x);

                if (mapType == ArenaType.AncientTemple && hpRatio < 0.28f && absX <= 5.0f)
                {
                    float escapeDir = transform.position.x >= 0f ? 1f : -1f;
                    if (_self.DashCooldownProgress >= 1f && Random.value < 0.6f)
                    {
                        _self.TryDash(new Vector2(escapeDir, 0.25f).normalized);
                        return;
                    }
                    _desiredMoveX = escapeDir;
                    _moveCommitTimer = 0.30f;
                    return;
                }

                if (mapType == ArenaType.MysticWaterfall && !IsBossOrElite() && hpRatio < 0.55f && dist > 3.5f && absX > 4.2f)
                {
                    _desiredMoveX = -Mathf.Sign(transform.position.x);
                    _moveCommitTimer = 0.30f;
                    return;
                }

                if (mapType == ArenaType.VolcanicCanyon && !IsBossOrElite() && absX > 12.2f && dist < 4.5f && diffY >= -1.0f)
                {
                    _desiredMoveX = Mathf.Sign(transform.position.x) * (absX < 13.6f ? 1f : -1f);
                    _queuedJump = true;
                    _moveCommitTimer = 0.25f;
                    return;
                }
            }

            bool arenaHasManaShrine = Arena.ArenaBuilder.Instance != null && !FighterCustomization.IsStoryOnlyArena(Arena.ArenaBuilder.Instance.currentArenaType);
            if (arenaHasManaShrine && _self.currentMana < 30f && dist > 4.2f && difficulty != ControlType.AI_Easy)
            {
                float dirToShrine = -transform.position.x;
                _desiredMoveX = Mathf.Abs(dirToShrine) > 0.6f ? Mathf.Sign(dirToShrine) : 0f;
                if (transform.position.y < 1.8f && Random.value < 0.45f)
                {
                    _queuedJump = true;
                }
                _moveCommitTimer = 0.28f;
                return;
            }

            // 5. AGGRESSIVE GAP-CLOSING & COMMITTED LOCOMOTION (Fixes weak Phase 1 & 50m arena chase)
            if (dist > preferredRange + 0.45f)
            {
                // Commit forward chase smoothly
                if (_moveCommitTimer <= 0f || _desiredMoveX == 0f)
                {
                    _desiredMoveX = dirToTarget;
                    _moveCommitTimer = IsBossOrElite() ? 0.26f : 0.20f;
                }

                // High-priority proactive gap-close Dash on medium/wide distance (especially 50m Boss arenas!)
                float gapDashDist = preferredRange + 2.4f;
                float gapDashChance = IsBossOrElite() ? 0.78f : (difficulty == ControlType.AI_Hard ? 0.62f : 0.42f);
                if (dist > gapDashDist && _self.DashCooldownProgress >= 1f && _self.HasStamina(20f) && Random.value < gapDashChance)
                {
                    Vector2 dashVec = new Vector2(dirToTarget, diffY > 1.25f ? 0.42f : 0f).normalized;
                    _self.TryDash(dashVec);
                    return;
                }
            }
            else if (dist < preferredRange - 1.1f && (_self.weaponType == WeaponType.Ranged || _self.weaponType == WeaponType.WindTome))
            {
                // Smooth committed kiting for ranged fighters only
                if (_moveCommitTimer <= 0f)
                {
                    _desiredMoveX = -dirToTarget;
                    _moveCommitTimer = 0.35f;
                }
                if (_self.DashCooldownProgress >= 1f && _self.HasStamina(18f) && Random.value < 0.45f)
                {
                    _self.TryDash(new Vector2(-dirToTarget, 0.45f).normalized);
                    return;
                }
            }
            else if (absDiffX < FACING_DEADZONE && Mathf.Abs(diffY) >= maxVertAttackDiff)
            {
                // Directly under/above target: hold or step cleanly to line up jump instead of flipping left/right
                if (_moveCommitTimer <= 0f)
                {
                    _desiredMoveX = 0f;
                }
            }
            else if (_moveCommitTimer <= 0f)
            {
                // Inside ideal melee pocket: stop jittering and face opponent
                _desiredMoveX = 0f;
            }

            // 6. VERTICAL PURSUIT (Jump onto platforms / reliably drop through one-way platforms without getting stuck)
            if (diffY > 1.35f && (absDiffX < 8.5f || IsBossOrElite()) && Random.value < (IsBossOrElite() ? 0.58f : 0.40f))
            {
                _queuedJump = true;
            }
            else if (diffY < -1.25f && transform.position.y > -2.5f && Random.value < (IsBossOrElite() ? 0.88f : 0.62f))
            {
                _desiredMoveY = -1f;
                if (absDiffX > 0.6f)
                {
                    _desiredMoveX = dirToTarget;
                    _moveCommitTimer = 0.18f;
                }
            }
        }
    }
}
