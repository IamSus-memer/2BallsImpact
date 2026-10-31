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
            if (_self.controlType == ControlType.Human || _self.controlType == ControlType.NetworkRemote || _self.IsDead) return;
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            if (_target == null)
            {
                _target = _self.opponent;
                if (_target == null) return;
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
            if (_self.weaponType == WeaponType.Spear) preferredRange = 3.2f;
            else if (_self.weaponType == WeaponType.Ranged) preferredRange = 6.5f;
            else if (_self.weaponType == WeaponType.Unarmed) preferredRange = 1.1f;
            else if (_self.weaponType == WeaponType.Katana) preferredRange = 2.0f;

            // 1. REACTIVE DEFENSE (DODGE OR PARRY)
            if (_target.state == FighterState.Attack || _target.state == FighterState.HeavyAttack || _target.state == FighterState.SkillCast)
            {
                float parryChance = difficulty == ControlType.AI_Hard ? 0.75f : (difficulty == ControlType.AI_Medium ? 0.45f : 0.15f);
                float dodgeChance = difficulty == ControlType.AI_Hard ? 0.85f : 0.5f;

                if (dist < 3.5f && Random.value < parryChance)
                {
                    // Block / Parry
                    _self.SetBlocking(true);
                    return;
                }
                else if (Random.value < dodgeChance && _self.DashCooldownProgress >= 1f)
                {
                    // Omnidirectional Dash to evade!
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
            if (_self.currentMana >= 40f && Random.value < 0.4f)
            {
                // Try Skill 1 or Skill 2
                int slot = Random.value > 0.5f ? 1 : 2;
                if (_self.TryCastSkill(slot))
                    return;
            }

            // 3. ATTACK EXECUTION IF IN RANGE
            if (dist <= preferredRange + 0.4f)
            {
                if (Random.value < 0.25f)
                {
                    _self.PerformHeavyAttack();
                }
                else
                {
                    _self.PerformNormalAttack();
                }
                return;
            }

            // 4. SPACING & REPOSITIONING
            float moveX = 0f;
            bool jump = false;

            if (dist > preferredRange + 0.5f)
            {
                // Move towards target
                moveX = dirToTarget;

                // If far and dash available, dash in!
                if (dist > 4f && _self.DashCooldownProgress >= 1f && Random.value < 0.4f)
                {
                    _self.TryDash(new Vector2(dirToTarget, 0));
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

            // Jump if target is above or obstacle
            if (diffY > 1.5f && Random.value < 0.3f)
            {
                jump = true;
            }

            _self.ExecuteMovement(moveX, 0, jump);
        }
    }
}
