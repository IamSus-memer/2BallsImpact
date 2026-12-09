using System.Collections;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Skills;
using ShadowFight2D.Combat;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;
using ShadowFight2D.Story;

namespace ShadowFight2D.Fighters
{
    /// <summary>
    /// Partial FighterController extension hosting Story Mode Active Healing,
    /// BossMechanicController event dispatch, and Elite 1..5 / Final Boss combat & skin implementations.
    /// </summary>
    public partial class FighterController
    {
        [Header("Story Mode / Boss Hooks")]
        public BossMechanicController bossMechanic;
        public int maxHpCapOverride = -1;

        // Elite 3: ForgeHammer 3-stack thermal forge + Molten Burn DoT + ForgeLavaZone slow + Visual Furnace glow
        private int _forgeHeatStacks = 0;
        private float _forgeHeatDecayTimer = 0f;
        private float _moltenBurnTimer = 0f;
        private float _moltenBurnTickAcc = 0f;
        private int _moltenBurnDps = 0;
        private FighterController _moltenBurnSource = null;
        private float _forgeLavaSlowTimer = 0f;
        private SpriteRenderer[] _forgeCrackRenderers;
        private float _forgeEmberTimer = 0f;

        // Elite 4: BossCyberCommander dynamic visor/reactor/hex-shield + Cyber slow
        private SpriteRenderer _cyberCoreRenderer;
        private Transform _cyberVisorScanline;
        private GameObject _cyberHexShieldVisual;
        private float _cyberPincerSlowTimer = 0f;

        // Elite 5: Astral Guardian debuffs & Skill Seal
        public float suffocationTimer = 0f;
        public float superGravityJumpLockTimer = 0f;
        public float superGravitySlowTimer = 0f;
        public int sealedSkillSlot = 0;
        public float sealedSkillTimer = 0f;
        public float singularityDebuffTimer = 0f;

        // Final Boss Phase 2 visual helpers (afterimage trail + Backlash chest-core flash)
        private SpriteRenderer _voidSovereignGemRenderer;
        private float _voidAfterimageTimer = 0f;

        public void ApplyZeroGSuffocation(float duration)
        {
            suffocationTimer = Mathf.Max(suffocationTimer, duration);
        }

        public void ApplySuperGravityDebuff(float duration)
        {
            superGravityJumpLockTimer = Mathf.Max(superGravityJumpLockTimer, duration);
            superGravitySlowTimer = Mathf.Max(superGravitySlowTimer, duration);
        }

        public void ApplyEventHorizonSeal(float lockDuration, float sealDuration)
        {
            ApplyHitStun(lockDuration, Vector2.zero);
            sealedSkillSlot = Random.value < 0.5f ? 1 : 2;
            sealedSkillTimer = sealDuration;
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.9f, $"PHONG ẤN CHIÊU {sealedSkillSlot} ({sealDuration:F0}s)!", new Color(0.96f, 0.72f, 0.25f));
            }
        }

        public void ApplySingularityDebuff(float duration)
        {
            bool showText = singularityDebuffTimer <= 0.1f;
            singularityDebuffTimer = Mathf.Max(singularityDebuffTimer, duration);
            sealedSkillSlot = 3; // Seal both Skill 1 & Skill 2
            sealedSkillTimer = Mathf.Max(sealedSkillTimer, duration);
            if (showText && ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.95f, "ĐIỂM KỲ DỊ • KHÓA 2 CHIÊU & GIẢM 30%!", new Color(0.75f, 0.42f, 1.00f));
            }
        }

        public float GetEffectiveSkillCooldown(SkillData skill)
        {
            if (skill == null) return 1f;
            float cd = skill.cooldown;
            if (isRaidBoss && bossMechanic != null && bossMechanic.isActive && bossMechanic.isRaidMode)
            {
                cd *= Mathf.Clamp(bossMechanic.raidCooldownMultiplier, 0.5f, 1.0f);
            }
            return cd;
        }

        public void ForceDieBypassIntercept()
        {
            currentHealth = 0;
            Die();
        }

        public void ApplyCyberPincerSlow(float duration)
        {
            _cyberPincerSlowTimer = Mathf.Max(_cyberPincerSlowTimer, duration);
        }

        public bool TryCastMimickedSkill(SkillId skillId, float damageScale)
        {
            if (_isDashing || state == FighterState.SkillCast || IsDead) return false;
            SkillData src = SkillData.GetDefault(skillId);
            if (src == null) return false;

            SkillData copy = new SkillData
            {
                id = src.id,
                skillName = src.skillName,
                vietnameseTitle = src.vietnameseTitle,
                description = src.description,
                manaCost = 0,
                cooldown = src.cooldown,
                damage = Mathf.Max(1, Mathf.RoundToInt(src.damage * damageScale)),
                castTime = src.castTime
            };

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.9f, $"MÔ PHỎNG: {copy.vietnameseTitle}!", new Color(0.00f, 0.90f, 1.00f));
            }
            StartCoroutine(ExecuteSkillRoutine(copy));
            return true;
        }

        public void ApplyMoltenBurn(int dps, float duration, FighterController source)
        {
            if (IsDead || dps <= 0 || duration <= 0f) return;
            _moltenBurnDps = Mathf.Max(_moltenBurnDps, dps);
            _moltenBurnTimer = Mathf.Max(_moltenBurnTimer, duration);
            _moltenBurnSource = source;
        }

        public void ApplyForgeLavaSlow(float duration)
        {
            _forgeLavaSlowTimer = Mathf.Max(_forgeLavaSlowTimer, duration);
        }

        private void AddForgeHeatStack(int amount = 1)
        {
            int maxStacks = (WeaponData != null && WeaponData.maxHeatStacks > 0) ? WeaponData.maxHeatStacks : 3;
            float decayDur = (WeaponData != null && WeaponData.heatDecayDuration > 0f) ? WeaponData.heatDecayDuration : 4.0f;
            if (bossMechanic != null && bossMechanic.isActive && bossMechanic.mechanicId == BossMechanicId.Elite3_TemperedArmor)
            {
                decayDur = 4.5f;
            }
            _forgeHeatStacks = Mathf.Clamp(_forgeHeatStacks + amount, 0, maxStacks);
            _forgeHeatDecayTimer = decayDur;
            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetForgeHeatVisual(_forgeHeatStacks);
            }
        }

        public int EffectiveMaxHealth => (maxHpCapOverride > 0) ? Mathf.Min(maxHealth, maxHpCapOverride) : maxHealth;

        /// <summary>
        /// Safely heals this fighter up to EffectiveMaxHealth (used by Active Healing rewards
        /// in Elite/Boss stages — never passive regen).
        /// </summary>
        public void HealHealth(int amount, bool showVfx = true, string customLabel = null)
        {
            if (amount <= 0 || IsDead) return;
            if (suffocationTimer > 0f)
            {
                amount = Mathf.Max(1, Mathf.RoundToInt(amount * 0.40f));
            }

            int cap = EffectiveMaxHealth;
            int before = currentHealth;
            currentHealth = Mathf.Min(cap, currentHealth + amount);
            int gained = currentHealth - before;

            if (showVfx && ShadowVFXManager.Instance != null)
            {
                Color healCol = new Color(0.24f, 0.98f, 0.56f);
                ShadowVFXManager.Instance.SpawnHealBurst(transform.position, healCol, 1.35f);
                string label = !string.IsNullOrEmpty(customLabel) ? customLabel : $"+{(gained > 0 ? gained : amount)} HP";
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.65f, label, healCol);
                ProceduralAudio.Play(SoundType.HealChime, 0.72f, 1.0f);
            }
        }

        public Color GetBaseBodyColor()
        {
            switch (skinType)
            {
                case SkinType.BossBrother:        return new Color(0.88f, 0.96f, 0.98f);
                case SkinType.BossBloodLeader:    return new Color(0.05f, 0.015f, 0.024f);
                case SkinType.BossForgeMaster:    return new Color(0.11f, 0.10f, 0.09f);
                case SkinType.BossCyberCommander: return new Color(0.12f, 0.16f, 0.22f);
                case SkinType.BossAstralGuardian: return new Color(0.02f, 0.025f, 0.055f);
                case SkinType.BossEmperor:        return new Color(0.08f, 0.07f, 0.12f);
                case SkinType.BossVoidSovereign:  return new Color(0.02f, 0.01f, 0.05f);
                default:                          return new Color(0.08f, 0.08f, 0.10f);
            }
        }

        private static bool HasBuiltInStoryWindup(SkillId id)
        {
            switch (id)
            {
                case SkillId.TempestWindCombo:
                case SkillId.BloodmoonSwords:
                case SkillId.ForgeQuake:
                case SkillId.CyberVanguard:
                case SkillId.ImperialSwordArray:
                case SkillId.SovereignJudgmentBeam:
                case SkillId.VoidEclipseDomain:
                case SkillId.ChaosRiftCataclysm:
                    return true;
                default:
                    return false;
            }
        }

        private static float GetSkillDamageScale(SkillData skill)
        {
            if (skill == null) return 1f;
            SkillData def = SkillData.GetDefault(skill.id);
            if (def == null || def.damage <= 0) return 1f;
            return Mathf.Clamp((float)skill.damage / def.damage, 0.25f, 2.0f);
        }

        public void SetBossFlightPhysics(bool flying, Vector2 velocity)
        {
            isStoryGravityLocked = flying;
            if (_rb == null) return;
            if (flying)
            {
                _rb.gravityScale = 0f;
                if (state != FighterState.HitStun && state != FighterState.Attack && state != FighterState.HeavyAttack && state != FighterState.SkillCast)
                {
                    _rb.linearVelocity = velocity;
                    state = FighterState.Jump;
                }
            }
            else
            {
                _rb.gravityScale = 3.6f;
                if (velocity.sqrMagnitude > 0.01f)
                {
                    _rb.linearVelocity = velocity;
                }
            }
        }

        public void ApplyStoryLandingRecovery(float duration)
        {
            if (IsDead || duration <= 0f) return;
            StartCoroutine(StoryLandingRecoveryRoutine(duration));
        }

        private IEnumerator StoryLandingRecoveryRoutine(float duration)
        {
            state = FighterState.HitStun;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                if (_rb != null)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.85f, _rb.linearVelocity.y);
                }
                yield return null;
            }
            if (state == FighterState.HitStun && !IsDead)
            {
                state = FighterState.Idle;
            }
        }

        private void UpdateStoryFighterSystems()
        {
            float dt = Time.deltaTime;
            if (maxHpCapOverride > 0 && currentHealth > maxHpCapOverride)
            {
                currentHealth = maxHpCapOverride;
            }
            if (skinType == SkinType.BossBrother && _bodyRenderer != null && state != FighterState.HitStun && state != FighterState.Dead)
            {
                _bodyRenderer.color = new Color(0.88f, 0.96f, 0.98f);
            }

            // ForgeHammer thermal stack decay
            if (_forgeHeatStacks > 0)
            {
                _forgeHeatDecayTimer -= dt;
                if (_forgeHeatDecayTimer <= 0f)
                {
                    _forgeHeatStacks = 0;
                    if (_weaponRenderer != null) _weaponRenderer.SetForgeHeatVisual(0);
                }
            }

            // Molten Burn DoT ticking every 0.5s
            if (_moltenBurnTimer > 0f && !IsDead)
            {
                _moltenBurnTimer -= dt;
                _moltenBurnTickAcc += dt;
                if (_moltenBurnTickAcc >= 0.5f)
                {
                    _moltenBurnTickAcc -= 0.5f;
                    int tickDmg = Mathf.Max(1, Mathf.RoundToInt(_moltenBurnDps * 0.5f));
                    bool inTraining = UI.FightHUD.Instance != null && UI.FightHUD.Instance.isTrainingMode;
                    currentHealth = inTraining
                        ? Mathf.Max(1, currentHealth - tickDmg)
                        : Mathf.Max(0, currentHealth - tickDmg);
                    if (_moltenBurnSource != null) _moltenBurnSource.matchTotalDamageDealt += tickDmg;
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnDamageNumber(transform.position + Vector3.up * 0.35f, tickDmg, false);
                        ShadowVFXManager.Instance.SpawnHitSparks(transform.position, new Color(1f, 0.42f, 0.12f), 4);
                    }
                    if (!inTraining && currentHealth <= 0 && !OnStoryInterceptDeath())
                    {
                        Die();
                    }
                }
                if (_moltenBurnTimer <= 0f)
                {
                    _moltenBurnDps = 0;
                    _moltenBurnTickAcc = 0f;
                }
            }

            // ForgeLavaZone 15% slow, CyberVanguard pincer 20% slow & Super-G 50% slow (isolated from Arena speedMultiplier)
            float slowMult = 1f;
            if (_forgeLavaSlowTimer > 0f)
            {
                _forgeLavaSlowTimer -= dt;
                slowMult = Mathf.Min(slowMult, 0.85f);
            }
            if (_cyberPincerSlowTimer > 0f)
            {
                _cyberPincerSlowTimer -= dt;
                slowMult = Mathf.Min(slowMult, 0.80f);
            }
            if (suffocationTimer > 0f)
            {
                suffocationTimer = Mathf.Max(0f, suffocationTimer - dt);
            }
            if (superGravityJumpLockTimer > 0f)
            {
                superGravityJumpLockTimer = Mathf.Max(0f, superGravityJumpLockTimer - dt);
            }
            if (superGravitySlowTimer > 0f)
            {
                superGravitySlowTimer = Mathf.Max(0f, superGravitySlowTimer - dt);
                slowMult = Mathf.Min(slowMult, 0.50f);
            }
            if (singularityDebuffTimer > 0f)
            {
                singularityDebuffTimer = Mathf.Max(0f, singularityDebuffTimer - dt);
                slowMult = Mathf.Min(slowMult, 0.70f);
            }
            storySlowMultiplier = slowMult;
            if (sealedSkillTimer > 0f)
            {
                sealedSkillTimer = Mathf.Max(0f, sealedSkillTimer - dt);
                if (sealedSkillTimer <= 0f) sealedSkillSlot = 0;
            }

            // Final Boss Phase 2: continuous dark-violet afterimages + white Backlash chest core flash
            if (skinType == SkinType.BossVoidSovereign && !IsDead)
            {
                if (_voidSovereignGemRenderer != null)
                {
                    bool backlash = bossMechanic != null && bossMechanic.isVoidBacklashVulnerable;
                    if (backlash)
                    {
                        float flash = 0.55f + 0.45f * Mathf.Sin(Time.time * 28f);
                        _voidSovereignGemRenderer.color = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.45f), flash);
                    }
                    else
                    {
                        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
                        _voidSovereignGemRenderer.color = Color.Lerp(new Color(0.68f, 0.12f, 0.96f), new Color(0.98f, 0.16f, 0.48f), pulse);
                    }
                }
                if (_rb != null && _rb.linearVelocity.sqrMagnitude > 4f && ShadowVFXManager.Instance != null)
                {
                    _voidAfterimageTimer += dt;
                    if (_voidAfterimageTimer >= 0.09f)
                    {
                        _voidAfterimageTimer = 0f;
                        ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, transform.localScale * 0.92f, new Color(0.65f, 0.10f, 0.55f), 0.18f);
                    }
                }
            }

            // Elite 4 dynamic CyberCoreReactor state color + CyberVisor scanline + Hex Shield visual
            if (skinType == SkinType.BossCyberCommander && !IsDead)
            {
                if (_cyberVisorScanline != null)
                {
                    float scanX = Mathf.Sin(Time.time * 5.2f) * 0.24f;
                    _cyberVisorScanline.localPosition = new Vector3(scanX, 0f, 0f);
                }
                if (_cyberCoreRenderer != null)
                {
                    if (bossMechanic != null && bossMechanic.isCyberTitanMorphed)
                        _cyberCoreRenderer.color = new Color(0.48f, 0.42f, 1.00f); // Overload Purple
                    else if (bossMechanic != null && bossMechanic.isCyberScanningVisual)
                        _cyberCoreRenderer.color = new Color(1.00f, 0.82f, 0.40f); // Scan Gold
                    else
                        _cyberCoreRenderer.color = new Color(0.00f, 0.90f, 1.00f); // Ice Neon Cyan
                }
                if (_cyberHexShieldVisual != null)
                {
                    bool showShield = bossMechanic != null && bossMechanic.isCyberTitanMorphed && bossMechanic.virtualShieldHp > 0;
                    _cyberHexShieldVisual.SetActive(showShield);
                    if (showShield) _cyberHexShieldVisual.transform.Rotate(0f, 0f, 70f * dt);
                }
            }

            // Elite 3 visual-only "Lò Nung Nóng Dần" (< 50% HP) — strictly NO stat changes!
            if (skinType == SkinType.BossForgeMaster && !IsDead)
            {
                bool heatedUp = currentHealth < maxHealth * 0.50f;
                bool overheated = bossMechanic != null && bossMechanic.isOverheated;
                if (_forgeCrackRenderers != null)
                {
                    float pulseSpeed = heatedUp ? 7.5f : 3.2f;
                    float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * pulseSpeed);

                    Color crackCol = overheated
                        ? new Color(0.35f, 0.28f, 0.24f, 0.75f)
                        : (heatedUp
                            ? Color.Lerp(new Color(1f, 0.37f, 0.10f), new Color(1f, 0.78f, 0.18f), pulse)
                            : Color.Lerp(new Color(0.55f, 0.12f, 0.12f), new Color(0.88f, 0.25f, 0.10f), pulse));

                    for (int i = 0; i < _forgeCrackRenderers.Length; i++)
                    {
                        if (_forgeCrackRenderers[i] != null)
                        {
                            _forgeCrackRenderers[i].color = crackCol;
                        }
                    }
                }

                if (heatedUp && !overheated)
                {
                    _forgeEmberTimer += dt;
                    if (_forgeEmberTimer >= 0.32f)
                    {
                        _forgeEmberTimer = 0f;
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnHitSparks(transform.position + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.2f, 0.6f), 0f), new Color(1f, 0.45f, 0.12f), 2);
                        }
                    }
                }
            }
        }

        private void ResetStoryFighterState()
        {
            maxHpCapOverride = -1;
            _forgeHeatStacks = 0;
            _forgeHeatDecayTimer = 0f;
            _moltenBurnTimer = 0f;
            _moltenBurnTickAcc = 0f;
            _moltenBurnDps = 0;
            _moltenBurnSource = null;
            _forgeLavaSlowTimer = 0f;
            _cyberPincerSlowTimer = 0f;
            suffocationTimer = 0f;
            superGravityJumpLockTimer = 0f;
            superGravitySlowTimer = 0f;
            sealedSkillSlot = 0;
            sealedSkillTimer = 0f;
            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetForgeHeatVisual(0);
                _weaponRenderer.SetCyberBladeForm(0);
            }

            if (skinType == SkinType.BossBrother && _bodyRenderer != null)
            {
                _bodyRenderer.color = new Color(0.88f, 0.96f, 0.98f);
            }
            if (bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.ResetMechanicState();
            }
        }

        private bool OnStoryBeforeTakeDamage(ref int rawDamage, ref Vector2 knockback, FighterController attacker, bool canBeParried)
        {
            if (bossMechanic != null && bossMechanic.isActive)
            {
                return bossMechanic.OnBeforeBossTakeDamage(ref rawDamage, ref knockback, attacker, canBeParried);
            }
            return false;
        }

        private void OnStoryPerfectParrySuccess(FighterController attacker)
        {
            // Active Healing: Perfect Parry against an Elite or Final Boss heals Player +25 HP (1.5s CD)
            if (attacker != null && attacker.bossMechanic != null && attacker.bossMechanic.isActive)
            {
                attacker.bossMechanic.TryHealPlayerOnParry(this);
            }
        }

        private void OnStoryAfterTakeDamage(int finalDamage, FighterController attacker, bool canBeParried)
        {
            // Active Healing: Cumulative 450 damage dealt to Elite/Boss spawns StoryHealOrb (+75 HP) near Boss
            if (bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.OnBossTookDamage(finalDamage, attacker, canBeParried);
            }
        }

        private bool OnStoryInterceptDeath()
        {
            if (bossMechanic != null && bossMechanic.isActive)
            {
                return bossMechanic.OnBossInterceptDeath();
            }
            return false;
        }

        // ============================================================
        // STORY / BOSS EXCLUSIVE SKINS
        // ============================================================

        private void BuildStorySkinDecorators(Color brightTheme, Color darkTheme, Color goldAccent)
        {
            if (_skinDecorRoot == null) return;

            // Ensure base renderers are reset before applying Boss/Elite skin rig
            if (_bodyRenderer != null) _bodyRenderer.enabled = true;
            if (_eyeRenderer != null) _eyeRenderer.enabled = true;

            // Attach Overwhelming V2 Boss/Elite Visual Rig (Kenney 512x512 HDR Magic Halos, Energy Wings, Rim-Outline,
            // Continuous ParticleSystem Aura, and Plug-and-Play High-Res Boss PNG Support)
            BossVisualOverhaulRig v2Rig = BossVisualOverhaulRig.AttachToBoss(
                _skinDecorRoot.transform,
                skinType,
                _bodyRenderer,
                _glowRenderer,
                _eyeRenderer,
                _rb
            );
            _bossOverhaulRig = v2Rig;
            bool hasHdAcc = v2Rig != null && v2Rig.HasHighResAccessory;

            // ALWAYS build full 2D Shadow Sphere thematic layers (ribbons, cloaks, molten cracks,
            // orbiting nodes/stars/shards, Titan Hex Shield, Void Backlash Core)!
            // When an HD transparent PNG headgear/crown/mask accessory is mounted on the sphere,
            // skip only redundant crude procedural hat/mask shapes while keeping all dynamic sphere craft.
            switch (skinType)
            {
                case SkinType.BossBrother:
                    BuildBossBrotherSkin(hasHdAcc);
                    break;
                case SkinType.BossBloodLeader:
                    BuildBossBloodLeaderSkin(hasHdAcc);
                    break;
                case SkinType.BossForgeMaster:
                    BuildBossForgeMasterSkin(hasHdAcc);
                    break;
                case SkinType.BossCyberCommander:
                    BuildBossCyberCommanderSkin(hasHdAcc);
                    break;
                case SkinType.BossAstralGuardian:
                    BuildBossAstralGuardianSkin(hasHdAcc);
                    break;
                case SkinType.BossEmperor:
                    BuildBossEmperorSkin(hasHdAcc);
                    break;
                case SkinType.BossVoidSovereign:
                    BuildBossVoidSovereignSkin(hasHdAcc);
                    break;

                default:
                {
                    GameObject bossRing = new GameObject("StoryBossFallbackRing");
                    bossRing.transform.SetParent(_skinDecorRoot.transform, false);
                    bossRing.transform.localScale = Vector3.one * 1.32f;
                    var rsr = bossRing.AddComponent<SpriteRenderer>();
                    rsr.sprite = ProceduralSprites.GetRing(128, 0.14f);
                    rsr.color = new Color(brightTheme.r, brightTheme.g, brightTheme.b, 0.85f);
                    rsr.sortingOrder = 10;

                    GameObject crown = new GameObject("StoryBossCrest");
                    crown.transform.SetParent(_skinDecorRoot.transform, false);
                    crown.transform.localPosition = new Vector3(0f, 0.54f, 0f);
                    crown.transform.localScale = Vector3.one * 0.36f;
                    var csr = crown.AddComponent<SpriteRenderer>();
                    csr.sprite = ProceduralSprites.GetDiamondStar(64);
                    csr.color = goldAccent;
                    csr.sortingOrder = 12;
                    break;
                }
            }
        }

        /// <summary>
        /// Elite 1 — Đại Sư Huynh: Righteous Thái Cổ Môn aesthetic
        /// (Ivory-white Daoist robe, Jade Emerald trim #4EE2EC, pale cyan aura, gold crown & fluttering silk ribbons).
        /// </summary>
        private void AttachHighResBossMechanicOverlays()
        {
            if (_skinDecorRoot == null) return;
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();

            if (skinType == SkinType.BossCyberCommander)
            {
                // Sleek rotating HDR Titan Virtual Shield barrier when Elite 4 activates Cyber Titan Morph
                _cyberHexShieldVisual = new GameObject("CyberTitanArtHexShield");
                _cyberHexShieldVisual.transform.SetParent(_skinDecorRoot.transform, false);
                _cyberHexShieldVisual.transform.localPosition = new Vector3(0f, 0.58f, -0.02f);
                _cyberHexShieldVisual.transform.localScale = Vector3.one * 2.55f;
                var shieldSr = _cyberHexShieldVisual.AddComponent<SpriteRenderer>();
                shieldSr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_05") ?? ProceduralSprites.GetRing(128, 0.10f);
                shieldSr.sharedMaterial = hdrAdd;
                Color sCol = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.05f, 0.92f, 1.00f), 1.35f);
                sCol.a = 0.62f;
                shieldSr.color = sCol;
                shieldSr.sortingOrder = 13;
                _cyberHexShieldVisual.SetActive(false);
            }
            else if (skinType == SkinType.BossVoidSovereign)
            {
                // Glowing chest-core indicator that flashes bright white-gold during 1.4s Backlash (x1.5 vulnerability)
                GameObject coreGem = new GameObject("VoidArtBacklashCore");
                coreGem.transform.SetParent(_skinDecorRoot.transform, false);
                coreGem.transform.localPosition = new Vector3(0f, 0.78f, -0.02f);
                coreGem.transform.localScale = Vector3.one * 0.58f;
                _voidSovereignGemRenderer = coreGem.AddComponent<SpriteRenderer>();
                _voidSovereignGemRenderer.sprite = ArtAssetLoader.LoadKenneyVfxSprite("star_07") ?? ProceduralSprites.GetDiamondStar(64);
                _voidSovereignGemRenderer.sharedMaterial = hdrAdd;
                _voidSovereignGemRenderer.color = new Color(0.85f, 0.18f, 0.82f, 0.85f);
                _voidSovereignGemRenderer.sortingOrder = 13;
            }
        }

        private void BuildBossBrotherSkin(bool hasHdAcc = false)
        {
            Color ivory = new Color(0.95f, 0.98f, 1.00f);
            Color jade = new Color(0.31f, 0.89f, 0.93f);
            Color paleCyan = new Color(0.66f, 0.96f, 1.00f);
            Color softGold = new Color(1.00f, 0.91f, 0.62f);

            // Bright noble ivory-jade body hue
            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = new Color(0.86f, 0.94f, 0.96f);
            }
            if (_glowRenderer != null)
            {
                _glowRenderer.color = new Color(jade.r, jade.g, jade.b, 0.42f);
            }
            if (_eyeRenderer != null)
            {
                _eyeRenderer.color = jade;
            }

            // Soft translucent wind aura ring
            GameObject windRing = new GameObject("BrotherWindAuraRing");
            windRing.transform.SetParent(_skinDecorRoot.transform, false);
            windRing.transform.localScale = Vector3.one * 1.36f;
            var wrsr = windRing.AddComponent<SpriteRenderer>();
            wrsr.sprite = ProceduralSprites.GetRing(128, 0.11f);
            wrsr.color = new Color(jade.r, jade.g, jade.b, 0.72f);
            wrsr.sortingOrder = 10;

            // Thái Cổ Môn Daoist White-Jade Robe Mantle (lower collar)
            GameObject robeMantle = new GameObject("DaoistRobeMantle");
            robeMantle.transform.SetParent(_skinDecorRoot.transform, false);
            robeMantle.transform.localPosition = new Vector3(0f, -0.26f, 0f);
            robeMantle.transform.localScale = new Vector3(1.12f, 0.46f, 1f);
            var rmsr = robeMantle.AddComponent<SpriteRenderer>();
            rmsr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 10);
            rmsr.color = ivory;
            rmsr.sortingOrder = 11;

            GameObject jadeTrim = new GameObject("DaoistRobeJadeTrim");
            jadeTrim.transform.SetParent(robeMantle.transform, false);
            jadeTrim.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            jadeTrim.transform.localScale = new Vector3(0.96f, 0.24f, 1f);
            var jtsr = jadeTrim.AddComponent<SpriteRenderer>();
            jtsr.sprite = ProceduralSprites.GetSolidSquare(32);
            jtsr.color = jade;
            jtsr.sortingOrder = 12;

            // V4.1 Imperial Daoist Immortal Kasa Hat (2-tier curved eaves + 3-petal lotus crown + jade jewel + twin hanging tassels)
            GameObject daoistHat = new GameObject("BrotherDaoistConicalHat");
            daoistHat.transform.SetParent(_skinDecorRoot.transform, false);
            daoistHat.transform.localPosition = new Vector3(0.02f, 0.30f, -0.01f);
            daoistHat.transform.localScale = new Vector3(0.92f, 0.88f, 1f);
            var dhsr = daoistHat.AddComponent<SpriteRenderer>();
            dhsr.sprite = ProceduralSprites.GetDaoistConicalHat(256, 128);
            dhsr.color = Color.white;
            dhsr.sortingOrder = 13;
            _bossOverhaulRig?.RegisterCraftTintRenderer(dhsr);
            _bossOverhaulRig?.RegisterCraftTintRenderer(rmsr);

            // Twin hanging jade-gold brim tassels (left & right outer eaves)
            for (int tSide = -1; tSide <= 1; tSide += 2)
            {
                GameObject tassel = new GameObject(tSide < 0 ? "DaoistHatTassel_L" : "DaoistHatTassel_R");
                tassel.transform.SetParent(daoistHat.transform, false);
                tassel.transform.localPosition = new Vector3(tSide * 1.12f, -0.14f, 0.005f);
                tassel.transform.localScale = new Vector3(0.11f, 0.36f, 1f);
                tassel.transform.localRotation = Quaternion.Euler(0f, 0f, tSide * -6f);
                var tsr = tassel.AddComponent<SpriteRenderer>();
                tsr.sprite = ProceduralSprites.GetRoundedRect(16, 48, 6);
                tsr.color = jade;
                tsr.sortingOrder = 12;

                GameObject bead = new GameObject("TasselGoldBead");
                bead.transform.SetParent(tassel.transform, false);
                bead.transform.localPosition = new Vector3(0f, 0.42f, -0.002f);
                bead.transform.localScale = new Vector3(1.55f, 0.36f, 1f);
                var bsr = bead.AddComponent<SpriteRenderer>();
                bsr.sprite = ProceduralSprites.GetCircle(32);
                bsr.color = new Color(1.00f, 0.84f, 0.30f, 1f);
                bsr.sortingOrder = 13;
            }

            // Dual flowing white silk ribbons behind him (animated automatically via _skinScarfTail)
            GameObject ribbonPivot = new GameObject("BrotherSilkRibbonPivot");
            ribbonPivot.transform.SetParent(_skinDecorRoot.transform, false);
            ribbonPivot.transform.localPosition = new Vector3(-0.34f, 0.22f, 0f);
            _skinScarfTail = ribbonPivot.transform;

            GameObject silkUpper = new GameObject("SilkRibbonUpper");
            silkUpper.transform.SetParent(ribbonPivot.transform, false);
            silkUpper.transform.localPosition = new Vector3(-0.48f, 0.08f, 0f);
            silkUpper.transform.localScale = new Vector3(1.05f, 0.22f, 1f);
            silkUpper.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            var susr = silkUpper.AddComponent<SpriteRenderer>();
            susr.sprite = ProceduralSprites.GetSlashCrescent(64);
            susr.color = ivory;
            susr.sortingOrder = 9;

            GameObject silkLower = new GameObject("SilkRibbonLower");
            silkLower.transform.SetParent(ribbonPivot.transform, false);
            silkLower.transform.localPosition = new Vector3(-0.56f, -0.14f, 0f);
            silkLower.transform.localScale = new Vector3(1.18f, 0.20f, 1f);
            silkLower.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            var slsr = silkLower.AddComponent<SpriteRenderer>();
            slsr.sprite = ProceduralSprites.GetSlashCrescent(64);
            slsr.color = paleCyan;
            slsr.sortingOrder = 9;

            // Orbiting Wind Leaves / Qi Petals (animated via _skinOrbitRoot)
            GameObject orbit = new GameObject("BrotherWindOrbit");
            orbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = orbit.transform;

            for (int i = 0; i < 3; i++)
            {
                float ang = i * (Mathf.PI * 2f / 3f);
                GameObject petal = new GameObject($"WindLeafOrbit_{i}");
                petal.transform.SetParent(_skinOrbitRoot, false);
                petal.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.86f, Mathf.Sin(ang) * 0.86f, 0f);
                petal.transform.localScale = new Vector3(0.32f, 0.14f, 1f);
                petal.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                var psr = petal.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetSlashCrescent(64);
                psr.color = (i == 0) ? softGold : ((i == 1) ? jade : ivory);
                psr.sortingOrder = 12;
            }
        }

        /// <summary>
        /// Elite 2 — Thủ Lĩnh Huyết Nguyệt: Dark Bloodmoon Demon Mask + #8A0303 Smoky Swirl Aura + Tattered Crimson Cloak.
        /// (4 floating Bloodmoon swords are built on WeaponVisualRenderer.BloodmoonKatana so Player unlock also displays them!)
        /// </summary>
        private void BuildBossBloodLeaderSkin(bool hasHdAcc = false)
        {
            Color bloodRed = new Color(0.54f, 0.012f, 0.012f);      // #8A0303
            Color brightCrimson = new Color(0.92f, 0.14f, 0.20f);
            Color obsidian = new Color(0.05f, 0.015f, 0.024f);     // #0D0406

            if (_bodyRenderer != null) _bodyRenderer.color = obsidian;
            if (_glowRenderer != null) _glowRenderer.color = new Color(bloodRed.r, bloodRed.g, bloodRed.b, 0.55f);
            if (_eyeRenderer != null) _eyeRenderer.color = brightCrimson;

            // Smoky Swirl Inner Ring
            GameObject smokeRing = new GameObject("BloodmoonSmokyRing");
            smokeRing.transform.SetParent(_skinDecorRoot.transform, false);
            smokeRing.transform.localScale = Vector3.one * 1.48f;
            var srsr = smokeRing.AddComponent<SpriteRenderer>();
            srsr.sprite = ProceduralSprites.GetRing(128, 0.18f);
            srsr.color = new Color(bloodRed.r, bloodRed.g, bloodRed.b, 0.85f);
            srsr.sortingOrder = 10;

            // V4 High-Craft Geometric Bloodmoon Oni Samurai Mask + Layered Crimson Shoulder Armor (scaled up to frame sphere boldly!)
            GameObject mask = new GameObject("BloodmoonOniWarMask");
            mask.transform.SetParent(_skinDecorRoot.transform, false);
            mask.transform.localPosition = new Vector3(0.11f, 0.14f, -0.01f);
            mask.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            var msr = mask.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetOniWarMask(192, 160);
            msr.color = Color.white;
            msr.sortingOrder = 13;
            _bossOverhaulRig?.RegisterCraftTintRenderer(msr);

            // Layered Samurai Blood-Iron Collar Plates
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject guard = new GameObject(side < 0 ? "BloodGuardL" : "BloodGuardR");
                guard.transform.SetParent(_skinDecorRoot.transform, false);
                guard.transform.localPosition = new Vector3(side * 0.48f, -0.25f, 0f);
                guard.transform.localScale = new Vector3(0.54f, 0.30f, 1f);
                guard.transform.localRotation = Quaternion.Euler(0f, 0f, side * 24f);
                var gsr = guard.AddComponent<SpriteRenderer>();
                gsr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 6);
                gsr.color = new Color(0.28f, 0.02f, 0.04f, 0.96f);
                gsr.sortingOrder = 12;
                _bossOverhaulRig?.RegisterCraftTintRenderer(gsr);
            }

            // Swirling Smoky Swirl puffs orbiting body (#8A0303 + dark smoke)
            GameObject swirlOrbit = new GameObject("BloodmoonSmokySwirlOrbit");
            swirlOrbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = swirlOrbit.transform;

            for (int i = 0; i < 4; i++)
            {
                float ang = i * (Mathf.PI * 0.5f);
                GameObject puff = new GameObject($"SmokySwirlPuff_{i}");
                puff.transform.SetParent(_skinOrbitRoot, false);
                puff.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.68f, Mathf.Sin(ang) * 0.68f, 0f);
                puff.transform.localScale = Vector3.one * (i % 2 == 0 ? 0.58f : 0.46f);
                var psr = puff.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetSoftSmokePuff(64);
                psr.color = (i % 2 == 0) ? new Color(bloodRed.r, bloodRed.g, bloodRed.b, 0.62f) : new Color(0.18f, 0.01f, 0.02f, 0.58f);
                psr.sortingOrder = 9;
            }

            // Tattered Dark Crimson Cloak Streamers
            GameObject cloakPivot = new GameObject("BloodmoonCloakPivot");
            cloakPivot.transform.SetParent(_skinDecorRoot.transform, false);
            cloakPivot.transform.localPosition = new Vector3(-0.36f, 0.14f, 0f);
            _skinScarfTail = cloakPivot.transform;

            GameObject cloakA = new GameObject("CloakTailUpper");
            cloakA.transform.SetParent(cloakPivot.transform, false);
            cloakA.transform.localPosition = new Vector3(-0.50f, 0.06f, 0f);
            cloakA.transform.localScale = new Vector3(1.28f, 0.34f, 1f);
            cloakA.transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            var casr = cloakA.AddComponent<SpriteRenderer>();
            casr.sprite = ProceduralSprites.GetSlashCrescent(64);
            casr.color = bloodRed;
            casr.sortingOrder = 8;

            GameObject cloakB = new GameObject("CloakTailLower");
            cloakB.transform.SetParent(cloakPivot.transform, false);
            cloakB.transform.localPosition = new Vector3(-0.62f, -0.20f, 0f);
            cloakB.transform.localScale = new Vector3(1.40f, 0.30f, 1f);
            cloakB.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            var cbsr = cloakB.AddComponent<SpriteRenderer>();
            cbsr.sprite = ProceduralSprites.GetSlashCrescent(64);
            cbsr.color = new Color(0.24f, 0.01f, 0.02f, 0.92f);
            cbsr.sortingOrder = 8;
        }

        /// <summary>
        /// Elite 3 — Tổng Quản Lò Rèn: Heavy Basalt-Steel Armor (#1C1917) with Ancient Molten Cracks
        /// (#8B1E1E -> #FF5E1A below 50% HP) and Royal Crescent-Sun Gold Crest (#FBBF24).
        /// </summary>
        private void BuildBossForgeMasterSkin(bool hasHdAcc = false)
        {
            Color basalt = new Color(0.11f, 0.10f, 0.09f);      // #1C1917
            Color lavaDark = new Color(0.55f, 0.12f, 0.12f);    // #8B1E1E
            Color moltenOrange = new Color(1.00f, 0.37f, 0.10f);// #FF5E1A
            Color ancientGold = new Color(0.98f, 0.75f, 0.14f); // #FBBF24

            if (_bodyRenderer != null) _bodyRenderer.color = basalt;
            if (_glowRenderer != null) _glowRenderer.color = new Color(moltenOrange.r, moltenOrange.g, moltenOrange.b, 0.38f);
            if (_eyeRenderer != null) _eyeRenderer.color = moltenOrange;

            // Thick Tempered Armor Outer Ring
            GameObject armorRing = new GameObject("ForgeArmorShell");
            armorRing.transform.SetParent(_skinDecorRoot.transform, false);
            armorRing.transform.localScale = Vector3.one * 1.44f;
            var arsr = armorRing.AddComponent<SpriteRenderer>();
            arsr.sprite = ProceduralSprites.GetRing(128, 0.20f);
            arsr.color = new Color(0.22f, 0.20f, 0.19f, 0.95f);
            arsr.sortingOrder = 10;

            // Heavy Beveled Basalt-Iron Shoulder Pauldrons with Forged Gold Trim (scaled up cleanly!)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pauldron = new GameObject(side < 0 ? "ForgePauldronL" : "ForgePauldronR");
                pauldron.transform.SetParent(_skinDecorRoot.transform, false);
                pauldron.transform.localPosition = new Vector3(side * 0.54f, 0.06f, 0f);
                pauldron.transform.localScale = new Vector3(0.60f, 0.45f, 1f);
                pauldron.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 22f);
                var psr = pauldron.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetRoundedRect(64, 48, 8);
                psr.color = new Color(0.18f, 0.15f, 0.14f, 1f);
                psr.sortingOrder = 12;
                _bossOverhaulRig?.RegisterCraftTintRenderer(psr);

                GameObject rivet = new GameObject("PauldronGoldRim");
                rivet.transform.SetParent(pauldron.transform, false);
                rivet.transform.localPosition = new Vector3(0f, 0.24f, -0.01f);
                rivet.transform.localScale = new Vector3(0.82f, 0.20f, 1f);
                var rvsr = rivet.AddComponent<SpriteRenderer>();
                rvsr.sprite = ProceduralSprites.GetSolidSquare(16);
                rvsr.color = ancientGold;
                rvsr.sortingOrder = 13;
            }

            // Glowing Molten Armor Cracks (pulse orange brighter below 50% HP — visual only)
            _forgeCrackRenderers = new SpriteRenderer[3];
            float[] crackAngles = { -28f, 0f, 34f };
            Vector3[] crackPos = { new Vector3(-0.20f, -0.18f, 0f), new Vector3(0f, -0.28f, 0f), new Vector3(0.22f, -0.16f, 0f) };
            for (int i = 0; i < 3; i++)
            {
                GameObject crack = new GameObject($"MoltenCrack_{i}");
                crack.transform.SetParent(_skinDecorRoot.transform, false);
                crack.transform.localPosition = crackPos[i];
                crack.transform.localScale = new Vector3(0.50f, 0.10f, 1f);
                crack.transform.localRotation = Quaternion.Euler(0f, 0f, crackAngles[i]);
                var csr = crack.AddComponent<SpriteRenderer>();
                csr.sprite = ProceduralSprites.GetSolidSquare(16);
                csr.color = lavaDark;
                csr.sortingOrder = 12;
                _forgeCrackRenderers[i] = csr;
            }

            // V4 High-Craft Geometric Volcanic Warlord Helm with Swept Molten Horns & Glowing T-Visor (scaled up boldly!)
            GameObject warHelm = new GameObject("ForgeVolcanicWarHelm");
            warHelm.transform.SetParent(_skinDecorRoot.transform, false);
            warHelm.transform.localPosition = new Vector3(0.03f, 0.30f, -0.01f);
            warHelm.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
            var whsr = warHelm.AddComponent<SpriteRenderer>();
            whsr.sprite = ProceduralSprites.GetForgeWarHelm(256, 192);
            whsr.color = Color.white;
            whsr.sortingOrder = 13;
            _bossOverhaulRig?.RegisterCraftTintRenderer(whsr);

            // Orbiting Forged Ember Shards around the armored sphere
            GameObject forgeOrbit = new GameObject("ForgeEmberOrbit");
            forgeOrbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = forgeOrbit.transform;
            for (int i = 0; i < 3; i++)
            {
                float ang = i * (Mathf.PI * 2f / 3f);
                GameObject shard = new GameObject($"ForgeAnvilShard_{i}");
                shard.transform.SetParent(_skinOrbitRoot, false);
                shard.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.86f, Mathf.Sin(ang) * 0.86f, 0f);
                shard.transform.localScale = new Vector3(0.24f, 0.14f, 1f);
                shard.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                var ssr = shard.AddComponent<SpriteRenderer>();
                ssr.sprite = ProceduralSprites.GetDiamondStar(32);
                ssr.color = (i == 0) ? ancientGold : moltenOrange;
                ssr.sortingOrder = 12;
            }
        }

        /// <summary>
        /// Elite 4 — Thống Lĩnh Cận Vệ Cyber: Cold Metallic Neon Armor (#1F2937 / #8FA3B8 / #00E5FF / #6C5CE7),
        /// scanning CyberVisor, state-reactive CyberCoreReactor, twin 2-tier MechaWings, 4 orbiting CyberNodes & Hex Shield.
        /// </summary>
        private void BuildBossCyberCommanderSkin(bool hasHdAcc = false)
        {
            Color titanSteel = new Color(0.12f, 0.16f, 0.22f);  // #1F2937
            Color alloySilver = new Color(0.56f, 0.64f, 0.72f); // #8FA3B8
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);    // #00E5FF
            Color plasmaPurple = new Color(0.42f, 0.36f, 0.91f);// #6C5CE7

            if (_bodyRenderer != null) _bodyRenderer.color = titanSteel;
            if (_glowRenderer != null) _glowRenderer.color = new Color(neonCyan.r, neonCyan.g, neonCyan.b, 0.40f);
            if (_eyeRenderer != null) _eyeRenderer.color = neonCyan;

            // Polygon Titan Frame Ring
            GameObject frameRing = new GameObject("CyberTitanFrameRing");
            frameRing.transform.SetParent(_skinDecorRoot.transform, false);
            frameRing.transform.localScale = Vector3.one * 1.32f;
            var frsr = frameRing.AddComponent<SpriteRenderer>();
            frsr.sprite = ProceduralSprites.GetBaguaRing(128);
            frsr.color = new Color(neonCyan.r, neonCyan.g, neonCyan.b, 0.78f);
            frsr.sortingOrder = 10;

            // V4 High-Craft Geometric Cyber Mecha Samurai Helm + Animated Scanning Visor Strip
            GameObject cyberHelm = new GameObject("CyberSamuraiGeometricHelm");
            cyberHelm.transform.SetParent(_skinDecorRoot.transform, false);
            cyberHelm.transform.localPosition = new Vector3(0.06f, 0.24f, -0.01f);
            cyberHelm.transform.localScale = new Vector3(0.66f, 0.66f, 1f);
            var chsr = cyberHelm.AddComponent<SpriteRenderer>();
            chsr.sprite = ProceduralSprites.GetCyberSamuraiHelm(256, 176);
            chsr.color = Color.white;
            chsr.sortingOrder = 13;
            _bossOverhaulRig?.RegisterCraftTintRenderer(chsr);

            GameObject visor = new GameObject("CyberVisor");
            visor.transform.SetParent(_skinDecorRoot.transform, false);
            visor.transform.localPosition = new Vector3(0.20f, 0.14f, -0.02f);
            visor.transform.localScale = new Vector3(0.56f, 0.13f, 1f);
            var vsr = visor.AddComponent<SpriteRenderer>();
            vsr.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
            vsr.color = new Color(0.02f, 0.10f, 0.16f, 0.92f);
            vsr.sortingOrder = 14;

            GameObject scanline = new GameObject("CyberVisorScanline");
            scanline.transform.SetParent(visor.transform, false);
            scanline.transform.localScale = new Vector3(0.26f, 0.82f, 1f);
            var slsr = scanline.AddComponent<SpriteRenderer>();
            slsr.sprite = ProceduralSprites.GetSolidSquare(16);
            slsr.color = neonCyan;
            slsr.sortingOrder = 15;
            _cyberVisorScanline = scanline.transform;

            // State-reactive Chest Reactor Core (Cyan -> Gold on Scan -> Purple on Titan Morph)
            GameObject reactor = new GameObject("CyberCoreReactor");
            reactor.transform.SetParent(_skinDecorRoot.transform, false);
            reactor.transform.localPosition = new Vector3(0.10f, -0.18f, 0f);
            reactor.transform.localScale = Vector3.one * 0.30f;
            _cyberCoreRenderer = reactor.AddComponent<SpriteRenderer>();
            _cyberCoreRenderer.sprite = ProceduralSprites.GetDiamondStar(64);
            _cyberCoreRenderer.color = neonCyan;
            _cyberCoreRenderer.sortingOrder = 13;

            // 2-Tier Crisp Geometric Mecha Wings behind Boss
            GameObject wingPivot = new GameObject("CyberMechaWingPivot");
            wingPivot.transform.SetParent(_skinDecorRoot.transform, false);
            wingPivot.transform.localPosition = new Vector3(-0.34f, 0.18f, 0f);
            _skinScarfTail = wingPivot.transform;

            for (int tier = 0; tier < 2; tier++)
            {
                GameObject wing = new GameObject($"MechaWingTier_{tier}");
                wing.transform.SetParent(wingPivot.transform, false);
                wing.transform.localPosition = new Vector3(-0.48f - tier * 0.12f, 0.18f - tier * 0.28f, 0f);
                wing.transform.localScale = new Vector3(1.12f - tier * 0.14f, 0.42f, 1f);
                wing.transform.localRotation = Quaternion.Euler(0f, 0f, tier == 0 ? 18f : -16f);
                var wsr = wing.AddComponent<SpriteRenderer>();
                wsr.sprite = ProceduralSprites.GetMechaWing(96, 64);
                wsr.color = tier == 0 ? alloySilver : neonCyan;
                wsr.sortingOrder = 9;
                _bossOverhaulRig?.RegisterCraftTintRenderer(wsr);
            }

            // 4 Orbiting CyberNodes
            GameObject nodeOrbit = new GameObject("CyberNodesOrbit");
            nodeOrbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = nodeOrbit.transform;
            for (int i = 0; i < 4; i++)
            {
                float ang = i * (Mathf.PI * 0.5f);
                GameObject node = new GameObject($"CyberNode_{i}");
                node.transform.SetParent(_skinOrbitRoot, false);
                node.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.88f, Mathf.Sin(ang) * 0.88f, 0f);
                node.transform.localScale = Vector3.one * 0.22f;
                var nsr = node.AddComponent<SpriteRenderer>();
                nsr.sprite = ProceduralSprites.GetDiamondStar(32);
                nsr.color = (i % 2 == 0) ? neonCyan : alloySilver;
                nsr.sortingOrder = 12;
            }

            // Expandable Hex Titan Shield Visual (shown when Cyber Titan Morph is active)
            _cyberHexShieldVisual = new GameObject("CyberTitanHexShield");
            _cyberHexShieldVisual.transform.SetParent(_skinDecorRoot.transform, false);
            _cyberHexShieldVisual.transform.localScale = Vector3.one * 1.85f;
            var hsr = _cyberHexShieldVisual.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetBaguaRing(128);
            hsr.color = new Color(plasmaPurple.r, plasmaPurple.g, plasmaPurple.b, 0.82f);
            hsr.sortingOrder = 15;
            _cyberHexShieldVisual.SetActive(false);
        }

        /// <summary>
        /// Elite 5 — Hộ Vệ Tinh Tú: Deep cosmic void sphere (#04050B) filled with drifting glowing stars
        /// surrounded by counter-rotating concentric golden & icy-blue Celestial Rings.
        /// </summary>
        private void BuildBossAstralGuardianSkin(bool hasHdAcc = false)
        {
            Color deepVoid = new Color(0.02f, 0.025f, 0.055f); // #04050B
            Color starWhite = new Color(0.86f, 0.94f, 1.00f);  // #DCEEFF
            Color iceBlue = new Color(0.60f, 0.85f, 1.00f);    // #9AD8FF
            Color eventGold = new Color(0.96f, 0.72f, 0.25f);  // #F5B841

            if (_bodyRenderer != null) _bodyRenderer.color = deepVoid;
            if (_glowRenderer != null) _glowRenderer.color = new Color(iceBlue.r, iceBlue.g, iceBlue.b, 0.36f);
            if (_eyeRenderer != null) _eyeRenderer.color = eventGold;

            // Drifting stars inside the cosmic sphere
            GameObject starCluster = new GameObject("AstralInnerStars");
            starCluster.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = starCluster.transform;
            Vector2[] starOffsets = {
                new Vector2(-0.22f, 0.20f), new Vector2(0.18f, -0.22f), new Vector2(-0.15f, -0.18f),
                new Vector2(0.28f, 0.08f), new Vector2(0.0f, 0.30f), new Vector2(-0.30f, -0.02f)
            };
            for (int i = 0; i < starOffsets.Length; i++)
            {
                GameObject s = new GameObject($"InnerStar_{i}");
                s.transform.SetParent(_skinOrbitRoot, false);
                s.transform.localPosition = new Vector3(starOffsets[i].x, starOffsets[i].y, 0f);
                s.transform.localScale = Vector3.one * (i % 2 == 0 ? 0.14f : 0.09f);
                var ssr = s.AddComponent<SpriteRenderer>();
                ssr.sprite = ProceduralSprites.GetDiamondStar(32);
                ssr.color = (i % 3 == 0) ? eventGold : ((i % 3 == 1) ? starWhite : iceBlue);
                ssr.sortingOrder = 11;
            }

            // V4 Mysterious Faceless Cosmic Entity Shroud, Eclipse Astrolabe Crown & Star-Prism Satellites
            GameObject astralVeil = new GameObject("AstralEntityVeilCrown");
            astralVeil.transform.SetParent(_skinDecorRoot.transform, false);
            astralVeil.transform.localPosition = new Vector3(0.0f, 0.22f, -0.01f);
            astralVeil.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
            var avsr = astralVeil.AddComponent<SpriteRenderer>();
            avsr.sprite = ProceduralSprites.GetAstralVeilCrown(256, 192);
            avsr.color = Color.white;
            avsr.sortingOrder = 13;
            _bossOverhaulRig?.RegisterCraftTintRenderer(avsr);

            // Ethereal Drifting Cosmic Shroud Tails behind the unknown entity
            GameObject shroudPivot = new GameObject("AstralCosmicShroudPivot");
            shroudPivot.transform.SetParent(_skinDecorRoot.transform, false);
            shroudPivot.transform.localPosition = new Vector3(-0.34f, 0.08f, 0.01f);
            _skinScarfTail = shroudPivot.transform;
            for (int t = 0; t < 2; t++)
            {
                GameObject tail = new GameObject($"AstralShroudTail_{t}");
                tail.transform.SetParent(shroudPivot.transform, false);
                tail.transform.localPosition = new Vector3(-0.50f - t * 0.12f, t == 0 ? 0.10f : -0.18f, 0f);
                tail.transform.localScale = new Vector3(1.18f, 0.26f, 1f);
                tail.transform.localRotation = Quaternion.Euler(0f, 0f, t == 0 ? 12f : -14f);
                var tsr = tail.AddComponent<SpriteRenderer>();
                tsr.sprite = ProceduralSprites.GetSlashCrescent(64);
                tsr.color = t == 0 ? new Color(0.14f, 0.28f, 0.56f, 0.85f) : new Color(iceBlue.r, iceBlue.g, iceBlue.b, 0.72f);
                tsr.sortingOrder = 8;
                _bossOverhaulRig?.RegisterCraftTintRenderer(tsr);
            }

            // Outer counter-rotating Celestial Rune Ring + 4 Star-Prism Satellites
            GameObject outerRing = new GameObject("AstralOuterCelestialRing");
            outerRing.transform.SetParent(_skinDecorRoot.transform, false);
            outerRing.transform.localScale = Vector3.one * 1.62f;
            var orsr = outerRing.AddComponent<SpriteRenderer>();
            orsr.sprite = ProceduralSprites.GetBaguaRing(128);
            orsr.color = new Color(eventGold.r, eventGold.g, eventGold.b, 0.88f);
            orsr.sortingOrder = 10;
            _skinOuterOrbitRoot = outerRing.transform;

            for (int i = 0; i < 4; i++)
            {
                float ang = i * (Mathf.PI * 0.5f);
                GameObject prism = new GameObject($"AstralStarPrism_{i}");
                prism.transform.SetParent(_skinOuterOrbitRoot, false);
                prism.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.62f, Mathf.Sin(ang) * 0.62f, 0f);
                prism.transform.localScale = Vector3.one * 0.18f;
                var psr = prism.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetDiamondStar(32);
                psr.color = (i % 2 == 0) ? eventGold : iceBlue;
                psr.sortingOrder = 12;
            }

            // Mid icy-blue halo ring
            GameObject midRing = new GameObject("AstralMidRing");
            midRing.transform.SetParent(_skinDecorRoot.transform, false);
            midRing.transform.localScale = Vector3.one * 1.28f;
            var mrsr = midRing.AddComponent<SpriteRenderer>();
            mrsr.sprite = ProceduralSprites.GetRing(128, 0.10f);
            mrsr.color = new Color(iceBlue.r, iceBlue.g, iceBlue.b, 0.80f);
            mrsr.sortingOrder = 10;
        }

        /// <summary>
        /// Final Boss Phase 1 — Hoàng Đế Phán Quyết (BossEmperor, scale 1.45x):
        /// Charcoal body + Royal Gold rim + 3-Peak Crown with cracked purple Ảnh Tâm Ngọc +
        /// twin gilded mechanical pauldrons (_skinOrbitRoot) + flowing crimson-purple royal cape (_skinScarfTail).
        /// </summary>
        private void BuildBossEmperorSkin(bool hasHdAcc = false)
        {
            Color charcoal = new Color(0.08f, 0.07f, 0.12f);
            Color royalGold = new Color(1.00f, 0.78f, 0.18f);
            Color gemPurple = new Color(0.75f, 0.24f, 0.98f);
            Color royalCrimson = new Color(0.65f, 0.08f, 0.22f);

            if (_bodyRenderer != null) _bodyRenderer.color = charcoal;
            if (_glowRenderer != null) _glowRenderer.color = new Color(royalGold.r, royalGold.g, royalGold.b, 0.45f);
            if (_eyeRenderer != null) _eyeRenderer.color = royalGold;

            // Royal Gold Aura Ring
            GameObject goldRing = new GameObject("EmperorGoldRing");
            goldRing.transform.SetParent(_skinDecorRoot.transform, false);
            goldRing.transform.localScale = Vector3.one * 1.38f;
            var grsr = goldRing.AddComponent<SpriteRenderer>();
            grsr.sprite = ProceduralSprites.GetRing(128, 0.14f);
            grsr.color = royalGold;
            grsr.sortingOrder = 10;

            // V4 Supreme 5-Spire Imperial Dragon Crown with Cracked Purple Ảnh Tâm Ngọc
            GameObject emperorCrown = new GameObject("EmperorSupremeCrown");
            emperorCrown.transform.SetParent(_skinDecorRoot.transform, false);
            emperorCrown.transform.localPosition = new Vector3(0.0f, 0.42f, -0.01f);
            emperorCrown.transform.localScale = new Vector3(0.64f, 0.64f, 1f);
            var ecs = emperorCrown.AddComponent<SpriteRenderer>();
            ecs.sprite = ProceduralSprites.GetImperialDragonCrown(256, 144);
            ecs.color = Color.white;
            ecs.sortingOrder = 14;
            _bossOverhaulRig?.RegisterCraftTintRenderer(ecs);

            // Royal Chest Sovereign Emblem
            GameObject chestSigil = new GameObject("EmperorChestEmblem");
            chestSigil.transform.SetParent(_skinDecorRoot.transform, false);
            chestSigil.transform.localPosition = new Vector3(0.08f, -0.14f, -0.01f);
            chestSigil.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
            var csig = chestSigil.AddComponent<SpriteRenderer>();
            csig.sprite = ProceduralSprites.GetDiamondStar(64);
            csig.color = gemPurple;
            csig.sortingOrder = 13;

            // 2 Gilded Mechanical Shoulder Plates orbiting slowly
            GameObject orbit = new GameObject("EmperorGildedPauldrons");
            orbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = orbit.transform;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject plate = new GameObject(side < 0 ? "GildedPlateL" : "GildedPlateR");
                plate.transform.SetParent(_skinOrbitRoot, false);
                plate.transform.localPosition = new Vector3(side * 0.78f, 0.05f, 0f);
                plate.transform.localScale = new Vector3(0.42f, 0.26f, 1f);
                var plsr = plate.AddComponent<SpriteRenderer>();
                plsr.sprite = ProceduralSprites.GetRoundedRect(48, 32, 6);
                plsr.color = royalGold;
                plsr.sortingOrder = 12;
                _bossOverhaulRig?.RegisterCraftTintRenderer(plsr);

                GameObject inlay = new GameObject("GildedPlateCrimsonInlay");
                inlay.transform.SetParent(plate.transform, false);
                inlay.transform.localScale = new Vector3(0.68f, 0.52f, 1f);
                var insr = inlay.AddComponent<SpriteRenderer>();
                insr.sprite = ProceduralSprites.GetSolidSquare(16);
                insr.color = royalCrimson;
                insr.sortingOrder = 13;
            }
            // Note: Flowing Multi-Layer Royal Imperial Cape is animated dynamically on BossVisualOverhaulRig!
        }

        /// <summary>
        /// Final Boss Phase 2 — Chúa Tể Hỗn Mang (BossVoidSovereign, scale 1.75x):
        /// Abyssal black body + blazing Void Purple-Crimson rim + 6 crystal crown spikes +
        /// pulsing chest Ảnh Tâm Ngọc + 2 counter-rotating rings (3 broken red Cyber shards + 4 void stars) + twin void tails.
        /// </summary>
        private void BuildBossVoidSovereignSkin(bool hasHdAcc = false)
        {
            Color abyss = new Color(0.02f, 0.01f, 0.05f);
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color voidPurple = new Color(0.56f, 0.12f, 0.94f);
            Color darkStar = new Color(0.14f, 0.06f, 0.24f);

            if (_bodyRenderer != null) _bodyRenderer.color = abyss;
            if (_glowRenderer != null) _glowRenderer.color = new Color(voidCrimson.r, voidCrimson.g, voidCrimson.b, 0.56f);
            if (_eyeRenderer != null) _eyeRenderer.color = voidCrimson;

            // Blazing Void-Crimson Rim
            GameObject rim = new GameObject("VoidSovereignRim");
            rim.transform.SetParent(_skinDecorRoot.transform, false);
            rim.transform.localScale = Vector3.one * 1.44f;
            var rsr = rim.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.16f);
            rsr.color = voidCrimson;
            rsr.sortingOrder = 10;

            // V4 Towering Shattered Obsidian-Crimson Demonic Sovereign Horns (Articulated Demon Wings live on BossVisualOverhaulRig!)
            GameObject voidHorns = new GameObject("VoidSovereignDemonHorns");
            voidHorns.transform.SetParent(_skinDecorRoot.transform, false);
            voidHorns.transform.localPosition = new Vector3(0.0f, 0.38f, -0.01f);
            voidHorns.transform.localScale = new Vector3(0.76f, 0.76f, 1f);
            var vhsr = voidHorns.AddComponent<SpriteRenderer>();
            vhsr.sprite = ProceduralSprites.GetVoidSovereignHorns(256, 160);
            vhsr.color = Color.white;
            vhsr.sortingOrder = 14;
            _bossOverhaulRig?.RegisterCraftTintRenderer(vhsr);

            // Pulsing Chest Ảnh Tâm Ngọc Core (flashes bright white during 1.4s Backlash)
            GameObject chestGem = new GameObject("VoidShadowHeartCore");
            chestGem.transform.SetParent(_skinDecorRoot.transform, false);
            chestGem.transform.localPosition = new Vector3(0.12f, -0.08f, 0f);
            chestGem.transform.localScale = Vector3.one * 0.42f;
            _voidSovereignGemRenderer = chestGem.AddComponent<SpriteRenderer>();
            _voidSovereignGemRenderer.sprite = ProceduralSprites.GetDiamondStar(64);
            _voidSovereignGemRenderer.color = voidCrimson;
            _voidSovereignGemRenderer.sortingOrder = 14;

            // Inner Orbit: 3 broken glowing-red Cyber ring shards
            GameObject innerOrbit = new GameObject("VoidBrokenCyberRing");
            innerOrbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOrbitRoot = innerOrbit.transform;
            for (int i = 0; i < 3; i++)
            {
                float ang = i * (Mathf.PI * 2f / 3f);
                GameObject shard = new GameObject($"BrokenCyberShard_{i}");
                shard.transform.SetParent(_skinOrbitRoot, false);
                shard.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.85f, Mathf.Sin(ang) * 0.85f, 0f);
                shard.transform.localScale = new Vector3(0.46f, 0.14f, 1f);
                shard.transform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 90f);
                var shsr = shard.AddComponent<SpriteRenderer>();
                shsr.sprite = ProceduralSprites.GetSolidSquare(16);
                shsr.color = voidCrimson;
                shsr.sortingOrder = 12;
            }

            // Outer Counter-Rotating Orbit: 4 Dark Void Stars
            GameObject outerOrbit = new GameObject("VoidOuterStarsOrbit");
            outerOrbit.transform.SetParent(_skinDecorRoot.transform, false);
            _skinOuterOrbitRoot = outerOrbit.transform;
            for (int i = 0; i < 4; i++)
            {
                float ang = i * (Mathf.PI * 0.5f);
                GameObject star = new GameObject($"VoidDarkStar_{i}");
                star.transform.SetParent(_skinOuterOrbitRoot, false);
                star.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.18f, Mathf.Sin(ang) * 1.18f, 0f);
                star.transform.localScale = Vector3.one * 0.30f;
                var stsr = star.AddComponent<SpriteRenderer>();
                stsr.sprite = ProceduralSprites.GetDiamondStar(64);
                stsr.color = (i % 2 == 0) ? voidPurple : darkStar;
                stsr.sortingOrder = 11;
            }

            // 2 Long Sinuous Chaos Aura Tails
            GameObject tailPivot = new GameObject("VoidAuraTailsPivot");
            tailPivot.transform.SetParent(_skinDecorRoot.transform, false);
            tailPivot.transform.localPosition = new Vector3(-0.40f, 0.12f, 0f);
            _skinScarfTail = tailPivot.transform;

            for (int t = 0; t < 2; t++)
            {
                GameObject tail = new GameObject($"VoidTail_{t}");
                tail.transform.SetParent(tailPivot.transform, false);
                tail.transform.localPosition = new Vector3(-0.68f - t * 0.14f, t == 0 ? 0.16f : -0.22f, 0f);
                tail.transform.localScale = new Vector3(1.55f, 0.28f, 1f);
                tail.transform.localRotation = Quaternion.Euler(0f, 0f, t == 0 ? 16f : -18f);
                var tsr = tail.AddComponent<SpriteRenderer>();
                tsr.sprite = ProceduralSprites.GetSlashCrescent(64);
                tsr.color = t == 0 ? voidCrimson : voidPurple;
                tsr.sortingOrder = 8;
            }
        }

        // ============================================================
        // STORY / ELITE WEAPON ATTACKS (PLAYER & BOSS)
        // ============================================================

        private bool TryExecuteStoryNormalAttack(int hitIdx, int damage, out IEnumerator customRoutine)
        {
            switch (weaponType)
            {
                case WeaponType.WindTome:
                    customRoutine = WindTomeNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.BloodmoonKatana:
                    customRoutine = BloodmoonKatanaNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.ForgeHammer:
                    customRoutine = ForgeHammerNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.CyberLightblade:
                    customRoutine = CyberLightbladeNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.CelestialRing:
                    customRoutine = CelestialRingNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.BossScepterBlade:
                    customRoutine = BossScepterNormalAttackRoutine(hitIdx, damage);
                    return true;
                case WeaponType.BossVoidScythe:
                    customRoutine = BossVoidScytheNormalAttackRoutine(hitIdx, damage);
                    return true;
                default:
                    customRoutine = null;
                    return false;
            }
        }

        private bool TryExecuteStoryHeavyAttack(out IEnumerator customRoutine)
        {
            switch (weaponType)
            {
                case WeaponType.WindTome:
                    customRoutine = WindTomeHeavyAttackRoutine();
                    return true;
                case WeaponType.BloodmoonKatana:
                    customRoutine = BloodmoonKatanaHeavyAttackRoutine();
                    return true;
                case WeaponType.ForgeHammer:
                    customRoutine = ForgeHammerHeavyAttackRoutine();
                    return true;
                case WeaponType.CyberLightblade:
                    customRoutine = CyberLightbladeHeavyAttackRoutine();
                    return true;
                case WeaponType.CelestialRing:
                    customRoutine = CelestialRingHeavyAttackRoutine();
                    return true;
                case WeaponType.BossScepterBlade:
                    customRoutine = BossScepterHeavyAttackRoutine();
                    return true;
                case WeaponType.BossVoidScythe:
                    customRoutine = BossVoidScytheHeavyAttackRoutine();
                    return true;
                default:
                    customRoutine = null;
                    return false;
            }
        }

        // --- FINAL BOSS PHASE 1 WEAPON: VƯƠNG TRƯỢNG NHẬT NGUYỆT ---
        private IEnumerator BossScepterNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.24f;
            float range = WeaponData != null ? WeaponData.attackRange : 3.8f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color royalGold = new Color(1.00f, 0.80f, 0.22f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.88f, 0.85f + hitIdx * 0.1f);
            if (_rb != null) _rb.linearVelocity = new Vector2(facingDirection * 3.8f, _rb.linearVelocity.y);

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                    yield return null;
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, hitIdx >= 2);

                if (!hitChecked && progress >= 0.44f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 2.1f, 0.1f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, hitIdx == 1 ? 0f : 28f, royalGold, hitIdx >= 2 ? 3.0f : 2.3f, 0.24f, -100f);
                        ShadowVFXManager.Instance.SpawnGoldDustTrail(arcPos, hitIdx >= 2 ? 8 : 5);
                    }
                    Vector2 knock = new Vector2(facingDirection * (hitIdx >= 2 ? 10.2f : 6.0f), hitIdx >= 2 ? 5.0f : 1.8f);
                    CheckMeleeHit(range, damage, knock, false);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator BossScepterHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float elapsed = 0f;
            Color royalGold = new Color(1.00f, 0.82f, 0.24f);
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            Vector3 laneCenter = new Vector3(transform.position.x + facingDirection * 2.6f, groundY + 0.8f, 0f);

            ProceduralAudio.Play(SoundType.EnergyCharge, 0.88f, 1.0f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphZone(laneCenter, new Vector2(4.8f, 1.4f), royalGold, 0.30f);
            }

            while (elapsed < 0.30f)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(elapsed / 0.50f, 0, true);
                yield return null;
            }

            // Phán Quyết Trảm: Narrow golden light-pillar wave rushing 4.8m along the floor + golden rubble & crater!
            ProceduralAudio.Play(SoundType.GroundSlam, 1.0f, 0.88f);
            for (int step = 0; step < 3; step++)
            {
                Vector3 p = new Vector3(transform.position.x + facingDirection * (1.6f + step * 1.55f), groundY + 0.7f, 0f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnEnergyPillar(p, royalGold, 4.2f, 0.30f);
                }
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(laneCenter, isVoidPhase: false, count: 9, spreadForce: 7.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(laneCenter, isVoidPhase: false, width: 3.8f, duration: 5.0f);
                ShadowVFXManager.Instance.SpawnGoldDustTrail(laneCenter, 10);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.38f, 0.24f);
            }
            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(targets);
                int heavyDmg = WeaponData != null ? WeaponData.heavyDamage : 96;
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < targets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = targets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    float dx = (tgt.transform.position.x - transform.position.x) * facingDirection;
                    float dy = tgt.transform.position.y - (groundY + 1.0f);
                    if (dx >= -0.3f && dx <= 5.0f && dy <= 2.3f)
                    {
                        hits++;
                        tgt.TakeDamage(heavyDmg, new Vector2(facingDirection * 11.5f, 5.5f), this, false);
                    }
                }
            }

            yield return new WaitForSeconds(0.16f);
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        // --- FINAL BOSS PHASE 2 WEAPON: ĐẠI LIÊM HƯ KHÔNG (+ DƯ ẢNH CHÉM TRỄ 0.45s / 35% DMG) ---
        private IEnumerator BossVoidScytheNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.18f;
            float range = WeaponData != null ? WeaponData.attackRange : 4.8f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color voidPurple = new Color(0.58f, 0.14f, 0.96f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.92f, 0.75f + hitIdx * 0.12f);
            if (_rb != null) _rb.linearVelocity = new Vector2(facingDirection * 5.2f, _rb.linearVelocity.y);

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                    yield return null;
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, hitIdx >= 3);

                if (!hitChecked && progress >= 0.42f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 2.5f, 0.1f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        if (hitIdx >= 3)
                        {
                            ShadowVFXManager.Instance.SpawnCrossSlash(arcPos, facingDirection, voidCrimson, 3.4f, 0.26f);
                            ShadowVFXManager.Instance.SpawnTriRealmWeaponSlash(arcPos, facingDirection, 15f, 3.2f);
                            ShadowVFXManager.Instance.SpawnBattleDebrisBurst(arcPos, isVoidPhase: true, count: 6, spreadForce: 6.5f);
                        }
                        else
                        {
                            ShadowVFXManager.Instance.SpawnTriRealmWeaponSlash(arcPos, facingDirection, hitIdx % 2 == 0 ? 32f : -32f, 2.9f);
                        }
                    }

                    Vector2 knock = new Vector2(facingDirection * (hitIdx >= 3 ? 10.2f : 5.8f), hitIdx >= 3 ? 4.8f : 2.0f);
                    CheckMeleeHit(range, damage, knock, false);

                    // Passive Shadow Echo: stationary phantom cut executes 0.45s later for 40% bonus damage!
                    int echoDmg = Mathf.Max(10, Mathf.RoundToInt(damage * 0.40f));
                    ShadowEchoSlash.Spawn(arcPos, facingDirection, 2.40f, echoDmg, delay: 0.45f, owner: this);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator BossVoidScytheHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float elapsed = 0f;
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Vector3 arcPos = transform.position + new Vector3(facingDirection * 2.8f, 0.15f, 0f);

            ProceduralAudio.Play(SoundType.EnergyCharge, 0.9f, 0.78f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(arcPos, 2.6f, voidCrimson, 0.28f);
            }

            while (elapsed < 0.28f)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(elapsed / 0.48f, 0, true);
                yield return null;
            }

            // Hắc Ảnh Đoạn Hồn: 5.2m wide crescent pull + crimson detonation + rubble/crater + 40% Shadow Echo!
            ProceduralAudio.Play(SoundType.SwingHeavy, 1.0f, 0.65f);
            ProceduralAudio.Play(SoundType.EnergyBlast, 0.90f, 0.78f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCrossSlash(arcPos, facingDirection, voidCrimson, 4.0f, 0.32f);
                ShadowVFXManager.Instance.SpawnTriRealmWeaponSlash(arcPos, facingDirection, 0f, 3.6f);
                ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(arcPos, 2.2f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(arcPos, isVoidPhase: true, count: 10, spreadForce: 8.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(arcPos, isVoidPhase: true, width: 4.0f, duration: 5.5f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.42f, 0.26f);
            }

            int heavyDmg = WeaponData != null ? WeaponData.heavyDamage : 112;
            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(targets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < targets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = targets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    float dist = Vector2.Distance(transform.position, tgt.transform.position);
                    float dx = (tgt.transform.position.x - transform.position.x) * facingDirection;
                    if (dist <= 5.4f && dx >= -0.6f)
                    {
                        hits++;
                        tgt.TakeDamage(heavyDmg, new Vector2(-facingDirection * 6.8f, 3.8f), this, false);
                    }
                }
            }

            ShadowEchoSlash.Spawn(arcPos, facingDirection, 2.90f, Mathf.RoundToInt(heavyDmg * 0.40f), delay: 0.45f, owner: this);

            yield return new WaitForSeconds(0.16f);
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private IEnumerator CelestialRingNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.24f;
            float range = WeaponData != null ? WeaponData.attackRange : 4.2f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color iceBlue = new Color(0.60f, 0.85f, 1.00f);
            Color eventGold = new Color(0.96f, 0.72f, 0.25f);

            ProceduralAudio.Play(SoundType.SwingLight, 0.82f, 1.15f + hitIdx * 0.14f);
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * 3.2f, _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, hitIdx >= 2);
                if (!hitChecked && progress >= 0.42f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 2.0f, 0.05f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, hitIdx % 2 == 0 ? 22f : -22f, hitIdx >= 2 ? eventGold : iceBlue, hitIdx >= 2 ? 2.5f : 2.0f, 0.22f, -110f);
                        ShadowVFXManager.Instance.SpawnCosmicStarBurst(arcPos, iceBlue, hitIdx >= 2 ? 7 : 4, 1.4f);
                    }
                    Vector2 knock = new Vector2(facingDirection * (hitIdx >= 2 ? 8.5f : 5.0f), hitIdx >= 2 ? 3.5f : 1.8f);
                    CheckMeleeHit(range, damage, knock, false);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator CelestialRingHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float duration = 0.40f;
            float elapsed = 0f;
            bool fired = false;

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f, 1.2f);
            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, 0, true);
                if (!fired && progress >= 0.40f)
                {
                    fired = true;
                    Vector3 startPos = transform.position + new Vector3(facingDirection * 0.95f, 0.08f, 0f);
                    CelestialBoomerangProjectile.Spawn(startPos, facingDirection, this, outDamage: 48, returnDamage: 40, maxDist: 6.5f);
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.82f, 1.35f);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        /// <summary>
        /// Elite 4 Weapon Normal Combo: 4-hit morphing Photon Modular Sabre
        /// [22, 26, 32, 46] dmg with perHitRanges [3.0f, 3.2f, 3.8f, 4.4f], attackSpeed 0.16f.
        /// </summary>
        private IEnumerator CyberLightbladeNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.16f;
            float range = WeaponData != null ? WeaponData.GetRangeForHit(hitIdx) : 3.5f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Color overloadCol = hitIdx >= 3 ? new Color(0.48f, 0.42f, 1.00f) : neonCyan;

            if (_weaponRenderer != null) _weaponRenderer.SetCyberBladeForm(hitIdx);
            ProceduralAudio.Play(hitIdx >= 2 ? SoundType.SwingHeavy : SoundType.SwingLight, 0.78f, 1.35f + hitIdx * 0.12f);

            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * (hitIdx >= 3 ? 5.5f : 3.4f), _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, hitIdx >= 3);
                _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(1.20f, 0.86f), Mathf.Sin(progress * Mathf.PI));
                _attackTilt = facingDirection * (hitIdx % 2 == 0 ? 16f : -14f) * Mathf.Sin(progress * Mathf.PI);

                if (!hitChecked && progress >= 0.40f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * (range * 0.48f), 0.05f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        if (hitIdx == 1)
                        {
                            ShadowVFXManager.Instance.SpawnCrossSlash(arcPos, facingDirection, neonCyan, 1.9f, 0.18f);
                        }
                        else if (hitIdx == 2)
                        {
                            ShadowVFXManager.Instance.SpawnCyberScanBeam(transform.position, transform.position + new Vector3(facingDirection * range, 0f, 0f), 0.16f);
                        }
                        else
                        {
                            float scale = hitIdx >= 3 ? 2.65f : 1.75f;
                            ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, hitIdx >= 3 ? 20f : 32f, overloadCol, scale, 0.18f, -100f);
                        }
                        ShadowVFXManager.Instance.SpawnDigitalShards(arcPos, overloadCol, hitIdx >= 3 ? 8 : 4);
                    }

                    Vector2 knock = hitIdx >= 3
                        ? new Vector2(facingDirection * 8.5f, 3.8f)
                        : new Vector2(facingDirection * 4.2f, 1.4f);
                    CheckMeleeHit(range, damage, knock, false);
                }
                yield return null;
            }

            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetCyberBladeForm(0);
                _weaponRenderer.ResetPosition();
            }
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        /// <summary>
        /// Elite 4 Weapon Heavy — Quang Trảm Tách Mạch:
        /// Plants feet (steps back 0.4f) and fires a mid-range crescent photon wave (speed 16f, maxDist 5.5f)
        /// dealing 62 direct dmg + planting an EMP core that detonates after 0.22s for +26 AoE dmg (1.6f radius).
        /// </summary>
        private IEnumerator CyberLightbladeHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float duration = 0.38f;
            float elapsed = 0f;
            bool fired = false;
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);

            if (_weaponRenderer != null) _weaponRenderer.SetCyberBladeForm(3);
            ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f, 1.25f);

            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(-facingDirection * 2.2f, _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, 0, true);
                if (!fired && progress >= 0.42f)
                {
                    fired = true;
                    Vector3 spawnPos = transform.position + new Vector3(facingDirection * 0.9f, 0.05f, 0f);
                    CyberWaveProjectile.Spawn(spawnPos, facingDirection, this, directDamage: 62, delayedBlastDamage: 26, speed: 16.0f, maxDistance: 5.5f);
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.85f, 1.45f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnDigitalShards(spawnPos, neonCyan, 8);
                    }
                }
                yield return null;
            }

            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetCyberBladeForm(0);
                _weaponRenderer.ResetPosition();
            }
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private void ApplyForgeHammerHitOutcome(int baseDamage, Vector2 knockback, float range, bool isHeavy)
        {
            // Support hitting Elite 5 Astral Twin & 4 Ancient Pillars with ForgeHammer
            if (StoryTargetRegistry.TryDamageMelee(this, range, baseDamage))
            {
                AddForgeHeatStack(1);
                currentMana = Mathf.Min(maxMana, currentMana + (WeaponData != null ? WeaponData.manaGainOnHit : 14));
                ProceduralAudio.Play(SoundType.HitBlunt, 0.9f, 0.92f);
            }

            if (opponent == null || opponent.IsDead || opponent.IsInvulnerable) return;
            float dist = Vector2.Distance(transform.position, opponent.transform.position);
            float dx = (opponent.transform.position.x - transform.position.x) * facingDirection;
            if (dist > range || dx < -0.7f) return;

            bool isBossWielder = bossMechanic != null && bossMechanic.isActive && bossMechanic.mechanicId == BossMechanicId.Elite3_TemperedArmor;
            int maxStacks = (WeaponData != null && WeaponData.maxHeatStacks > 0) ? WeaponData.maxHeatStacks : 3;
            bool triggerOverdrive = (_forgeHeatStacks >= maxStacks);

            int totalDmg = baseDamage;
            Vector2 finalKnock = knockback;

            if (triggerOverdrive)
            {
                _forgeHeatStacks = 0;
                if (_weaponRenderer != null) _weaponRenderer.SetForgeHeatVisual(0);

                int bonusLava = isBossWielder ? 30 : (WeaponData != null && WeaponData.overdriveBonusDamage > 0 ? WeaponData.overdriveBonusDamage : 32);
                int burnDps = isBossWielder ? 8 : (WeaponData != null && WeaponData.burnDps > 0f ? Mathf.RoundToInt(WeaponData.burnDps) : 10);
                float burnDur = (WeaponData != null && WeaponData.burnDuration > 0f) ? WeaponData.burnDuration : 3.0f;

                totalDmg += bonusLava;
                finalKnock *= 1.30f;

                opponent.ApplyMoltenBurn(burnDps, burnDur, this);
                ProceduralAudio.Play(SoundType.GroundSlam, 0.95f, 1.15f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnForgeLavaBurst(opponent.transform.position, 1.85f);
                    ShadowVFXManager.Instance.SpawnStatusText(opponent.transform.position + Vector3.up * 0.75f, "QUÁ NHIỆT LAVA!", new Color(1f, 0.74f, 0.16f));
                    ShadowVFXManager.Instance.TriggerHitStop(0.065f);
                }
                if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                {
                    GameManager.Instance.gameCamera.Shake(0.36f, 0.22f);
                }
            }
            else
            {
                AddForgeHeatStack(1);
                ProceduralAudio.Play(SoundType.HitBlunt, 0.9f, 0.85f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, new Color(1f, 0.42f, 0.12f), isHeavy ? 14 : 8);
                }
            }

            opponent.TakeDamage(totalDmg, finalKnock, this, !isHeavy);
            currentMana = Mathf.Min(maxMana, currentMana + (WeaponData != null ? WeaponData.manaGainOnHit : 14));
        }

        private IEnumerator ForgeHammerNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.28f;
            float range = WeaponData != null ? WeaponData.attackRange : 3.6f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color molten = new Color(1f, 0.37f, 0.10f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.85f, 0.72f + hitIdx * 0.08f);
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * 3.0f, _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, false);
                _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(1.18f, 0.85f), Mathf.Sin(progress * Mathf.PI));
                _attackTilt = facingDirection * (hitIdx % 2 == 0 ? 22f : -18f) * Mathf.Sin(progress * Mathf.PI);

                if (!hitChecked && progress >= 0.48f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 1.55f, 0.05f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, hitIdx % 2 == 0 ? 35f : -35f, molten, 2.55f, 0.24f, hitIdx % 2 == 0 ? -105f : 105f);
                        ShadowVFXManager.Instance.SpawnHitSparks(arcPos, new Color(1f, 0.78f, 0.18f), 10);
                        ShadowVFXManager.Instance.SpawnFireBurst(arcPos, molten, 6, 0.95f);
                    }
                    Vector2 knock = new Vector2(facingDirection * (hitIdx >= 2 ? 9.5f : 6.2f), hitIdx >= 2 ? 4.2f : 2.2f);
                    ApplyForgeHammerHitOutcome(damage, knock, range, isHeavy: false);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator ForgeHammerHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float duration = 0.46f;
            float range = (WeaponData != null ? WeaponData.attackRange : 3.6f) * 1.22f;
            bool isBossWielder = bossMechanic != null && bossMechanic.isActive && bossMechanic.mechanicId == BossMechanicId.Elite3_TemperedArmor;
            int heavyDmg = isBossWielder ? 84 : (WeaponData != null ? WeaponData.heavyDamage : 86);
            float elapsed = 0f;
            bool hitChecked = false;
            Color molten = new Color(1f, 0.37f, 0.10f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.95f, 0.65f);
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * 6.5f, 2.5f);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, 0, true);
                if (!hitChecked && progress >= 0.54f)
                {
                    hitChecked = true;
                    Vector3 slamPos = transform.position + new Vector3(facingDirection * 1.8f, -0.35f, 0f);
                    float gY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
                    ProceduralAudio.Play(SoundType.GroundSlam, 0.95f, 0.88f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnForgeLavaBurst(slamPos, 2.4f);
                        ShadowVFXManager.Instance.SpawnBattleDebrisBurst(slamPos, BattleDebrisTheme.VolcanicBasalt, count: 9, spreadForce: 8.0f);
                        // Rushing 3-step molten ground wave forward for heavy volcanic hammer feel!
                        for (int waveStep = 1; waveStep <= 3; waveStep++)
                        {
                            Vector3 wp = new Vector3(transform.position.x + facingDirection * (1.8f + waveStep * 1.45f), gY + 0.65f, 0f);
                            ShadowVFXManager.Instance.SpawnShockwave(wp, molten, 1.45f + waveStep * 0.25f, 0.26f);
                            ShadowVFXManager.Instance.SpawnFireBurst(wp, molten, 5, 0.85f);
                        }
                    }
                    ApplyForgeHammerHitOutcome(heavyDmg, new Vector2(facingDirection * 12.5f, 5.5f), range, isHeavy: true);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private IEnumerator BloodmoonKatanaNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.22f;
            float range = WeaponData != null ? WeaponData.attackRange : 3.2f;
            float elapsed = 0f;
            bool hitChecked = false;
            Color bloodRed = new Color(0.86f, 0.08f, 0.14f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.75f, 1.05f + hitIdx * 0.14f);
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * 4.2f, _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, hitIdx, false);
                _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(1.22f, 0.84f), Mathf.Sin(progress * Mathf.PI));
                _attackTilt = facingDirection * (hitIdx % 2 == 0 ? 18f : -14f) * Mathf.Sin(progress * Mathf.PI);

                if (!hitChecked && progress >= 0.42f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 1.45f, 0.06f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        float ang = hitIdx == 0 ? 32f : (hitIdx == 1 ? -32f : 12f);
                        ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, ang, bloodRed, hitIdx >= 2 ? 2.3f : 1.85f, 0.20f, hitIdx % 2 == 0 ? -90f : 90f);
                        if (hitIdx >= 2)
                        {
                            ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(arcPos, 0.95f);
                        }
                    }
                    Vector2 knock = new Vector2(facingDirection * (hitIdx >= 2 ? 8.2f : 5.2f), hitIdx >= 2 ? 3.5f : 1.8f);
                    CheckMeleeHit(range, damage, knock, false);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator BloodmoonKatanaHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float duration = 0.40f;
            float range = (WeaponData != null ? WeaponData.attackRange : 3.2f) * 1.32f;
            int heavyDmg = WeaponData != null ? WeaponData.heavyDamage : 78;
            float elapsed = 0f;
            bool hitChecked = false;
            Color bloodRed = new Color(0.88f, 0.08f, 0.14f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.92f, 0.88f);
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(facingDirection * 18.5f, 0f);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(progress, 0, true);
                if (ShadowVFXManager.Instance != null && progress < 0.6f && Random.value < 0.5f)
                {
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, new Color(0.54f, 0.012f, 0.012f), 0.18f);
                }

                if (!hitChecked && progress >= 0.46f)
                {
                    hitChecked = true;
                    Vector3 arcPos = transform.position + new Vector3(facingDirection * 1.6f, 0.05f, 0f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCrossSlash(arcPos, facingDirection, bloodRed, 2.75f, 0.28f);
                        ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(arcPos, 1.35f);
                    }
                    CheckMeleeHit(range, heavyDmg, new Vector2(facingDirection * 10.5f, 4.2f), true);
                }
                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private IEnumerator WindTomeNormalAttackRoutine(int hitIdx, int damage)
        {
            state = FighterState.Attack;
            float duration = WeaponData != null ? WeaponData.attackSpeed : 0.25f;
            float elapsed = 0f;
            bool fired = false;

            ProceduralAudio.Play(SoundType.SwingLight, 0.8f, 1.25f + hitIdx * 0.14f);

            // Slight graceful float/glide step
            if (_rb != null && (bossMechanic == null || !bossMechanic.isFlying))
            {
                _rb.linearVelocity = new Vector2(facingDirection * 2.2f, _rb.linearVelocity.y);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, hitIdx, false);
                }
                _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(1.14f, 0.90f), Mathf.Sin(progress * Mathf.PI));
                _attackTilt = facingDirection * 12f * Mathf.Sin(progress * Mathf.PI);

                if (!fired && progress >= 0.35f)
                {
                    fired = true;
                    Vector2 aimDir = GetWindTomeAimDirection();
                    Color jade = new Color(0.31f, 0.89f, 0.93f);

                    if (hitIdx >= 2)
                    {
                        // Hit 3: Dual X-cross crescent wind blades pushing opponent lightly
                        int splitDmg = Mathf.Max(1, Mathf.RoundToInt(damage * 0.55f));
                        Vector2 dirUp = RotateVector2(aimDir, 9f);
                        Vector2 dirDown = RotateVector2(aimDir, -9f);
                        SpawnWindBladeProjectile(dirUp, splitDmg, 17.5f, 0.62f, new Vector2(facingDirection * 7.5f, 3.2f), isPiercing: false, scale: 1.35f);
                        SpawnWindBladeProjectile(dirDown, splitDmg, 17.5f, 0.62f, new Vector2(facingDirection * 7.5f, 3.2f), isPiercing: false, scale: 1.35f);
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnWindLeavesBurst(transform.position + (Vector3)(aimDir * 0.85f), 5, jade);
                        }
                    }
                    else
                    {
                        // Hit 1 & 2: Single crisp crescent wind blade
                        SpawnWindBladeProjectile(aimDir, damage, 16.5f, 0.55f, new Vector2(facingDirection * 4.5f, 1.8f), isPiercing: false, scale: 1.18f);
                    }
                }

                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.Attack) state = FighterState.Idle;
        }

        private IEnumerator WindTomeHeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            float duration = 0.44f;
            float elapsed = 0f;
            bool fired = false;
            Color jade = new Color(0.31f, 0.89f, 0.93f);

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.85f, 1.25f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnWindLeavesBurst(transform.position, 6, jade);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, 0, true);
                }

                if (progress < 0.42f)
                {
                    float u = progress / 0.42f;
                    _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(0.86f, 1.18f), u);
                    _attackTilt = -facingDirection * 18f * u;
                }
                else
                {
                    float u = (progress - 0.42f) / 0.58f;
                    _squashStretch = Vector2.Lerp(new Vector2(1.26f, 0.82f), Vector2.one, u);
                    _attackTilt = Mathf.Lerp(facingDirection * 20f, 0f, u);
                }

                if (!fired && progress >= 0.42f)
                {
                    fired = true;
                    Vector2 aimDir = GetWindTomeAimDirection();
                    int heavyDmg = WeaponData != null ? WeaponData.heavyDamage : 74;

                    // Recoil glide back slightly
                    if (_rb != null && (bossMechanic == null || !bossMechanic.isFlying))
                    {
                        _rb.linearVelocity = new Vector2(-facingDirection * 3.8f, _rb.linearVelocity.y);
                    }

                    SpawnWindBladeProjectile(aimDir, heavyDmg, 19.5f, 0.92f, new Vector2(facingDirection * 11f, 4.8f), isPiercing: true, scale: 1.65f);
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.8f, 1.45f);

                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnWindLeavesBurst(transform.position + (Vector3)(aimDir * 0.9f), 6, jade);
                    }
                }

                yield return null;
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            if (state == FighterState.HeavyAttack) state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private Vector2 GetWindTomeAimDirection()
        {
            if (opponent != null)
            {
                Vector2 diff = opponent.transform.position - transform.position;
                // Aim diagonally down/up if elevated (especially while flying in Ngự Phong Phi Hành)
                if (Mathf.Abs(diff.y) > 0.75f && diff.sqrMagnitude > 0.5f)
                {
                    Vector2 dir = diff.normalized;
                    // Respect facing horizontal sign if enemy is in front
                    if (Mathf.Sign(dir.x) == facingDirection || Mathf.Abs(diff.x) < 1.5f)
                    {
                        return dir;
                    }
                }
            }
            return new Vector2(facingDirection, 0f);
        }

        private void SpawnWindBladeProjectile(Vector2 dir, int damage, float speed, float hitRadius, Vector2 knockback, bool isPiercing, float scale)
        {
            Color jade = new Color(0.18f, 0.96f, 0.92f);
            Color paleCyan = new Color(0.84f, 0.99f, 1.00f);
            Color darkJadeRim = new Color(0.02f, 0.22f, 0.28f, 0.85f);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            // Sleek, crisp crescent matching actual projectile hitRadius (never screen-clogging!)
            float visualScale = scale * 0.82f;

            Vector3 spawnPos = transform.position + (Vector3)(dir * 0.88f);
            GameObject projObj = new GameObject(isPiercing ? "WindCycloneWave" : "WindCrescentBlade");
            projObj.transform.position = spawnPos;
            projObj.transform.localScale = new Vector3(visualScale, visualScale * (isPiercing ? 1.12f : 0.94f), 1f);

            // Layer 0 (Main): Dark-emerald contrast silhouette so wind blades pop sharply over waterfall backdrops
            SpriteRenderer sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSlashCrescent(128);
            sr.color = darkJadeRim;
            sr.sortingOrder = 18;

            // Layer 1: Normalized HDR Jade Wind Blade (Kenney slash_02 normalized from 5.12m -> 1.0m unit size)
            GameObject bladeObj = new GameObject("WindBladeHDR");
            bladeObj.transform.SetParent(projObj.transform, false);
            SpriteRenderer bsr = bladeObj.AddComponent<SpriteRenderer>();
            bsr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("slash_02") ?? ProceduralSprites.GetSlashCrescent(128);
            float bladeNorm = (bsr.sprite != null && bsr.sprite.bounds.size.x > 0.01f) ? (1.15f / bsr.sprite.bounds.size.x) : 1f;
            bladeObj.transform.localScale = Vector3.one * bladeNorm;
            bsr.sharedMaterial = hdrAdd;
            Color bladeCol = GraphicsPipelineBootstrap.ToHDRColor(isPiercing ? paleCyan : jade, 1.38f);
            bladeCol.a = 0.88f;
            bsr.color = bladeCol;
            bsr.sortingOrder = 19;

            // Layer 2: Thin razor-sharp core edge (normalized so it never balloons into a huge white ring)
            GameObject coreObj = new GameObject("WindBladeWhiteCore");
            coreObj.transform.SetParent(projObj.transform, false);
            coreObj.transform.localPosition = new Vector3(0.05f, 0f, 0f);
            SpriteRenderer csr = coreObj.AddComponent<SpriteRenderer>();
            csr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("slash_04") ?? ProceduralSprites.GetSlashCrescent(128);
            float coreNorm = (csr.sprite != null && csr.sprite.bounds.size.x > 0.01f) ? (0.76f / csr.sprite.bounds.size.x) : 1f;
            coreObj.transform.localScale = Vector3.one * coreNorm;
            csr.sharedMaterial = hdrAdd;
            Color coreCol = GraphicsPipelineBootstrap.ToHDRColor(paleCyan, 1.42f);
            coreCol.a = 0.78f;
            csr.color = coreCol;
            csr.sortingOrder = 20;

            // Slim wind ribbon TrailRenderer (replaces stacked orb afterimages for clean combat clarity)
            TrailRenderer tr = projObj.AddComponent<TrailRenderer>();
            tr.time = isPiercing ? 0.14f : 0.085f;
            tr.startWidth = isPiercing ? 0.28f : 0.15f;
            tr.endWidth = 0.02f;
            tr.minVertexDistance = 0.12f;
            tr.sharedMaterial = hdrAdd;
            tr.startColor = GraphicsPipelineBootstrap.ToHDRColor(jade, 1.28f);
            tr.endColor = new Color(jade.r, jade.g, jade.b, 0f);
            tr.sortingOrder = 17;

            // Compact muzzle burst ONLY on Heavy piercing cast (no noisy white puff ring on normal clicks!)
            if (isPiercing && ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(spawnPos, jade, 1.15f, 0.18f);
            }

            CombatProjectile proj = projObj.AddComponent<CombatProjectile>();
            proj.owner = this;
            proj.damage = damage;
            proj.velocity = dir.normalized * speed;
            proj.knockback = knockback;
            proj.isPiercing = isPiercing;
            proj.trailColor = jade;
            proj.hitRadius = hitRadius;
            proj.lifetime = isPiercing ? 0.58f : 0.46f; // ~7.0m - 10.0m effective range
            proj.spawnTrail = false; // TrailRenderer already provides sleek streak without giant orb ghost spam
            proj.manaGainOnHit = WeaponData != null ? WeaponData.manaGainOnHit : 15;
            proj.canBeParried = !isPiercing;
        }

        private static Vector2 RotateVector2(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        // ============================================================
        // STORY / ELITE SKILLS (PLAYER & BOSS)
        // ============================================================

        private IEnumerator ExecuteStorySkillRoutine(SkillData skill)
        {
            switch (skill.id)
            {
                case SkillId.TempestWindCombo:
                    yield return StartCoroutine(ExecuteTempestWindComboRoutine(skill));
                    yield break;
                case SkillId.BloodmoonSwords:
                    yield return StartCoroutine(ExecuteBloodmoonSwordsRoutine(skill));
                    yield break;
                case SkillId.ForgeQuake:
                    yield return StartCoroutine(ExecuteForgeQuakeRoutine(skill));
                    yield break;
                case SkillId.CyberVanguard:
                    yield return StartCoroutine(ExecuteCyberVanguardRoutine(skill));
                    yield break;
                case SkillId.WormholeShift:
                    yield return StartCoroutine(ExecuteWormholeShiftRoutine(skill));
                    yield break;
                case SkillId.ImperialSwordArray:
                    yield return StartCoroutine(ExecuteImperialSwordArrayRoutine(skill));
                    yield break;
                case SkillId.SovereignJudgmentBeam:
                    yield return StartCoroutine(ExecuteSovereignJudgmentBeamRoutine(skill));
                    yield break;
                case SkillId.VoidEclipseDomain:
                    yield return StartCoroutine(ExecuteVoidEclipseDomainRoutine(skill));
                    yield break;
                case SkillId.ChaosRiftCataclysm:
                    yield return StartCoroutine(ExecuteChaosRiftCataclysmRoutine(skill));
                    yield break;
            }

            // Default fallback for unimplemented future steps (Steps 8..12)
            ProceduralAudio.Play(SoundType.EnergyBlast, 0.9f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnBossAuraPulse(transform.position, themeColor, 3.2f, 0.32f);
                ShadowVFXManager.Instance.SpawnCrossSlash(transform.position + new Vector3(facingDirection * 1.4f, 0f, 0f), facingDirection, themeColor, 2.5f, 0.25f);
            }

            if (opponent != null && Vector2.Distance(transform.position, opponent.transform.position) <= 4.5f)
            {
                opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 10f, 5f), this, false);
            }

            yield return new WaitForSeconds(0.15f);
        }

        /// <summary>
        /// Elite 1 Signature Skill — BÍCH THỦY CUỒNG PHONG (TempestWindCombo)
        /// 3-beat Yasuo-inspired wind combo (total 145 dmg = 30 + 40 + 75):
        ///   Beat 1 (0.00 - 0.25s): Thủy Phong Trảm — Dash forward wind slash (30 dmg).
        ///   Beat 2 (0.25 - 0.50s): Nghịch Lưu Cuồng Phong — Rising Emerald Tornado (40 dmg + Airborne 0.65s).
        ///   Beat 3 (0.50 - 1.00s): Thác Đổ Liên Trảm — ONLY triggers if Beat 2 connects!
        ///                          Teleports midair, slashes 3 times (20+20+35 = 75 dmg), slams target down,
        ///                          cleanly ending Airborne with 0.25s recovery (no infinite chain).
        /// </summary>
        private IEnumerator ExecuteTempestWindComboRoutine(SkillData skill)
        {
            Color jade = new Color(0.31f, 0.89f, 0.93f);
            Color ivory = new Color(0.95f, 0.99f, 1f);
            float dmgScale = GetSkillDamageScale(skill);
            int beat1Dmg = Mathf.Max(1, Mathf.RoundToInt(30 * dmgScale));
            int beat2Dmg = Mathf.Max(1, Mathf.RoundToInt(40 * dmgScale));

            if (opponent != null)
            {
                SetFacing(opponent.transform.position.x >= transform.position.x ? 1 : -1);
            }

            // --- BEAT 1: THỦY PHONG TRẢM (0.00s - 0.25s, 30 DMG) ---
            ProceduralAudio.Play(SoundType.Dash, 0.9f, 1.3f);
            ProceduralAudio.Play(SoundType.SwingHeavy, 0.85f, 1.35f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnSlashArc(transform.position + new Vector3(facingDirection * 1.2f, 0.1f, 0f), facingDirection, 25f, jade, 2.4f, 0.22f, -90f);
                ShadowVFXManager.Instance.SpawnWindLeavesBurst(transform.position, 7, jade);
            }

            float dashElapsed = 0f;
            bool beat1Hit = false;
            bool beat1StoryHit = false;
            float savedGrav = _rb != null ? _rb.gravityScale : 3.6f;

            while (dashElapsed < 0.24f)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                dashElapsed += Time.deltaTime;
                if (_rb != null)
                {
                    _rb.linearVelocity = new Vector2(facingDirection * 14.5f, bossMechanic != null && bossMechanic.isFlying ? 0f : _rb.linearVelocity.y);
                }
                if (ShadowVFXManager.Instance != null && Random.value < 0.45f)
                {
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, jade, 0.15f);
                }

                if (!beat1StoryHit && StoryTargetRegistry.TryDamageAtPoint(transform.position + new Vector3(facingDirection * 1.2f, 0f, 0f), 2.1f, beat1Dmg, this))
                {
                    beat1StoryHit = true;
                }

                if (!beat1Hit && opponent != null && !opponent.IsInvulnerable && !opponent.IsDead)
                {
                    float dx = (opponent.transform.position.x - transform.position.x) * facingDirection;
                    float dy = Mathf.Abs(opponent.transform.position.y - transform.position.y);
                    if (dx >= -0.6f && dx <= 3.6f && dy <= 1.85f)
                    {
                        beat1Hit = true;
                        opponent.TakeDamage(beat1Dmg, new Vector2(facingDirection * 4.5f, 2.5f), this, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.9f, 1.25f);
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnImpactFlash(opponent.transform.position, jade, 1.9f);
                        }
                    }
                }
                ClampWithinArenaBounds();
                yield return null;
            }

            // --- BEAT 2: NGHỊCH LƯU CUỒNG PHONG (0.25s - 0.50s, 40 DMG + AIRBORNE 0.65s) ---
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            Vector3 tornadoPos = transform.position + new Vector3(facingDirection * 1.9f, -0.4f, 0f);
            ProceduralAudio.Play(SoundType.WindCyclone, 0.95f, 1.05f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnWindTornado(tornadoPos, 5.4f, 0.52f);
                ShadowVFXManager.Instance.SpawnWindLandingRing(tornadoPos, 2.8f);
            }

            StoryTargetRegistry.TryDamageAtPoint(tornadoPos + Vector3.up * 1.0f, 2.6f, beat2Dmg, this);

            bool beat2Launched = false;
            float beat2Elapsed = 0f;
            while (beat2Elapsed < 0.24f)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                beat2Elapsed += Time.deltaTime;

                if (!beat2Launched && opponent != null && !opponent.IsInvulnerable && !opponent.IsDead)
                {
                    float distX = Mathf.Abs(opponent.transform.position.x - tornadoPos.x);
                    float distY = Mathf.Abs(opponent.transform.position.y - (tornadoPos.y + 1.5f));
                    if (distX <= 2.45f && distY <= 3.1f)
                    {
                        beat2Launched = true;
                        opponent.TakeDamage(beat2Dmg, new Vector2(facingDirection * 2.2f, 13.8f), this, false);
                        opponent.ApplyHitStun(0.65f, new Vector2(facingDirection * 1.8f, 13.8f));
                        ProceduralAudio.Play(SoundType.HitBlunt, 0.95f, 1.2f);
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnStatusText(opponent.transform.position + Vector3.up * 0.6f, "HẤT TUNG!", jade);
                            ShadowVFXManager.Instance.TriggerHitStop(0.055f);
                        }
                    }
                }
                yield return null;
            }

            // If Beat 2 missed, finish cleanly right here (0.50s total)
            if (!beat2Launched || opponent == null || opponent.IsDead)
            {
                yield return new WaitForSeconds(0.10f);
                yield break;
            }

            // --- BEAT 3: THÁC ĐỔ LIÊN TRẢM (0.50s - 1.00s, 75 DMG = 20 + 20 + 35) ---
            float aerialX = GetSafeTeleportX(opponent, 1.15f);
            float aerialY = Mathf.Clamp(opponent.transform.position.y + 0.35f, -1.8f, 7.2f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTeleportEffect(transform.position, jade);
            }
            transform.position = new Vector3(aerialX, aerialY, transform.position.z);
            SetFacing(opponent.transform.position.x >= aerialX ? 1 : -1);
            ProceduralAudio.Play(SoundType.Teleport, 0.9f, 1.35f);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTeleportEffect(transform.position, ivory);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.8f, "THÁC ĐỔ LIÊN TRẢM!", ivory);
            }

            isStoryGravityLocked = true;
            if (_rb != null)
            {
                _rb.gravityScale = 0f;
                _rb.linearVelocity = Vector2.zero;
            }

            int[] aerialSlashDmgs = {
                Mathf.Max(1, Mathf.RoundToInt(20 * dmgScale)),
                Mathf.Max(1, Mathf.RoundToInt(20 * dmgScale)),
                Mathf.Max(1, Mathf.RoundToInt(35 * dmgScale))
            };
            float[] slashAngles = { 40f, -40f, 15f };

            for (int i = 0; i < 3; i++)
            {
                if (opponent == null || opponent.IsDead) break;

                // Keep hovering near target for rapid aerial slices
                Vector3 oppPos = opponent.transform.position;
                Vector3 hoverOffset = new Vector3((i % 2 == 0 ? -1.1f : 1.1f) * facingDirection, 0.25f, 0f);
                transform.position = new Vector3(
                    Mathf.Clamp(oppPos.x + hoverOffset.x, -GetArenaHorizontalLimit(), GetArenaHorizontalLimit()),
                    Mathf.Clamp(oppPos.y + hoverOffset.y, -2.5f, 8.2f),
                    transform.position.z
                );
                SetFacing(oppPos.x >= transform.position.x ? 1 : -1);

                bool isFinalSlam = (i == 2);
                Vector2 knock = isFinalSlam
                    ? new Vector2(facingDirection * 7.5f, -14.5f)
                    : new Vector2(facingDirection * 1.0f, 3.0f);

                opponent.TakeDamage(aerialSlashDmgs[i], knock, this, false);
                ProceduralAudio.Play(isFinalSlam ? SoundType.GroundSlam : SoundType.HitSlash, 0.95f, 1.15f + i * 0.15f);

                if (ShadowVFXManager.Instance != null)
                {
                    if (isFinalSlam)
                    {
                        Vector3 groundImpact = new Vector3(oppPos.x, (Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f) + 0.6f, 0f);
                        ShadowVFXManager.Instance.SpawnCrossSlash(oppPos, facingDirection, jade, 3.1f, 0.30f);
                        ShadowVFXManager.Instance.SpawnWindTempestFinisher(groundImpact, 3.8f);
                        ShadowVFXManager.Instance.TriggerHitStop(0.07f);
                        if (UI.FightHUD.Instance != null)
                        {
                            UI.FightHUD.Instance.TriggerBossImpactFlash(jade, 0.22f);
                        }
                        if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                        {
                            GameManager.Instance.gameCamera.Shake(0.42f, 0.26f);
                            GameManager.Instance.gameCamera.PunchZoom(1.22f);
                        }
                    }
                    else
                    {
                        ShadowVFXManager.Instance.SpawnSlashArc(oppPos, facingDirection, slashAngles[i], i == 0 ? jade : ivory, 2.5f, 0.20f, -100f);
                        ShadowVFXManager.Instance.SpawnWindLeavesBurst(oppPos, 5, jade);
                    }
                }

                yield return new WaitForSeconds(isFinalSlam ? 0.18f : 0.12f);
            }

            // Restore gravity & clean balanced 0.25s recovery (ends Airborne with no infinite chain)
            isStoryGravityLocked = (bossMechanic != null && bossMechanic.isFlying);
            if (_rb != null)
            {
                _rb.gravityScale = isStoryGravityLocked ? 0f : savedGrav;
            }
            yield return new WaitForSeconds(0.22f);
        }

        /// <summary>
        /// Elite 2 Signature Skill — HUYẾT NGUYỆT TỨ KIẾM / VẠN KIẾM QUY TÔNG (BloodmoonSwords)
        /// Detaches 4 crimson floating blades from behind the back and launches them in 4 locked-position
        /// straight-line dashes (high speed 46.0f, no mid-dash steering so targets can dodge, 0.15s pause
        /// to re-lock target position between dashes, 35 dmg/hit capped at 4 hits = 140 dmg),
        /// then returns all 4 swords behind the owner's back.
        /// </summary>
        private IEnumerator ExecuteBloodmoonSwordsRoutine(SkillData skill)
        {
            Color bloodRed = new Color(0.75f, 0.04f, 0.08f);
            if (opponent != null)
            {
                SetFacing(opponent.transform.position.x >= transform.position.x ? 1 : -1);
            }

            ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f, 1.55f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnBloodmoonSmokeSwirl(transform.position, 1.5f);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.75f, "HUYẾT NGUYỆT TỨ KIẾM!", new Color(0.95f, 0.16f, 0.22f));
            }

            Vector3[] spawnPositions = _weaponRenderer != null
                ? _weaponRenderer.GetFloatingBloodSwordWorldPositions()
                : new Vector3[]
                {
                    transform.position + new Vector3(-facingDirection * 0.7f, 0.9f, 0f),
                    transform.position + new Vector3(-facingDirection * 1.0f, 0.35f, 0f),
                    transform.position + new Vector3(-facingDirection * 1.0f, -0.25f, 0f),
                    transform.position + new Vector3(-facingDirection * 0.7f, -0.75f, 0f)
                };

            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetFloatingBloodSwordsVisible(false);
            }

            BloodmoonVolleyTracker tracker = new BloodmoonVolleyTracker
            {
                owner = this,
                remainingSwords = 4,
                maxTotalHits = 4,
                hitsDealt = 0,
                hitInvulnPerPass = 0.35f,
                lastHitTime = -10f
            };

            float[] spreadAngles = { 24f, 8f, -8f, -24f };
            Vector2 baseDir = opponent != null
                ? ((Vector2)(opponent.transform.position - transform.position)).normalized
                : new Vector2(facingDirection, 0f);
            if (baseDir.sqrMagnitude < 0.01f) baseDir = new Vector2(facingDirection, 0f);

            float dmgScale = GetSkillDamageScale(skill);
            int swordHitDmg = Mathf.Max(1, Mathf.RoundToInt(35 * dmgScale));

            // Crisp 0.25s bloodmoon aura windup with trembling floating swords before launch
            ProceduralAudio.Play(SoundType.BloodmoonPulse, 0.85f, 1.08f);
            if (_weaponRenderer != null) _weaponRenderer.SetFloatingBloodSwordsVisible(true);
            float bmWindup = 0f;
            while (bmWindup < 0.25f)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                bmWindup += Time.deltaTime;
                if (_weaponRenderer != null) _weaponRenderer.AnimateSkillCast(SkillId.BloodmoonSwords, Mathf.Clamp01(bmWindup / 0.25f));
                yield return null;
            }
            if (_weaponRenderer != null)
            {
                _weaponRenderer.ResetPosition();
                _weaponRenderer.SetFloatingBloodSwordsVisible(false);
            }

            for (int i = 0; i < 4; i++)
            {
                BloodmoonHomingSword.Spawn(
                    spawnPositions[i],
                    RotateVector2(baseDir, spreadAngles[i]),
                    this,
                    opponent,
                    tracker,
                    damagePerHit: swordHitDmg,
                    swordSpeed: 46.0f,
                    pauseDuration: 0.15f,
                    maxChasePasses: 4,
                    returnSpeed: 22.0f
                );
            }

            yield return new WaitForSeconds(0.10f);
        }

        public void OnBloodmoonVolleyReturned()
        {
            if (_weaponRenderer != null)
            {
                _weaponRenderer.SetFloatingBloodSwordsVisible(true);
            }
        }

        /// <summary>
        /// Elite 3 Signature Skill — CỔ NHAM LIỆT ĐỊA (ForgeQuake)
        /// Beat 1: Crisp orange-red telegraph (0.25s Player / 0.38s Boss) -> molten ground slam
        ///         dealing 95 burst damage (2.6m / 3.2m radius) + light pushback + +1 Thermal Forge stack on hit.
        /// Beat 2: Spawns at most 1 active ForgeLavaZone (2.4m / 2.8m radius, 2.5s duration,
        ///         12 dmg every 0.5s up to 60 dmg + 15% slow while standing inside).
        /// </summary>
        private IEnumerator ExecuteForgeQuakeRoutine(SkillData skill)
        {
            bool isBossCast = bossMechanic != null && bossMechanic.isActive && bossMechanic.mechanicId == BossMechanicId.Elite3_TemperedArmor;
            float windup = isBossCast ? 0.38f : 0.25f;
            float impactRadius = isBossCast ? 3.2f : 2.6f;
            float zoneRadius = isBossCast ? 2.8f : 2.4f;
            float kbMult = isBossCast ? 1.35f : 1.20f;
            float dmgScale = GetSkillDamageScale(skill);
            int impactDmg = Mathf.Max(1, Mathf.RoundToInt(95 * dmgScale));
            int tickDmg = Mathf.Max(1, Mathf.RoundToInt(12 * dmgScale));

            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            Vector3 slamCenter = new Vector3(transform.position.x + facingDirection * 0.9f, groundY + 0.55f, 0f);
            Color moltenOrange = new Color(1.00f, 0.37f, 0.10f);

            // Beat 1 Telegraph
            ProceduralAudio.Play(SoundType.EnergyCharge, 0.85f, 0.72f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(slamCenter, impactRadius, moltenOrange, windup);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.8f, "CỔ NHAM LIỆT ĐỊA!", new Color(1f, 0.72f, 0.18f));
            }

            float elapsed = 0f;
            while (elapsed < windup)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                if (_rb != null) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.8f, _rb.linearVelocity.y);
                if (_weaponRenderer != null) _weaponRenderer.AnimateSkillCast(SkillId.ForgeQuake, Mathf.Clamp01(elapsed / windup));
                yield return null;
            }
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();

            // Beat 1 Impact Slam
            ProceduralAudio.Play(SoundType.ForgeAnvil, 0.95f, 0.86f);
            ProceduralAudio.Play(SoundType.GroundSlam, 1.0f, 0.80f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnForgeLavaBurst(slamCenter, impactRadius);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(slamCenter, BattleDebrisTheme.VolcanicBasalt, count: 10, spreadForce: 8.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(slamCenter, BattleDebrisTheme.VolcanicBasalt, width: impactRadius * 1.15f, duration: 4.2f);
                ShadowVFXManager.Instance.TriggerHitStop(0.06f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(moltenOrange, 0.24f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.45f, 0.28f);
            }

            StoryTargetRegistry.TryDamageAtPoint(slamCenter, impactRadius + 0.45f, impactDmg, this);

            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(targets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                bool addedHeat = false;
                for (int ti = 0; ti < targets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = targets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    float d = Vector2.Distance(slamCenter, tgt.transform.position);
                    if (d <= impactRadius + 0.45f)
                    {
                        hits++;
                        float pushDir = tgt.transform.position.x >= slamCenter.x ? 1f : -1f;
                        tgt.TakeDamage(impactDmg, new Vector2(pushDir * 8.5f * kbMult, 5.2f), this, false);
                        if (!addedHeat && weaponType == WeaponType.ForgeHammer)
                        {
                            addedHeat = true;
                            AddForgeHeatStack(1);
                        }
                    }
                }
            }

            // Beat 2: Spawn max 1 ForgeLavaZone per owner (3.0s, 12 dmg / 0.5s, 15% slow, high-visibility molten pool)
            ForgeLavaZone.SpawnOrReplace(slamCenter, zoneRadius, duration: 3.0f, tickInterval: 0.5f, tickDamage: tickDmg, owner: this, target: opponent);

            // Beat 3 (V3 Anti-Platform-Camping Upgrade!): 3 Towering Vertical Magma Eruption Geysers (8.5m tall!)
            // Cuts cleanly through ALL 5 platforms on VolcanicCanyon (1 targets opponent X directly + 2 flank ±4.8m)!
            int geyserDmg = Mathf.Max(1, Mathf.RoundToInt((isBossCast ? 55 : 48) * dmgScale));
            StartCoroutine(ExecuteForgeMagmaGeysersRoutine(slamCenter.x, groundY, geyserDmg, kbMult));

            yield return new WaitForSeconds(0.16f);
        }

        private IEnumerator ExecuteForgeMagmaGeysersRoutine(float slamX, float groundY, int geyserDmg, float kbMult)
        {
            float halfW = GetArenaHorizontalLimit() - 1.2f;
            float targetX = opponent != null && !opponent.IsDead
                ? Mathf.Clamp(opponent.transform.position.x, -halfW, halfW)
                : Mathf.Clamp(slamX + facingDirection * 3.8f, -halfW, halfW);

            float[] geyserXs = new float[]
            {
                targetX,
                Mathf.Clamp(targetX - 4.8f, -halfW, halfW),
                Mathf.Clamp(targetX + 4.8f, -halfW, halfW)
            };
            float geyserHeight = 8.5f;
            float geyserWidth = 2.1f;
            float telegraphDur = 0.45f;
            float floorY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : (groundY + 0.65f);

            // 1. Crisp 0.45s Vertical Telegraph Beams stretching from floor past all 5 platforms
            if (ShadowVFXManager.Instance != null)
            {
                for (int i = 0; i < geyserXs.Length; i++)
                {
                    ShadowVFXManager.Instance.SpawnVerticalMagmaTelegraph(new Vector3(geyserXs[i], floorY, 0f), geyserHeight, geyserWidth, telegraphDur);
                }
            }

            float wait = 0f;
            while (wait < telegraphDur)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                if (IsDead || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting)) yield break;
                wait += Time.deltaTime;
                yield return null;
            }
            if (IsDead || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting)) yield break;

            // 2. Simultaneous Towering Vertical Magma Eruption!
            ProceduralAudio.Play(SoundType.EnergyBlast, 0.92f, 0.68f);
            ProceduralAudio.Play(SoundType.GroundSlam, 0.85f, 1.05f);
            if (ShadowVFXManager.Instance != null)
            {
                for (int i = 0; i < geyserXs.Length; i++)
                {
                    ShadowVFXManager.Instance.SpawnForgeMagmaGeyser(new Vector3(geyserXs[i], floorY, 0f), geyserHeight, geyserWidth, 0.65f);
                }
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.38f, 0.24f);
            }

            // Vertical column damage check (hits targets on ANY elevated platform; capped at 1 geyser hit per target!)
            var targets = new System.Collections.Generic.List<FighterController>(4);
            GetActiveHostileTargets(targets);
            for (int ti = 0; ti < targets.Count; ti++)
            {
                FighterController tgt = targets[ti];
                if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                Vector3 tp = tgt.transform.position;
                if (tp.y < floorY - 0.8f || tp.y > floorY + geyserHeight + 0.4f) continue;

                for (int g = 0; g < geyserXs.Length; g++)
                {
                    if (Mathf.Abs(tp.x - geyserXs[g]) <= geyserWidth * 0.56f)
                    {
                        float pushDir = tp.x >= geyserXs[g] ? 1f : -1f;
                        tgt.TakeDamage(geyserDmg, new Vector2(pushDir * 6.5f * kbMult, 11.2f), this, false);
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnImpactFlash(tp, new Color(1f, 0.55f, 0.12f), 2.1f);
                        }
                        break; // Max 1 geyser hit per target per cast
                    }
                }
            }
        }

        /// <summary>
        /// Elite 4 Signature Skill — CẬN VỆ QUANG TỬ (CyberVanguard)
        /// Max range 9.0f, 3 phases (total 165 dmg = 35 + 35 + 95):
        ///   Phase 1 (0.00-0.45s): Summon 2 flanking Hologram Drones (±3.4, +1.2) + 2.0f radar lock zone (NO slow!).
        ///                         Caster is free to move after castTime.
        ///   Phase 2 (0.45-0.85s): Drones dash diagonally inward at 18f (35 dmg each, parriable + 20% slow 0.35s on hit).
        ///   Phase 3 (0.85-1.20s): Synchronized Laser Grid blast (2.0f radius, 95 dmg, unparriable + knockback).
        /// </summary>
        private IEnumerator ExecuteCyberVanguardRoutine(SkillData skill)
        {
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Vector3 lockTarget = transform.position + new Vector3(facingDirection * 4.5f, 0f, 0f);
            if (opponent != null)
            {
                Vector3 diff = opponent.transform.position - transform.position;
                if (diff.magnitude > 9.0f)
                {
                    lockTarget = transform.position + diff.normalized * 9.0f;
                }
                else
                {
                    lockTarget = opponent.transform.position;
                }
                SetFacing(lockTarget.x >= transform.position.x ? 1 : -1);
            }

            float halfW = GetArenaHorizontalLimit();
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            lockTarget.x = Mathf.Clamp(lockTarget.x, -halfW + 1.0f, halfW - 1.0f);
            lockTarget.y = Mathf.Max(lockTarget.y, groundY + 0.95f);

            ProceduralAudio.Play(SoundType.CyberScan, 0.92f, 1.10f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnDigitalShards(transform.position, neonCyan, 8);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.85f, "CẬN VỆ QUANG TỬ!", neonCyan);
            }

            CyberVanguardController.Spawn(lockTarget, this, opponent, GetSkillDamageScale(skill));
            yield return new WaitForSeconds(0.08f);
        }

        /// <summary>
        /// Elite 5 Signature Skill — TINH KHÔNG LỖ SÂU (WormholeShift)
        /// Opens 1 persistent pair of cosmic Wormhole Portals (Portal A at departure, Portal B beside target)
        /// lasting 7.0s (max 1 active pair per caster). Teleports caster instantly to Portal B dealing 105
        /// spatial shockwave damage. Both fighters share a per-pair 3.0s transit cooldown after each warp
        /// (the initial skill-cast teleport does not trigger the 3.0s pair cooldown).
        /// </summary>
        private IEnumerator ExecuteWormholeShiftRoutine(SkillData skill)
        {
            Vector3 portalAPos = transform.position;
            Vector3 portalBPos = transform.position + new Vector3(facingDirection * 4.5f, 0f, 0f);
            if (opponent != null)
            {
                float destX = GetSafeTeleportX(opponent, 1.65f);
                float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
                portalBPos = new Vector3(destX, Mathf.Max(opponent.transform.position.y, groundY + 1.05f), 0f);
            }

            CosmicWormholePair.SpawnOrReplace(portalAPos, portalBPos, duration: 7.0f, owner: this);

            ProceduralAudio.Play(SoundType.WormholeWarp, 0.95f, 1.05f);
            transform.position = new Vector3(portalBPos.x, portalBPos.y, transform.position.z);
            if (opponent != null)
            {
                SetFacing(opponent.transform.position.x >= transform.position.x ? 1 : -1);
            }

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCosmicStarBurst(portalAPos, new Color(0.60f, 0.85f, 1.00f), 8, 1.8f);
                ShadowVFXManager.Instance.SpawnCosmicStarBurst(portalBPos, new Color(0.96f, 0.72f, 0.25f), 12, 2.4f);
                ShadowVFXManager.Instance.SpawnStatusText(portalBPos + Vector3.up * 0.8f, "TINH KHÔNG LỖ SÂU!", new Color(0.75f, 0.90f, 1.00f));
            }

            int dmg = skill != null ? skill.damage : 105;
            StoryTargetRegistry.TryDamageAtPoint(portalBPos, 2.5f, dmg, this);
            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(targets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < targets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = targets[ti];
                    if (tgt != null && !tgt.IsDead && !tgt.IsInvulnerable && Vector2.Distance(portalBPos, tgt.transform.position) <= 2.45f)
                    {
                        hits++;
                        float pushDir = tgt.transform.position.x >= portalBPos.x ? 1f : -1f;
                        tgt.TakeDamage(dmg, new Vector2(pushDir * 8.5f, 4.2f), this, false);
                        if (hits == 1) ProceduralAudio.Play(SoundType.HitBlunt, 0.9f, 1.25f);
                    }
                }
            }

            yield return new WaitForSeconds(0.10f);
        }

        /// <summary>
        /// Final Boss Phase 1 Skill — THIÊN KIẾM HOÀNG QUYỀN (ImperialSwordArray)
        /// Summons 5 Golden Light Swords in an arc high above, 0.48s sightline telegraph,
        /// fires staggered (0.10s apart, 25 dmg each capped at 3 direct hits), impales floor for 2.0s (12 dmg barrier).
        /// </summary>
        private IEnumerator ExecuteImperialSwordArrayRoutine(SkillData skill)
        {
            Color royalGold = new Color(1.00f, 0.84f, 0.24f);
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            float halfW = GetArenaHorizontalLimit() - 1.5f;
            Vector3 targetBase = opponent != null ? opponent.transform.position : (transform.position + new Vector3(facingDirection * 6f, 0f, 0f));

            ProceduralAudio.Play(SoundType.RoyalThunder, 0.88f, 1.12f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnRoyalDecreePulse(transform.position, royalGold, 4.2f);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 1.1f, "THIÊN KIẾM HOÀNG QUYỀN!", royalGold);
            }

            ImperialSwordVolleyTracker tracker = new ImperialSwordVolleyTracker { maxDirectHits = GetMaxMultiTargetHits(), directHitsDealt = 0 };
            for (int i = 0; i < 5; i++)
            {
                float offset = (i - 2) * 2.6f;
                Vector3 skyPos = new Vector3(Mathf.Clamp(targetBase.x + offset * 1.15f, -halfW, halfW), groundY + 10.5f + (2 - Mathf.Abs(i - 2)) * 0.8f, 0f);
                Vector3 floorPos = new Vector3(Mathf.Clamp(targetBase.x + offset, -halfW, halfW), groundY + 0.65f, 0f);
                ImperialSwordEntity.Spawn(skyPos, floorPos, telegraphDelay: 0.48f + i * 0.10f, owner: this, target: opponent, tracker: tracker);
            }

            yield return new WaitForSeconds(0.22f);
        }

        /// <summary>
        /// Final Boss Phase 2 Skill — HỖN MANG NHẬT THỰC (VoidEclipseDomain)
        /// Fast 3-beat 1.65s ultimate combining Cổ Võ + Cyber + Tinh Tú:
        ///   Beat 1 (0.00-0.45s): Pull 5.5m + twin shadow clones slash (30 dmg).
        ///   Beat 2 (0.45-1.10s): Levitate + Giant Void Eclipse Halo + 5 Astral Meteors + 2 Cyber Lasers (42 dmg, max 2 hits).
        ///   Beat 3 (1.10-1.65s): Diagonal dive slam (68 dmg + launch) -> opens 1.4s Ảnh Tâm Ngọc Phản Phệ!
        /// </summary>
        private IEnumerator ExecuteVoidEclipseDomainRoutine(SkillData skill)
        {
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color voidPurple = new Color(0.58f, 0.14f, 0.96f);
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            float halfW = GetArenaHorizontalLimit() - 2.0f;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 1.25f, "HỖN MANG NHẬT THỰC!", voidCrimson);
            }

            // --- BEAT 1 (0.00 - 0.45s): Phong Ấn Thái Cổ (Pull + Twin Shadow Clones, 40 dmg) ---
            ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 0.72f);
            {
                var pullTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(pullTargets);
                for (int ti = 0; ti < pullTargets.Count; ti++)
                {
                    FighterController tgt = pullTargets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    Vector3 toBoss = transform.position - tgt.transform.position;
                    if (toBoss.magnitude <= 5.5f && toBoss.magnitude > 1.2f)
                    {
                        Rigidbody2D orb = tgt.GetComponent<Rigidbody2D>();
                        if (orb != null) orb.linearVelocity = new Vector2(Mathf.Sign(toBoss.x) * 11.5f, 2.5f);
                    }
                }
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, voidPurple, 5.5f, 0.30f);
            }
            yield return new WaitForSeconds(0.28f);

            {
                var slashTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(slashTargets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < slashTargets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = slashTargets[ti];
                    if (tgt == null || tgt.IsDead) continue;
                    Vector3 oppPos = tgt.transform.position;
                    if (Vector2.Distance(transform.position, oppPos) <= 6.2f)
                    {
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnCrossSlash(oppPos, 1, voidCrimson, 3.0f, 0.24f);
                            if (hits == 0)
                            {
                                ShadowVFXManager.Instance.SpawnAfterimage(oppPos + Vector3.left * 1.6f, Quaternion.identity, Vector3.one * 1.3f, voidPurple, 0.28f);
                                ShadowVFXManager.Instance.SpawnAfterimage(oppPos + Vector3.right * 1.6f, Quaternion.identity, Vector3.one * 1.3f, voidCrimson, 0.28f);
                            }
                        }
                        if (!tgt.IsInvulnerable)
                        {
                            hits++;
                            tgt.TakeDamage(40, new Vector2(facingDirection * 4f, 3f), this, false);
                        }
                    }
                }
                if (hits > 0) ProceduralAudio.Play(SoundType.HitSlash, 0.9f, 0.85f);
            }

            // --- BEAT 2 (0.45 - 1.10s): Nhật Thực Tam Giới (5 Meteors + 2 Cyber Lasers, 54 dmg, max 2 hits) ---
            Vector3 hoverPos = new Vector3(Mathf.Clamp(transform.position.x, -halfW * 0.5f, halfW * 0.5f), groundY + 6.4f, 0f);
            float savedGrav = _rb != null ? _rb.gravityScale : 3.6f;
            isStoryGravityLocked = true;
            if (_rb != null)
            {
                _rb.gravityScale = 0f;
                _rb.linearVelocity = Vector2.zero;
            }
            transform.position = hoverPos;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnVoidEclipseHalo(hoverPos, 0.75f);
            }
            ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 1.2f);

            Vector3 targetSnapshot = opponent != null ? opponent.transform.position : new Vector3(0f, groundY + 1.0f, 0f);
            Vector3[] meteorImpacts = new Vector3[5];
            for (int i = 0; i < 5; i++)
            {
                float mx = Mathf.Clamp(targetSnapshot.x + (i - 2) * 3.0f, -halfW, halfW);
                meteorImpacts[i] = new Vector3(mx, groundY + 0.7f, 0f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnTelegraphCircle(meteorImpacts[i], 1.55f, voidCrimson, 0.45f);
                }
            }
            // 2 criss-cross Cyber Laser sightlines
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCyberScanBeam(hoverPos, targetSnapshot + Vector3.left * 2.5f, 0.45f);
                ShadowVFXManager.Instance.SpawnCyberScanBeam(hoverPos, targetSnapshot + Vector3.right * 2.5f, 0.45f);
            }

            yield return new WaitForSeconds(0.45f);

            {
                var b2Targets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(b2Targets);
                var hitsPerTarget = new System.Collections.Generic.Dictionary<FighterController, int>();
                ProceduralAudio.Play(SoundType.EnergyBlast, 1.0f, 0.82f);
                for (int i = 0; i < 5; i++)
                {
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCosmicStarBurst(meteorImpacts[i], voidCrimson, 7, 1.8f);
                    }
                    for (int ti = 0; ti < b2Targets.Count; ti++)
                    {
                        FighterController tgt = b2Targets[ti];
                        if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                        hitsPerTarget.TryGetValue(tgt, out int th);
                        if (th < 2 && Vector2.Distance(meteorImpacts[i], tgt.transform.position) <= 1.8f)
                        {
                            hitsPerTarget[tgt] = th + 1;
                            tgt.TakeDamage(54, new Vector2(0f, 4.5f), this, false);
                        }
                    }
                }
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnCyberLaserGridBlast(targetSnapshot, 2.3f);
                }
                for (int ti = 0; ti < b2Targets.Count; ti++)
                {
                    FighterController tgt = b2Targets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    hitsPerTarget.TryGetValue(tgt, out int th);
                    if (th < 2 && Vector2.Distance(targetSnapshot, tgt.transform.position) <= 2.3f)
                    {
                        hitsPerTarget[tgt] = th + 1;
                        tgt.TakeDamage(54, new Vector2(facingDirection * 6f, 4f), this, false);
                    }
                }
            }

            yield return new WaitForSeconds(0.18f);

            // --- BEAT 3 (1.10 - 1.65s): Phán Quyết Ảnh Tâm Ngọc (Diagonal Dive Slam, 68 dmg + Launch) ---
            Vector3 diveDest = new Vector3(
                opponent != null ? Mathf.Clamp(opponent.transform.position.x, -halfW, halfW) : 0f,
                groundY + 1.25f,
                0f
            );
            float diveT = 0f;
            while (diveT < 0.24f)
            {
                while (Time.timeScale == 0f) yield return null;
                diveT += Time.deltaTime;
                transform.position = Vector3.Lerp(hoverPos, diveDest, Mathf.Clamp01(diveT / 0.24f));
                yield return null;
            }
            transform.position = diveDest;
            isStoryGravityLocked = false;
            if (_rb != null) _rb.gravityScale = savedGrav;

            ProceduralAudio.Play(SoundType.VoidCataclysm, 0.96f, 0.98f);
            ProceduralAudio.Play(SoundType.GroundSlam, 0.95f, 0.65f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnChaosVoidExplosion(diveDest, 6.8f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(diveDest, isVoidPhase: true, count: 14, spreadForce: 10.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(diveDest, isVoidPhase: true, width: 4.8f, duration: 5.8f);
                ShadowVFXManager.Instance.TriggerHitStop(0.085f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(0.95f, 0.14f, 0.45f), 0.34f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.60f, 0.38f);
                GameManager.Instance.gameCamera.PunchZoom(1.34f);
            }

            {
                var diveTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(diveTargets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < diveTargets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = diveTargets[ti];
                    if (tgt != null && !tgt.IsDead && !tgt.IsInvulnerable && Vector2.Distance(diveDest, tgt.transform.position) <= 4.3f)
                    {
                        hits++;
                        float pushDir = tgt.transform.position.x >= diveDest.x ? 1f : -1f;
                        tgt.TakeDamage(88, new Vector2(pushDir * 12f, 12f), this, false);
                    }
                }
            }

            // Opens 1.4s Ảnh Tâm Ngọc Phản Phệ punish window!
            if (bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.TriggerVoidBacklashWindow();
            }

            yield return new WaitForSeconds(0.18f);
        }

        /// <summary>
        /// Final Boss Phase 1 Skill 2 — LONG UY PHÁN QUYẾT (SovereignJudgmentBeam)
        /// Plants scepter, aims a 0.50s golden-crimson hallway sightline, fires a 14.5m horizontal
        /// Royal Judgment Beam (65 dmg) followed by 3 advancing golden floor eruptions (40 dmg each, max 2 extra hits)
        /// shattering marble floor into temporary bouncing rubble & glowing craters.
        /// Counter-play: Jump onto side platforms or Dash i-frame vertically/through Boss during 0.50s telegraph!
        /// </summary>
        private IEnumerator ExecuteSovereignJudgmentBeamRoutine(SkillData skill)
        {
            Color royalGold = new Color(1.00f, 0.84f, 0.24f);
            Color imperialCrimson = new Color(0.95f, 0.22f, 0.18f);
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;

            if (opponent != null)
            {
                SetFacing(opponent.transform.position.x >= transform.position.x ? 1 : -1);
            }

            Vector3 beamOrigin = new Vector3(transform.position.x + facingDirection * 0.9f, transform.position.y + 0.1f, 0f);
            Vector3 beamCenter = beamOrigin + new Vector3(facingDirection * 7.25f, 0f, 0f);

            ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 0.88f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnRoyalDecreePulse(transform.position, royalGold, 4.4f);
                ShadowVFXManager.Instance.SpawnTelegraphZone(beamCenter, new Vector2(14.5f, 1.85f), imperialCrimson, 0.50f);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 1.15f, "LONG UY PHÁN QUYẾT!", royalGold);
            }

            float elapsed = 0f;
            while (elapsed < 0.50f)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                if (_rb != null) _rb.linearVelocity = new Vector2(_rb.linearVelocity.x * 0.8f, _rb.linearVelocity.y);
                if (_weaponRenderer != null) _weaponRenderer.AnimateSkillCast(SkillId.SovereignJudgmentBeam, Mathf.Clamp01(elapsed / 0.50f));
                yield return null;
            }
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();

            // Fire horizontal Sovereign Judgment Beam (65 dmg)
            ProceduralAudio.Play(SoundType.DragonBeam, 1.0f, 0.95f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnImperialJudgmentBeam(beamOrigin, facingDirection, 14.5f, 0.44f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(royalGold, 0.28f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.45f, 0.28f);
            }

            {
                var beamTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(beamTargets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < beamTargets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = beamTargets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    float dx = (tgt.transform.position.x - beamOrigin.x) * facingDirection;
                    float dy = Mathf.Abs(tgt.transform.position.y - beamOrigin.y);
                    if (dx >= -0.4f && dx <= 14.6f && dy <= 1.45f)
                    {
                        hits++;
                        tgt.TakeDamage(65, new Vector2(facingDirection * 11f, 4.5f), this, false);
                    }
                }
            }

            // 3 advancing golden floor eruptions (40 dmg each, capped at 2 extra hits per player) + marble rubble & craters!
            var pillarHitsByTarget = new System.Collections.Generic.Dictionary<FighterController, int>();
            float halfW = GetArenaHorizontalLimit() - 1.5f;
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.11f);
                float px = Mathf.Clamp(beamOrigin.x + facingDirection * (3.2f + i * 3.6f), -halfW, halfW);
                Vector3 pillarPos = new Vector3(px, groundY + 0.75f, 0f);
                ProceduralAudio.Play(SoundType.GroundSlam, 0.85f, 0.95f + i * 0.08f);

                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnEnergyPillar(pillarPos, royalGold, 5.2f, 0.34f);
                    ShadowVFXManager.Instance.SpawnBattleDebrisBurst(pillarPos, isVoidPhase: false, count: 6, spreadForce: 7.5f);
                    ShadowVFXManager.Instance.SpawnFloorCrater(pillarPos, isVoidPhase: false, width: 3.2f, duration: 4.8f);
                }

                var pTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(pTargets);
                for (int ti = 0; ti < pTargets.Count; ti++)
                {
                    FighterController tgt = pTargets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    pillarHitsByTarget.TryGetValue(tgt, out int ph);
                    if (ph < 2 && Mathf.Abs(tgt.transform.position.x - px) <= 1.65f && tgt.transform.position.y <= groundY + 4.4f)
                    {
                        pillarHitsByTarget[tgt] = ph + 1;
                        tgt.TakeDamage(40, new Vector2(facingDirection * 7.5f, 7.5f), this, false);
                    }
                }
            }

            yield return new WaitForSeconds(0.14f);
        }

        /// <summary>
        /// Final Boss Phase 2 Skill 2 — HƯ KHÔNG ĐOẠN GIỚI (ChaosRiftCataclysm)
        /// 3 rapid blink-slashes weaving a glowing purple-crimson spatial triangle around the player
        /// (38 dmg each, max 2 slash hits = 76 dmg), then after 0.38s warning detonates all 3 rifts
        /// simultaneously (115 dmg + launch + bouncing void rubble & craters), then opens 1.4s Backlash!
        /// Counter-play: Parry a blink cut OR Dash cleanly out of the triangle core during the 0.38s rift hum!
        /// </summary>
        private IEnumerator ExecuteChaosRiftCataclysmRoutine(SkillData skill)
        {
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);
            Color voidPurple = new Color(0.58f, 0.14f, 0.96f);
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;
            float halfW = GetArenaHorizontalLimit() - 2.0f;

            Vector3 anchor = opponent != null ? opponent.transform.position : transform.position + new Vector3(facingDirection * 4f, 0f, 0f);
            anchor.x = Mathf.Clamp(anchor.x, -halfW + 3.0f, halfW - 3.0f);
            anchor.y = Mathf.Max(anchor.y, groundY + 1.25f);

            ProceduralAudio.Play(SoundType.EnergyCharge, 0.95f, 1.15f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 1.2f, "HƯ KHÔNG ĐOẠN GIỚI!", voidCrimson);
                ShadowVFXManager.Instance.SpawnTelegraphCircle(anchor, 3.6f, voidPurple, 0.40f);
            }

            float riftWindup = 0f;
            while (riftWindup < 0.40f)
            {
                while (Time.timeScale == 0f) yield return null;
                riftWindup += Time.deltaTime;
                if (_weaponRenderer != null) _weaponRenderer.AnimateSkillCast(SkillId.ChaosRiftCataclysm, Mathf.Clamp01(riftWindup / 0.40f));
                yield return null;
            }
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();

            // 3 triangle vertices around the anchor point
            Vector3 pA = new Vector3(Mathf.Clamp(anchor.x - 3.4f, -halfW, halfW), groundY + 1.25f, 0f);
            Vector3 pB = new Vector3(Mathf.Clamp(anchor.x + 3.4f, -halfW, halfW), groundY + 1.25f, 0f);
            Vector3 pC = new Vector3(anchor.x, groundY + 4.3f, 0f);
            Vector3[] verts = { pA, pC, pB, pA };

            float savedGrav = _rb != null ? _rb.gravityScale : 3.6f;
            isStoryGravityLocked = true;
            if (_rb != null)
            {
                _rb.gravityScale = 0f;
                _rb.linearVelocity = Vector2.zero;
            }

            var slashHitsByTarget = new System.Collections.Generic.Dictionary<FighterController, int>();
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = verts[i];
                Vector3 to = verts[i + 1];
                transform.position = new Vector3(to.x, to.y, transform.position.z);
                SetFacing(anchor.x >= to.x ? 1 : -1);

                ProceduralAudio.Play(SoundType.Teleport, 0.88f, 1.20f + i * 0.14f);
                ProceduralAudio.Play(SoundType.SwingHeavy, 0.85f, 1.15f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnChaosRiftSlashLine(from, to, 0.68f);
                    ShadowVFXManager.Instance.SpawnTriRealmWeaponSlash((from + to) * 0.5f, facingDirection, i * 45f, 2.5f);
                }

                var segTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(segTargets);
                for (int ti = 0; ti < segTargets.Count; ti++)
                {
                    FighterController tgt = segTargets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    slashHitsByTarget.TryGetValue(tgt, out int sh);
                    if (sh < 2 && Vector2.Distance((from + to) * 0.5f, tgt.transform.position) <= 2.9f)
                    {
                        slashHitsByTarget[tgt] = sh + 1;
                        tgt.TakeDamage(38, new Vector2(facingDirection * 4.5f, 2.5f), this, true);
                    }
                }
                yield return new WaitForSeconds(0.14f);
            }

            // Land near triangle side and detonate all 3 spatial rifts after 0.38s crisp warning!
            isStoryGravityLocked = false;
            if (_rb != null) _rb.gravityScale = savedGrav;
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(anchor, 3.6f, voidCrimson, 0.38f);
            }
            yield return new WaitForSeconds(0.38f);

            ProceduralAudio.Play(SoundType.VoidCataclysm, 1.0f, 0.88f);
            ProceduralAudio.Play(SoundType.GroundSlam, 0.95f, 0.62f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnChaosVoidExplosion(anchor, 7.6f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(anchor, isVoidPhase: true, count: 16, spreadForce: 11.0f);
                ShadowVFXManager.Instance.SpawnFloorCrater(anchor, isVoidPhase: true, width: 5.2f, duration: 6.0f);
                ShadowVFXManager.Instance.TriggerHitStop(0.09f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(voidCrimson, 0.36f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.64f, 0.42f);
                GameManager.Instance.gameCamera.PunchZoom(1.36f);
            }

            {
                var detTargets = new System.Collections.Generic.List<FighterController>(4);
                GetActiveHostileTargets(detTargets);
                int hits = 0;
                int maxHits = GetMaxMultiTargetHits();
                for (int ti = 0; ti < detTargets.Count && hits < maxHits; ti++)
                {
                    FighterController tgt = detTargets[ti];
                    if (tgt != null && !tgt.IsDead && !tgt.IsInvulnerable && Vector2.Distance(anchor, tgt.transform.position) <= 3.75f)
                    {
                        hits++;
                        float pushDir = tgt.transform.position.x >= anchor.x ? 1f : -1f;
                        tgt.TakeDamage(115, new Vector2(pushDir * 13f, 11f), this, false);
                    }
                }
            }

            // Opens 1.4s Ảnh Tâm Ngọc Phản Phệ counter-play punish window!
            if (bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.TriggerVoidBacklashWindow();
            }

            yield return new WaitForSeconds(0.16f);
        }
    }

    // ============================================================
    // ELITE 5 HELPERS: TARGET REGISTRY, BOOMERANG, WORMHOLE, GRAVITY, EVENT HORIZON, TWIN & PILLARS
    // ============================================================

    public interface IStoryDamageable
    {
        Vector3 WorldPosition { get; }
        float HitRadius { get; }
        bool CanBeDamaged { get; }
        void ApplyStoryDamage(int damage, FighterController attacker);
    }

    public static class StoryTargetRegistry
    {
        private static readonly System.Collections.Generic.List<IStoryDamageable> _targets =
            new System.Collections.Generic.List<IStoryDamageable>();

        public static void Register(IStoryDamageable t)
        {
            if (t != null && !_targets.Contains(t)) _targets.Add(t);
        }

        public static void Unregister(IStoryDamageable t)
        {
            _targets.Remove(t);
        }

        public static bool TryDamageMelee(FighterController attacker, float range, int damage)
        {
            if (attacker == null || (attacker.playerId != PlayerId.Player1 && !attacker.isRaidPlayer) || _targets.Count == 0) return false;
            bool hitAny = false;
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                IStoryDamageable t = _targets[i];
                if (t == null || !t.CanBeDamaged) continue;
                float dist = Vector2.Distance(attacker.transform.position, t.WorldPosition);
                bool inFront = (attacker.facingDirection > 0 && t.WorldPosition.x >= attacker.transform.position.x - 0.6f)
                            || (attacker.facingDirection < 0 && t.WorldPosition.x <= attacker.transform.position.x + 0.6f);
                if (dist <= range + t.HitRadius && inFront)
                {
                    t.ApplyStoryDamage(damage, attacker);
                    hitAny = true;
                }
            }
            return hitAny;
        }

        public static bool TryDamageAtPoint(Vector3 pos, float radius, int damage, FighterController attacker)
        {
            if (attacker == null || (attacker.playerId != PlayerId.Player1 && !attacker.isRaidPlayer) || _targets.Count == 0) return false;
            bool hitAny = false;
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                IStoryDamageable t = _targets[i];
                if (t == null || !t.CanBeDamaged) continue;
                if (Vector2.Distance(pos, t.WorldPosition) <= radius + t.HitRadius)
                {
                    t.ApplyStoryDamage(damage, attacker);
                    hitAny = true;
                }
            }
            return hitAny;
        }

        public static void ClearAllElite5Entities()
        {
            _targets.Clear();
            CelestialBoomerangProjectile.ClearAll();
            CosmicWormholePair.ClearAll();
            AstralAnomalyField.ClearAll();
            AstralSingularityZone.ClearAll();
            EventHorizonProjectile.ClearAll();
            AstralTwinEntity.ClearAll();
            AstralAncientPillar.ClearAll();
        }

        public static void ClearAllFinalBossEntities()
        {
            ImperialSwordEntity.ClearAll();
            ShadowEchoSlash.ClearAll();
            ChaosLaserWall.ClearAll();
        }

        public static void AppendAllRaidEntitySnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            if (list == null) return;
            AstralAncientPillar.AppendSnapshots(list);
            AstralTwinEntity.AppendSnapshots(list);
            ForgeLavaZone.AppendSnapshots(list);
            ChaosLaserWall.AppendSnapshots(list);
            ImperialSwordEntity.AppendSnapshots(list);
            CosmicWormholePair.AppendSnapshots(list);
            BloodmoonHomingSword.AppendSnapshots(list);
            AstralAnomalyField.AppendSnapshots(list);
            EventHorizonProjectile.AppendSnapshots(list);
        }
    }

    public class ImperialSwordVolleyTracker
    {
        public int maxDirectHits = 3;
        public int directHitsDealt = 0;
    }

    /// <summary>
    /// Golden Light Sword summoned by Final Boss Phase 1 (ImperialSwordArray).
    /// Displays sightline telegraph -> strikes down (25 dmg, max 3 direct hits/volley) ->
    /// impales floor for 2.0s as a golden barrier (12 dmg + pushback on touch; Dash passes through).
    /// </summary>
    public class ImperialSwordEntity : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<ImperialSwordEntity> _active =
            new System.Collections.Generic.List<ImperialSwordEntity>();

        private Vector3 _skyPos;
        private Vector3 _floorPos;
        private float _delay;
        private FighterController _owner;
        private FighterController _target;
        private ImperialSwordVolleyTracker _tracker;
        private float _lastBarrierTouchTime = -10f;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var item = _active[i];
                if (item == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = item.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.ImperialSword,
                    position = item.transform.position,
                    rotZ = item.transform.eulerAngles.z,
                    radius = 1.0f
                });
            }
        }

        public static void Spawn(Vector3 skyPos, Vector3 floorPos, float telegraphDelay, FighterController owner, FighterController target, ImperialSwordVolleyTracker tracker)
        {
            GameObject go = new GameObject("ImperialGoldenSword");
            go.transform.position = skyPos;

            Vector3 dir = (floorPos - skyPos).normalized;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, ang);

            GameObject blade = new GameObject("SwordBlade");
            blade.transform.SetParent(go.transform, false);
            blade.transform.localScale = new Vector3(2.15f, 0.22f, 1f);
            var bsr = blade.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetSpearHead(96, 24);
            bsr.color = new Color(1.00f, 0.86f, 0.28f, 0.96f);
            bsr.sortingOrder = 21;

            ImperialSwordEntity sword = go.AddComponent<ImperialSwordEntity>();
            sword._skyPos = skyPos;
            sword._floorPos = floorPos;
            sword._delay = telegraphDelay;
            sword._owner = owner;
            sword._target = target;
            sword._tracker = tracker;

            _active.Add(sword);
            sword.StartCoroutine(sword.RunSwordRoutine());
        }

        private IEnumerator RunSwordRoutine()
        {
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCyberScanBeam(_skyPos, _floorPos, _delay);
            }

            float elapsed = 0f;
            while (elapsed < _delay)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Strike down swiftly
            ProceduralAudio.Play(SoundType.SwingHeavy, 0.72f, 1.45f);
            float flight = 0f;
            bool hitDirect = false;
            while (flight < 0.16f)
            {
                while (Time.timeScale == 0f) yield return null;
                flight += Time.deltaTime;
                transform.position = Vector3.Lerp(_skyPos, _floorPos, Mathf.Clamp01(flight / 0.16f));
                if (!hitDirect && (_tracker == null || _tracker.directHitsDealt < _tracker.maxDirectHits))
                {
                    var targets = new System.Collections.Generic.List<FighterController>(4);
                    Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, targets);
                    for (int ti = 0; ti < targets.Count; ti++)
                    {
                        FighterController tgt = targets[ti];
                        if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                        if (Vector2.Distance(transform.position, tgt.transform.position) <= 1.25f)
                        {
                            hitDirect = true;
                            if (_tracker != null) _tracker.directHitsDealt++;
                            tgt.TakeDamage(34, new Vector2(0f, 3.2f), _owner, true);
                            ProceduralAudio.Play(SoundType.HitSlash, 0.85f, 1.35f);
                            break;
                        }
                    }
                }
                yield return null;
            }
            transform.position = _floorPos;
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(_floorPos, new Color(1f, 0.84f, 0.24f), 1.9f, 0.22f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(_floorPos, isVoidPhase: false, count: 3, spreadForce: 5.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(_floorPos, isVoidPhase: false, width: 1.9f, duration: 3.8f);
            }

            // Impaled energy barrier for 2.0s (18 light dmg + small knockback; Dash passes through via IsInvulnerable)
            float impaleTime = 0f;
            while (impaleTime < 2.0f)
            {
                while (Time.timeScale == 0f) yield return null;
                impaleTime += Time.deltaTime;
                if (Time.time - _lastBarrierTouchTime >= 0.65f)
                {
                    var targets = new System.Collections.Generic.List<FighterController>(4);
                    Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, targets);
                    for (int ti = 0; ti < targets.Count; ti++)
                    {
                        FighterController tgt = targets[ti];
                        if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                        if (Vector2.Distance(transform.position, tgt.transform.position) <= 1.05f)
                        {
                            _lastBarrierTouchTime = Time.time;
                            float push = tgt.transform.position.x >= transform.position.x ? 1f : -1f;
                            tgt.TakeDamage(18, new Vector2(push * 6.5f, 2.5f), _owner, false);
                        }
                    }
                }
                yield return null;
            }

            Destroy(gameObject);
        }

        private void OnDestroy() => _active.Remove(this);
    }

    /// <summary>
    /// Final Boss Phase 2 Weapon Passive — Dư Ảnh Chém Trễ (Shadow Echo):
    /// Hovers at the exact slash position for 0.45s then slashes a second time for 35% bonus damage.
    /// </summary>
    public class ShadowEchoSlash : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<ShadowEchoSlash> _active =
            new System.Collections.Generic.List<ShadowEchoSlash>();

        private int _facing;
        private float _radius;
        private int _damage;
        private float _delay;
        private FighterController _owner;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null) Destroy(_active[i].gameObject);
            _active.Clear();
        }

        public static void Spawn(Vector3 pos, int facing, float radius, int damage, float delay, FighterController owner)
        {
            GameObject go = new GameObject("VoidShadowEchoSlash");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(facing * radius * 1.15f, radius * 1.05f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSlashCrescent(128);
            sr.color = new Color(0.75f, 0.14f, 0.88f, 0.38f);
            sr.sortingOrder = 19;

            ShadowEchoSlash echo = go.AddComponent<ShadowEchoSlash>();
            echo._facing = facing;
            echo._radius = radius;
            echo._damage = damage;
            echo._delay = delay;
            echo._owner = owner;

            _active.Add(echo);
            echo.StartCoroutine(echo.RunEchoRoutine(sr));
        }

        private IEnumerator RunEchoRoutine(SpriteRenderer sr)
        {
            float elapsed = 0f;
            while (elapsed < _delay)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _delay);
                if (sr != null) sr.color = new Color(0.88f, 0.14f, 0.65f, Mathf.Lerp(0.28f, 0.88f, t));
                yield return null;
            }

            // Second delayed phantom cut!
            ProceduralAudio.Play(SoundType.SwingLight, 0.68f, 1.45f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnSlashArc(transform.position, _facing, 18f, new Color(0.95f, 0.14f, 0.50f), _radius * 1.15f, 0.18f, -105f);
            }
            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_owner, _owner != null ? _owner.opponent : null, targets);
                for (int ti = 0; ti < targets.Count; ti++)
                {
                    FighterController target = targets[ti];
                    if (target != null && !target.IsDead && !target.IsInvulnerable && Vector2.Distance(transform.position, target.transform.position) <= _radius + 0.35f)
                    {
                        target.TakeDamage(_damage, new Vector2(_facing * 3.0f, 1.0f), _owner, true);
                    }
                }
            }

            Destroy(gameObject);
        }

        private void OnDestroy() => _active.Remove(this);
    }

    /// <summary>
    /// Twin Cyber Laser Walls spawned at x = ±16m during Final Boss Phase 2 Tri-Realm Overdrive,
    /// narrowing the 50m ChaosThrone arena to a 32m center combat zone.
    /// </summary>
    public class ChaosLaserWall : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<ChaosLaserWall> _active =
            new System.Collections.Generic.List<ChaosLaserWall>();

        private float _wallX;
        private float _duration;
        private FighterController _boss;
        private FighterController _player;
        private float _elapsed = 0f;
        private float _lastZapTime = -10f;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void SpawnPair(float halfLimitX, float duration, FighterController boss, FighterController player)
        {
            ClearAll();
            SpawnSingle(-halfLimitX, duration, boss, player);
            SpawnSingle(halfLimitX, duration, boss, player);
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var item = _active[i];
                if (item == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = item.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.ChaosLaserWall,
                    position = item.transform.position,
                    rotZ = 0f,
                    radius = 0.55f
                });
            }
        }

        private static void SpawnSingle(float x, float duration, FighterController boss, FighterController player)
        {
            float floorTopY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : -3.80f;
            GameObject go = new GameObject("ChaosCyberLaserWall");
            go.transform.position = new Vector3(x, floorTopY + 7.5f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.00f, 0.90f, 1.00f, 0.78f);
            sr.sortingOrder = 18;
            ProceduralSprites.SetWorldSize(go.transform, sr.sprite, 0.55f, 15.0f);

            ChaosLaserWall wall = go.AddComponent<ChaosLaserWall>();
            wall._wallX = x;
            wall._duration = duration;
            wall._boss = boss;
            wall._player = player;
            _active.Add(wall);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            if (Time.time - _lastZapTime >= 0.75f)
            {
                var targets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_boss, _player, targets);
                bool zappedAny = false;
                for (int ti = 0; ti < targets.Count; ti++)
                {
                    FighterController tgt = targets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    bool crossed = (_wallX < 0f && tgt.transform.position.x <= _wallX + 0.65f)
                                || (_wallX > 0f && tgt.transform.position.x >= _wallX - 0.65f);
                    if (crossed)
                    {
                        zappedAny = true;
                        float inwardDir = _wallX < 0f ? 1f : -1f;
                        tgt.TakeDamage(30, new Vector2(inwardDir * 12.0f, 4.5f), _boss, false);
                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnDigitalShards(tgt.transform.position, new Color(0.00f, 0.90f, 1.00f), 10);
                            ShadowVFXManager.Instance.SpawnStatusText(tgt.transform.position + Vector3.up * 0.7f, "TƯỜNG LASER CYBER!", new Color(0.00f, 0.90f, 1.00f));
                        }
                    }
                }
                if (zappedAny)
                {
                    _lastZapTime = Time.time;
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.8f, 1.5f);
                }
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    public class CelestialBoomerangProjectile : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<CelestialBoomerangProjectile> _active =
            new System.Collections.Generic.List<CelestialBoomerangProjectile>();

        private FighterController _owner;
        private int _dir;
        private int _outDmg;
        private int _retDmg;
        private float _maxDist;
        private float _traveled = 0f;
        private bool _returning = false;
        private bool _hitOut = false;
        private bool _hitRet = false;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null) Destroy(_active[i].gameObject);
            _active.Clear();
        }

        public static void Spawn(Vector3 pos, int dir, FighterController owner, int outDamage, int returnDamage, float maxDist)
        {
            GameObject go = new GameObject("CelestialBoomerangRing");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 1.45f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetBaguaRing(128);
            sr.color = new Color(0.96f, 0.72f, 0.25f, 0.95f);
            sr.sortingOrder = 21;

            CelestialBoomerangProjectile b = go.AddComponent<CelestialBoomerangProjectile>();
            b._owner = owner;
            b._dir = dir;
            b._outDmg = outDamage;
            b._retDmg = returnDamage;
            b._maxDist = maxDist;
            _active.Add(b);
        }

        private void Update()
        {
            if (Time.timeScale == 0f || _owner == null || _owner.IsDead)
            {
                if (_owner == null || _owner.IsDead) Destroy(gameObject);
                return;
            }
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, 0f, -720f * dt);

            if (!_returning)
            {
                float step = 18.5f * dt;
                transform.position += new Vector3(_dir * step, 0f, 0f);
                _traveled += step;
                if (_traveled >= _maxDist) _returning = true;
            }
            else
            {
                Vector3 toOwner = _owner.transform.position - transform.position;
                if (toOwner.magnitude <= 0.85f)
                {
                    Destroy(gameObject);
                    return;
                }
                transform.position += toOwner.normalized * (21.0f * dt);
            }

            var boomTargets = new System.Collections.Generic.List<FighterController>(4);
            Raid.BossRaidManager.PopulateHostileTargets(_owner, _owner.opponent, boomTargets);
            if (!_returning && !_hitOut)
            {
                if (StoryTargetRegistry.TryDamageAtPoint(transform.position, 1.05f, _outDmg, _owner)) _hitOut = true;
                for (int ti = 0; ti < boomTargets.Count; ti++)
                {
                    FighterController target = boomTargets[ti];
                    if (target != null && !target.IsDead && !target.IsInvulnerable && Vector2.Distance(transform.position, target.transform.position) <= 1.15f)
                    {
                        _hitOut = true;
                        target.TakeDamage(_outDmg, new Vector2(_dir * 5.0f, 2.0f), _owner, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.85f, 1.3f);
                    }
                }
            }
            else if (_returning && !_hitRet)
            {
                if (StoryTargetRegistry.TryDamageAtPoint(transform.position, 1.05f, _retDmg, _owner)) _hitRet = true;
                for (int ti = 0; ti < boomTargets.Count; ti++)
                {
                    FighterController target = boomTargets[ti];
                    if (target != null && !target.IsDead && !target.IsInvulnerable && Vector2.Distance(transform.position, target.transform.position) <= 1.15f)
                    {
                        _hitRet = true;
                        target.TakeDamage(_retDmg, new Vector2(-_dir * 4.5f, 2.2f), _owner, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.85f, 1.4f);
                    }
                }
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    public class CosmicWormholePair : MonoBehaviour
    {
        private static readonly System.Collections.Generic.Dictionary<FighterController, CosmicWormholePair> _pairsByOwner =
            new System.Collections.Generic.Dictionary<FighterController, CosmicWormholePair>();

        private const float TRANSIT_COOLDOWN_SECONDS = 3.0f;

        private FighterController _owner;
        private Transform _portalA;
        private Transform _portalB;
        private SpriteRenderer _rimA;
        private SpriteRenderer _rimB;
        private float _duration;
        private float _elapsed = 0f;
        private float _sharedTransitCooldownUntil = -10f;
        private float _ownerSpawnGraceUntil = -10f;

        public static void ClearAll()
        {
            foreach (var kv in _pairsByOwner)
                if (kv.Value != null && kv.Value.gameObject != null)
                {
                    if (Application.isPlaying) Destroy(kv.Value.gameObject);
                    else DestroyImmediate(kv.Value.gameObject);
                }
            _pairsByOwner.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            foreach (var kv in _pairsByOwner)
            {
                var pair = kv.Value;
                if (pair == null) continue;
                int baseId = pair.GetEntityId().GetHashCode();
                if (pair._portalA != null)
                {
                    list.Add(new Network.RaidWorldEntityNet
                    {
                        entityId = baseId * 2,
                        kind = Network.RaidWorldEntityKind.WormholePortal,
                        position = pair._portalA.position,
                        radius = 1.2f,
                        flags = 0
                    });
                }
                if (pair._portalB != null)
                {
                    list.Add(new Network.RaidWorldEntityNet
                    {
                        entityId = baseId * 2 + 1,
                        kind = Network.RaidWorldEntityKind.WormholePortal,
                        position = pair._portalB.position,
                        radius = 1.2f,
                        flags = 1
                    });
                }
            }
        }

        public static void SpawnOrReplace(Vector3 posA, Vector3 posB, float duration, FighterController owner)
        {
            if (owner != null && _pairsByOwner.TryGetValue(owner, out CosmicWormholePair existing) && existing != null)
            {
                Destroy(existing.gameObject);
            }

            GameObject go = new GameObject("CosmicWormholePair");
            CosmicWormholePair pair = go.AddComponent<CosmicWormholePair>();
            pair._owner = owner;
            pair._duration = duration;
            pair._portalA = pair.CreatePortalVisual("WormholePortal_A", posA, out pair._rimA);
            pair._portalB = pair.CreatePortalVisual("WormholePortal_B", posB, out pair._rimB);

            // Prevent caster from immediately re-warping back on arrival without starting the 3s shared pair cooldown
            if (owner != null)
            {
                pair._ownerSpawnGraceUntil = Time.time + 0.45f;
                _pairsByOwner[owner] = pair;
            }
        }

        private Transform CreatePortalVisual(string name, Vector3 pos, out SpriteRenderer rimRenderer)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(transform, false);
            p.transform.position = pos;

            GameObject core = new GameObject("VoidCore");
            core.transform.SetParent(p.transform, false);
            core.transform.localScale = Vector3.one * 1.15f;
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCircle(64);
            csr.color = new Color(0.03f, 0.04f, 0.09f, 0.92f);
            csr.sortingOrder = 14;

            GameObject rim = new GameObject("StarRim");
            rim.transform.SetParent(p.transform, false);
            rim.transform.localScale = Vector3.one * 1.48f;
            var rsr = rim.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.16f);
            rsr.color = new Color(0.65f, 0.88f, 1.00f, 0.95f);
            rsr.sortingOrder = 15;
            rimRenderer = rsr;

            return p.transform;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            _elapsed += Time.deltaTime;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            if (_owner != null && _ownerSpawnGraceUntil > Time.time && _portalB != null)
            {
                if (Vector2.Distance(_owner.transform.position, _portalB.position) > 1.15f)
                {
                    _ownerSpawnGraceUntil = -10f;
                }
            }

            bool onCooldown = Time.time < _sharedTransitCooldownUntil;
            float spinSpeed = onCooldown ? 45f : 180f;
            if (_portalA != null) _portalA.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
            if (_portalB != null) _portalB.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);

            Color rimCol = onCooldown ? new Color(0.45f, 0.55f, 0.70f, 0.30f) : new Color(0.65f, 0.88f, 1.00f, 0.95f);
            if (_rimA != null) _rimA.color = rimCol;
            if (_rimB != null) _rimB.color = rimCol;

            // Both fighters can step into either portal to warp to the paired portal (shared 3.0s pair cooldown)
            if (GameManager.Instance != null)
            {
                TryWarpFighter(GameManager.Instance.player1);
                TryWarpFighter(GameManager.Instance.player2);
            }
        }

        private void TryWarpFighter(FighterController f)
        {
            if (f == null || f.IsDead || f.state == FighterState.KnockedDown || _portalA == null || _portalB == null) return;
            if (f.bossMechanic != null && f.bossMechanic.IsBossAIControlSuspended) return;
            if (Time.time < _sharedTransitCooldownUntil) return;
            if (f == _owner && Time.time < _ownerSpawnGraceUntil) return;

            float dA = Vector2.Distance(f.transform.position, _portalA.position);
            float dB = Vector2.Distance(f.transform.position, _portalB.position);

            if (dA <= 0.92f)
            {
                _sharedTransitCooldownUntil = Time.time + TRANSIT_COOLDOWN_SECONDS;
                f.transform.position = new Vector3(_portalB.position.x, _portalB.position.y, f.transform.position.z);
                ProceduralAudio.Play(SoundType.Teleport, 0.7f, 1.3f);
                if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.SpawnCosmicStarBurst(_portalB.position, new Color(0.65f, 0.88f, 1f), 6, 1.4f);
            }
            else if (dB <= 0.92f)
            {
                _sharedTransitCooldownUntil = Time.time + TRANSIT_COOLDOWN_SECONDS;
                f.transform.position = new Vector3(_portalA.position.x, _portalA.position.y, f.transform.position.z);
                ProceduralAudio.Play(SoundType.Teleport, 0.7f, 1.3f);
                if (ShadowVFXManager.Instance != null) ShadowVFXManager.Instance.SpawnCosmicStarBurst(_portalA.position, new Color(0.65f, 0.88f, 1f), 6, 1.4f);
            }
        }

        private void OnDestroy()
        {
            if (_owner != null && _pairsByOwner.TryGetValue(_owner, out CosmicWormholePair p) && p == this)
                _pairsByOwner.Remove(_owner);
        }
    }

    public class AstralAnomalyField : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<AstralAnomalyField> _active =
            new System.Collections.Generic.List<AstralAnomalyField>();

        private FighterController _boss;
        private FighterController _player;
        private float _radius;
        private float _duration;
        private bool _isSuperGravity;
        private float _elapsed = 0f;
        private float _dpsAcc = 0f;
        private bool _zeroGLaunched = false;
        private readonly System.Collections.Generic.HashSet<AstralAnomalyField> _mergedWith =
            new System.Collections.Generic.HashSet<AstralAnomalyField>();

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var item = _active[i];
                if (item == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = item.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.AstralAnomaly,
                    position = item.transform.position,
                    radius = item._radius,
                    flags = item._isSuperGravity ? (byte)1 : (byte)0
                });
            }
        }

        public static void Spawn(Vector3 center, float radius, float duration, bool isSuperGravity, FighterController boss, FighterController player)
        {
            GameObject go = new GameObject(isSuperGravity ? "SuperGravityField" : "ZeroGravityField");
            go.transform.position = center;

            Color col = isSuperGravity ? new Color(0.45f, 0.16f, 0.78f, 0.24f) : new Color(0.55f, 0.86f, 1.00f, 0.22f);
            GameObject fill = new GameObject("FieldFill");
            fill.transform.SetParent(go.transform, false);
            fill.transform.localScale = Vector3.one * (radius * 2f);
            var fsr = fill.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralSprites.GetCircle(64);
            fsr.color = col;
            fsr.sortingOrder = 5;

            GameObject ring = new GameObject("FieldRing");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = Vector3.one * (radius * 2f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.08f);
            rsr.color = isSuperGravity ? new Color(0.68f, 0.34f, 1.00f, 0.88f) : new Color(0.75f, 0.94f, 1.00f, 0.88f);
            rsr.sortingOrder = 6;

            AstralAnomalyField f = go.AddComponent<AstralAnomalyField>();
            f._boss = boss;
            f._player = player;
            f._radius = radius;
            f._duration = duration;
            f._isSuperGravity = isSuperGravity;
            _active.Add(f);
            ProceduralAudio.Play(SoundType.EnergyBlast, 0.8f, isSuperGravity ? 0.6f : 1.4f);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            // Detect Zero-G <-> Super-G intersection to form a Black Singularity Zone (0.3s formation)
            if (!_isSuperGravity)
            {
                for (int i = 0; i < _active.Count; i++)
                {
                    AstralAnomalyField other = _active[i];
                    if (other == null || !other._isSuperGravity || _mergedWith.Contains(other)) continue;
                    float distBetween = Vector2.Distance(transform.position, other.transform.position);
                    if (distBetween < (_radius + other._radius))
                    {
                        _mergedWith.Add(other);
                        other._mergedWith.Add(this);
                        Vector3 midPos = (transform.position + other.transform.position) * 0.5f;
                        AstralSingularityZone.Spawn(midPos, _boss, _player);
                    }
                }
            }

            var anomTargets = new System.Collections.Generic.List<FighterController>(4);
            Raid.BossRaidManager.PopulateHostileTargets(_boss, _player, anomTargets);
            bool anyInsideSuper = false;
            for (int ti = 0; ti < anomTargets.Count; ti++)
            {
                FighterController p = anomTargets[ti];
                if (p == null || p.IsDead) continue;
                float dist = Vector2.Distance(transform.position, p.transform.position);
                if (dist <= _radius)
                {
                    if (!_isSuperGravity)
                    {
                        if (!_zeroGLaunched && !p.IsInvulnerable)
                        {
                            Rigidbody2D prb = p.GetComponent<Rigidbody2D>();
                            if (prb != null) prb.linearVelocity = new Vector2(prb.linearVelocity.x, 16.0f);
                            p.ApplyZeroGSuffocation(4.0f);
                            if (ShadowVFXManager.Instance != null)
                            {
                                ShadowVFXManager.Instance.SpawnStatusText(p.transform.position + Vector3.up * 0.7f, "KHÔNG TRỌNG LỰC • NGẠT THỞ 4s!", new Color(0.62f, 0.90f, 1f));
                            }
                        }
                    }
                    else
                    {
                        p.ApplySuperGravityDebuff(0.25f);
                        anyInsideSuper = true;
                    }
                }
            }
            if (!_isSuperGravity && !_zeroGLaunched && anomTargets.Exists(p => p != null && !p.IsDead && !p.IsInvulnerable && Vector2.Distance(transform.position, p.transform.position) <= _radius))
            {
                _zeroGLaunched = true;
            }
            if (_isSuperGravity && anyInsideSuper)
            {
                _dpsAcc += dt;
                if (_dpsAcc >= 0.5f)
                {
                    _dpsAcc -= 0.5f;
                    for (int ti = 0; ti < anomTargets.Count; ti++)
                    {
                        FighterController p = anomTargets[ti];
                        if (p != null && !p.IsDead && !p.IsInvulnerable && Vector2.Distance(transform.position, p.transform.position) <= _radius)
                        {
                            p.TakeDamage(11, Vector2.zero, _boss, false); // 22 dmg/s
                        }
                    }
                }
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    /// <summary>
    /// Formed at the intersection of Zero-G and Super-G fields after a 0.3s formation delay.
    /// Creates a solid black Singularity core with a surrounding escapable pull zone:
    /// touching the core seals both player skills and reduces speed/jump/dash by 30% for 2.5s.
    /// </summary>
    public class AstralSingularityZone : MonoBehaviour
    {
        private const float FORMATION_TIME = 0.30f;
        private const float ACTIVE_DURATION = 4.0f;
        private const float CORE_RADIUS = 1.55f;
        private const float PULL_RADIUS = 6.2f;
        private const float DEBUFF_DURATION = 2.5f;

        private static readonly System.Collections.Generic.List<AstralSingularityZone> _active =
            new System.Collections.Generic.List<AstralSingularityZone>();

        private FighterController _boss;
        private FighterController _player;
        private Transform _coreTf;
        private Transform _rimTf;
        private Transform _pullRingTf;
        private SpriteRenderer _pullRingSr;
        private float _elapsed = 0f;
        private bool _formed = false;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void Spawn(Vector3 pos, FighterController boss, FighterController player)
        {
            GameObject go = new GameObject("AstralSingularityZone");
            go.transform.position = pos;

            GameObject core = new GameObject("SingularityBlackCore");
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = Vector3.one * (CORE_RADIUS * 2f * 0.25f);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCircle(128);
            csr.color = new Color(0.01f, 0.01f, 0.02f, 1.0f);
            csr.sortingOrder = 18;

            GameObject rim = new GameObject("SingularityRim");
            rim.transform.SetParent(go.transform, false);
            rim.transform.localScale = Vector3.one * (CORE_RADIUS * 2.15f * 0.25f);
            var rsr = rim.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.14f);
            rsr.color = new Color(0.48f, 0.16f, 0.85f, 0.96f);
            rsr.sortingOrder = 19;

            GameObject pullRing = new GameObject("SingularityPullZone");
            pullRing.transform.SetParent(go.transform, false);
            pullRing.transform.localScale = Vector3.one * (PULL_RADIUS * 2f);
            var psr = pullRing.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetRing(128, 0.05f);
            psr.color = new Color(0.32f, 0.10f, 0.56f, 0.35f);
            psr.sortingOrder = 6;

            AstralSingularityZone zone = go.AddComponent<AstralSingularityZone>();
            zone._boss = boss;
            zone._player = player;
            zone._coreTf = core.transform;
            zone._rimTf = rim.transform;
            zone._pullRingTf = pullRing.transform;
            zone._pullRingSr = psr;
            _active.Add(zone);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnStatusText(pos + Vector3.up * 0.9f, "⚫ ĐIỂM KỲ DỊ ĐANG HÌNH THÀNH!", new Color(0.75f, 0.42f, 1.00f));
            }
            ProceduralAudio.Play(SoundType.EnergyCharge, 0.90f, 0.55f);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= FORMATION_TIME + ACTIVE_DURATION)
            {
                Destroy(gameObject);
                return;
            }

            if (!_formed)
            {
                float t = Mathf.Clamp01(_elapsed / FORMATION_TIME);
                if (_coreTf != null) _coreTf.localScale = Vector3.one * Mathf.Lerp(CORE_RADIUS * 0.4f, CORE_RADIUS * 2f, t);
                if (_rimTf != null) _rimTf.localScale = Vector3.one * Mathf.Lerp(CORE_RADIUS * 0.5f, CORE_RADIUS * 2.15f, t);
                if (_elapsed >= FORMATION_TIME)
                {
                    _formed = true;
                    if (_pullRingSr != null) _pullRingSr.color = new Color(0.32f, 0.10f, 0.56f, 0.55f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCosmicStarBurst(transform.position, new Color(0.55f, 0.22f, 0.92f), 10, 2.2f);
                    }
                    ProceduralAudio.Play(SoundType.WormholeWarp, 0.95f, 0.65f);
                }
                return;
            }

            if (_rimTf != null) _rimTf.Rotate(0f, 0f, -210f * dt);
            if (_pullRingTf != null) _pullRingTf.Rotate(0f, 0f, 45f * dt);

            var targets = new System.Collections.Generic.List<FighterController>(4);
            Raid.BossRaidManager.PopulateHostileTargets(_boss, _player, targets);
            for (int i = 0; i < targets.Count; i++)
            {
                FighterController p = targets[i];
                if (p == null || p.IsDead) continue;

                float dist = Vector2.Distance(transform.position, p.transform.position);
                if (dist <= PULL_RADIUS)
                {
                    if (dist > 0.25f && !p.IsInvulnerable)
                    {
                        Vector2 pullDir = ((Vector2)(transform.position - p.transform.position)).normalized;
                        float pullSpeed = Mathf.Lerp(4.4f, 2.2f, dist / PULL_RADIUS);
                        p.transform.position += (Vector3)(pullDir * pullSpeed * dt);
                        p.ClampWithinArenaBounds();
                    }

                    if (dist <= CORE_RADIUS && !p.IsInvulnerable)
                    {
                        p.ApplySingularityDebuff(DEBUFF_DURATION);
                    }
                }
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    public class EventHorizonProjectile : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<EventHorizonProjectile> _active =
            new System.Collections.Generic.List<EventHorizonProjectile>();

        private FighterController _boss;
        private FighterController _player;
        private Vector2 _dir;
        private float _elapsed = 0f;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var item = _active[i];
                if (item == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = item.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.EventHorizon,
                    position = item.transform.position,
                    rotZ = item.transform.eulerAngles.z,
                    radius = 1.5f
                });
            }
        }

        public static void Spawn(Vector3 pos, Vector2 dir, FighterController boss, FighterController player)
        {
            GameObject go = new GameObject("EventHorizonBlackHole");
            go.transform.position = pos;

            GameObject core = new GameObject("HoleCore");
            core.transform.SetParent(go.transform, false);
            core.transform.localScale = Vector3.one * 1.4f;
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCircle(64);
            csr.color = new Color(0.02f, 0.02f, 0.04f, 0.96f);
            csr.sortingOrder = 21;

            GameObject rim = new GameObject("GoldHorizonRim");
            rim.transform.SetParent(go.transform, false);
            rim.transform.localScale = Vector3.one * 1.95f;
            var rsr = rim.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.16f);
            rsr.color = new Color(0.96f, 0.72f, 0.25f, 0.98f);
            rsr.sortingOrder = 22;

            EventHorizonProjectile eh = go.AddComponent<EventHorizonProjectile>();
            eh._boss = boss;
            eh._player = player;
            eh._dir = dir.normalized;
            _active.Add(eh);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= 2.8f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_dir * 13.5f * dt);
            transform.Rotate(0f, 0f, 300f * dt);

            var targets = new System.Collections.Generic.List<FighterController>(4);
            Raid.BossRaidManager.PopulateHostileTargets(_boss, _player, targets);
            for (int ti = 0; ti < targets.Count; ti++)
            {
                FighterController p = targets[ti];
                if (p == null || p.IsDead || p.IsInvulnerable) continue;
                if (Vector2.Distance(transform.position, p.transform.position) <= 1.35f)
                {
                    p.TakeDamage(72, new Vector2(Mathf.Sign(_dir.x) * 6.5f, 3.0f), _boss, true);
                    p.ApplyEventHorizonSeal(0.45f, 4.0f);
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.95f, 0.65f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnCosmicStarBurst(transform.position, new Color(0.96f, 0.72f, 0.25f), 14, 2.8f);
                    }
                    Destroy(gameObject);
                    return;
                }
            }
        }

        private void OnDestroy() => _active.Remove(this);
    }

    public class AstralTwinEntity : MonoBehaviour, IStoryDamageable
    {
        private static readonly System.Collections.Generic.List<AstralTwinEntity> _active =
            new System.Collections.Generic.List<AstralTwinEntity>();

        public int maxHp;
        public int currentHp;
        public bool isIncapacitated = false;

        private FighterController _boss;
        private FighterController _player;
        private BossMechanicController _controller;
        private float _cooldownMultiplier = 1.5f;
        private float _attackTimer = 1.4f;
        private float _gravityCooldownTimer = 4.0f;
        private bool _gravityPreparing = false;
        private float _gravityTelegraphTimer = 0f;
        private bool _nextGravityIsSuper = true;
        private Vector3 _gravityCenter;
        private SpriteRenderer _bodySr;
        private Transform _ringTransform;

        public Vector3 WorldPosition => transform.position;
        public float HitRadius => 0.95f;
        public bool CanBeDamaged => !isIncapacitated && currentHp > 0;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var item = _active[i];
                if (item == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = item.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.AstralTwin,
                    position = item.transform.position,
                    radius = item.HitRadius,
                    hp = item.currentHp,
                    maxHp = item.maxHp,
                    flags = item.isIncapacitated ? (byte)1 : (byte)0
                });
            }
        }

        public static AstralTwinEntity Spawn(Vector3 pos, int hp, FighterController boss, FighterController player, BossMechanicController ctrl)
        {
            GameObject go = new GameObject("AstralTwinClone");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 1.08f;

            GameObject orb = new GameObject("TwinBody");
            orb.transform.SetParent(go.transform, false);
            orb.transform.localScale = Vector3.one * 1.15f;
            var bsr = orb.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetCircle(128);
            bsr.color = new Color(0.06f, 0.08f, 0.18f, 0.92f);
            bsr.sortingOrder = 10;

            GameObject ring = new GameObject("TwinCelestialRing");
            ring.transform.SetParent(go.transform, false);
            ring.transform.localScale = Vector3.one * 1.55f;
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetBaguaRing(128);
            rsr.color = new Color(0.62f, 0.88f, 1.00f, 0.85f);
            rsr.sortingOrder = 11;

            AstralTwinEntity twin = go.AddComponent<AstralTwinEntity>();
            twin.maxHp = hp;
            twin.currentHp = hp;
            twin._boss = boss;
            twin._player = player;
            twin._controller = ctrl;
            twin._bodySr = bsr;
            twin._ringTransform = ring.transform;

            _active.Add(twin);
            StoryTargetRegistry.Register(twin);
            return twin;
        }

        public void SetCooldownMultiplier(float mult)
        {
            _cooldownMultiplier = mult;
        }

        public void HoldChantPosition(Vector3 targetPos)
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5f);
        }

        public void ApplyStoryDamage(int damage, FighterController attacker)
        {
            if (isIncapacitated || damage <= 0) return;
            damage = DemoMod.DemoModConfig.ModifyWorldEntityDamage(damage, attacker);
            currentHp = Mathf.Max(0, currentHp - damage);
            if (attacker != null) attacker.matchTotalDamageDealt += damage;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnDamageNumber(transform.position, damage, damage > 80);
                ShadowVFXManager.Instance.SpawnHitSparks(transform.position, new Color(0.65f, 0.88f, 1f), 10);
            }
            ProceduralAudio.Play(SoundType.HitSlash, 0.8f, 1.25f);

            if (currentHp <= 0)
            {
                isIncapacitated = true;
                if (_bodySr != null) _bodySr.color = new Color(0.18f, 0.20f, 0.28f, 0.55f);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.7f, "SONG THỂ BẤT ĐỘNG!", new Color(0.65f, 0.90f, 1f));
                }
                if (_controller != null) _controller.OnAstralTwinDefeated();
            }
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (_ringTransform != null) _ringTransform.Rotate(0f, 0f, (isIncapacitated ? 35f : -160f) * Time.deltaTime);
            if (isIncapacitated || _player == null || _player.IsDead) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY + 1.1f : -3.4f;
            float halfW = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.arenaWidth * 0.5f - 1.5f : 15f;

            // Glide smoothly toward preferred range 3.6m from player
            float dx = _player.transform.position.x - transform.position.x;
            float dist = Mathf.Abs(dx);
            if (dist > 3.6f)
            {
                float nx = Mathf.Clamp(transform.position.x + Mathf.Sign(dx) * 6.5f * dt, -halfW, halfW);
                transform.position = new Vector3(nx, Mathf.Lerp(transform.position.y, groundY, dt * 4f), 0f);
            }

            _attackTimer -= dt;
            if (_attackTimer <= 0f)
            {
                _attackTimer = 1.65f * _cooldownMultiplier;
                int dir = dx >= 0f ? 1 : -1;
                if (Vector2.Distance(transform.position, _player.transform.position) <= 4.3f)
                {
                    if (!_player.IsInvulnerable)
                    {
                        _player.TakeDamage(32, new Vector2(dir * 5.5f, 2.2f), _boss, true);
                    }
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnSlashArc(transform.position + new Vector3(dir * 1.6f, 0f, 0f), dir, 24f, new Color(0.62f, 0.88f, 1f), 2.1f, 0.22f, -95f);
                    }
                    ProceduralAudio.Play(SoundType.SwingLight, 0.7f, 1.3f);
                }
                else
                {
                    CelestialBoomerangProjectile.Spawn(transform.position + new Vector3(dir * 0.8f, 0f, 0f), dir, _boss, 30, 24, 6.0f);
                }
            }

            // Twin also casts Zero-G and Super-G with 1.5x slower cooldown than the original Boss (9.0s * 1.5 = 13.5s)
            if (_gravityPreparing)
            {
                _gravityTelegraphTimer -= dt;
                if (_gravityTelegraphTimer <= 0f)
                {
                    _gravityPreparing = false;
                    _gravityCooldownTimer = 9.0f * _cooldownMultiplier;
                    AstralAnomalyField.Spawn(_gravityCenter, 5.0f, 3.5f, _nextGravityIsSuper, _boss, _player);
                    _nextGravityIsSuper = !_nextGravityIsSuper;
                }
            }
            else
            {
                _gravityCooldownTimer -= dt;
                if (_gravityCooldownTimer <= 0f)
                {
                    _gravityPreparing = true;
                    _gravityTelegraphTimer = 0.55f;
                    _gravityCenter = _player.transform.position;
                    Color teleCol = _nextGravityIsSuper ? new Color(0.58f, 0.28f, 0.96f) : new Color(0.60f, 0.88f, 1.00f);
                    string teleText = _nextGravityIsSuper ? "SONG THỂ • SIÊU TRỌNG LỰC!" : "SONG THỂ • KHÔNG TRỌNG LỰC!";
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnTelegraphCircle(_gravityCenter, 5.0f, teleCol, 0.55f);
                        ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.85f, teleText, teleCol);
                    }
                    ProceduralAudio.Play(SoundType.EnergyCharge, 0.85f, _nextGravityIsSuper ? 0.65f : 1.35f);
                }
            }
        }

        private void OnDestroy()
        {
            _active.Remove(this);
            StoryTargetRegistry.Unregister(this);
        }
    }

    public class AstralAncientPillar : MonoBehaviour, IStoryDamageable
    {
        private static readonly System.Collections.Generic.List<AstralAncientPillar> _active =
            new System.Collections.Generic.List<AstralAncientPillar>();

        public int maxHp = 75;
        public int currentHp = 75;
        private BossMechanicController _controller;
        private FighterController _player;
        private Transform _hpBarFill;
        private SpriteRenderer _pillarSr;

        public Vector3 WorldPosition => transform.position;
        public float HitRadius => 1.05f;
        public bool CanBeDamaged => currentHp > 0;

        public static int ActiveCount
        {
            get
            {
                _active.RemoveAll(p => p == null);
                return _active.Count;
            }
        }

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                if (_active[i] != null && _active[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_active[i].gameObject);
                    else DestroyImmediate(_active[i].gameObject);
                }
            _active.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                if (p == null) { _active.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = p.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.AstralPillar,
                    position = p.transform.position,
                    radius = p.HitRadius,
                    hp = p.currentHp,
                    maxHp = p.maxHp
                });
            }
        }

        public static AstralAncientPillar Spawn(Vector3 pos, int hp, BossMechanicController ctrl, FighterController player)
        {
            GameObject go = new GameObject("AstralAncientPillar");
            go.transform.position = pos;

            GameObject col = new GameObject("PillarColumn");
            col.transform.SetParent(go.transform, false);
            var psr = col.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetRoundedRect(48, 96, 6);
            psr.color = new Color(0.18f, 0.22f, 0.36f, 0.96f);
            psr.sortingOrder = 11;
            ProceduralSprites.SetWorldSize(col.transform, psr.sprite, 0.85f, 2.25f);

            GameObject rune = new GameObject("PillarRuneGlow");
            rune.transform.SetParent(go.transform, false);
            var rsr = rune.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetSolidSquare(16);
            rsr.color = new Color(0.96f, 0.72f, 0.25f, 0.92f);
            rsr.sortingOrder = 12;
            ProceduralSprites.SetWorldSize(rune.transform, rsr.sprite, 0.22f, 1.65f);

            // Mini world HP bar above each pillar (1.45m x 0.22m world size for crisp combat readability)
            GameObject hpBg = new GameObject("PillarHpBg");
            hpBg.transform.SetParent(go.transform, false);
            hpBg.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            var bgSr = hpBg.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSprites.GetSolidSquare(16);
            bgSr.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
            bgSr.sortingOrder = 16;
            ProceduralSprites.SetWorldSize(hpBg.transform, bgSr.sprite, 1.45f, 0.22f);

            GameObject hpFill = new GameObject("PillarHpFill");
            hpFill.transform.SetParent(hpBg.transform, false);
            hpFill.transform.localScale = Vector3.one;
            var fSr = hpFill.AddComponent<SpriteRenderer>();
            fSr.sprite = ProceduralSprites.GetSolidSquare(16);
            fSr.color = new Color(0.98f, 0.78f, 0.24f, 1f);
            fSr.sortingOrder = 17;

            AstralAncientPillar p = go.AddComponent<AstralAncientPillar>();
            p.maxHp = hp;
            p.currentHp = hp;
            p._controller = ctrl;
            p._player = player;
            p._hpBarFill = hpFill.transform;
            p._pillarSr = psr;

            _active.Add(p);
            StoryTargetRegistry.Register(p);
            return p;
        }

        public void ApplyStoryDamage(int damage, FighterController attacker)
        {
            if (currentHp <= 0 || damage <= 0) return;
            damage = DemoMod.DemoModConfig.ModifyWorldEntityDamage(damage, attacker);
            currentHp = Mathf.Max(0, currentHp - damage);
            if (_hpBarFill != null)
            {
                float r = Mathf.Clamp01((float)currentHp / Mathf.Max(1, maxHp));
                _hpBarFill.localScale = new Vector3(r, 1f, 1f);
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnDamageNumber(transform.position + Vector3.up * 0.6f, damage, false);
                ShadowVFXManager.Instance.SpawnCosmicStarBurst(transform.position, new Color(0.96f, 0.72f, 0.25f), 6, 1.2f);
            }
            ProceduralAudio.Play(SoundType.HitBlunt, 0.85f, 1.25f);

            if (currentHp <= 0)
            {
                Vector3 pos = transform.position;
                _active.Remove(this);
                StoryTargetRegistry.Unregister(this);
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnCosmicStarBurst(pos, new Color(0.96f, 0.72f, 0.25f), 16, 2.6f);
                    ShadowVFXManager.Instance.SpawnBattleDebrisBurst(pos, BattleDebrisTheme.AstralStone, count: 10, spreadForce: 8.5f);
                    ShadowVFXManager.Instance.SpawnFloorCrater(pos, BattleDebrisTheme.AstralStone, width: 2.6f, duration: 4.2f);
                    ShadowVFXManager.Instance.TriggerHitStop(0.06f);
                }
                if (UI.FightHUD.Instance != null)
                {
                    UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(0.96f, 0.74f, 0.26f), 0.22f);
                }
                if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                {
                    GameManager.Instance.gameCamera.Shake(0.36f, 0.22f);
                }
                ProceduralAudio.Play(SoundType.GroundSlam, 0.9f, 1.35f);
                if (_controller != null) _controller.OnAstralPillarDestroyed(pos);
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            _active.Remove(this);
            StoryTargetRegistry.Unregister(this);
        }
    }

    /// <summary>
    /// Mid-range crescent photon wave fired by CyberLightblade Heavy Attack (Quang Trảm Tách Mạch).
    /// Deals 62 direct damage on contact and triggers a delayed +26 AoE EMP detonation after 0.22s.
    /// </summary>
    public class CyberWaveProjectile : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<CyberWaveProjectile> _active =
            new System.Collections.Generic.List<CyberWaveProjectile>();

        private FighterController _owner;
        private int _dir;
        private int _directDmg;
        private int _blastDmg;
        private float _speed;
        private float _maxDist;
        private float _traveled = 0f;
        private bool _detonating = false;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] != null && _active[i].gameObject != null)
                    Destroy(_active[i].gameObject);
            }
            _active.Clear();
        }

        public static void Spawn(Vector3 pos, int dir, FighterController owner, int directDamage, int delayedBlastDamage, float speed, float maxDistance)
        {
            GameObject go = new GameObject("CyberPhotonWave");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(dir * 1.85f, 2.05f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSlashCrescent(128);
            sr.color = new Color(0.00f, 0.90f, 1.00f, 0.96f);
            sr.sortingOrder = 21;

            CyberWaveProjectile wave = go.AddComponent<CyberWaveProjectile>();
            wave._owner = owner;
            wave._dir = dir;
            wave._directDmg = directDamage;
            wave._blastDmg = delayedBlastDamage;
            wave._speed = speed;
            wave._maxDist = maxDistance;
            _active.Add(wave);
        }

        private void Update()
        {
            if (_detonating || Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused) return;

            float step = _speed * Time.deltaTime;
            transform.position += new Vector3(_dir * step, 0f, 0f);
            _traveled += step;

            if (_owner != null && StoryTargetRegistry.TryDamageAtPoint(transform.position, 1.15f, _directDmg, _owner))
            {
                ProceduralAudio.Play(SoundType.HitSlash, 0.9f, 1.3f);
                StartCoroutine(DelayedEmpBlastRoutine(transform.position));
                return;
            }

            {
                var empTargets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_owner, _owner != null ? _owner.opponent : null, empTargets);
                for (int ti = 0; ti < empTargets.Count; ti++)
                {
                    FighterController target = empTargets[ti];
                    if (target != null && !target.IsDead && !target.IsInvulnerable && Vector2.Distance(transform.position, target.transform.position) <= 1.25f)
                    {
                        target.TakeDamage(_directDmg, new Vector2(_dir * 7.5f, 2.8f), _owner, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.9f, 1.3f);
                        StartCoroutine(DelayedEmpBlastRoutine(target.transform.position));
                        return;
                    }
                }
            }

            if (_traveled >= _maxDist)
            {
                StartCoroutine(DelayedEmpBlastRoutine(transform.position));
            }
        }

        private IEnumerator DelayedEmpBlastRoutine(Vector3 blastPos)
        {
            _detonating = true;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(blastPos, 1.6f, new Color(0.48f, 0.42f, 1.00f), 0.22f);
            }
            yield return new WaitForSeconds(0.22f);

            ProceduralAudio.Play(SoundType.EnergyBlast, 0.85f, 1.35f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCyberLaserGridBlast(blastPos, 1.6f);
            }

            if (_owner != null)
            {
                StoryTargetRegistry.TryDamageAtPoint(blastPos, 1.75f, _blastDmg, _owner);
            }
            {
                var blastTargets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_owner, _owner != null ? _owner.opponent : null, blastTargets);
                for (int ti = 0; ti < blastTargets.Count; ti++)
                {
                    FighterController target = blastTargets[ti];
                    if (target != null && !target.IsDead && !target.IsInvulnerable && Vector2.Distance(blastPos, target.transform.position) <= 1.75f)
                    {
                        float pushDir = target.transform.position.x >= blastPos.x ? 1f : -1f;
                        target.TakeDamage(_blastDmg, new Vector2(pushDir * 7.5f, 4.2f), _owner, false);
                    }
                }
            }
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _active.Remove(this);
        }
    }

    /// <summary>
    /// 3-Phase Photon Vanguard Drone formation controller (SkillId.CyberVanguard).
    /// </summary>
    public class CyberVanguardController : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<CyberVanguardController> _active =
            new System.Collections.Generic.List<CyberVanguardController>();

        private FighterController _owner;
        private FighterController _target;
        private Vector3 _lockCenter;
        private float _dmgScale = 1f;
        private Transform _droneL;
        private Transform _droneR;

        public static void ClearAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] != null && _active[i].gameObject != null)
                    Destroy(_active[i].gameObject);
            }
            _active.Clear();
        }

        public static void Spawn(Vector3 lockCenter, FighterController owner, FighterController target, float damageScale = 1f)
        {
            GameObject go = new GameObject("CyberVanguardFormation");
            go.transform.position = lockCenter;

            CyberVanguardController ctrl = go.AddComponent<CyberVanguardController>();
            ctrl._owner = owner;
            ctrl._target = target;
            ctrl._lockCenter = lockCenter;
            ctrl._dmgScale = damageScale;
            _active.Add(ctrl);
            ctrl.StartCoroutine(ctrl.RunVanguardRoutine());
        }

        private Transform CreateDroneVisual(string name, Vector3 worldPos)
        {
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Color steel = new Color(0.16f, 0.22f, 0.30f);

            GameObject drone = new GameObject(name);
            drone.transform.SetParent(transform, false);
            drone.transform.position = worldPos;

            GameObject hull = new GameObject("DroneHull");
            hull.transform.SetParent(drone.transform, false);
            hull.transform.localScale = new Vector3(0.68f, 0.42f, 1f);
            var hsr = hull.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetDiamondStar(64);
            hsr.color = steel;
            hsr.sortingOrder = 20;

            GameObject core = new GameObject("DroneCore");
            core.transform.SetParent(drone.transform, false);
            core.transform.localScale = Vector3.one * 0.36f;
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCircle(32);
            csr.color = neonCyan;
            csr.sortingOrder = 21;

            return drone.transform;
        }

        private IEnumerator RunVanguardRoutine()
        {
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Color plasmaPurple = new Color(0.48f, 0.42f, 1.00f);

            Vector3 startL = _lockCenter + new Vector3(-3.4f, 1.2f, 0f);
            Vector3 startR = _lockCenter + new Vector3(3.4f, 1.2f, 0f);
            _droneL = CreateDroneVisual("VanguardDrone_L", startL);
            _droneR = CreateDroneVisual("VanguardDrone_R", startR);

            // Phase 1 (0.00 - 0.45s): Radar lock zone (NO slow!)
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(_lockCenter, 2.0f, neonCyan, 0.45f);
                ShadowVFXManager.Instance.SpawnDigitalShards(startL, neonCyan, 5);
                ShadowVFXManager.Instance.SpawnDigitalShards(startR, neonCyan, 5);
            }

            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                while (Time.timeScale == 0f) yield return null;
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Phase 2 (0.45 - 0.85s): Pincer diagonal dash at 18f (35 dmg each, parriable + 20% slow 0.35s on hit)
            ProceduralAudio.Play(SoundType.Dash, 0.9f, 1.45f);
            bool hitL = false;
            bool hitR = false;
            elapsed = 0f;
            while (elapsed < 0.40f)
            {
                while (Time.timeScale == 0f) yield return null;
                float dt = Time.deltaTime;
                elapsed += dt;

                if (_droneL != null)
                    _droneL.position = Vector3.MoveTowards(_droneL.position, _lockCenter, 18.0f * dt);
                if (_droneR != null)
                    _droneR.position = Vector3.MoveTowards(_droneR.position, _lockCenter, 18.0f * dt);

                int pincerDmg = Mathf.Max(1, Mathf.RoundToInt(35 * _dmgScale));
                var vanTargets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, vanTargets);
                for (int ti = 0; ti < vanTargets.Count; ti++)
                {
                    FighterController tgt = vanTargets[ti];
                    if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                    if (!hitL && _droneL != null && Vector2.Distance(_droneL.position, tgt.transform.position) <= 1.15f)
                    {
                        hitL = true;
                        tgt.TakeDamage(pincerDmg, new Vector2(4.0f, 1.5f), _owner, true);
                        tgt.ApplyCyberPincerSlow(0.35f);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.8f, 1.4f);
                    }
                    if (!hitR && _droneR != null && Vector2.Distance(_droneR.position, tgt.transform.position) <= 1.15f)
                    {
                        hitR = true;
                        tgt.TakeDamage(pincerDmg, new Vector2(-4.0f, 1.5f), _owner, true);
                        tgt.ApplyCyberPincerSlow(0.35f);
                        ProceduralAudio.Play(SoundType.HitSlash, 0.8f, 1.4f);
                    }
                }
                yield return null;
            }

            // Phase 3 (0.85 - 1.20s): Synchronized Laser Grid detonation (2.0f radius, 95 dmg, unparriable)
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnTelegraphCircle(_lockCenter, 2.0f, plasmaPurple, 0.18f);
            }
            yield return new WaitForSeconds(0.18f);

            ProceduralAudio.Play(SoundType.EnergyBlast, 1.0f, 1.25f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnCyberLaserGridBlast(_lockCenter, 2.0f);
                ShadowVFXManager.Instance.SpawnBattleDebrisBurst(_lockCenter, BattleDebrisTheme.CyberAlloy, count: 7, spreadForce: 7.5f);
                ShadowVFXManager.Instance.SpawnFloorCrater(_lockCenter, BattleDebrisTheme.CyberAlloy, width: 3.0f, duration: 4.0f);
                ShadowVFXManager.Instance.TriggerHitStop(0.06f);
            }
            if (UI.FightHUD.Instance != null)
            {
                UI.FightHUD.Instance.TriggerBossImpactFlash(new Color(0.00f, 0.90f, 1.00f), 0.22f);
            }
            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
            {
                GameManager.Instance.gameCamera.Shake(0.40f, 0.24f);
            }

            int laserBlastDmg = Mathf.Max(1, Mathf.RoundToInt(95 * _dmgScale));
            if (_owner != null)
            {
                StoryTargetRegistry.TryDamageAtPoint(_lockCenter, 2.2f, laserBlastDmg, _owner);
            }
            {
                var gridTargets = new System.Collections.Generic.List<FighterController>(4);
                Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, gridTargets);
                for (int ti = 0; ti < gridTargets.Count; ti++)
                {
                    FighterController tgt = gridTargets[ti];
                    if (tgt != null && !tgt.IsDead && !tgt.IsInvulnerable && Vector2.Distance(_lockCenter, tgt.transform.position) <= 2.15f)
                    {
                        float pushDir = tgt.transform.position.x >= _lockCenter.x ? 1f : -1f;
                        tgt.TakeDamage(laserBlastDmg, new Vector2(pushDir * 10.5f, 5.5f), _owner, false);
                    }
                }
            }

            yield return new WaitForSeconds(0.12f);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _active.Remove(this);
        }
    }

    /// <summary>
    /// Ground volcanic lava pool created by SkillId.ForgeQuake (max 1 active per caster).
    /// Deals 12 dmg every 0.5s for 2.5s (max 60 dmg) and applies 15% movement slow while inside.
    /// </summary>
    public class ForgeLavaZone : MonoBehaviour
    {
        private static readonly System.Collections.Generic.Dictionary<FighterController, ForgeLavaZone> _zonesByOwner =
            new System.Collections.Generic.Dictionary<FighterController, ForgeLavaZone>();

        private FighterController _owner;
        private FighterController _target;
        private float _radius;
        private float _duration;
        private float _tickInterval;
        private int _tickDamage;
        private float _elapsed = 0f;
        private float _tickAcc = 0f;
        private SpriteRenderer _poolRenderer;
        private SpriteRenderer _rimRenderer;

        public static void ClearAllZones()
        {
            foreach (var kv in _zonesByOwner)
            {
                if (kv.Value != null && kv.Value.gameObject != null)
                {
                    if (Application.isPlaying) Destroy(kv.Value.gameObject);
                    else DestroyImmediate(kv.Value.gameObject);
                }
            }
            _zonesByOwner.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            foreach (var kv in _zonesByOwner)
            {
                var z = kv.Value;
                if (z == null) continue;
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = z.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.ForgeLavaZone,
                    position = z.transform.position,
                    radius = z._radius
                });
            }
        }

        public static void SpawnOrReplace(Vector3 pos, float radius, float duration, float tickInterval, int tickDamage, FighterController owner, FighterController target)
        {
            if (owner != null && _zonesByOwner.TryGetValue(owner, out ForgeLavaZone existing) && existing != null)
            {
                Destroy(existing.gameObject);
            }

            float floorTopY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.FloorTopY : -3.80f;
            GameObject go = new GameObject("ForgeLavaZone");
            go.transform.position = new Vector3(pos.x, floorTopY + 0.14f, 0f);
            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();

            GameObject pool = new GameObject("LavaPoolFill");
            pool.transform.SetParent(go.transform, false);
            SpriteRenderer psr = pool.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetCircle(64);
            psr.color = new Color(1.00f, 0.32f, 0.05f, 0.92f);
            psr.sortingOrder = 10;
            ProceduralSprites.SetWorldSize(pool.transform, psr.sprite, radius * 2.10f, 0.72f);

            GameObject rim = new GameObject("LavaPoolRim");
            rim.transform.SetParent(go.transform, false);
            SpriteRenderer rsr = rim.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.18f);
            rsr.sharedMaterial = hdrAdd;
            rsr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.80f, 0.18f, 0.98f), 1.55f);
            rsr.sortingOrder = 11;
            ProceduralSprites.SetWorldSize(rim.transform, rsr.sprite, radius * 2.18f, 0.82f);

            // Rising heat glow ribbon hovering visibly above the boiling magma pool
            GameObject heatGlow = new GameObject("LavaPoolHeatAura");
            heatGlow.transform.SetParent(go.transform, false);
            heatGlow.transform.localPosition = new Vector3(0f, 0.42f, 0f);
            SpriteRenderer hsr = heatGlow.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetGlowHalo(128);
            hsr.sharedMaterial = hdrAdd;
            hsr.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.42f, 0.08f, 0.45f), 1.35f);
            hsr.sortingOrder = 12;
            ProceduralSprites.SetWorldSize(heatGlow.transform, hsr.sprite, radius * 2.25f, 1.35f);

            ForgeLavaZone zone = go.AddComponent<ForgeLavaZone>();
            zone._owner = owner;
            zone._target = target;
            zone._radius = radius;
            zone._duration = duration;
            zone._tickInterval = tickInterval;
            zone._tickDamage = tickDamage;
            zone._poolRenderer = psr;
            zone._rimRenderer = rsr;

            if (owner != null) _zonesByOwner[owner] = zone;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
                return;
            }

            float lifeRatio = Mathf.Clamp01(_elapsed / _duration);
            float boil = 0.85f + 0.15f * Mathf.Sin(_elapsed * 14f);

            // Cool down to volcanic ash during the final 0.45s
            Color poolCol = lifeRatio > 0.82f
                ? Color.Lerp(new Color(1f, 0.34f, 0.08f, 0.72f), new Color(0.18f, 0.16f, 0.16f, 0.0f), (lifeRatio - 0.82f) / 0.18f)
                : new Color(1f, 0.34f * boil, 0.08f, 0.72f);
            if (_poolRenderer != null) _poolRenderer.color = poolCol;
            if (_rimRenderer != null)
            {
                Color hdrRim = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.80f, 0.18f, 1f), 1.50f);
                hdrRim.a = lifeRatio > 0.82f ? (1f - (lifeRatio - 0.82f) / 0.18f) * 0.95f : 0.95f * boil;
                _rimRenderer.color = hdrRim;
            }
            if (lifeRatio <= 0.84f && ShadowVFXManager.Instance != null && Random.value < dt * 5.5f)
            {
                Vector3 bubblePos = transform.position + new Vector3(Random.Range(-_radius * 0.82f, _radius * 0.82f), 0.15f, 0f);
                ShadowVFXManager.Instance.SpawnFireBurst(bubblePos, new Color(1f, 0.45f, 0.08f), 2, 0.45f);
            }

            // Apply 15% slow and 12 dmg / 0.5s tick when any hostile target stands inside the lava pool
            var lavaTargets = new System.Collections.Generic.List<FighterController>(4);
            Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, lavaTargets);
            bool anyInsideLava = false;
            for (int ti = 0; ti < lavaTargets.Count; ti++)
            {
                FighterController tgt = lavaTargets[ti];
                if (tgt == null || tgt.IsDead) continue;
                float dx = Mathf.Abs(tgt.transform.position.x - transform.position.x);
                float dy = tgt.transform.position.y - transform.position.y;
                if (dx <= _radius && dy >= -0.8f && dy <= 1.55f)
                {
                    tgt.ApplyForgeLavaSlow(0.20f);
                    anyInsideLava = true;
                }
            }
            if (anyInsideLava)
            {
                _tickAcc += dt;
                if (_tickAcc >= _tickInterval)
                {
                    _tickAcc -= _tickInterval;
                    for (int ti = 0; ti < lavaTargets.Count; ti++)
                    {
                        FighterController tgt = lavaTargets[ti];
                        if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                        float dx = Mathf.Abs(tgt.transform.position.x - transform.position.x);
                        float dy = tgt.transform.position.y - transform.position.y;
                        if (dx <= _radius && dy >= -0.8f && dy <= 1.55f)
                        {
                            tgt.TakeDamage(_tickDamage, Vector2.zero, _owner, false);
                            if (ShadowVFXManager.Instance != null)
                            {
                                ShadowVFXManager.Instance.SpawnHitSparks(tgt.transform.position + Vector3.down * 0.3f, new Color(1f, 0.45f, 0.12f), 5);
                            }
                        }
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (_owner != null && _zonesByOwner.TryGetValue(_owner, out ForgeLavaZone z) && z == this)
            {
                _zonesByOwner.Remove(_owner);
            }
        }
    }

    public class BloodmoonVolleyTracker
    {
        public FighterController owner;
        public int remainingSwords;
        public int maxTotalHits;
        public int hitsDealt;
        public float hitInvulnPerPass;
        public float lastHitTime;
    }

    /// <summary>
    /// Individual crimson blade launched by SkillId.BloodmoonSwords.
    /// Locks onto the target's current position and dashes straight at high speed without steering
    /// so opponents can dodge; pauses 0.6s to re-lock and repeats for 4 dashes before returning.
    /// </summary>
    public class BloodmoonHomingSword : MonoBehaviour
    {
        private enum SwordState
        {
            Dashing,
            Pausing,
            Returning
        }

        private static readonly System.Collections.Generic.List<BloodmoonHomingSword> _activeSwords =
            new System.Collections.Generic.List<BloodmoonHomingSword>();

        private FighterController _owner;
        private FighterController _target;
        private BloodmoonVolleyTracker _tracker;
        private Vector2 _dir;
        private Vector2 _lockedEndPos;
        private int _damage;
        private float _speed;
        private float _pauseDuration;
        private int _maxPasses;
        private float _returnSpeed;

        private SwordState _state = SwordState.Dashing;
        private int _currentPass = 0;
        private float _dashTimer = 0f;
        private float _pauseTimer = 0f;
        private bool _hitThisDash = false;
        private float _trailTimer = 0f;

        public static void ClearAllSwords()
        {
            for (int i = _activeSwords.Count - 1; i >= 0; i--)
            {
                if (_activeSwords[i] != null && _activeSwords[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_activeSwords[i].gameObject);
                    else DestroyImmediate(_activeSwords[i].gameObject);
                }
            }
            _activeSwords.Clear();
        }

        public static void AppendSnapshots(System.Collections.Generic.List<Network.RaidWorldEntityNet> list)
        {
            for (int i = _activeSwords.Count - 1; i >= 0; i--)
            {
                var sw = _activeSwords[i];
                if (sw == null) { _activeSwords.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = sw.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.BloodmoonSword,
                    position = sw.transform.position,
                    rotZ = sw.transform.eulerAngles.z,
                    radius = 0.85f
                });
            }
        }

        public static void Spawn(
            Vector3 startPos,
            Vector2 initialDir,
            FighterController owner,
            FighterController target,
            BloodmoonVolleyTracker tracker,
            int damagePerHit,
            float swordSpeed,
            float pauseDuration,
            int maxChasePasses,
            float returnSpeed)
        {
            GameObject go = new GameObject("BloodmoonHomingSword");
            go.transform.position = startPos;

            Color bloodRed = new Color(0.68f, 0.04f, 0.08f);
            Color brightCrimson = new Color(1f, 0.24f, 0.26f);

            GameObject blade = new GameObject("Blade");
            blade.transform.SetParent(go.transform, false);
            blade.transform.localScale = new Vector3(1.18f, 0.16f, 1f);
            var bsr = blade.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetSpearHead(96, 24);
            bsr.color = brightCrimson;
            bsr.sortingOrder = 20;

            GameObject glow = new GameObject("CrimsonGlow");
            glow.transform.SetParent(go.transform, false);
            glow.transform.localScale = new Vector3(1.45f, 0.42f, 1f);
            var gsr = glow.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetGlowHalo(64);
            gsr.color = new Color(bloodRed.r, bloodRed.g, bloodRed.b, 0.72f);
            gsr.sortingOrder = 19;

            BloodmoonHomingSword sword = go.AddComponent<BloodmoonHomingSword>();
            sword._owner = owner;
            sword._target = target;
            sword._tracker = tracker;
            sword._dir = initialDir.sqrMagnitude > 0.01f ? initialDir.normalized : Vector2.right;
            sword._damage = damagePerHit;
            sword._speed = swordSpeed;
            sword._pauseDuration = pauseDuration;
            sword._maxPasses = maxChasePasses;
            sword._returnSpeed = returnSpeed;
            sword.BeginLockedDash();

            _activeSwords.Add(sword);
        }

        private void BeginLockedDash()
        {
            _state = SwordState.Dashing;
            _dashTimer = 0f;
            _hitThisDash = false;

            Vector3 lockPos = (_target != null && !_target.IsDead)
                ? _target.transform.position
                : (transform.position + (Vector3)(_dir * 7.5f));

            Vector2 toTarget = (Vector2)(lockPos - transform.position);
            if (toTarget.sqrMagnitude > 0.0025f)
            {
                _dir = toTarget.normalized;
            }

            _lockedEndPos = (Vector2)lockPos + _dir * 1.4f;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting) return;

            if (_owner == null || _owner.IsDead)
            {
                Destroy(gameObject);
                return;
            }

            float dt = Time.deltaTime;

            if (_state == SwordState.Dashing)
            {
                _dashTimer += dt;
                transform.position += (Vector3)(_dir * _speed * dt);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg);

                if (!_hitThisDash && _tracker != null && _tracker.hitsDealt < _tracker.maxTotalHits && Time.time - _tracker.lastHitTime >= _tracker.hitInvulnPerPass)
                {
                    if (StoryTargetRegistry.TryDamageAtPoint(transform.position, 0.95f, _damage, _owner))
                    {
                        _tracker.lastHitTime = Time.time;
                        _tracker.hitsDealt++;
                        _hitThisDash = true;
                    }
                }

                if (!_hitThisDash && _tracker != null && _tracker.hitsDealt < _tracker.maxTotalHits && Time.time - _tracker.lastHitTime >= _tracker.hitInvulnPerPass)
                {
                    var swordTargets = new System.Collections.Generic.List<FighterController>(4);
                    Raid.BossRaidManager.PopulateHostileTargets(_owner, _target, swordTargets);
                    for (int ti = 0; ti < swordTargets.Count; ti++)
                    {
                        FighterController tgt = swordTargets[ti];
                        if (tgt == null || tgt.IsDead || tgt.IsInvulnerable) continue;
                        if (Vector2.Distance(transform.position, tgt.transform.position) <= 0.85f)
                        {
                            _tracker.lastHitTime = Time.time;
                            _tracker.hitsDealt++;
                            _hitThisDash = true;
                            tgt.TakeDamage(_damage, new Vector2(Mathf.Sign(_dir.x) * 5.5f, 2.2f), _owner, true);
                            ProceduralAudio.Play(SoundType.HitSlash, 0.85f, 1.15f);
                            if (ShadowVFXManager.Instance != null)
                            {
                                ShadowVFXManager.Instance.SpawnHitSparks(tgt.transform.position, new Color(0.92f, 0.12f, 0.18f), 14);
                                ShadowVFXManager.Instance.SpawnImpactFlash(tgt.transform.position, new Color(0.82f, 0.06f, 0.10f), 1.7f);
                            }
                            break;
                        }
                    }
                }

                bool reachedLockedSpot = Vector2.Dot(_lockedEndPos - (Vector2)transform.position, _dir) <= 0f;
                if (reachedLockedSpot || _dashTimer >= 0.75f)
                {
                    _currentPass++;
                    if (_currentPass >= _maxPasses)
                    {
                        _state = SwordState.Returning;
                    }
                    else
                    {
                        _state = SwordState.Pausing;
                        _pauseTimer = _pauseDuration;
                    }
                }
            }
            else if (_state == SwordState.Pausing)
            {
                _pauseTimer -= dt;
                if (_target != null && !_target.IsDead)
                {
                    Vector2 aim = (Vector2)(_target.transform.position - transform.position);
                    if (aim.sqrMagnitude > 0.0025f)
                    {
                        float aimAng = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                        transform.rotation = Quaternion.Euler(0f, 0f, aimAng);
                    }
                }

                if (_pauseTimer <= 0f)
                {
                    BeginLockedDash();
                }
            }
            else
            {
                Vector3 targetBack = _owner.transform.position + new Vector3(-_owner.facingDirection * 0.7f, 0.1f, 0f);
                Vector3 toOwner = targetBack - transform.position;
                float dist = toOwner.magnitude;
                if (dist <= 0.75f)
                {
                    Destroy(gameObject);
                    return;
                }
                Vector2 retDir = ((Vector2)toOwner).normalized;
                transform.position += (Vector3)(retDir * _returnSpeed * dt);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(retDir.y, retDir.x) * Mathf.Rad2Deg);
            }

            if (_state != SwordState.Pausing)
            {
                _trailTimer += dt;
                if (_trailTimer >= 0.045f && ShadowVFXManager.Instance != null)
                {
                    _trailTimer = 0f;
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, Vector3.one * 0.65f, new Color(0.58f, 0.02f, 0.06f), 0.13f);
                }
            }
        }

        private void OnDestroy()
        {
            _activeSwords.Remove(this);
            if (_tracker != null)
            {
                _tracker.remainingSwords--;
                if (_tracker.remainingSwords <= 0 && _tracker.owner != null)
                {
                    _tracker.owner.OnBloodmoonVolleyReturned();
                }
            }
        }
    }
}
