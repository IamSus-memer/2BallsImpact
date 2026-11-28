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

        private FighterController _self;
        private FighterController _target;
        private float _decisionTimer = 0f;
        private float _decisionInterval = 0.15f;

        private void Awake()
        {
            _self = GetComponent<FighterController>();
        }

        private void Start()
        {
            _target = _self.opponent;
            ConfigureDifficulty();
        }

        public void ConfigureDifficulty()
        {
            switch (difficulty)
            {
                case ControlType.AI_Easy:
                    _decisionInterval = 0.28f;
                    break;
                case ControlType.AI_Medium:
                    _decisionInterval = 0.16f;
                    break;
                case ControlType.AI_Hard:
                    _decisionInterval = 0.08f;
                    break;
            }
        }

        private void Update()
        {
            if (_self.controlType == ControlType.NetworkRemote || _self.IsDead) return;
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            bool isTraining = UI.FightHUD.Instance != null && UI.FightHUD.Instance.isTrainingMode;
            if (!isTraining && _self.controlType == ControlType.Human) return;

            if (_target == null)
            {
                _target = _self.opponent;
                if (_target == null) return;
            }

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

            _decisionTimer += Time.deltaTime;
            if (_decisionTimer >= _decisionInterval)
            {
                _decisionTimer = 0f;
                MakeDecision();
            }
        }

        private void MakeDecision()
        {
            if (_self.state == FighterState.HitStun || _self.state == FighterState.KnockedDown || _self.IsDashing)
                return;

            float dist = Vector2.Distance(transform.position, _target.transform.position);
            float diffX = _target.transform.position.x - transform.position.x;
            float diffY = _target.transform.position.y - transform.position.y;
            int dirToTarget = diffX > 0 ? 1 : -1;

            float preferredRange = 1.5f;
            if (_self.weaponType == WeaponType.Spear) preferredRange = 4.2f;
            else if (_self.weaponType == WeaponType.Ranged) preferredRange = 7.0f;
            else if (_self.weaponType == WeaponType.Unarmed) preferredRange = 1.3f;
            else if (_self.weaponType == WeaponType.Katana) preferredRange = 2.8f;

            // 1. REACTIVE DEFENSE (SHADOW COUNTER, DODGE OR PARRY)
            if (_target.state == FighterState.Attack || _target.state == FighterState.HeavyAttack || _target.state == FighterState.SkillCast)
            {
                float counterChance = difficulty == ControlType.AI_Hard ? 0.65f : (difficulty == ControlType.AI_Medium ? 0.35f : 0.12f);
                if (dist < 4.2f && Random.value < counterChance)
                {
                    if (_self.skill1 == SkillId.ShadowCounter && _self.TryCastSkill(1))
                        return;
                    if (_self.skill2 == SkillId.ShadowCounter && _self.TryCastSkill(2))
                        return;
                }

                if (_target.state == FighterState.SkillCast && Mathf.Abs(diffY) < 1.6f)
                {
                    if (_self.DashCooldownProgress >= 1f && _self.HasStamina(18f) && Random.value < 0.75f)
                    {
                        _self.TryDash(new Vector2(-dirToTarget * 0.35f, 0.92f).normalized);
                        return;
                    }
                    _self.ExecuteMovement(-dirToTarget, 1f, true);
                    return;
                }

                float parryChance = difficulty == ControlType.AI_Hard ? 0.75f : (difficulty == ControlType.AI_Medium ? 0.45f : 0.15f);
                float dodgeChance = difficulty == ControlType.AI_Hard ? 0.85f : 0.5f;

                if (dist < 3.5f && _self.ParryCooldownProgress >= 1f && _self.HasStamina(12f) && Random.value < parryChance)
                {
                    _self.SetBlocking(true);
                    return;
                }
                else if (Random.value < dodgeChance && _self.DashCooldownProgress >= 1f && _self.HasStamina(18f))
                {
                    Vector2 evadeDir = new Vector2(-dirToTarget, Random.value > 0.5f ? 0.8f : -0.2f).normalized;
                    _self.TryDash(evadeDir);
                    return;
                }
            }
            else
            {
                _self.SetBlocking(false);
            }

            // 2. OFFENSIVE SKILL CASTING
            if (_self.currentMana >= 35f && Random.value < 0.42f)
            {
                int slot = Random.value > 0.5f ? 1 : 2;
                SkillId chosenSkill = slot == 1 ? _self.skill1 : _self.skill2;

                if (chosenSkill != SkillId.ShadowCounter)
                {
                    bool goodRange = true;
                    if (chosenSkill == SkillId.CycloneSpin && dist > 3.4f) goodRange = false;
                    if (chosenSkill == SkillId.ExecutionLaser && Mathf.Abs(diffY) > 1.4f) goodRange = false;

                    if (goodRange && _self.TryCastSkill(slot))
                        return;
                }
            }

            if (dist <= preferredRange + 0.4f && Mathf.Abs(diffY) < 1.6f)
            {
                if (_self.WeaponData != null && !_self.HasStamina(_self.WeaponData.normalStaminaCost))
                {
                    _self.ExecuteMovement(-dirToTarget, 0f, false);
                    return;
                }

                if (_self.WeaponData != null && _self.HasStamina(_self.WeaponData.heavyStaminaCost) && _self.HeavyCooldownProgress >= 1f && Random.value < 0.25f)
                {
                    _self.PerformHeavyAttack();
                }
                else if (_self.WeaponData == null || _self.HasStamina(_self.WeaponData.normalStaminaCost))
                {
                    _self.PerformNormalAttack();
                }
                return;
            }

            float moveX = 0f;
            float moveY = 0f;
            bool jump = false;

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
                    _self.ExecuteMovement(escapeDir, 0f, false);
                    return;
                }

                if (mapType == ArenaType.MysticWaterfall && hpRatio < 0.55f && dist > 3.5f && absX > 4.2f)
                {
                    float toWaterfall = -Mathf.Sign(transform.position.x);
                    _self.ExecuteMovement(toWaterfall, 0f, false);
                    return;
                }

                if (mapType == ArenaType.VolcanicCanyon && absX > 10.6f && dist < 4.5f)
                {
                    float toGeyser = Mathf.Sign(transform.position.x) * (absX < 11.8f ? 1f : -1f);
                    _self.ExecuteMovement(toGeyser, 0f, true);
                    return;
                }
            }

            if (_self.currentMana < 30f && dist > 4.2f && difficulty != ControlType.AI_Easy)
            {
                float dirToShrine = -transform.position.x;
                moveX = Mathf.Abs(dirToShrine) > 0.6f ? Mathf.Sign(dirToShrine) : 0f;
                if (transform.position.y < 1.8f && Random.value < 0.45f)
                {
                    jump = true;
                }
                _self.ExecuteMovement(moveX, moveY, jump);
                return;
            }

            if (dist > preferredRange + 0.5f)
            {
                // Move towards target
                moveX = dirToTarget;

                // If far and dash available, dash in!
                if (dist > 4f && _self.DashCooldownProgress >= 1f && Random.value < 0.4f)
                {
                    _self.TryDash(new Vector2(dirToTarget, diffY > 1.2f ? 0.45f : 0f).normalized);
                    return;
                }
            }
            else if (dist < preferredRange - 0.3f && _self.weaponType == WeaponType.Ranged)
            {
                // Retreat to maintain range
                moveX = -dirToTarget;
                if (_self.DashCooldownProgress >= 1f)
                {
                    _self.TryDash(new Vector2(-dirToTarget, 0.5f));
                    return;
                }
            }

            // Jump if target is above or obstacle, or drop down if target is below on a one-way platform
            if (diffY > 1.4f && Random.value < 0.38f)
            {
                jump = true;
            }
            else if (diffY < -1.5f && transform.position.y > -2.2f && Random.value < 0.45f)
            {
                moveY = -1f;
            }

            _self.ExecuteMovement(moveX, moveY, jump);
        }
    }
}
