using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Weapons;
using ShadowFight2D.Skills;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;
using ShadowFight2D.Combat;

namespace ShadowFight2D.Fighters
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public partial class FighterController : MonoBehaviour
    {
        [Header("Identity")]
        public PlayerId playerId = PlayerId.Player1;
        public string fighterName = "Shadow Warrior";
        public Color themeColor = Color.cyan;
        public int colorIndex = 0;
        public SkinType skinType = SkinType.Classic;
        public ControlType controlType = ControlType.Human;

        [Header("Stats")]
        public int maxHealth = 1000;
        public int currentHealth = 1000;
        public float maxMana = 100f;
        public float currentMana = 50f;
        public float manaRegenRate = 4.5f;
        public float maxStamina = 100f;
        public float currentStamina = 100f;
        public float staminaRegenRate = 24f;
        public float staminaRegenDelay = 0.55f;
        private float _lastStaminaSpendTime = -10f;
        private float _lastLowStaminaNoticeTime = -10f;

        [Header("Movement")]
        public float moveSpeed = 8.5f;
        public float jumpForce = 15.5f;
        public float speedMultiplier = 1f;
        public float storySlowMultiplier = 1f;
        public float jumpMultiplier = 1f;
        public float damageMultiplier = 1f;
        public float baseDamageMultiplier = 1f;
        public bool isStoryGravityLocked = false;
        private Coroutine _hitStunCoroutine;
        private float _hitStunEndTime = -10f;
        public int maxJumps = 2;
        private int _jumpsRemaining = 2;
        private float _jumpBufferTimer = 0f;
        private float _dropThroughTimer = 0f;

        [Header("Dash (Omnidirectional)")]
        public float dashSpeed = 22f;
        public float dashDuration = 0.22f;
        public float dashCooldown = 1.35f;
        public float dashCooldownMultiplier = 1f;
        private float _lastDashTime = -10f;
        private bool _isDashing = false;
        private Vector2 _dashDirection;

        [Header("Match Stats & Arena Status")]
        public int matchTotalDamageDealt = 0;
        public int matchMaxCombo = 0;
        public int matchParryCount = 0;
        public string activeArenaBuffText = "";
        public Color activeArenaBuffColor = Color.white;
        private float _lastCombatActivityTime = -10f;

        [Header("Loadout")]
        public WeaponType weaponType = WeaponType.Katana;
        public SkillId skill1 = SkillId.ShadowStep;
        public SkillId skill2 = SkillId.DarkSurge;

        [Header("Combat State")]
        public FighterState state = FighterState.Idle;
        public bool isGrounded = false;
        public int facingDirection = 1; // 1 = right, -1 = left
        public FighterController opponent;

        [Header("Co-op Boss Raid State")]
        public bool isRaidPlayer = false;
        public bool isRaidBoss = false;
        public int raidSlotIndex = -1;
        public bool isDowned = false;
        public float reviveProgress = 0f;
        public float raidInvulnUntil = -10f;
        public float raidStunImmunityUntil = -10f;

        // Block & Parry
        private bool _isBlocking = false;
        private float _blockStartTime = -10f;
        private const float PARRY_WINDOW = 0.18f;

        private bool _isCounterStance = false;
        private bool _counterTriggered = false;
        private FighterController _counterAttacker = null;

        // Combos
        private int _comboIndex = 0;
        private float _lastAttackTime = -10f;
        private int _currentComboCount = 0;
        private float _comboResetTimer = 0f;

        // Cooldowns
        public float heavyAttackCooldown = 0.3f;
        public float parryCooldown = 0.25f;
        private float _lastHeavyAttackEndTime = -10f;
        private float _lastParryTime = -10f;
        private float _lastSkill1Time = -10f;
        private float _lastSkill2Time = -10f;

        // Components
        private Rigidbody2D _rb;
        private CircleCollider2D _collider;
        private WeaponVisualRenderer _weaponRenderer;
        private GameObject _visualBody;
        private SpriteRenderer _bodyRenderer;
        private SpriteRenderer _glowRenderer;
        private Material _defaultSpriteMaterial;
        private SpriteRenderer _eyeRenderer;
        private BossVisualOverhaulRig _bossOverhaulRig;
        private GameObject _skinDecorRoot;
        private Transform _skinOrbitRoot;
        private Transform _skinOuterOrbitRoot;
        private Transform _skinScarfTail;

        private Vector2 _squashStretch = Vector2.one;
        private float _visualTilt = 0f;
        private float _attackTilt = 0f;
        private bool _wasGrounded = true;

        // Cached Data
        public WeaponData WeaponData { get; private set; }
        public SkillData Skill1Data { get; private set; }
        public SkillData Skill2Data { get; private set; }

        public bool IsDead => currentHealth <= 0;
        public bool IsInvulnerable => _isDashing || isDowned || Time.time < raidInvulnUntil || state == FighterState.Dead || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting);
        public bool CanAct => !IsDead && !isDowned && UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Fighting;
        public bool IsDashing => _isDashing;
        public bool IsBlocking => _isBlocking;
        public float EffectiveDashCooldown => dashCooldown * Mathf.Max(0.25f, dashCooldownMultiplier);
        public float DashCooldownProgress => Mathf.Clamp01((Time.time - _lastDashTime) / EffectiveDashCooldown);
        public float HeavyCooldownProgress
        {
            get
            {
                if (state == FighterState.HeavyAttack) return 0f;
                return Mathf.Clamp01((Time.time - _lastHeavyAttackEndTime) / heavyAttackCooldown);
            }
        }
        public float ParryCooldownProgress => Mathf.Clamp01((Time.time - _lastParryTime) / parryCooldown);
        public float Skill1CooldownProgress => Mathf.Clamp01((Time.time - _lastSkill1Time) / Skill1Data.cooldown);
        public float Skill2CooldownProgress => Mathf.Clamp01((Time.time - _lastSkill2Time) / Skill2Data.cooldown);

        public void ResetAllCooldowns()
        {
            _lastDashTime = -100f;
            _lastHeavyAttackEndTime = -100f;
            _lastParryTime = -100f;
            _lastSkill1Time = -100f;
            _lastSkill2Time = -100f;
        }
        public int ComboHits => _currentComboCount;
        private Vector2 _savedVelocityBeforePause;

        public void ResetMatchStats()
        {
            matchTotalDamageDealt = 0;
            matchMaxCombo = 0;
            matchParryCount = 0;
        }

        public bool IsHostileTo(FighterController target)
        {
            return Raid.BossRaidManager.AreHostile(this, target);
        }

        public int GetActiveHostileTargets(List<FighterController> buffer)
        {
            return Raid.BossRaidManager.PopulateHostileTargets(this, opponent, buffer);
        }

        public int GetMaxMultiTargetHits()
        {
            if (isRaidBoss && bossMechanic != null && bossMechanic.isActive && bossMechanic.isRaidMode)
            {
                return Mathf.Max(1, bossMechanic.raidMaxMultiTargetHits);
            }
            return 3;
        }

        public void EnterRaidDownedState()
        {
            if (isDowned) return;
            StopAllCoroutines();
            _hitStunCoroutine = null;
            _hitStunEndTime = -10f;
            _isDashing = false;
            _isBlocking = false;
            _isCounterStance = false;
            isDowned = true;
            reviveProgress = 0f;
            currentHealth = 1;
            state = FighterState.KnockedDown;
            if (_rb != null)
            {
                _rb.linearVelocity = new Vector2(0f, Mathf.Min(0f, _rb.linearVelocity.y));
                _rb.gravityScale = 3.6f;
            }
            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = new Color(0.32f, 0.34f, 0.40f, 0.72f);
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, new Color(0.22f, 0.96f, 0.68f), 2.8f, 0.35f);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.85f, "GỤC NGÃ — CẦN CỨU HỘ!", new Color(1f, 0.72f, 0.24f));
            }
            ProceduralAudio.Play(SoundType.ArmorBreak, 0.80f, 0.72f);
        }

        public void CompleteRaidRevive(float healPercent)
        {
            if (!isDowned) return;
            isDowned = false;
            reviveProgress = 0f;
            int targetHp = Mathf.Clamp(Mathf.RoundToInt(EffectiveMaxHealth * Mathf.Clamp01(healPercent)), 1, EffectiveMaxHealth);
            currentHealth = targetHp;
            currentStamina = maxStamina * 0.75f;
            state = FighterState.Idle;
            raidInvulnUntil = Time.time + 1.5f;
            _squashStretch = new Vector2(0.82f, 1.24f);
            _attackTilt = 0f;
            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = GetBaseBodyColor();
            }
            if (_bossOverhaulRig != null && _bossOverhaulRig.HasTintableArt)
            {
                _bossOverhaulRig.SetArtTint(Color.white);
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnHealBurst(transform.position, new Color(0.22f, 0.98f, 0.62f), 2.2f);
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, new Color(0.22f, 0.98f, 0.62f), 3.4f, 0.32f);
                ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.9f, $"ĐƯỢC CỨU! (+{targetHp} HP)", new Color(0.25f, 1f, 0.62f));
            }
            ProceduralAudio.Play(SoundType.HealChime, 0.95f, 1.08f);
        }

        public void ForceKillFromRaidWipe()
        {
            isDowned = false;
            reviveProgress = 0f;
            currentHealth = 0;
            Die();
        }

        public void RegisterHitCombo()
        {
            _currentComboCount++;
            _comboResetTimer = 0f;
            if (_currentComboCount > matchMaxCombo)
            {
                matchMaxCombo = _currentComboCount;
            }
        }

        public bool HasStamina(float cost)
        {
            return currentStamina >= cost;
        }

        public bool TryConsumeStamina(float cost)
        {
            if (cost <= 0f) return true;
            if (currentStamina < cost)
            {
                if (Time.time - _lastLowStaminaNoticeTime > 0.65f)
                {
                    _lastLowStaminaNoticeTime = Time.time;
                    ProceduralAudio.Play(SoundType.MenuClick, 0.45f, 0.55f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnStatusText(transform.position, "HẾT THỂ LỰC!", new Color(1f, 0.68f, 0.18f));
                    }
                }
                return false;
            }
            currentStamina = Mathf.Max(0f, currentStamina - cost);
            _lastStaminaSpendTime = Time.time;
            return true;
        }

        public void RestoreStamina(float amount)
        {
            currentStamina = Mathf.Min(maxStamina, currentStamina + amount);
        }

        private float GetArenaHorizontalLimit()
        {
            float halfW = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.arenaWidth * 0.5f : 17f;
            return Mathf.Max(4f, halfW - 1.25f);
        }

        private float GetSafeTeleportX(FighterController target, float offsetBehind)
        {
            float limit = GetArenaHorizontalLimit() - 0.15f;
            float behindX = target.transform.position.x - (target.facingDirection * offsetBehind);
            if (behindX < -limit || behindX > limit)
            {
                float frontX = target.transform.position.x + (target.facingDirection * offsetBehind);
                return Mathf.Clamp(frontX, -limit, limit);
            }
            return Mathf.Clamp(behindX, -limit, limit);
        }

        public void ClampWithinArenaBounds()
        {
            float limitX = GetArenaHorizontalLimit();
            float minY = (Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f) + 1.05f;
            float maxY = 12.6f;

            Vector3 pos = transform.position;
            bool clampedX = false;
            bool clampedY = false;

            if (pos.x < -limitX)
            {
                pos.x = -limitX;
                clampedX = true;
            }
            else if (pos.x > limitX)
            {
                pos.x = limitX;
                clampedX = true;
            }

            if (pos.y < minY)
            {
                pos.y = minY;
                clampedY = true;
            }
            else if (pos.y > maxY)
            {
                pos.y = maxY;
                clampedY = true;
            }

            if (clampedX || clampedY)
            {
                transform.position = pos;
                if (_rb != null)
                {
                    Vector2 vel = _rb.linearVelocity;
                    if (clampedX) vel.x = 0f;
                    if (clampedY && ((pos.y <= minY && vel.y < 0f) || (pos.y >= maxY && vel.y > 0f))) vel.y = 0f;
                    _rb.linearVelocity = vel;
                }
            }
        }

        public void OnPauseStateChanged(bool isPaused)
        {
            if (isPaused)
            {
                if (_rb != null)
                {
                    _savedVelocityBeforePause = _rb.linearVelocity;
                    _rb.linearVelocity = Vector2.zero;
                }
            }
            else
            {
                if (_rb != null)
                {
                    _rb.linearVelocity = _savedVelocityBeforePause;
                }
            }
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CircleCollider2D>();
            _rb.gravityScale = 3.6f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.freezeRotation = true;

            _collider.radius = 0.55f;
            BuildProceduralBody();
        }

        private void Start()
        {
            ApplyCustomization(themeColor, skinType, colorIndex);
            ApplyLoadout(weaponType, skill1, skill2);
        }

        public void ApplyCustomization(Color newColor, SkinType newSkin, int newColorIdx = 0)
        {
            this.themeColor = newColor;
            this.skinType = newSkin;
            this.colorIndex = newColorIdx;

            if (_glowRenderer != null)
            {
                _glowRenderer.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.35f);
            }
            if (_eyeRenderer != null)
            {
                _eyeRenderer.color = themeColor;
            }
            BuildSkinDecorators();
            if (_weaponRenderer != null)
            {
                _weaponRenderer.Setup(weaponType, themeColor);
            }
        }

        public void ApplyLoadout(WeaponType weapon, SkillId s1, SkillId s2)
        {
            this.weaponType = weapon;
            this.skill1 = s1;
            this.skill2 = s2;

            WeaponData = WeaponData.GetDefault(weapon);
            if (WeaponData != null && WeaponData.heavyCooldown > 0f)
            {
                heavyAttackCooldown = WeaponData.heavyCooldown;
            }
            Skill1Data = SkillData.GetDefault(s1);
            Skill2Data = SkillData.GetDefault(s2);

            if (_weaponRenderer != null)
            {
                _weaponRenderer.Setup(weapon, themeColor);
            }
        }

        private void BuildProceduralBody()
        {
            if (_visualBody != null)
            {
                if (Application.isPlaying) Destroy(_visualBody);
                else DestroyImmediate(_visualBody);
            }

            _visualBody = new GameObject("VisualBody");
            _visualBody.transform.SetParent(transform, false);

            // Shadow Body Orb
            GameObject orb = new GameObject("ShadowOrb");
            orb.transform.SetParent(_visualBody.transform, false);
            _bodyRenderer = orb.AddComponent<SpriteRenderer>();
            _bodyRenderer.sprite = ProceduralSprites.GetCircle(128);
            _bodyRenderer.color = new Color(0.08f, 0.08f, 0.1f);
            _bodyRenderer.sortingOrder = 10;
            orb.transform.localScale = Vector3.one * 1.15f;

            // Outer Aura Glow
            GameObject glow = new GameObject("GlowAura");
            glow.transform.SetParent(_visualBody.transform, false);
            _glowRenderer = glow.AddComponent<SpriteRenderer>();
            _defaultSpriteMaterial = _glowRenderer.sharedMaterial;
            _glowRenderer.sprite = ProceduralSprites.GetGlowHalo(128);
            _glowRenderer.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.35f);
            _glowRenderer.sortingOrder = 8;
            glow.transform.localScale = Vector3.one * 1.6f;

            // Glowing Eye / Core
            GameObject eye = new GameObject("GlowEye");
            eye.transform.SetParent(_visualBody.transform, false);
            eye.transform.localPosition = new Vector3(0.22f, 0.12f, 0);
            eye.transform.localScale = new Vector3(0.32f, 0.22f, 1f);

            _eyeRenderer = eye.AddComponent<SpriteRenderer>();
            _eyeRenderer.sprite = ProceduralSprites.GetCircle(64);
            _eyeRenderer.color = themeColor;
            _eyeRenderer.sortingOrder = 11;

            BuildSkinDecorators();

            // Weapon Renderer
            GameObject wObj = new GameObject("WeaponMount");
            wObj.transform.SetParent(_visualBody.transform, false);
            _weaponRenderer = wObj.AddComponent<WeaponVisualRenderer>();
        }

        private void BuildSkinDecorators()
        {
            if (_visualBody == null) return;
            if (_skinDecorRoot != null)
            {
                if (Application.isPlaying) Destroy(_skinDecorRoot);
                else DestroyImmediate(_skinDecorRoot);
            }
            if (_bodyRenderer != null)
            {
                _bodyRenderer.enabled = true;
                _bodyRenderer.color = GetBaseBodyColor();
            }
            if (_eyeRenderer != null) _eyeRenderer.enabled = true;
            if (_glowRenderer != null)
            {
                _glowRenderer.transform.localScale = Vector3.one * 1.6f;
                if (_defaultSpriteMaterial != null) _glowRenderer.sharedMaterial = _defaultSpriteMaterial;
                _glowRenderer.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.35f);
            }
            _bossOverhaulRig = null;

            _skinDecorRoot = new GameObject("SkinDecor");
            _skinDecorRoot.transform.SetParent(_visualBody.transform, false);
            _skinOrbitRoot = null;
            _skinOuterOrbitRoot = null;
            _skinScarfTail = null;

            Color brightTheme = Color.Lerp(themeColor, Color.white, 0.45f);
            Color darkTheme = Color.Lerp(themeColor, Color.black, 0.35f);
            Color goldAccent = new Color(1f, 0.84f, 0.25f);

            switch (skinType)
            {
                case SkinType.Classic:
                {
                    GameObject chiRing = new GameObject("ClassicChiRing");
                    chiRing.transform.SetParent(_skinDecorRoot.transform, false);
                    chiRing.transform.localScale = Vector3.one * 1.18f;
                    var crsr = chiRing.AddComponent<SpriteRenderer>();
                    crsr.sprite = ProceduralSprites.GetRing(128, 0.1f);
                    crsr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.7f);
                    crsr.sortingOrder = 10;

                    GameObject headBand = new GameObject("RoninHeadband");
                    headBand.transform.SetParent(_skinDecorRoot.transform, false);
                    headBand.transform.localPosition = new Vector3(0.02f, 0.32f, 0);
                    headBand.transform.localScale = new Vector3(1.06f, 0.14f, 1f);
                    var hbsr = headBand.AddComponent<SpriteRenderer>();
                    hbsr.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
                    hbsr.color = themeColor;
                    hbsr.sortingOrder = 11;

                    GameObject kasaHat = new GameObject("RoninKasaHat");
                    kasaHat.transform.SetParent(_skinDecorRoot.transform, false);
                    kasaHat.transform.localPosition = new Vector3(-0.02f, 0.46f, 0);
                    kasaHat.transform.localScale = new Vector3(1.52f, 0.85f, 1f);
                    kasaHat.transform.localRotation = Quaternion.Euler(0, 0, 5f);
                    var ksr = kasaHat.AddComponent<SpriteRenderer>();
                    ksr.sprite = ProceduralSprites.GetRoninHat(128, 48);
                    ksr.color = Color.Lerp(new Color(0.18f, 0.2f, 0.26f), themeColor, 0.35f);
                    ksr.sortingOrder = 12;

                    GameObject kasaRim = new GameObject("RoninKasaGlow");
                    kasaRim.transform.SetParent(kasaHat.transform, false);
                    kasaRim.transform.localPosition = new Vector3(0, 0.04f, 0);
                    kasaRim.transform.localScale = new Vector3(0.98f, 0.16f, 1f);
                    var krsr = kasaRim.AddComponent<SpriteRenderer>();
                    krsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    krsr.color = brightTheme;
                    krsr.sortingOrder = 13;

                    GameObject scarfPivot = new GameObject("RoninScarfPivot");
                    scarfPivot.transform.SetParent(_skinDecorRoot.transform, false);
                    scarfPivot.transform.localPosition = new Vector3(-0.36f, 0.24f, 0);
                    _skinScarfTail = scarfPivot.transform;

                    GameObject scarfUpper = new GameObject("ScarfStreamUpper");
                    scarfUpper.transform.SetParent(scarfPivot.transform, false);
                    scarfUpper.transform.localPosition = new Vector3(-0.38f, 0.04f, 0);
                    scarfUpper.transform.localScale = new Vector3(0.78f, 0.2f, 1f);
                    scarfUpper.transform.localRotation = Quaternion.Euler(0, 0, 12f);
                    var susr = scarfUpper.AddComponent<SpriteRenderer>();
                    susr.sprite = ProceduralSprites.GetSlashCrescent(64);
                    susr.color = themeColor;
                    susr.sortingOrder = 9;

                    GameObject scarfLower = new GameObject("ScarfStreamLower");
                    scarfLower.transform.SetParent(scarfPivot.transform, false);
                    scarfLower.transform.localPosition = new Vector3(-0.48f, -0.12f, 0);
                    scarfLower.transform.localScale = new Vector3(0.92f, 0.18f, 1f);
                    scarfLower.transform.localRotation = Quaternion.Euler(0, 0, -8f);
                    var slsr = scarfLower.AddComponent<SpriteRenderer>();
                    slsr.sprite = ProceduralSprites.GetSlashCrescent(64);
                    slsr.color = brightTheme;
                    slsr.sortingOrder = 9;

                    GameObject orbit = new GameObject("ClassicSealsOrbit");
                    orbit.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOrbitRoot = orbit.transform;

                    for (int i = 0; i < 2; i++)
                    {
                        float side = i == 0 ? 0.72f : -0.72f;
                        GameObject seal = new GameObject("ChiSeal_" + i);
                        seal.transform.SetParent(_skinOrbitRoot, false);
                        seal.transform.localPosition = new Vector3(side, 0, 0);
                        seal.transform.localScale = Vector3.one * 0.26f;
                        var ssr = seal.AddComponent<SpriteRenderer>();
                        ssr.sprite = ProceduralSprites.GetDiamondStar(64);
                        ssr.color = brightTheme;
                        ssr.sortingOrder = 12;
                    }
                    break;
                }

                case SkinType.Oni:
                {
                    GameObject auraRing = new GameObject("OniFlameRing");
                    auraRing.transform.SetParent(_skinDecorRoot.transform, false);
                    auraRing.transform.localScale = Vector3.one * 1.28f;
                    var rsr = auraRing.AddComponent<SpriteRenderer>();
                    rsr.sprite = ProceduralSprites.GetRing(128, 0.16f);
                    rsr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.82f);
                    rsr.sortingOrder = 10;

                    GameObject menpo = new GameObject("OniMenpoMask");
                    menpo.transform.SetParent(_skinDecorRoot.transform, false);
                    menpo.transform.localPosition = new Vector3(0.16f, -0.18f, 0);
                    menpo.transform.localScale = new Vector3(0.78f, 0.65f, 1f);
                    var mpsr = menpo.AddComponent<SpriteRenderer>();
                    mpsr.sprite = ProceduralSprites.GetDemonMask(96, 64);
                    mpsr.color = Color.Lerp(themeColor, Color.white, 0.5f);
                    mpsr.sortingOrder = 12;

                    GameObject thirdEye = new GameObject("OniThirdEye");
                    thirdEye.transform.SetParent(_skinDecorRoot.transform, false);
                    thirdEye.transform.localPosition = new Vector3(0.22f, 0.34f, 0);
                    thirdEye.transform.localScale = new Vector3(0.28f, 0.18f, 1f);
                    var tesr = thirdEye.AddComponent<SpriteRenderer>();
                    tesr.sprite = ProceduralSprites.GetDiamondStar(64);
                    tesr.color = Color.white;
                    tesr.sortingOrder = 12;

                    GameObject fHorn = new GameObject("OniHornFront");
                    fHorn.transform.SetParent(_skinDecorRoot.transform, false);
                    fHorn.transform.localPosition = new Vector3(0.16f, 0.46f, 0);
                    fHorn.transform.localScale = new Vector3(0.62f, 0.88f, 1f);
                    fHorn.transform.localRotation = Quaternion.Euler(0, 0, -20f);
                    var fsr = fHorn.AddComponent<SpriteRenderer>();
                    fsr.sprite = ProceduralSprites.GetHorn(64);
                    fsr.color = brightTheme;
                    fsr.sortingOrder = 12;

                    GameObject bHorn = new GameObject("OniHornBack");
                    bHorn.transform.SetParent(_skinDecorRoot.transform, false);
                    bHorn.transform.localPosition = new Vector3(-0.2f, 0.44f, 0);
                    bHorn.transform.localScale = new Vector3(0.54f, 0.78f, 1f);
                    bHorn.transform.localRotation = Quaternion.Euler(0, 0, 18f);
                    var bsr = bHorn.AddComponent<SpriteRenderer>();
                    bsr.sprite = ProceduralSprites.GetHorn(64);
                    bsr.color = darkTheme;
                    bsr.sortingOrder = 9;

                    GameObject cHorn = new GameObject("OniHornCenter");
                    cHorn.transform.SetParent(_skinDecorRoot.transform, false);
                    cHorn.transform.localPosition = new Vector3(-0.02f, 0.52f, 0);
                    cHorn.transform.localScale = new Vector3(0.38f, 0.56f, 1f);
                    cHorn.transform.localRotation = Quaternion.Euler(0, 0, -4f);
                    var chsr = cHorn.AddComponent<SpriteRenderer>();
                    chsr.sprite = ProceduralSprites.GetHorn(64);
                    chsr.color = goldAccent;
                    chsr.sortingOrder = 11;

                    GameObject orbit = new GameObject("OniWillOWisps");
                    orbit.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOrbitRoot = orbit.transform;

                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i * 90f * Mathf.Deg2Rad;
                        GameObject wisp = new GameObject("HellfireWisp_" + i);
                        wisp.transform.SetParent(_skinOrbitRoot, false);
                        wisp.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.82f, Mathf.Sin(angle) * 0.82f, 0);
                        wisp.transform.localScale = Vector3.one * 0.24f;
                        var wsr = wisp.AddComponent<SpriteRenderer>();
                        wsr.sprite = ProceduralSprites.GetCircle(64);
                        wsr.color = Color.white;
                        wsr.sortingOrder = 12;

                        GameObject wHalo = new GameObject("WispHalo");
                        wHalo.transform.SetParent(wisp.transform, false);
                        wHalo.transform.localScale = Vector3.one * 2.6f;
                        var whsr = wHalo.AddComponent<SpriteRenderer>();
                        whsr.sprite = ProceduralSprites.GetGlowHalo(64);
                        whsr.color = themeColor;
                        whsr.sortingOrder = 11;
                    }
                    break;
                }

                case SkinType.Taiji:
                {
                    GameObject outerBagua = new GameObject("BaguaOuterOrbit");
                    outerBagua.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOuterOrbitRoot = outerBagua.transform;

                    GameObject bagua = new GameObject("BaguaRing");
                    bagua.transform.SetParent(_skinOuterOrbitRoot, false);
                    bagua.transform.localScale = Vector3.one * 1.48f;
                    var bgsr = bagua.AddComponent<SpriteRenderer>();
                    bgsr.sprite = ProceduralSprites.GetBaguaRing(128);
                    bgsr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.78f);
                    bgsr.sortingOrder = 9;

                    GameObject orbit = new GameObject("TaijiOrbit");
                    orbit.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOrbitRoot = orbit.transform;

                    GameObject symbol = new GameObject("TaijiCore");
                    symbol.transform.SetParent(_skinOrbitRoot, false);
                    symbol.transform.localScale = Vector3.one * 1.08f;
                    var ssr = symbol.AddComponent<SpriteRenderer>();
                    ssr.sprite = ProceduralSprites.GetTaijiSymbol(128);
                    ssr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.9f);
                    ssr.sortingOrder = 10;

                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i * 90f * Mathf.Deg2Rad;
                        GameObject bead = new GameObject("SpiritBead_" + i);
                        bead.transform.SetParent(_skinOrbitRoot, false);
                        bead.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.78f, Mathf.Sin(angle) * 0.78f, 0);
                        bead.transform.localScale = Vector3.one * 0.24f;
                        var bsr = bead.AddComponent<SpriteRenderer>();
                        bsr.sprite = ProceduralSprites.GetCircle(64);
                        bsr.color = (i % 2 == 0) ? themeColor : Color.white;
                        bsr.sortingOrder = 12;

                        GameObject bGlow = new GameObject("BeadGlow");
                        bGlow.transform.SetParent(bead.transform, false);
                        bGlow.transform.localScale = Vector3.one * 2.2f;
                        var bgs = bGlow.AddComponent<SpriteRenderer>();
                        bgs.sprite = ProceduralSprites.GetGlowHalo(64);
                        bgs.color = (i % 2 == 0) ? brightTheme : themeColor;
                        bgs.sortingOrder = 11;
                    }
                    break;
                }

                case SkinType.Cyber:
                {
                    GameObject armorRing = new GameObject("CyberArmor");
                    armorRing.transform.SetParent(_skinDecorRoot.transform, false);
                    armorRing.transform.localScale = Vector3.one * 1.24f;
                    var arsr = armorRing.AddComponent<SpriteRenderer>();
                    arsr.sprite = ProceduralSprites.GetBaguaRing(128);
                    arsr.color = brightTheme;
                    arsr.sortingOrder = 10;

                    GameObject coreReactor = new GameObject("CyberCoreReactor");
                    coreReactor.transform.SetParent(_skinDecorRoot.transform, false);
                    coreReactor.transform.localPosition = new Vector3(0.05f, -0.14f, 0);
                    coreReactor.transform.localScale = Vector3.one * 0.42f;
                    var crsr = coreReactor.AddComponent<SpriteRenderer>();
                    crsr.sprite = ProceduralSprites.GetDiamondStar(64);
                    crsr.color = Color.white;
                    crsr.sortingOrder = 12;

                    GameObject visor = new GameObject("CyberVisor");
                    visor.transform.SetParent(_skinDecorRoot.transform, false);
                    visor.transform.localPosition = new Vector3(0.22f, 0.14f, 0);
                    visor.transform.localScale = new Vector3(0.62f, 0.36f, 1f);
                    var vsr = visor.AddComponent<SpriteRenderer>();
                    vsr.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
                    vsr.color = brightTheme;
                    vsr.sortingOrder = 12;

                    GameObject visorLine = new GameObject("CyberVisorScanline");
                    visorLine.transform.SetParent(visor.transform, false);
                    visorLine.transform.localScale = new Vector3(0.92f, 0.24f, 1f);
                    var vlsr = visorLine.AddComponent<SpriteRenderer>();
                    vlsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    vlsr.color = Color.white;
                    vlsr.sortingOrder = 13;

                    GameObject wingRoot = new GameObject("CyberWings");
                    wingRoot.transform.SetParent(_skinDecorRoot.transform, false);
                    wingRoot.transform.localPosition = new Vector3(-0.28f, 0.08f, 0);
                    _skinScarfTail = wingRoot.transform;

                    GameObject uWing = new GameObject("MechaWingUpper");
                    uWing.transform.SetParent(wingRoot.transform, false);
                    uWing.transform.localPosition = new Vector3(-0.15f, 0.16f, 0);
                    uWing.transform.localScale = new Vector3(-0.92f, 0.72f, 1f);
                    uWing.transform.localRotation = Quaternion.Euler(0, 0, -18f);
                    var uwsr = uWing.AddComponent<SpriteRenderer>();
                    uwsr.sprite = ProceduralSprites.GetMechaWing(96, 64);
                    uwsr.color = themeColor;
                    uwsr.sortingOrder = 9;

                    GameObject lWing = new GameObject("MechaWingLower");
                    lWing.transform.SetParent(wingRoot.transform, false);
                    lWing.transform.localPosition = new Vector3(-0.12f, -0.14f, 0);
                    lWing.transform.localScale = new Vector3(-0.76f, 0.56f, 1f);
                    lWing.transform.localRotation = Quaternion.Euler(0, 0, 16f);
                    var lwsr = lWing.AddComponent<SpriteRenderer>();
                    lwsr.sprite = ProceduralSprites.GetMechaWing(96, 64);
                    lwsr.color = brightTheme;
                    lwsr.sortingOrder = 9;

                    GameObject orbit = new GameObject("CyberNodes");
                    orbit.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOrbitRoot = orbit.transform;

                    Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
                    for (int i = 0; i < dirs.Length; i++)
                    {
                        GameObject node = new GameObject("CyberNode_" + i);
                        node.transform.SetParent(_skinOrbitRoot, false);
                        node.transform.localPosition = dirs[i] * 0.76f;
                        node.transform.localScale = Vector3.one * 0.32f;
                        var nsr = node.AddComponent<SpriteRenderer>();
                        nsr.sprite = ProceduralSprites.GetShuriken(64);
                        nsr.color = brightTheme;
                        nsr.sortingOrder = 11;
                    }
                    break;
                }

                case SkinType.Celestial:
                {
                    GameObject crown = new GameObject("CelestialCrown");
                    crown.transform.SetParent(_skinDecorRoot.transform, false);
                    crown.transform.localPosition = new Vector3(0f, 0.52f, 0);
                    crown.transform.localScale = new Vector3(0.86f, 0.65f, 1f);
                    var crsr = crown.AddComponent<SpriteRenderer>();
                    crsr.sprite = ProceduralSprites.GetCrown(96, 56);
                    crsr.color = goldAccent;
                    crsr.sortingOrder = 12;

                    GameObject ring1 = new GameObject("CelestialHaloPrimary");
                    ring1.transform.SetParent(_skinDecorRoot.transform, false);
                    ring1.transform.localScale = new Vector3(1.76f, 0.48f, 1f);
                    ring1.transform.localRotation = Quaternion.Euler(0, 0, 24f);
                    var hsr1 = ring1.AddComponent<SpriteRenderer>();
                    hsr1.sprite = ProceduralSprites.GetRing(128, 0.16f);
                    hsr1.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.85f);
                    hsr1.sortingOrder = 11;

                    GameObject ring2 = new GameObject("CelestialHaloSecondary");
                    ring2.transform.SetParent(_skinDecorRoot.transform, false);
                    ring2.transform.localScale = new Vector3(1.62f, 0.44f, 1f);
                    ring2.transform.localRotation = Quaternion.Euler(0, 0, -24f);
                    var hsr2 = ring2.AddComponent<SpriteRenderer>();
                    hsr2.sprite = ProceduralSprites.GetRing(128, 0.12f);
                    hsr2.color = new Color(goldAccent.r, goldAccent.g, goldAccent.b, 0.72f);
                    hsr2.sortingOrder = 9;

                    GameObject orbit = new GameObject("CelestialStarsInner");
                    orbit.transform.SetParent(_skinDecorRoot.transform, false);
                    _skinOrbitRoot = orbit.transform;

                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * 60f * Mathf.Deg2Rad;
                        GameObject star = new GameObject("Star_" + i);
                        star.transform.SetParent(_skinOrbitRoot, false);
                        star.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.84f, Mathf.Sin(angle) * 0.84f, 0);
                        star.transform.localScale = Vector3.one * ((i % 2 == 0) ? 0.36f : 0.24f);
                        var ssr = star.AddComponent<SpriteRenderer>();
                        ssr.sprite = ProceduralSprites.GetDiamondStar(64);
                        ssr.color = (i % 2 == 0) ? brightTheme : goldAccent;
                        ssr.sortingOrder = 12;
                    }
                    break;
                }
                default:
                    BuildStorySkinDecorators(brightTheme, darkTheme, goldAccent);
                    break;
            }
        }

        private void Update()
        {
            if (IsDead) return;

            // Completely freeze activities when paused
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (UI.FightHUD.Instance != null && (UI.FightHUD.Instance.matchState == MatchState.Selection || UI.FightHUD.Instance.matchState == MatchState.RoundIntro || UI.FightHUD.Instance.matchState == MatchState.MatchOver))
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                state = FighterState.Idle;
                UpdateVisualTransform();
                return;
            }

            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.isTrainingMode && Time.time - _lastCombatActivityTime > 2.2f && state != FighterState.HitStun)
            {
                if (currentHealth < maxHealth)
                {
                    currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.CeilToInt(350f * Time.deltaTime));
                }
                if (currentMana < maxMana)
                {
                    currentMana = Mathf.Min(maxMana, currentMana + 45f * Time.deltaTime);
                }
                if (currentStamina < maxStamina)
                {
                    currentStamina = Mathf.Min(maxStamina, currentStamina + 65f * Time.deltaTime);
                }
            }

            if (_dropThroughTimer > 0f)
            {
                _dropThroughTimer -= Time.deltaTime;
            }

            UpdateOneWayPlatformCollisions();

            currentMana = Mathf.Min(maxMana, currentMana + manaRegenRate * Time.deltaTime);

            if (Time.time - _lastStaminaSpendTime >= staminaRegenDelay && state != FighterState.Attack && state != FighterState.HeavyAttack && !_isDashing)
            {
                float sRate = _isBlocking ? 8f : staminaRegenRate;
                if (suffocationTimer > 0f) sRate *= 0.40f;
                currentStamina = Mathf.Min(maxStamina, currentStamina + sRate * Time.deltaTime);
            }

            // Combo reset timer
            if (_currentComboCount > 0)
            {
                _comboResetTimer += Time.deltaTime;
                if (_comboResetTimer > 1.25f)
                {
                    _currentComboCount = 0;
                }
            }

            // Ground check
            CheckGrounded();

            // Ensure physical pass-through: fighters NEVER block each other physically
            if (opponent != null && _collider != null)
            {
                Collider2D oppCol = opponent.GetComponent<Collider2D>();
                if (oppCol != null)
                {
                    Physics2D.IgnoreCollision(_collider, oppCol, true);
                }
            }

            // Downed teammate in Co-op Boss Raid: cannot act, stays grounded awaiting 3.0s rescue
            if (isDowned)
            {
                if (_rb != null)
                {
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                }
                state = FighterState.KnockedDown;
                if (_bodyRenderer != null)
                {
                    float pulse = 0.52f + 0.25f * Mathf.Sin(Time.time * 6f);
                    Color downedTint = Color.Lerp(new Color(0.32f, 0.34f, 0.40f), new Color(0.22f, 0.95f, 0.66f), reviveProgress);
                    downedTint.a = pulse + reviveProgress * 0.25f;
                    _bodyRenderer.color = downedTint;
                }
                _attackTilt = -facingDirection * 65f;
                CheckGrounded();
                UpdateVisualTransform();
                ClampWithinArenaBounds();
                return;
            }

            // Handle Input if human controlled (offline only)
            // In network mode, ShadowNetworkController handles input collection and calls ExecuteNetworkInputs directly.
            if (controlType == ControlType.Human && (!Mirror.NetworkClient.active || Mirror.NetworkServer.active))
            {
                HandlePlayerInput();
            }

            // Eye position facing forward with subtle vertical gaze towards opponent
            if (_eyeRenderer != null)
            {
                float vertGaze = opponent != null ? Mathf.Clamp((opponent.transform.position.y - transform.position.y) * 0.08f, -0.06f, 0.10f) : 0f;
                _eyeRenderer.transform.localPosition = new Vector3(0.22f, 0.12f + vertGaze, 0);
            }

            UpdateStoryFighterSystems();
            UpdateVisualTransform();
            ClampWithinArenaBounds();
        }

        private void UpdateOneWayPlatformCollisions()
        {
            if (_collider == null || Arena.ArenaBuilder.Instance == null) return;

            bool shouldPassThrough = (_rb != null && _rb.linearVelocity.y > 0.08f) || _dropThroughTimer > 0f;
            var platforms = Arena.ArenaBuilder.Instance.oneWayPlatforms;
            for (int i = 0; i < platforms.Count; i++)
            {
                if (platforms[i] != null)
                {
                    Physics2D.IgnoreCollision(_collider, platforms[i], shouldPassThrough);
                }
            }
        }

        private bool IsIgnoredOneWayPlatform(Collider2D col)
        {
            if (col == null || Arena.ArenaBuilder.Instance == null) return false;
            bool shouldPassThrough = (_rb != null && _rb.linearVelocity.y > 0.08f) || _dropThroughTimer > 0f;
            if (!shouldPassThrough) return false;
            return Arena.ArenaBuilder.Instance.oneWayPlatforms.Contains(col);
        }

        private void UpdateVisualTransform()
        {
            float horizSpeed = Mathf.Abs(_rb != null ? _rb.linearVelocity.x : 0f);

            // Dynamic locomotion squash/stretch & idle breathing
            if (state == FighterState.Idle || state == FighterState.Move)
            {
                if (isGrounded && horizSpeed > 0.5f)
                {
                    // Running cycle bounce and squash
                    float runCycle = Time.time * (11f + horizSpeed * 0.7f);
                    float bounceY = Mathf.Abs(Mathf.Sin(runCycle)) * 0.14f;
                    float squashX = 1f + Mathf.Sin(runCycle * 2f) * 0.09f;
                    _squashStretch = Vector2.Lerp(_squashStretch, new Vector2(squashX, 1f / squashX), Time.deltaTime * 18f);
                    if (_visualBody != null)
                    {
                        _visualBody.transform.localPosition = new Vector3(0, bounceY, 0);
                    }
                }
                else if (isGrounded)
                {
                    // Idle breathing bob
                    float breath = Mathf.Sin(Time.time * 3.5f) * 0.04f;
                    _squashStretch = Vector2.Lerp(_squashStretch, new Vector2(1f - breath * 0.5f, 1f + breath), Time.deltaTime * 6f);
                    if (_visualBody != null)
                    {
                        _visualBody.transform.localPosition = Vector3.Lerp(_visualBody.transform.localPosition, Vector3.zero, Time.deltaTime * 10f);
                    }
                }
                else if (_rb != null)
                {
                    // In-air vertical velocity stretch
                    float vy = _rb.linearVelocity.y;
                    float stretchY = Mathf.Clamp(1f + vy * 0.025f, 0.75f, 1.35f);
                    float squashX = 1f / Mathf.Sqrt(stretchY);
                    _squashStretch = Vector2.Lerp(_squashStretch, new Vector2(squashX, stretchY), Time.deltaTime * 12f);
                }
            }
            else if (state != FighterState.Attack && state != FighterState.HeavyAttack && state != FighterState.SkillCast)
            {
                _squashStretch = Vector2.Lerp(_squashStretch, Vector2.one, Time.deltaTime * 12f);
            }

            float targetTilt = 0f;
            if (_rb != null && state != FighterState.Dead)
            {
                targetTilt = Mathf.Clamp(-_rb.linearVelocity.x * 1.5f, -16f, 16f);
            }
            _visualTilt = Mathf.Lerp(_visualTilt, targetTilt + _attackTilt, Time.deltaTime * 18f);

            if (_visualBody != null)
            {
                _visualBody.transform.localScale = new Vector3(facingDirection * _squashStretch.x, _squashStretch.y, 1f);
                _visualBody.transform.localRotation = Quaternion.Euler(0, 0, _visualTilt);
            }

            if (_skinOrbitRoot != null)
            {
                _skinOrbitRoot.Rotate(0, 0, -95f * Time.deltaTime);
            }
            if (_skinOuterOrbitRoot != null)
            {
                _skinOuterOrbitRoot.Rotate(0, 0, 55f * Time.deltaTime);
            }
            if (_skinScarfTail != null)
            {
                float velX = _rb != null ? _rb.linearVelocity.x : 0f;
                float velY = _rb != null ? _rb.linearVelocity.y : 0f;
                float lagAngle = -velX * facingDirection * 3.8f - velY * 2.2f;
                float wave = Mathf.Sin(Time.time * (10f + Mathf.Abs(velX) * 0.5f)) * (12f + Mathf.Abs(velX) * 1.8f);
                float targetAngle = Mathf.Clamp(lagAngle + wave, -75f, 75f);
                _skinScarfTail.localRotation = Quaternion.Slerp(_skinScarfTail.localRotation, Quaternion.Euler(0, 0, targetAngle), Time.deltaTime * 14f);
            }
        }

        private void CheckGrounded()
        {
            bool grounded = false;
            float r = _collider != null ? _collider.radius : 0.55f;

            // 1. Collider Cast downward (ignores self and opponent)
            if (_collider != null)
            {
                ContactFilter2D filter = new ContactFilter2D();
                filter.useTriggers = false;
                RaycastHit2D[] castHits = new RaycastHit2D[8];
                int count = _collider.Cast(Vector2.down, filter, castHits, 0.16f);
                for (int i = 0; i < count; i++)
                {
                    var hitCol = castHits[i].collider;
                    if (hitCol != null && hitCol.gameObject != gameObject &&
                        (opponent == null || hitCol.gameObject != opponent.gameObject) &&
                        hitCol.GetComponent<FighterController>() == null &&
                        !IsIgnoredOneWayPlatform(hitCol))
                    {
                        if (castHits[i].normal.y > 0.3f)
                        {
                            grounded = true;
                            break;
                        }
                    }
                }
            }

            // 2. Multi-point RaycastAll from lower half of circle downwards
            if (!grounded)
            {
                Vector2 centerFoot = (Vector2)transform.position + Vector2.down * (r * 0.7f);
                Vector2 leftFoot = centerFoot + Vector2.left * (r * 0.5f);
                Vector2 rightFoot = centerFoot + Vector2.right * (r * 0.5f);
                float checkDist = r * 0.45f + 0.12f;

                if (RayCheck(centerFoot, checkDist) || RayCheck(leftFoot, checkDist) || RayCheck(rightFoot, checkDist))
                {
                    grounded = true;
                }
            }

            if (!_wasGrounded && grounded && _rb != null && _rb.linearVelocity.y <= 0.1f)
            {
                _squashStretch = new Vector2(1.24f, 0.78f);
            }
            _wasGrounded = grounded;
            isGrounded = grounded;

            // Reset jumps when on ground and descending or resting
            if (isGrounded && _rb != null && _rb.linearVelocity.y <= 0.2f)
            {
                _jumpsRemaining = maxJumps;
            }
        }

        private bool RayCheck(Vector2 origin, float dist)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, dist);
            for (int i = 0; i < hits.Length; i++)
            {
                var hitCol = hits[i].collider;
                if (hitCol != null && hitCol.gameObject != gameObject &&
                    (opponent == null || hitCol.gameObject != opponent.gameObject) &&
                    hitCol.GetComponent<FighterController>() == null &&
                    !hitCol.isTrigger && !IsIgnoredOneWayPlatform(hitCol))
                {
                    if (hits[i].normal.y > 0.3f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void OnCollisionEnter2D(Collision2D col)
        {
            if (opponent != null && col.gameObject == opponent.gameObject) return;
            if (col.gameObject.GetComponent<FighterController>() != null) return;
            if (IsIgnoredOneWayPlatform(col.collider)) return;
            for (int i = 0; i < col.contactCount; i++)
            {
                if (col.GetContact(i).normal.y > 0.35f)
                {
                    isGrounded = true;
                    _jumpsRemaining = maxJumps;
                    break;
                }
            }
        }

        private void OnCollisionStay2D(Collision2D col)
        {
            if (opponent != null && col.gameObject == opponent.gameObject) return;
            if (col.gameObject.GetComponent<FighterController>() != null) return;
            if (IsIgnoredOneWayPlatform(col.collider)) return;
            for (int i = 0; i < col.contactCount; i++)
            {
                if (col.GetContact(i).normal.y > 0.35f)
                {
                    isGrounded = true;
                    if (_rb != null && _rb.linearVelocity.y <= 0.2f)
                    {
                        _jumpsRemaining = maxJumps;
                    }
                    break;
                }
            }
        }

        public void ExecuteNetworkInputs(float horizontal, float vertical, bool jumpDown, bool dashDown, bool attackDown, bool heavyDown, bool skill1Down, bool skill2Down, bool blockPressed)
        {
            if (state == FighterState.HitStun || state == FighterState.KnockedDown || _isDashing || IsDead)
                return;

            if (Mathf.Abs(horizontal) > 0.05f && state != FighterState.Attack && state != FighterState.HeavyAttack && state != FighterState.SkillCast)
            {
                SetFacing(horizontal > 0f ? 1 : -1);
            }

            ExecuteMovement(horizontal, vertical, jumpDown);
            SetBlocking(blockPressed);

            if (dashDown)
            {
                Vector2 dashDir = new Vector2(horizontal, vertical).normalized;
                TryDash(dashDir);
            }

            if (attackDown && state != FighterState.Attack && state != FighterState.HeavyAttack)
            {
                PerformNormalAttack();
            }
            else if (heavyDown && state != FighterState.Attack && state != FighterState.HeavyAttack)
            {
                PerformHeavyAttack();
            }
            else if (skill1Down)
            {
                TryCastSkill(1);
            }
            else if (skill2Down)
            {
                TryCastSkill(2);
            }
        }

        private Coroutine _clientSwingRoutine;
        private FighterState _lastLocalAuthState = FighterState.Idle;

        public void SyncLocalAuthoritativeState(Vector2 pos, int hp, float mp, float sta, FighterState authState, int combo)
        {
            currentHealth = hp;
            currentMana = mp;
            currentStamina = sta;
            _currentComboCount = combo;
            float drift = Vector2.Distance(transform.position, pos);
            if (drift > 4.0f || Time.deltaTime <= 0f)
            {
                transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            }
            else if (drift > 0.35f)
            {
                transform.position = Vector3.Lerp(transform.position, new Vector3(pos.x, pos.y, transform.position.z), 0.35f);
            }
            if (authState == FighterState.HitStun || authState == FighterState.KnockedDown || authState == FighterState.Dead)
            {
                state = authState;
            }
            else if (state == FighterState.HitStun || state == FighterState.KnockedDown || state == FighterState.Dead)
            {
                state = authState;
            }
            TriggerClientWeaponSwingIfNeeded(_lastLocalAuthState, authState);
            _lastLocalAuthState = authState;
        }

        private void TriggerClientWeaponSwingIfNeeded(FighterState prevState, FighterState nextState)
        {
            if (_weaponRenderer == null || prevState == nextState) return;
            bool isAtk = nextState == FighterState.Attack || nextState == FighterState.HeavyAttack || nextState == FighterState.SkillCast;
            if (isAtk)
            {
                if (_clientSwingRoutine != null) StopCoroutine(_clientSwingRoutine);
                bool isHeavy = nextState == FighterState.HeavyAttack || nextState == FighterState.SkillCast;
                _clientSwingRoutine = StartCoroutine(ClientWeaponSwingCoroutine(isHeavy));
            }
            else if (prevState == FighterState.Attack || prevState == FighterState.HeavyAttack || prevState == FighterState.SkillCast)
            {
                if (_clientSwingRoutine != null) { StopCoroutine(_clientSwingRoutine); _clientSwingRoutine = null; }
                _weaponRenderer.ResetPosition();
            }
        }

        private System.Collections.IEnumerator ClientWeaponSwingCoroutine(bool isHeavy)
        {
            float dur = isHeavy ? 0.28f : 0.18f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(Mathf.Clamp01(elapsed / dur), 0, isHeavy);
                }
                yield return null;
            }
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            _clientSwingRoutine = null;
        }

        public void SyncNetworkState(Vector2 pos, Vector2 vel, int facing, int hp, float mp, float sta, FighterState st, int combo)
        {
            FighterState prevState = state;
            Vector3 targetPos = new Vector3(pos.x, pos.y, transform.position.z);
            float distSqr = (transform.position - targetPos).sqrMagnitude;
            if (distSqr > 16f || Time.deltaTime <= 0f)
            {
                transform.position = targetPos;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(Time.deltaTime * 22f));
            }
            if (_rb != null)
            {
                _rb.linearVelocity = vel;
            }
            SetFacing(facing);
            currentHealth = hp;
            currentMana = mp;
            currentStamina = sta;
            state = st;
            _currentComboCount = combo;
            TriggerClientWeaponSwingIfNeeded(prevState, st);
        }

        public void SyncRaidNetworkState(
            Vector2 pos,
            Vector2 vel,
            int facing,
            int hp,
            int maxHp,
            float mp,
            float sta,
            FighterState st,
            int combo,
            float scale,
            bool downed,
            float revProg,
            WeaponType wType,
            SkillId sk1,
            SkillId sk2,
            int colIdx,
            SkinType skType)
        {
            Vector3 targetPos = new Vector3(pos.x, pos.y, transform.position.z);
            float distSqr = (transform.position - targetPos).sqrMagnitude;
            // Snap instantly across teleports/wormholes (> 4m) or when deltaTime is 0; smoothly interpolate otherwise
            if (distSqr > 16f || Time.deltaTime <= 0f)
            {
                transform.position = targetPos;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(Time.deltaTime * 22f));
            }

            if (_rb != null)
            {
                _rb.linearVelocity = vel;
            }

            FighterState prevState = state;
            SetFacing(facing);
            if (maxHp > 0) maxHealth = maxHp;
            currentHealth = hp;
            currentMana = mp;
            currentStamina = sta;
            state = st;
            _currentComboCount = combo;
            isDowned = downed;
            TriggerClientWeaponSwingIfNeeded(prevState, st);
            reviveProgress = Mathf.Clamp01(revProg);

            float safeScale = Mathf.Clamp(scale, 0.5f, 2.5f);
            transform.localScale = Vector3.one * safeScale;

            if (skinType != skType || colorIndex != colIdx)
            {
                Color c = isRaidBoss && skType == SkinType.BossVoidSovereign
                    ? new Color(0.95f, 0.12f, 0.45f)
                    : FighterCustomization.GetColor(colIdx);
                ApplyCustomization(c, skType, colIdx);
            }
            if (weaponType != wType || skill1 != sk1 || skill2 != sk2)
            {
                ApplyLoadout(wType, sk1, sk2);
            }
        }

        public void SetFacing(int dir)
        {
            if (dir == 0 || dir == facingDirection) return;
            facingDirection = dir;
            if (_visualBody != null)
                _visualBody.transform.localScale = new Vector3(facingDirection * _squashStretch.x, _squashStretch.y, 1f);
        }

        // --- CONTROLS ---
        private void HandlePlayerInput()
        {
            if (state == FighterState.HitStun || state == FighterState.KnockedDown || _isDashing)
                return;

            float horizontal = 0f;
            float vertical = 0f;
            bool jumpDown = false;
            bool dashDown = false;
            bool attackDown = false;
            bool heavyDown = false;
            bool skill1Down = false;
            bool skill2Down = false;
            bool blockPressed = false;

            if (playerId == PlayerId.Player1 || isRaidPlayer)
            {
                if (InputHelper.IsKey(KeyCode.A)) horizontal -= 1f;
                if (InputHelper.IsKey(KeyCode.D)) horizontal += 1f;
                if (InputHelper.IsKey(KeyCode.W)) vertical += 1f;
                if (InputHelper.IsKey(KeyCode.S)) vertical -= 1f;

                jumpDown = InputHelper.IsKeyDown(KeyCode.W) || InputHelper.IsKeyDown(KeyCode.Space);
                dashDown = InputHelper.IsKeyDown(KeyCode.LeftShift);
                attackDown = InputHelper.IsKeyDown(KeyCode.J);
                heavyDown = InputHelper.IsKeyDown(KeyCode.K);
                skill1Down = InputHelper.IsKeyDown(KeyCode.U);
                skill2Down = InputHelper.IsKeyDown(KeyCode.I);
                blockPressed = InputHelper.IsKey(KeyCode.L);
            }
            else // Player 2
            {
                if (InputHelper.IsKey(KeyCode.LeftArrow)) horizontal -= 1f;
                if (InputHelper.IsKey(KeyCode.RightArrow)) horizontal += 1f;
                if (InputHelper.IsKey(KeyCode.UpArrow)) vertical += 1f;
                if (InputHelper.IsKey(KeyCode.DownArrow)) vertical -= 1f;

                jumpDown = InputHelper.IsKeyDown(KeyCode.UpArrow) || InputHelper.IsKeyDown(KeyCode.Keypad8);
                dashDown = InputHelper.IsKeyDown(KeyCode.RightShift) || InputHelper.IsKeyDown(KeyCode.Keypad0);
                attackDown = InputHelper.IsKeyDown(KeyCode.Keypad1) || InputHelper.IsKeyDown(KeyCode.B);
                heavyDown = InputHelper.IsKeyDown(KeyCode.Keypad2) || InputHelper.IsKeyDown(KeyCode.N);
                skill1Down = InputHelper.IsKeyDown(KeyCode.Keypad4) || InputHelper.IsKeyDown(KeyCode.H);
                skill2Down = InputHelper.IsKeyDown(KeyCode.Keypad5) || InputHelper.IsKeyDown(KeyCode.Y);
                blockPressed = InputHelper.IsKey(KeyCode.Keypad3) || InputHelper.IsKey(KeyCode.M);
            }

            if (Mathf.Abs(horizontal) > 0.05f && state != FighterState.Attack && state != FighterState.HeavyAttack && state != FighterState.SkillCast)
            {
                SetFacing(horizontal > 0f ? 1 : -1);
            }

            // Movement
            ExecuteMovement(horizontal, vertical, jumpDown);

            // Block
            SetBlocking(blockPressed);

            // Dash (Omnidirectional)
            if (dashDown)
            {
                Vector2 dashDir = new Vector2(horizontal, vertical).normalized;
                TryDash(dashDir);
            }

            // Attacks
            if (attackDown && state != FighterState.Attack && state != FighterState.HeavyAttack)
            {
                PerformNormalAttack();
            }
            else if (heavyDown && state != FighterState.Attack && state != FighterState.HeavyAttack)
            {
                PerformHeavyAttack();
            }
            else if (skill1Down)
            {
                TryCastSkill(1);
            }
            else if (skill2Down)
            {
                TryCastSkill(2);
            }
        }

        public void ExecuteMovement(float horizontal, float vertical, bool jump)
        {
            if (_isDashing || state == FighterState.Attack || state == FighterState.HeavyAttack || state == FighterState.SkillCast)
                return;
            if (bossMechanic != null && bossMechanic.isFlying)
                return;

            if (_isBlocking)
            {
                _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
                return;
            }

            if (vertical < -0.5f && isGrounded && transform.position.y > -2.5f)
            {
                _dropThroughTimer = 0.28f;
                isGrounded = false;
                UpdateOneWayPlatformCollisions();
            }

            // Horizontal Move & player-controlled facing
            _rb.linearVelocity = new Vector2(horizontal * moveSpeed * speedMultiplier * storySlowMultiplier, _rb.linearVelocity.y);
            if (Mathf.Abs(horizontal) > 0.05f)
            {
                SetFacing(horizontal > 0f ? 1 : -1);
            }

            // Jump buffer & execution
            if (jump && superGravityJumpLockTimer <= 0f)
            {
                _jumpBufferTimer = 0.2f;
            }

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
                if (_jumpsRemaining > 0)
                {
                    float singJumpMult = singularityDebuffTimer > 0f ? 0.70f : 1f;
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce * jumpMultiplier * singJumpMult);
                    _jumpsRemaining--;
                    isGrounded = false;
                    _wasGrounded = false;
                    _jumpBufferTimer = 0f;
                    _squashStretch = new Vector2(0.82f, 1.24f);
                    UpdateOneWayPlatformCollisions();
                    ProceduralAudio.Play(SoundType.SwingLight, 0.5f, 1.35f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        float ringSize = jumpMultiplier > 1.05f ? 2.4f : 1.4f;
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position + Vector3.down * 0.45f, themeColor, ringSize, 0.18f);
                    }
                }
            }

            // Update State
            if (!isGrounded)
            {
                state = _rb.linearVelocity.y > 0 ? FighterState.Jump : FighterState.Fall;
            }
            else
            {
                state = Mathf.Abs(horizontal) > 0.1f ? FighterState.Move : FighterState.Idle;
            }
        }

        public void SetBlocking(bool isBlocking)
        {
            if (isBlocking && !_isBlocking)
            {
                if (Time.time - _lastParryTime >= parryCooldown)
                {
                    _lastParryTime = Time.time;
                    _blockStartTime = Time.time;
                }
                else
                {
                    _blockStartTime = -10f; // Parry on cooldown; regular block only
                }
            }
            _isBlocking = isBlocking;
            if (_isBlocking && state != FighterState.SkillCast && state != FighterState.Attack && state != FighterState.HeavyAttack)
            {
                state = FighterState.Block;
                _bodyRenderer.color = new Color(0.2f, 0.25f, 0.35f);
            }
            else if (!_isBlocking && state == FighterState.Block)
            {
                state = FighterState.Idle;
                _bodyRenderer.color = GetBaseBodyColor();
            }
        }

        // --- OMNIDIRECTIONAL DASH ---
        public bool TryDash(Vector2 inputDirection)
        {
            if (Time.time - _lastDashTime < EffectiveDashCooldown || _isDashing || IsDead)
                return false;

            if (!TryConsumeStamina(18f))
                return false;

            Vector2 dir = inputDirection;
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = new Vector2(facingDirection, 0f);
            }
            dir.Normalize();

            if (Mathf.Abs(dir.x) > 0.05f)
            {
                SetFacing(dir.x > 0f ? 1 : -1);
            }

            StartCoroutine(PerformDashRoutine(dir));
            return true;
        }

        private IEnumerator PerformDashRoutine(Vector2 direction)
        {
            _isDashing = true;
            _lastDashTime = Time.time;
            state = FighterState.Dash;
            _dashDirection = direction;
            _squashStretch = new Vector2(1.36f, 0.72f);
            _attackTilt = (direction.x < 0 ? -14f : 14f) * facingDirection;

            ProceduralAudio.Play(SoundType.Dash, 0.85f);
            Network.ShadowNetworkController.SendCombatAction((int)playerId, 5, transform.position);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnDustCloud(transform.position - (Vector3)(direction * 0.35f), themeColor, 6);
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 1.4f, 0.18f);
            }

            float elapsed = 0f;
            float ghostTimer = 0f;

            // Zero out gravity during dash for true omnidirectional flight
            _rb.gravityScale = 0f;

            while (elapsed < dashDuration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                ghostTimer += Time.deltaTime;

                float effDashSpeed = dashSpeed * (singularityDebuffTimer > 0f ? 0.70f : 1f);
                _rb.linearVelocity = direction * effDashSpeed;
                ClampWithinArenaBounds();

                // Spawn shadow afterimages
                if (ghostTimer >= 0.035f)
                {
                    ghostTimer = 0f;
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.2f);
                }

                yield return null;
            }

            // Recompute live gravity rather than restoring a stale pre-dash value (protects Elite 1 flight & Phase 2 gravity shifts)
            if (isStoryGravityLocked || (bossMechanic != null && bossMechanic.isFlying))
            {
                _rb.gravityScale = 0f;
            }
            else
            {
                float gravMult = 1.0f;
                if (Arena.ArenaBuilder.Instance != null)
                {
                    if (Arena.ArenaBuilder.Instance.currentArenaType == ArenaType.CosmicGalaxy) gravMult = 0.65f;
                    else if (Arena.ArenaBuilder.Instance.currentArenaType == ArenaType.ChaosThrone) gravMult = Arena.ArenaBuilder.Instance.chaosGravityOverride;
                }
                _rb.gravityScale = 3.6f * gravMult;
            }
            float endDashSpeed = dashSpeed * (singularityDebuffTimer > 0f ? 0.70f : 1f);
            _rb.linearVelocity = direction * (endDashSpeed * 0.3f);
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            _isDashing = false;
            state = FighterState.Idle;
        }

        public void PerformNormalAttack()
        {
            if (_isDashing || state == FighterState.SkillCast) return;
            if (!TryConsumeStamina(WeaponData.normalStaminaCost)) return;

            if (Time.time - _lastAttackTime > 0.8f)
            {
                _comboIndex = 0;
            }

            StartCoroutine(NormalAttackRoutine(_comboIndex));
            Network.ShadowNetworkController.SendCombatAction((int)playerId, 0, transform.position);
            _comboIndex = (_comboIndex + 1) % WeaponData.comboHits;
            _lastAttackTime = Time.time;
        }

        private IEnumerator NormalAttackRoutine(int hitIdx)
        {
            state = FighterState.Attack;
            int damage = WeaponData.comboDamage[Mathf.Clamp(hitIdx, 0, WeaponData.comboDamage.Length - 1)];

            if (TryExecuteStoryNormalAttack(hitIdx, damage, out IEnumerator storyNormalRoutine))
            {
                yield return StartCoroutine(storyNormalRoutine);
                yield break;
            }

            ProceduralAudio.Play(weaponType == WeaponType.Unarmed ? SoundType.SwingLight : SoundType.SwingHeavy, 0.7f, 1f + hitIdx * 0.15f);

            // Step slightly forward during attack
            _rb.linearVelocity = new Vector2(facingDirection * 3.5f, _rb.linearVelocity.y);

            float duration = WeaponData.attackSpeed;
            float elapsed = 0f;

            if (weaponType == WeaponType.Ranged)
            {
                FireRangedProjectile(damage, 15.5f, false);
            }

            bool arcSpawned = false;
            bool hitChecked = false;

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // Dynamic body anticipation, explosive lunge & elastic settle
                float bodyLunge;
                if (progress < 0.22f)
                {
                    float u = progress / 0.22f;
                    _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(0.85f, 1.18f), u);
                    bodyLunge = -0.18f * u;
                    _attackTilt = -facingDirection * (hitIdx % 2 == 0 ? 18f : -15f) * u;
                }
                else if (progress < 0.65f)
                {
                    float u = (progress - 0.22f) / 0.43f;
                    _squashStretch = Vector2.Lerp(new Vector2(0.85f, 1.18f), new Vector2(1.36f, 0.74f), Mathf.Sin(u * Mathf.PI * 0.5f));
                    bodyLunge = Mathf.Lerp(-0.18f, 0.48f, u);
                    _attackTilt = facingDirection * (hitIdx % 2 == 0 ? 28f : -22f);

                    // Synchronized slash arc burst exactly at the snap of the swing!
                    if (!arcSpawned && weaponType != WeaponType.Ranged)
                    {
                        arcSpawned = true;
                        if (ShadowVFXManager.Instance != null)
                        {
                            float arcAngle = hitIdx == 0 ? 35f : (hitIdx == 1 ? -35f : 10f);
                            float sweepAngle = hitIdx == 0 ? -75f : (hitIdx == 1 ? 75f : -40f);
                            float arcScale = weaponType == WeaponType.Unarmed ? 1.10f : (weaponType == WeaponType.Spear ? 2.15f : 1.72f);
                            Vector3 arcPos = transform.position + new Vector3(facingDirection * (WeaponData.attackRange * 0.5f), 0.05f, 0f);
                            ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, arcAngle, themeColor, arcScale, duration * 0.60f, sweepAngle);
                        }
                    }
                }
                else
                {
                    float u = (progress - 0.65f) / 0.35f;
                    _squashStretch = Vector2.Lerp(new Vector2(1.36f, 0.74f), Vector2.one, u);
                    bodyLunge = Mathf.Lerp(0.48f, 0f, u);
                    _attackTilt = Mathf.Lerp(facingDirection * (hitIdx % 2 == 0 ? 28f : -22f), 0f, u);
                }

                if (_visualBody != null)
                {
                    _visualBody.transform.localPosition = new Vector3(bodyLunge, 0, 0);
                }

                if (!hitChecked && progress >= 0.45f && weaponType != WeaponType.Ranged)
                {
                    hitChecked = true;
                    CheckMeleeHit(WeaponData.attackRange, damage, new Vector2(facingDirection * 6f, 3f));
                }

                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, hitIdx, false);
                }

                yield return null;
            }

            if (!hitChecked && weaponType != WeaponType.Ranged)
            {
                CheckMeleeHit(WeaponData.attackRange, damage, new Vector2(facingDirection * 6f, 3f));
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            state = FighterState.Idle;
        }

        public void PerformHeavyAttack()
        {
            if (_isDashing || state == FighterState.SkillCast || state == FighterState.Attack || state == FighterState.HeavyAttack) return;
            if (Time.time - _lastHeavyAttackEndTime < heavyAttackCooldown) return;
            if (!TryConsumeStamina(WeaponData.heavyStaminaCost)) return;
            Network.ShadowNetworkController.SendCombatAction((int)playerId, 1, transform.position, 0, Vector2.zero, true);
            StartCoroutine(HeavyAttackRoutine());
        }

        private IEnumerator HeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
            if (TryExecuteStoryHeavyAttack(out IEnumerator storyHeavyRoutine))
            {
                yield return StartCoroutine(storyHeavyRoutine);
                yield break;
            }
            ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f, 0.85f);

            float duration = 0.45f;
            float elapsed = 0f;

            // Signature action per weapon
            if (weaponType == WeaponType.Katana)
            {
                // Iaijutsu Flash Thrust: Teleport/Dash slice forward 3.5 meters!
                _rb.linearVelocity = new Vector2(facingDirection * 18f, 0f);
            }
            else if (weaponType == WeaponType.Unarmed)
            {
                // Uppercut Launch
                _rb.linearVelocity = new Vector2(facingDirection * 6f, 11f);
            }
            else if (weaponType == WeaponType.Spear)
            {
                // Helicopter spin forward
                _rb.linearVelocity = new Vector2(facingDirection * 5f, 0f);
            }
            else if (weaponType == WeaponType.Ranged)
            {
                // Back-dash flip shot
                _rb.linearVelocity = new Vector2(-facingDirection * 7f, 6f);
            }

            bool heavyArcSpawned = false;
            bool heavyHitChecked = false;

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                // Deep heavy anticipation, power dash lunge & follow-through
                float bodyLunge;
                if (progress < 0.25f)
                {
                    float u = progress / 0.25f;
                    _squashStretch = Vector2.Lerp(Vector2.one, new Vector2(0.8f, 1.28f), u);
                    bodyLunge = -0.28f * u;
                    _attackTilt = -facingDirection * (weaponType == WeaponType.Unarmed ? -22f : 32f) * u;
                }
                else if (progress < 0.68f)
                {
                    float u = (progress - 0.25f) / 0.43f;
                    _squashStretch = Vector2.Lerp(new Vector2(0.8f, 1.28f), new Vector2(1.48f, 0.68f), Mathf.Sin(u * Mathf.PI * 0.5f));
                    bodyLunge = Mathf.Lerp(-0.28f, 0.72f, u);
                    _attackTilt = facingDirection * (weaponType == WeaponType.Unarmed ? 38f : -35f);

                    // Synchronized heavy slash arc burst exactly at strike snap!
                    if (!heavyArcSpawned && weaponType != WeaponType.Ranged)
                    {
                        heavyArcSpawned = true;
                        if (ShadowVFXManager.Instance != null)
                        {
                            if (weaponType == WeaponType.Katana)
                            {
                                Vector3 arcPos = transform.position + new Vector3(facingDirection * 1.45f, 0.05f, 0f);
                                ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, 45f, Color.Lerp(themeColor, Color.white, 0.32f), 2.30f, 0.24f, -90f);
                                ShadowVFXManager.Instance.SpawnImpactFlash(arcPos, themeColor, 1.35f);
                            }
                            else if (weaponType == WeaponType.Unarmed)
                            {
                                Vector3 arcPos = transform.position + new Vector3(facingDirection * 0.90f, 0.42f, 0f);
                                ShadowVFXManager.Instance.SpawnSlashArc(arcPos, facingDirection, -55f, themeColor, 1.75f, 0.22f, 95f);
                                ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 1.35f, 0.18f);
                            }
                            else if (weaponType == WeaponType.Spear)
                            {
                                ShadowVFXManager.Instance.SpawnSlashArc(transform.position, facingDirection, 25f, themeColor, 2.25f, 0.26f, -110f);
                                ShadowVFXManager.Instance.SpawnSlashArc(transform.position, -facingDirection, -25f, themeColor, 2.25f, 0.26f, 110f);
                            }
                        }
                    }
                }
                else
                {
                    float u = (progress - 0.68f) / 0.32f;
                    _squashStretch = Vector2.Lerp(new Vector2(1.48f, 0.68f), Vector2.one, u);
                    bodyLunge = Mathf.Lerp(0.72f, 0f, u);
                    _attackTilt = Mathf.Lerp(facingDirection * (weaponType == WeaponType.Unarmed ? 38f : -35f), 0f, u);
                }

                if (_visualBody != null)
                {
                    _visualBody.transform.localPosition = new Vector3(bodyLunge, 0, 0);
                }

                if (!heavyHitChecked && progress >= 0.5f && weaponType != WeaponType.Ranged)
                {
                    heavyHitChecked = true;
                    Vector2 knock = (weaponType == WeaponType.Unarmed) ? new Vector2(facingDirection * 4f, 12f) : new Vector2(facingDirection * 10f, 4f);
                    CheckMeleeHit(WeaponData.attackRange * 1.3f, WeaponData.heavyDamage, knock, true);
                }

                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, 0, true);
                }

                if (weaponType == WeaponType.Katana && ShadowVFXManager.Instance != null && elapsed < duration * 0.65f)
                {
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.16f);
                }

                yield return null;
            }

            if (weaponType == WeaponType.Ranged)
            {
                FireRangedProjectile(WeaponData.heavyDamage, 21f, true);
            }
            else if (!heavyHitChecked)
            {
                Vector2 knock = (weaponType == WeaponType.Unarmed) ? new Vector2(facingDirection * 4f, 12f) : new Vector2(facingDirection * 10f, 4f);
                CheckMeleeHit(WeaponData.attackRange * 1.3f, WeaponData.heavyDamage, knock, true);
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            state = FighterState.Idle;
            _lastHeavyAttackEndTime = Time.time;
        }

        private void FireRangedProjectile(int damage, float speed, bool isPiercing)
        {
            GameObject projObj = new GameObject(isPiercing ? "SpiritArrowProjectile" : "ShadowShurikenProjectile");
            projObj.transform.position = transform.position + new Vector3(facingDirection * 0.75f, 0.1f, 0);

            var sr = projObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 18;

            CombatProjectile proj = projObj.AddComponent<CombatProjectile>();
            proj.owner = this;
            proj.damage = damage;
            proj.velocity = new Vector2(facingDirection * speed, 0);
            proj.knockback = new Vector2(facingDirection * (isPiercing ? 9.5f : 7f), isPiercing ? 4f : 3f);
            proj.isPiercing = isPiercing;
            proj.trailColor = themeColor;
            proj.spawnTrail = true;

            if (isPiercing)
            {
                sr.sprite = ProceduralSprites.GetSpearHead(96, 48);
                sr.color = Color.Lerp(themeColor, Color.white, 0.45f);
                projObj.transform.localScale = new Vector3(facingDirection * 1.35f, 0.95f, 1f);
                proj.spinSpeed = 0f;

                GameObject glow = new GameObject("ArrowHalo");
                glow.transform.SetParent(projObj.transform, false);
                glow.transform.localScale = new Vector3(1.5f, 1.8f, 1f);
                var gsr = glow.AddComponent<SpriteRenderer>();
                gsr.sprite = ProceduralSprites.GetGlowHalo(64);
                gsr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.65f);
                gsr.sortingOrder = 17;
            }
            else
            {
                sr.sprite = ProceduralSprites.GetShuriken(64);
                sr.color = Color.Lerp(themeColor, Color.white, 0.25f);
                projObj.transform.localScale = Vector3.one * 0.85f;
                proj.spinSpeed = -760f * facingDirection;
            }
        }

        private void CheckMeleeHit(float range, int damage, Vector2 knockback, bool isHeavy = false)
        {
            // Also allow melee attacks to hit Story targets (Elite 5 Astral Twin & 4 Ancient Pillars)
            if (StoryTargetRegistry.TryDamageMelee(this, range, damage))
            {
                currentMana = Mathf.Min(maxMana, currentMana + (WeaponData != null ? WeaponData.manaGainOnHit : 12));
            }

            List<FighterController> targets = new List<FighterController>(4);
            GetActiveHostileTargets(targets);
            if (targets.Count == 0) return;

            int maxHits = GetMaxMultiTargetHits();
            int hitCount = 0;
            for (int tIdx = 0; tIdx < targets.Count && hitCount < maxHits; tIdx++)
            {
                FighterController target = targets[tIdx];
                if (target == null || target.IsDead || target.isDowned) continue;

                float dist = Vector2.Distance(transform.position, target.transform.position);
                if (dist <= range + 0.5f)
                {
                    bool inFront = (facingDirection > 0 && target.transform.position.x >= transform.position.x - 0.4f) ||
                                   (facingDirection < 0 && target.transform.position.x <= transform.position.x + 0.4f);

                    if (inFront)
                    {
                        hitCount++;
                        target.TakeDamage(damage, knockback, this, true);
                        currentMana = Mathf.Min(maxMana, currentMana + WeaponData.manaGainOnHit);
                        Network.ShadowNetworkController.SendCombatAction((int)playerId, 6, target.transform.position, damage, knockback, isHeavy);

                        if (hitCount == 1)
                        {
                            SoundType snd = (weaponType == WeaponType.Unarmed) ? SoundType.HitPunch : (weaponType == WeaponType.Katana ? SoundType.HitSlash : SoundType.HitBlunt);
                            ProceduralAudio.Play(snd, 0.88f, Random.Range(0.93f, 1.07f));
                        }

                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnHitSparks(target.transform.position, themeColor, isHeavy ? 18 : 10);
                            if (hitCount == 1) ShadowVFXManager.Instance.TriggerHitStop(isHeavy ? 0.068f : 0.032f);

                            if (isHeavy)
                            {
                                ShadowVFXManager.Instance.SpawnShockwave(target.transform.position, themeColor, 2.8f, 0.28f);
                                ShadowVFXManager.Instance.SpawnImpactFlash(target.transform.position, Color.white, 3.0f);
                            }
                        }

                        if (hitCount == 1 && GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                        {
                            GameManager.Instance.gameCamera.Shake(isHeavy ? 0.35f : 0.14f, isHeavy ? 0.22f : 0.1f);
                            GameManager.Instance.gameCamera.PunchZoom(isHeavy ? 1.05f : 0.48f);
                        }
                    }
                }
            }
        }

        // --- SKILLS ---
        public bool TryCastSkill(int slot)
        {
            SkillData skill = slot == 1 ? Skill1Data : Skill2Data;
            float lastTime = slot == 1 ? _lastSkill1Time : _lastSkill2Time;

            if ((sealedSkillSlot == slot || sealedSkillSlot == 3) && sealedSkillTimer > 0f)
            {
                if (ShadowVFXManager.Instance != null)
                {
                    ShadowVFXManager.Instance.SpawnStatusText(transform.position + Vector3.up * 0.65f, "CHIÊU BỊ PHONG ẤN!", new Color(0.96f, 0.72f, 0.25f));
                }
                return false;
            }

            float effCd = GetEffectiveSkillCooldown(skill);
            if (skill == null || currentMana < skill.manaCost || Time.time - lastTime < effCd || _isDashing || state == FighterState.SkillCast || IsDead)
                return false;

            currentMana -= skill.manaCost;
            if (slot == 1) _lastSkill1Time = Time.time;
            else _lastSkill2Time = Time.time;

            StartCoroutine(ExecuteSkillRoutine(skill));
            return true;
        }

        private IEnumerator ExecuteSkillRoutine(SkillData skill)
        {
            state = FighterState.SkillCast;
            ProceduralAudio.Play(SoundType.EnergyCharge, 0.85f);

            // Notify BossMechanicController hooks for ALL skills (6 default + 5 Elite)
            if (opponent != null && opponent.bossMechanic != null && opponent.bossMechanic.isActive)
            {
                opponent.bossMechanic.OnPlayerSkillUsed(skill.id, this);
            }
            if (bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.OnBossSkillUsed(skill.id);
            }

            // Ground charging sigil & gathering energy motes
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnSkillChargingSigil(transform.position + Vector3.down * 0.45f, themeColor, skill.castTime + 0.3f);
                ShadowVFXManager.Instance.SpawnEnergyConvergence(transform.position, themeColor, 12);
            }

            // Cast animation / charge-up phase with dynamic hover & power tremor
            // Story/Elite/Boss skills with built-in telegraph/windup skip duplicate castTime here
            float effectiveCastTime = HasBuiltInStoryWindup(skill.id) ? 0f : skill.castTime;
            float elapsed = 0f;
            while (elapsed < effectiveCastTime)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                float progress = elapsed / Mathf.Max(0.01f, effectiveCastTime);

                // Charging float / levitation + power vibration
                float hover = Mathf.Sin(progress * Mathf.PI * 2f) * 0.16f;
                float jitter = Random.Range(-0.04f, 0.04f) * progress;
                if (_visualBody != null)
                {
                    _visualBody.transform.localPosition = new Vector3(jitter, hover + jitter, 0);
                }

                // Squash and stretch anticipation pulse
                float pulse = 1f + Mathf.Sin(progress * Mathf.PI * 4f) * 0.14f;
                _squashStretch = new Vector2(1f / pulse, pulse);
                _attackTilt = -facingDirection * 15f * progress;

                // Animate weapon charging during skill cast
                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateSkillCast(skill.id, progress);
                }

                ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.15f);
                yield return null;
            }
            _squashStretch = Vector2.one;
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;

            switch (skill.id)
            {
                case SkillId.ShadowStep:
                    // Teleport behind opponent & execute dual X-cut
                    if (opponent != null)
                    {
                        ProceduralAudio.Play(SoundType.Teleport, 0.9f);
                        ShadowVFXManager.Instance.SpawnTeleportEffect(transform.position, themeColor);

                        float behindX = GetSafeTeleportX(opponent, 1.2f);
                        float safeY = Mathf.Max(opponent.transform.position.y, -3.35f);
                        transform.position = new Vector3(behindX, safeY, transform.position.z);
                        SetFacing(opponent.transform.position.x >= behindX ? 1 : -1);

                        ShadowVFXManager.Instance.SpawnTeleportEffect(transform.position, themeColor);
                        ShadowVFXManager.Instance.SpawnCrossSlash(opponent.transform.position, facingDirection, themeColor, 2.8f, 0.28f);

                        // Dynamic execution cut posture
                        if (_visualBody != null) _visualBody.transform.localPosition = new Vector3(facingDirection * 0.45f, 0, 0);
                        _squashStretch = new Vector2(1.38f, 0.72f);
                        _attackTilt = facingDirection * 35f;
                        if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(0.55f, 0, true);

                        yield return new WaitForSeconds(0.08f);

                        opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 8f, 4f), this, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 1f);
                        ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, 24);
                        ShadowVFXManager.Instance.SpawnEnergyPillar(opponent.transform.position, themeColor, 4.5f, 0.42f);
                        ShadowVFXManager.Instance.TriggerHitStop(0.075f);
                        if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                        {
                            GameManager.Instance.gameCamera.Shake(0.38f, 0.24f);
                            GameManager.Instance.gameCamera.PunchZoom(1.25f);
                        }
                    }
                    break;

                case SkillId.DarkSurge:
                    // Massive Hadoken blast with rotating Taiji core
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.95f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position + new Vector3(facingDirection * 0.8f, 0, 0), themeColor, 2.8f, 0.24f);
                    ShadowVFXManager.Instance.SpawnFireBurst(transform.position, themeColor, 12, 1.2f);
                    ShadowVFXManager.Instance.SpawnEnergyPillar(transform.position, themeColor, 3.8f, 0.35f);

                    // Recoil pushback on caster + blast thrust posture
                    if (_rb != null) _rb.linearVelocity = new Vector2(-facingDirection * 4.5f, _rb.linearVelocity.y);
                    if (_visualBody != null) _visualBody.transform.localPosition = new Vector3(facingDirection * 0.4f, 0, 0);
                    _squashStretch = new Vector2(1.42f, 0.75f);
                    _attackTilt = facingDirection * 25f;

                    GameObject blast = new GameObject("DarkSurgeOrb");
                    blast.transform.position = transform.position + new Vector3(facingDirection * 1f, 0, 0);
                    blast.transform.localScale = Vector3.one * 1.65f;

                    var bsr = blast.AddComponent<SpriteRenderer>();
                    bsr.sprite = ProceduralSprites.GetCircle(128);
                    bsr.color = themeColor;
                    bsr.sortingOrder = 19;

                    GameObject innerCore = new GameObject("OrbCore");
                    innerCore.transform.SetParent(blast.transform, false);
                    innerCore.transform.localScale = Vector3.one * 0.72f;
                    var icsr = innerCore.AddComponent<SpriteRenderer>();
                    icsr.sprite = ProceduralSprites.GetTaijiSymbol(128);
                    icsr.color = Color.white;
                    icsr.sortingOrder = 20;

                    GameObject outerHalo = new GameObject("OrbHalo");
                    outerHalo.transform.SetParent(blast.transform, false);
                    outerHalo.transform.localScale = Vector3.one * 1.85f;
                    var ohsr = outerHalo.AddComponent<SpriteRenderer>();
                    ohsr.sprite = ProceduralSprites.GetGlowHalo(128);
                    ohsr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.65f);
                    ohsr.sortingOrder = 18;

                    GameObject burstRing = new GameObject("OrbBurstRing");
                    burstRing.transform.SetParent(blast.transform, false);
                    burstRing.transform.localScale = Vector3.one * 2.2f;
                    var brsr = burstRing.AddComponent<SpriteRenderer>();
                    brsr.sprite = ProceduralSprites.GetImpactBurst(128, 12);
                    brsr.color = Color.Lerp(themeColor, Color.white, 0.55f);
                    brsr.sortingOrder = 21;

                    CombatProjectile bp = blast.AddComponent<CombatProjectile>();
                    bp.owner = this;
                    bp.damage = skill.damage;
                    bp.velocity = new Vector2(facingDirection * 16f, 0);
                    bp.knockback = new Vector2(facingDirection * 12f, 5f);
                    bp.isPiercing = true;
                    bp.lifetime = 2f;
                    bp.trailColor = themeColor;
                    bp.spinSpeed = -380f * facingDirection;
                    bp.spawnTrail = true;

                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.Shake(0.32f, 0.22f);
                        GameManager.Instance.gameCamera.PunchZoom(0.85f);
                    }
                    break;

                case SkillId.CycloneSpin:
                    // Whirlwind multihit with suction pull and explosive finisher
                    ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f);
                    ShadowVFXManager.Instance.SpawnEnergyPillar(transform.position, themeColor, 3f, 0.55f);
                    for (int i = 0; i < 6; i++)
                    {
                        StoryTargetRegistry.TryDamageAtPoint(transform.position, 3.2f, Mathf.Max(1, skill.damage / 6), this);
                        List<FighterController> spinTargets = new List<FighterController>(4);
                        GetActiveHostileTargets(spinTargets);
                        int spinHits = 0;
                        int spinCap = GetMaxMultiTargetHits();
                        for (int ti = 0; ti < spinTargets.Count && spinHits < spinCap; ti++)
                        {
                            FighterController tgt = spinTargets[ti];
                            if (tgt != null && !tgt.IsDead && !tgt.isDowned && Vector2.Distance(transform.position, tgt.transform.position) < 3.2f)
                            {
                                spinHits++;
                                Vector2 pull = (transform.position - tgt.transform.position).normalized * 4.5f;
                                var trb = tgt.GetComponent<Rigidbody2D>();
                                if (trb != null) trb.linearVelocity = pull;
                                tgt.TakeDamage(skill.damage / 6, Vector2.zero, this, false);
                                ShadowVFXManager.Instance.SpawnHitSparks(tgt.transform.position, themeColor, 6);
                            }
                        }
                        int arcDir = (i % 2 == 0) ? 1 : -1;
                        ShadowVFXManager.Instance.SpawnSlashArc(transform.position, arcDir, (i % 3 - 1) * 18f, themeColor, 2.5f, 0.14f);
                        ShadowVFXManager.Instance.SpawnFireBurst(transform.position, themeColor, 5, 0.65f);
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 2.8f, 0.15f);

                        // Rapid body vortex rotation & afterimages
                        _attackTilt += -facingDirection * 120f;
                        if (_visualBody != null) _visualBody.transform.localRotation = Quaternion.Euler(0, 0, _attackTilt);
                        ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.18f);

                        if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                        {
                            GameManager.Instance.gameCamera.Shake(0.14f, 0.09f);
                        }
                        yield return new WaitForSeconds(0.08f);
                    }
                    StoryTargetRegistry.TryDamageAtPoint(transform.position, 3.5f, 40, this);
                    {
                        List<FighterController> finTargets = new List<FighterController>(4);
                        GetActiveHostileTargets(finTargets);
                        bool hitFin = false;
                        int finHits = 0;
                        int finCap = GetMaxMultiTargetHits();
                        for (int ti = 0; ti < finTargets.Count && finHits < finCap; ti++)
                        {
                            FighterController tgt = finTargets[ti];
                            if (tgt != null && !tgt.IsDead && !tgt.isDowned && Vector2.Distance(transform.position, tgt.transform.position) < 3.5f)
                            {
                                finHits++;
                                hitFin = true;
                                float pushDir = tgt.transform.position.x >= transform.position.x ? 1f : -1f;
                                tgt.TakeDamage(40, new Vector2(pushDir * 12f, 7f), this, false);
                            }
                        }
                        if (hitFin)
                        {
                            ProceduralAudio.Play(SoundType.EnergyBlast, 0.8f);
                            ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.white, 3.6f, 0.24f);
                            ShadowVFXManager.Instance.SpawnFireBurst(transform.position, themeColor, 12, 1.4f);
                            ShadowVFXManager.Instance.SpawnDustCloud(transform.position, themeColor, 6);
                            if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                            {
                                GameManager.Instance.gameCamera.Shake(0.48f, 0.3f);
                                GameManager.Instance.gameCamera.PunchZoom(1.35f);
                            }
                        }
                    }
                    break;

                case SkillId.MeteorSlam:
                    // Rocket up then crash down with lightning surge
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 2.5f, 0.2f);
                    ShadowVFXManager.Instance.SpawnFireBurst(transform.position, themeColor, 8, 1.0f);
                    _rb.linearVelocity = new Vector2(0, 25f);
                    _squashStretch = new Vector2(0.62f, 1.55f);
                    _attackTilt = -facingDirection * 10f;
                    yield return new WaitForSeconds(0.28f);

                    if (opponent != null)
                    {
                        transform.position = new Vector3(opponent.transform.position.x, transform.position.y, transform.position.z);
                    }
                    _rb.linearVelocity = new Vector2(0, -34f);
                    _squashStretch = new Vector2(0.68f, 1.6f);
                    _attackTilt = facingDirection * 15f;

                    float slamAirElapsed = 0f;
                    while (!isGrounded && slamAirElapsed < 1.6f)
                    {
                        while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                        {
                            yield return null;
                        }
                        slamAirElapsed += Time.deltaTime;
                        ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.14f);
                        if (Random.value > 0.5f)
                        {
                            ShadowVFXManager.Instance.SpawnLightningStrike(transform.position + Vector3.up * Random.Range(0.5f, 2f), themeColor, 0.1f);
                        }
                        yield return null;
                    }

                    ProceduralAudio.Play(SoundType.GroundSlam, 1f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 5.5f, 0.4f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.white, 3.2f, 0.26f);
                    ShadowVFXManager.Instance.SpawnFireBurst(transform.position, themeColor, 14, 1.8f);
                    ShadowVFXManager.Instance.SpawnGroundDebris(transform.position, themeColor, 16);
                    ShadowVFXManager.Instance.SpawnDustCloud(transform.position, themeColor, 8);
                    ShadowVFXManager.Instance.TriggerHitStop(0.085f);

                    // Massive pancake squash on ground crash
                    _squashStretch = new Vector2(1.78f, 0.52f);
                    if (_visualBody != null) _visualBody.transform.localPosition = new Vector3(0, -0.2f, 0);

                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.Shake(0.68f, 0.42f);
                        GameManager.Instance.gameCamera.PunchZoom(1.65f);
                    }

                    StoryTargetRegistry.TryDamageAtPoint(transform.position, 4.0f, skill.damage, this);
                    {
                        List<FighterController> slamTargets = new List<FighterController>(4);
                        GetActiveHostileTargets(slamTargets);
                        int slamHits = 0;
                        int slamCap = GetMaxMultiTargetHits();
                        for (int ti = 0; ti < slamTargets.Count && slamHits < slamCap; ti++)
                        {
                            FighterController tgt = slamTargets[ti];
                            if (tgt != null && !tgt.IsDead && !tgt.isDowned && Vector2.Distance(transform.position, tgt.transform.position) < 4f)
                            {
                                slamHits++;
                                float pushDir = tgt.transform.position.x >= transform.position.x ? 1f : -1f;
                                tgt.TakeDamage(skill.damage, new Vector2(pushDir * 6f, 16f), this, false);
                                ShadowVFXManager.Instance.SpawnHitSparks(tgt.transform.position, themeColor, 24);
                            }
                        }
                    }
                    break;

                case SkillId.ShadowCounter:
                    // Defensive counter stance with glowing shield bubble
                    _isCounterStance = true;
                    _counterTriggered = false;
                    _counterAttacker = null;
                    _bodyRenderer.color = Color.Lerp(themeColor, Color.white, 0.65f);
                    _squashStretch = new Vector2(1.15f, 0.88f);
                    _attackTilt = -facingDirection * 14f;
                    ShadowVFXManager.Instance.SpawnShieldBarrier(transform.position, themeColor, 0.85f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 1.8f, 0.2f);

                    float counterTimer = 0.85f;
                    while (counterTimer > 0f && !_counterTriggered)
                    {
                        while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                        {
                            yield return null;
                        }
                        counterTimer -= Time.deltaTime;
                        if (_rb != null) _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                        yield return null;
                    }

                    _isCounterStance = false;
                    FighterController counterTarget = _counterAttacker != null ? _counterAttacker : opponent;

                    if (_counterTriggered && counterTarget != null && !counterTarget.IsDead)
                    {
                        ProceduralAudio.Play(SoundType.Teleport, 0.9f);
                        float behindX = GetSafeTeleportX(counterTarget, 1.15f);
                        float safeY = Mathf.Max(counterTarget.transform.position.y, -3.35f);
                        transform.position = new Vector3(behindX, safeY, transform.position.z);
                        SetFacing(counterTarget.transform.position.x >= behindX ? 1 : -1);

                        ProceduralAudio.Play(SoundType.Parry, 1f);
                        ProceduralAudio.Play(SoundType.EnergyBlast, 1f);
                        ShadowVFXManager.Instance.TriggerHitStop(0.085f);
                        ShadowVFXManager.Instance.SpawnTeleportEffect(transform.position, Color.yellow);
                        ShadowVFXManager.Instance.SpawnLightningStrike(counterTarget.transform.position, Color.yellow, 0.28f);
                        ShadowVFXManager.Instance.SpawnCrossSlash(counterTarget.transform.position, facingDirection, Color.yellow, 3.0f, 0.32f);

                        if (_visualBody != null) _visualBody.transform.localPosition = new Vector3(facingDirection * 0.45f, 0, 0);
                        _attackTilt = facingDirection * 36f;
                        _squashStretch = new Vector2(1.4f, 0.72f);
                        if (_weaponRenderer != null) _weaponRenderer.AnimateAttack(0.55f, 0, true);

                        counterTarget.TakeDamage(skill.damage, new Vector2(facingDirection * 14f, 6f), this, false);
                        ShadowVFXManager.Instance.SpawnDamageNumber(counterTarget.transform.position, skill.damage, true, true);
                        ShadowVFXManager.Instance.SpawnHitSparks(counterTarget.transform.position, Color.yellow, 28);
                        ShadowVFXManager.Instance.SpawnFireBurst(counterTarget.transform.position, Color.yellow, 16, 1.6f);
                        ShadowVFXManager.Instance.SpawnShockwave(counterTarget.transform.position, Color.yellow, 4.0f, 0.32f);
                        ShadowVFXManager.Instance.SpawnEnergyPillar(counterTarget.transform.position, Color.yellow, 5.0f, 0.45f);

                        if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                        {
                            GameManager.Instance.gameCamera.Shake(0.58f, 0.38f);
                            GameManager.Instance.gameCamera.PunchZoom(1.45f);
                        }
                    }
                    _bodyRenderer.color = GetBaseBodyColor();
                    break;

                case SkillId.ExecutionLaser:
                    // Full screen annihilation plasma laser
                    ProceduralAudio.Play(SoundType.EnergyBlast, 1f);
                    ShadowVFXManager.Instance.SpawnMultiLayerBeam(transform.position, facingDirection, themeColor, 0.38f);
                    ShadowVFXManager.Instance.SpawnEnergyPillar(transform.position, themeColor, 4f, 0.4f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.white, 3.0f, 0.25f);
                    ShadowVFXManager.Instance.TriggerHitStop(0.07f);

                    // Recoil pushback on caster + recoil tilt
                    if (_rb != null) _rb.linearVelocity = new Vector2(-facingDirection * 10f, 1.5f);
                    _attackTilt = -facingDirection * 32f;
                    _squashStretch = new Vector2(1.52f, 0.7f);
                    if (_visualBody != null) _visualBody.transform.localPosition = new Vector3(-facingDirection * 0.35f, 0, 0);

                    if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                    {
                        GameManager.Instance.gameCamera.Shake(0.65f, 0.38f);
                        GameManager.Instance.gameCamera.PunchZoom(1.55f);
                    }

                    // Sizzling lightning bolts along the beam trajectory
                    for (int bi = 1; bi <= 4; bi++)
                    {
                        Vector3 beamPt = transform.position + new Vector3(facingDirection * bi * 3.8f, Random.Range(-0.4f, 0.4f), 0);
                        ShadowVFXManager.Instance.SpawnLightningStrike(beamPt, themeColor, 0.16f);
                    }

                    // Damage in beam (also damages Story targets along laser path)
                    for (int step = 1; step <= 6; step++)
                    {
                        Vector3 samplePt = transform.position + new Vector3(facingDirection * (step * 2.8f), 0f, 0f);
                        if (StoryTargetRegistry.TryDamageAtPoint(samplePt, 1.8f, skill.damage, this))
                            break;
                    }
                    {
                        List<FighterController> laserTargets = new List<FighterController>(4);
                        GetActiveHostileTargets(laserTargets);
                        int laserHits = 0;
                        int laserCap = GetMaxMultiTargetHits();
                        for (int ti = 0; ti < laserTargets.Count && laserHits < laserCap; ti++)
                        {
                            FighterController tgt = laserTargets[ti];
                            if (tgt == null || tgt.IsDead || tgt.isDowned) continue;
                            if (Mathf.Abs(tgt.transform.position.y - transform.position.y) < 1.6f)
                            {
                                bool inLaser = (facingDirection > 0 && tgt.transform.position.x > transform.position.x) ||
                                               (facingDirection < 0 && tgt.transform.position.x < transform.position.x);
                                if (inLaser)
                                {
                                    laserHits++;
                                    tgt.TakeDamage(skill.damage, new Vector2(facingDirection * 16f, 5f), this, false);
                                    ShadowVFXManager.Instance.SpawnHitSparks(tgt.transform.position, themeColor, 30);
                                    ShadowVFXManager.Instance.SpawnFireBurst(tgt.transform.position, themeColor, 12, 1.5f);
                                }
                            }
                        }
                    }
                    break;

                default:
                    yield return StartCoroutine(ExecuteStorySkillRoutine(skill));
                    break;
            }

            yield return new WaitForSeconds(0.12f);
            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;
            _squashStretch = Vector2.one;
            _attackTilt = 0f;
            state = FighterState.Idle;
        }

        // --- DAMAGE & COMBAT REACTIONS ---
        public void TakeDamage(int rawDamage, Vector2 knockback, FighterController attacker, bool canBeParried)
        {
            if (IsInvulnerable || IsDead) return;
            if (attacker != null && !attacker.IsHostileTo(this)) return;
            DemoMod.DemoModConfig.EvaluateBeforeTakeDamage(this, attacker, ref rawDamage);

            if (OnStoryBeforeTakeDamage(ref rawDamage, ref knockback, attacker, canBeParried))
            {
                return;
            }

            if (_isCounterStance)
            {
                _isCounterStance = false;
                _counterTriggered = true;
                _counterAttacker = attacker != null ? attacker : opponent;
                return;
            }

            // Check Parry
            if (_isBlocking && canBeParried && (Time.time - _blockStartTime <= PARRY_WINDOW))
            {
                // PERFECT PARRY!
                _lastParryTime = Time.time;
                _blockStartTime = -10f;
                ProceduralAudio.Play(SoundType.Parry, 1f);
                Network.ShadowNetworkController.SendCombatAction((int)playerId, 4, transform.position);
                ShadowVFXManager.Instance.SpawnDamageNumber(transform.position, 0, false, true);
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.yellow, 2.5f, 0.2f);
                ShadowVFXManager.Instance.TriggerHitStop(0.07f);

                if (GameManager.Instance != null && GameManager.Instance.gameCamera != null)
                {
                    GameManager.Instance.gameCamera.Shake(0.38f, 0.24f);
                    GameManager.Instance.gameCamera.PunchZoom(1.15f);
                }

                currentMana = Mathf.Min(maxMana, currentMana + 22f);
                RestoreStamina(25f);
                matchParryCount++;
                OnStoryPerfectParrySuccess(attacker);

                if (attacker != null)
                {
                    attacker.ApplyHitStun(0.45f, -knockback * 0.5f);
                }
                return;
            }

            int scaledDamage = attacker != null ? Mathf.RoundToInt(rawDamage * attacker.damageMultiplier * attacker.baseDamageMultiplier) : rawDamage;
            int finalDamage = scaledDamage;
            bool guardBroken = false;
            if (_isBlocking)
            {
                float blockStaminaDrain = 10f;
                float blockDamageMult = 0.25f;
                if (attacker != null && attacker.bossMechanic != null && attacker.bossMechanic.isActive)
                {
                    if (attacker.bossMechanic.isRoyalGuardBreakerActive)
                    {
                        // Phase 1 Decree B: pierces 60% of block mitigation (takes 70% instead of 25%) + heavy stamina drain
                        blockDamageMult = 0.70f;
                        blockStaminaDrain = 18f;
                    }
                    else if (attacker.bossMechanic.isTriRealmHighGravityPhase)
                    {
                        // Phase 2 Tri-Realm second half: +35% guard stamina drain
                        blockStaminaDrain = 13.5f;
                    }
                }

                currentStamina = Mathf.Max(0f, currentStamina - blockStaminaDrain);
                _lastStaminaSpendTime = Time.time;
                if (currentStamina <= 0.1f)
                {
                    guardBroken = true;
                    SetBlocking(false);
                    finalDamage = Mathf.RoundToInt(scaledDamage * 0.55f);
                    ProceduralAudio.Play(SoundType.ArmorBreak, 0.88f, 1.15f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnStatusText(transform.position, "PHÁ THỦ!", new Color(1f, 0.3f, 0.2f));
                    }
                }
                else
                {
                    finalDamage = Mathf.RoundToInt(scaledDamage * blockDamageMult);
                    currentMana = Mathf.Min(maxMana, currentMana + 10f);
                    ProceduralAudio.Play(SoundType.BlockHit, 0.82f, Random.Range(0.94f, 1.08f));
                }
            }
            else if (attacker != null)
            {
                attacker.RegisterHitCombo();
            }

            if (attacker != null)
            {
                attacker.matchTotalDamageDealt += finalDamage;
                if (isRaidBoss)
                {
                    Raid.BossRaidManager.NotifyDamageToBoss(attacker, finalDamage);
                }
            }

            _lastCombatActivityTime = Time.time;
            bool inTraining = UI.FightHUD.Instance != null && UI.FightHUD.Instance.isTrainingMode;
            bool keepAlive = inTraining || DemoMod.DemoModConfig.IsProtectedGodMode(this);
            currentHealth = keepAlive
                ? Mathf.Max(1, currentHealth - finalDamage)
                : Mathf.Max(0, currentHealth - finalDamage);

            OnStoryAfterTakeDamage(finalDamage, attacker, canBeParried);

            _squashStretch = new Vector2(0.76f, 1.26f);
            ShadowVFXManager.Instance.SpawnDamageNumber(transform.position, finalDamage, finalDamage > 100);

            if (guardBroken)
            {
                ApplyHitStun(0.36f, knockback * 0.85f);
            }
            else if (!_isBlocking)
            {
                bool skipNormalStun = bossMechanic != null && bossMechanic.isActive && bossMechanic.hasSuperArmor
                    && attacker != null && attacker.state == FighterState.Attack;
                if (!skipNormalStun)
                {
                    ApplyHitStun(0.24f, knockback);
                }
            }
            else
            {
                _rb.linearVelocity = knockback * 0.25f;
            }

            if (!keepAlive && currentHealth <= 0)
            {
                if (!OnStoryInterceptDeath())
                {
                    if (isRaidPlayer && Raid.BossRaidManager.TryInterceptPlayerDeathToDowned(this))
                    {
                        return;
                    }
                    Die();
                }
            }
        }

        public void ApplyHitStun(float duration, Vector2 knockback)
        {
            if (isDowned || state == FighterState.Dead) return;

            // Boss Raid 2P/3P stun-lock protection: Boss still takes knockback/damage but resists repeated HitStun
            if (isRaidBoss && bossMechanic != null && bossMechanic.isActive && bossMechanic.IsRaidStunImmune())
            {
                if (_rb != null)
                {
                    _rb.linearVelocity = new Vector2(knockback.x * 0.35f, _rb.linearVelocity.y);
                }
                return;
            }

            float proposedEnd = Time.time + duration;
            float effectiveDuration = Mathf.Max(duration, _hitStunEndTime - Time.time);
            _hitStunEndTime = Mathf.Max(_hitStunEndTime, proposedEnd);

            if (_hitStunCoroutine != null)
            {
                StopCoroutine(_hitStunCoroutine);
            }
            _hitStunCoroutine = StartCoroutine(HitStunRoutine(effectiveDuration, knockback));
        }

        private IEnumerator HitStunRoutine(float duration, Vector2 knockback)
        {
            state = FighterState.HitStun;
            if (_rb != null) _rb.linearVelocity = knockback;

            float knockDir = knockback.x != 0 ? Mathf.Sign(knockback.x) : -facingDirection;
            _attackTilt = -knockDir * 24f;

            float elapsed = 0f;
            Color baseBodyColor = GetBaseBodyColor();
            Color hitFlashColor = Color.white;
            Color damageTint = new Color(0.75f, 0.12f, 0.12f);

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                float t = elapsed / Mathf.Max(0.01f, duration);

                // Hit flinch trembling jitter
                float shakeIntensity = (1f - t) * 0.15f;
                if (_visualBody != null)
                {
                    _visualBody.transform.localPosition = (Vector3)Random.insideUnitCircle * shakeIntensity;
                }

                // Elastic jelly squash wobble
                float wobble = Mathf.Sin(t * Mathf.PI * 3.5f) * Mathf.Exp(-t * 3f) * 0.28f;
                _squashStretch = new Vector2(1f - wobble, 1f + wobble);

                // Flash: white -> red -> base (supports both procedural orb and High-Res Boss PNG art!)
                if (_bodyRenderer != null)
                {
                    if (t < 0.22f)
                    {
                        _bodyRenderer.color = Color.Lerp(hitFlashColor, damageTint, t / 0.22f);
                    }
                    else
                    {
                        _bodyRenderer.color = Color.Lerp(damageTint, baseBodyColor, (t - 0.22f) / 0.78f);
                    }
                }
                if (_bossOverhaulRig != null && _bossOverhaulRig.HasTintableArt)
                {
                    Color artFlash = new Color(1.65f, 1.65f, 1.65f, 1f);
                    Color artDamage = new Color(1.0f, 0.30f, 0.30f, 1f);
                    Color artTint = t < 0.22f
                        ? Color.Lerp(artFlash, artDamage, t / 0.22f)
                        : Color.Lerp(artDamage, Color.white, (t - 0.22f) / 0.78f);
                    _bossOverhaulRig.SetArtTint(artTint);
                }

                _attackTilt = Mathf.Lerp(-knockDir * 24f, 0f, t);
                yield return null;
            }

            if (_bodyRenderer != null) _bodyRenderer.color = GetBaseBodyColor();
            if (_bossOverhaulRig != null && _bossOverhaulRig.HasTintableArt) _bossOverhaulRig.SetArtTint(Color.white);
            _attackTilt = 0f;
            _squashStretch = Vector2.one;
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;
            _hitStunCoroutine = null;
            _hitStunEndTime = -10f;

            if (state == FighterState.HitStun)
            {
                state = FighterState.Idle;
            }
            if (isRaidBoss && bossMechanic != null && bossMechanic.isActive)
            {
                bossMechanic.NotifyRaidBossHitStunEnded();
            }
        }

        private void Die()
        {
            StopAllCoroutines();
            _hitStunCoroutine = null;
            _isDashing = false;
            _isBlocking = false;
            _isCounterStance = false;
            isStoryGravityLocked = false;
            if (_rb != null)
            {
                _rb.gravityScale = 3.6f;
            }
            currentHealth = 0;
            state = FighterState.Dead;
            ProceduralAudio.Play(SoundType.KO_Gong, 1f);
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.red, 4f, 0.5f);
            }
            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            }
            if (_bossOverhaulRig != null && _bossOverhaulRig.HasTintableArt)
            {
                _bossOverhaulRig.SetArtTint(new Color(0.35f, 0.35f, 0.40f, 0.48f));
            }
        }

        public void ResetForRound(Vector3 spawnPosition)
        {
            StopAllCoroutines();
            transform.position = spawnPosition;
            transform.rotation = Quaternion.identity;
            currentHealth = maxHealth;
            currentMana = 40f;
            currentStamina = maxStamina;
            _lastStaminaSpendTime = -10f;
            state = FighterState.Idle;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
                _rb.gravityScale = 3.6f;
            }
            _isDashing = false;
            _isBlocking = false;
            _isCounterStance = false;
            _counterTriggered = false;
            _counterAttacker = null;
            _currentComboCount = 0;
            _lastDashTime = -10f;
            dashCooldownMultiplier = 1f;
            _lastHeavyAttackEndTime = -10f;
            _lastParryTime = -10f;
            _lastSkill1Time = -10f;
            _lastSkill2Time = -10f;
            _jumpsRemaining = maxJumps;
            isGrounded = true;
            _wasGrounded = true;
            _jumpBufferTimer = 0f;
            _dropThroughTimer = 0f;
            speedMultiplier = 1f;
            storySlowMultiplier = 1f;
            isStoryGravityLocked = false;
            _hitStunCoroutine = null;
            _hitStunEndTime = -10f;
            _clientSwingRoutine = null;
            _lastLocalAuthState = FighterState.Idle;
            isDowned = false;
            reviveProgress = 0f;
            raidInvulnUntil = -10f;
            raidStunImmunityUntil = -10f;
            jumpMultiplier = 1f;
            damageMultiplier = 1f;
            activeArenaBuffText = "";
            activeArenaBuffColor = Color.white;
            _lastCombatActivityTime = -10f;
            _squashStretch = Vector2.one;
            _visualTilt = 0f;
            _attackTilt = 0f;
            if (_visualBody != null) _visualBody.transform.localPosition = Vector3.zero;

            if (_weaponRenderer != null)
            {
                _weaponRenderer.ResetPosition(forceRestoreFloating: true);
            }

            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = GetBaseBodyColor();
            }
            if (_bossOverhaulRig != null && _bossOverhaulRig.HasTintableArt)
            {
                _bossOverhaulRig.SetArtTint(Color.white);
            }
            ResetStoryFighterState();
        }

        public void SetArenaGravityScale(float scale)
        {
            if (_rb != null && !_isDashing && !isStoryGravityLocked && (bossMechanic == null || !bossMechanic.isFlying))
            {
                _rb.gravityScale = 3.6f * scale;
            }
        }

        public void ApplyUpdraftLift(float minUpwardVelocity)
        {
            if (_rb != null && state != FighterState.HitStun && state != FighterState.Dead && state != FighterState.SkillCast && !_isDashing && !isStoryGravityLocked)
            {
                if (_rb.linearVelocity.y < minUpwardVelocity)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, Mathf.Lerp(_rb.linearVelocity.y, minUpwardVelocity, Time.deltaTime * 10f));
                }
            }
        }

        public void ApplyBouncePad(float bounceVelocity)
        {
            if (_rb != null && state != FighterState.HitStun && state != FighterState.Dead && state != FighterState.SkillCast && !_isDashing && !isStoryGravityLocked)
            {
                if (_rb.linearVelocity.y < -5.5f)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, bounceVelocity);
                    _jumpsRemaining = Mathf.Max(_jumpsRemaining, 1);
                    isGrounded = false;
                    _squashStretch = new Vector2(0.80f, 1.28f);
                    ProceduralAudio.Play(SoundType.SwingLight, 0.55f, 1.55f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position + Vector3.down * 0.45f, new Color(0.18f, 0.96f, 1f), 2.3f, 0.22f);
                    }
                }
            }
        }
    }
}
