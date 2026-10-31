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
    public class FighterController : MonoBehaviour
    {
        [Header("Identity")]
        public PlayerId playerId = PlayerId.Player1;
        public string fighterName = "Shadow Warrior";
        public Color themeColor = Color.cyan;
        public ControlType controlType = ControlType.Human;

        [Header("Stats")]
        public int maxHealth = 1000;
        public int currentHealth = 1000;
        public float maxMana = 100f;
        public float currentMana = 50f;
        public float manaRegenRate = 4.5f;

        [Header("Movement")]
        public float moveSpeed = 8.5f;
        public float jumpForce = 15.5f;
        public int maxJumps = 2;
        private int _jumpsRemaining = 2;
        private float _jumpBufferTimer = 0f;

        [Header("Dash (Omnidirectional)")]
        public float dashSpeed = 22f;
        public float dashDuration = 0.22f;
        public float dashCooldown = 1.35f;
        private float _lastDashTime = -10f;
        private bool _isDashing = false;
        private Vector2 _dashDirection;

        [Header("Loadout")]
        public WeaponType weaponType = WeaponType.Katana;
        public SkillId skill1 = SkillId.ShadowStep;
        public SkillId skill2 = SkillId.DarkSurge;

        [Header("Combat State")]
        public FighterState state = FighterState.Idle;
        public bool isGrounded = false;
        public int facingDirection = 1; // 1 = right, -1 = left
        public FighterController opponent;

        // Block & Parry
        private bool _isBlocking = false;
        private float _blockStartTime = -10f;
        private const float PARRY_WINDOW = 0.18f;

        // Combos
        private int _comboIndex = 0;
        private float _lastAttackTime = -10f;
        private int _currentComboCount = 0;
        private float _comboResetTimer = 0f;

        // Cooldowns
        private float _lastSkill1Time = -10f;
        private float _lastSkill2Time = -10f;

        // Components
        private Rigidbody2D _rb;
        private CircleCollider2D _collider;
        private WeaponVisualRenderer _weaponRenderer;
        private GameObject _visualBody;
        private SpriteRenderer _bodyRenderer;
        private SpriteRenderer _eyeRenderer;

        // Cached Data
        public WeaponData WeaponData { get; private set; }
        public SkillData Skill1Data { get; private set; }
        public SkillData Skill2Data { get; private set; }

        public bool IsDead => currentHealth <= 0;
        public bool IsInvulnerable => _isDashing || state == FighterState.Dead || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting);
        public bool CanAct => !IsDead && UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Fighting;
        public bool IsDashing => _isDashing;
        public bool IsBlocking => _isBlocking;
        public float DashCooldownProgress => Mathf.Clamp01((Time.time - _lastDashTime) / dashCooldown);
        public float Skill1CooldownProgress => Mathf.Clamp01((Time.time - _lastSkill1Time) / Skill1Data.cooldown);
        public float Skill2CooldownProgress => Mathf.Clamp01((Time.time - _lastSkill2Time) / Skill2Data.cooldown);
        public int ComboHits => _currentComboCount;
        private Vector2 _savedVelocityBeforePause;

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
            ApplyLoadout(weaponType, skill1, skill2);
        }

        public void ApplyLoadout(WeaponType weapon, SkillId s1, SkillId s2)
        {
            this.weaponType = weapon;
            this.skill1 = s1;
            this.skill2 = s2;

            WeaponData = WeaponData.GetDefault(weapon);
            Skill1Data = SkillData.GetDefault(s1);
            Skill2Data = SkillData.GetDefault(s2);

            if (_weaponRenderer != null)
            {
                _weaponRenderer.Setup(weapon, themeColor);
            }
        }

        private void BuildProceduralBody()
        {
            if (_visualBody != null) Destroy(_visualBody);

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
            var glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = ProceduralSprites.GetGlowHalo(128);
            glowSr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.35f);
            glowSr.sortingOrder = 8;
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

            // Weapon Renderer
            GameObject wObj = new GameObject("WeaponMount");
            wObj.transform.SetParent(_visualBody.transform, false);
            _weaponRenderer = wObj.AddComponent<WeaponVisualRenderer>();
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

            // In pre-match waiting screen or countdown, fighters freeze and remain idle
            if (UI.FightHUD.Instance != null && (UI.FightHUD.Instance.matchState == MatchState.Selection || UI.FightHUD.Instance.matchState == MatchState.RoundIntro))
            {
                if (_rb != null) _rb.linearVelocity = Vector2.zero;
                state = FighterState.Idle;
                return;
            }

            // Mana passive regen
            currentMana = Mathf.Min(maxMana, currentMana + manaRegenRate * Time.deltaTime);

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

            // Auto-face opponent if free
            if (opponent != null && state != FighterState.Dash && state != FighterState.HitStun)
            {
                int desiredFace = opponent.transform.position.x > transform.position.x ? 1 : -1;
                SetFacing(desiredFace);
            }

            // Handle Input if human controlled (offline only)
            // In network mode, ShadowNetworkController handles input collection and calls ExecuteNetworkInputs directly.
            if (controlType == ControlType.Human && !Mirror.NetworkClient.active && !Mirror.NetworkServer.active)
            {
                HandlePlayerInput();
            }

            // Animate eye position towards opponent
            if (opponent != null && _eyeRenderer != null)
            {
                Vector2 dir = (opponent.transform.position - transform.position).normalized;
                _eyeRenderer.transform.localPosition = new Vector3(dir.x * 0.25f, Mathf.Clamp(dir.y * 0.15f, -0.1f, 0.2f), 0);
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
                    if (castHits[i].collider != null && castHits[i].collider.gameObject != gameObject &&
                        (opponent == null || castHits[i].collider.gameObject != opponent.gameObject))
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
                if (hits[i].collider != null && hits[i].collider.gameObject != gameObject &&
                    (opponent == null || hits[i].collider.gameObject != opponent.gameObject) && !hits[i].collider.isTrigger)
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

        public void SyncNetworkState(Vector2 pos, Vector2 vel, int facing, int hp, float mp, FighterState st, int combo)
        {
            transform.position = Vector3.Lerp(transform.position, new Vector3(pos.x, pos.y, transform.position.z), Time.deltaTime * 20f);
            if (_rb != null)
            {
                _rb.linearVelocity = vel;
            }
            SetFacing(facing);
            currentHealth = hp;
            currentMana = mp;
            state = st;
            _currentComboCount = combo;
        }

        public void SetFacing(int dir)
        {
            if (dir == 0 || dir == facingDirection) return;
            facingDirection = dir;
            if (_visualBody != null)
                _visualBody.transform.localScale = new Vector3(facingDirection, 1, 1);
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

            if (playerId == PlayerId.Player1)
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

            if (_isBlocking)
            {
                _rb.linearVelocity = new Vector2(0, _rb.linearVelocity.y);
                return;
            }

            // Horizontal Move
            _rb.linearVelocity = new Vector2(horizontal * moveSpeed, _rb.linearVelocity.y);

            // Jump buffer & execution
            if (jump)
            {
                _jumpBufferTimer = 0.2f;
            }

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
                if (_jumpsRemaining > 0)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                    _jumpsRemaining--;
                    isGrounded = false;
                    _jumpBufferTimer = 0f;
                    ProceduralAudio.Play(SoundType.SwingLight, 0.5f, 1.35f);
                    if (ShadowVFXManager.Instance != null)
                    {
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position + Vector3.down * 0.45f, themeColor, 1.4f, 0.16f);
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
                _blockStartTime = Time.time;
            }
            _isBlocking = isBlocking;
            if (_isBlocking && state != FighterState.SkillCast && state != FighterState.Attack)
            {
                state = FighterState.Block;
                _bodyRenderer.color = new Color(0.2f, 0.25f, 0.35f);
            }
            else if (!_isBlocking && state == FighterState.Block)
            {
                state = FighterState.Idle;
                _bodyRenderer.color = new Color(0.08f, 0.08f, 0.1f);
            }
        }

        // --- OMNIDIRECTIONAL DASH ---
        public bool TryDash(Vector2 inputDirection)
        {
            if (Time.time - _lastDashTime < dashCooldown || _isDashing || IsDead)
                return false;

            Vector2 dir = inputDirection;
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = new Vector2(facingDirection, 0f);
            }
            dir.Normalize();

            StartCoroutine(PerformDashRoutine(dir));
            return true;
        }

        private IEnumerator PerformDashRoutine(Vector2 direction)
        {
            _isDashing = true;
            _lastDashTime = Time.time;
            state = FighterState.Dash;
            _dashDirection = direction;

            ProceduralAudio.Play(SoundType.Dash, 0.85f);
            float elapsed = 0f;
            float ghostTimer = 0f;

            // Zero out gravity during dash for true omnidirectional flight
            float origGrav = _rb.gravityScale;
            _rb.gravityScale = 0f;

            while (elapsed < dashDuration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                ghostTimer += Time.deltaTime;

                _rb.linearVelocity = direction * dashSpeed;

                // Spawn shadow afterimages
                if (ghostTimer >= 0.035f)
                {
                    ghostTimer = 0f;
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.2f);
                }

                yield return null;
            }

            _rb.gravityScale = origGrav;
            _rb.linearVelocity = direction * (dashSpeed * 0.3f);
            _isDashing = false;
            state = FighterState.Idle;
        }

        // --- ATTACKS ---
        public void PerformNormalAttack()
        {
            if (_isDashing || state == FighterState.SkillCast) return;

            if (Time.time - _lastAttackTime > 0.8f)
            {
                _comboIndex = 0;
            }

            StartCoroutine(NormalAttackRoutine(_comboIndex));
            _comboIndex = (_comboIndex + 1) % WeaponData.comboHits;
            _lastAttackTime = Time.time;
        }

        private IEnumerator NormalAttackRoutine(int hitIdx)
        {
            state = FighterState.Attack;
            int damage = WeaponData.comboDamage[Mathf.Clamp(hitIdx, 0, WeaponData.comboDamage.Length - 1)];

            ProceduralAudio.Play(weaponType == WeaponType.Unarmed ? SoundType.SwingLight : SoundType.SwingHeavy, 0.7f, 1f + hitIdx * 0.15f);

            // Step slightly forward during attack
            _rb.linearVelocity = new Vector2(facingDirection * 3.5f, _rb.linearVelocity.y);

            float duration = WeaponData.attackSpeed;
            float elapsed = 0f;

            if (weaponType == WeaponType.Ranged)
            {
                // Fire Kunai projectile
                FireRangedProjectile(damage, 14f, false);
            }

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, hitIdx, false);
                }
                yield return null;
            }

            // Check hit in front
            if (weaponType != WeaponType.Ranged)
            {
                CheckMeleeHit(WeaponData.attackRange, damage, new Vector2(facingDirection * 6f, 3f));
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            state = FighterState.Idle;
        }

        public void PerformHeavyAttack()
        {
            if (_isDashing || state == FighterState.SkillCast) return;
            StartCoroutine(HeavyAttackRoutine());
        }

        private IEnumerator HeavyAttackRoutine()
        {
            state = FighterState.HeavyAttack;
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

            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                if (_weaponRenderer != null)
                {
                    _weaponRenderer.AnimateAttack(progress, 0, true);
                }
                yield return null;
            }

            if (weaponType == WeaponType.Ranged)
            {
                FireRangedProjectile(WeaponData.heavyDamage, 20f, true);
            }
            else
            {
                Vector2 knock = (weaponType == WeaponType.Unarmed) ? new Vector2(facingDirection * 4f, 12f) : new Vector2(facingDirection * 10f, 4f);
                CheckMeleeHit(WeaponData.attackRange * 1.3f, WeaponData.heavyDamage, knock, true);
            }

            if (_weaponRenderer != null) _weaponRenderer.ResetPosition();
            state = FighterState.Idle;
        }

        private void FireRangedProjectile(int damage, float speed, bool isPiercing)
        {
            GameObject projObj = new GameObject("ShadowProjectile");
            projObj.transform.position = transform.position + new Vector3(facingDirection * 0.7f, 0.1f, 0);

            var sr = projObj.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSlashCrescent(64);
            sr.color = themeColor;
            sr.sortingOrder = 18;

            CombatProjectile proj = projObj.AddComponent<CombatProjectile>();
            proj.owner = this;
            proj.damage = damage;
            proj.velocity = new Vector2(facingDirection * speed, 0);
            proj.knockback = new Vector2(facingDirection * 7f, 3f);
            proj.isPiercing = isPiercing;
            proj.trailColor = themeColor;
        }

        private void CheckMeleeHit(float range, int damage, Vector2 knockback, bool isHeavy = false)
        {
            if (opponent == null || opponent.IsDead) return;

            Vector2 center = (Vector2)transform.position + new Vector2(facingDirection * range * 0.5f, 0);
            float dist = Vector2.Distance(transform.position, opponent.transform.position);

            if (dist <= range + 0.5f)
            {
                // In front of us
                bool inFront = (facingDirection > 0 && opponent.transform.position.x >= transform.position.x - 0.4f) ||
                               (facingDirection < 0 && opponent.transform.position.x <= transform.position.x + 0.4f);

                if (inFront)
                {
                    opponent.TakeDamage(damage, knockback, this, true);
                    currentMana = Mathf.Min(maxMana, currentMana + WeaponData.manaGainOnHit);

                    _currentComboCount++;
                    _comboResetTimer = 0f;

                    // VFX & Sound
                    SoundType snd = (weaponType == WeaponType.Unarmed) ? SoundType.HitPunch : (weaponType == WeaponType.Katana ? SoundType.HitSlash : SoundType.HitBlunt);
                    ProceduralAudio.Play(snd, 0.85f);
                    ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, isHeavy ? 14 : 7);

                    if (isHeavy)
                    {
                        ShadowVFXManager.Instance.SpawnShockwave(opponent.transform.position, themeColor, 2.5f, 0.28f);
                    }
                }
            }
        }

        // --- SKILLS ---
        public bool TryCastSkill(int slot)
        {
            SkillData skill = slot == 1 ? Skill1Data : Skill2Data;
            float lastTime = slot == 1 ? _lastSkill1Time : _lastSkill2Time;

            if (skill == null || currentMana < skill.manaCost || Time.time - lastTime < skill.cooldown || _isDashing || state == FighterState.SkillCast || IsDead)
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

            // Cast animation / pause
            float elapsed = 0f;
            while (elapsed < skill.castTime)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }

                elapsed += Time.deltaTime;
                ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, _visualBody.transform.localScale, themeColor, 0.15f);
                yield return null;
            }

            switch (skill.id)
            {
                case SkillId.ShadowStep:
                    // Teleport behind opponent & stab
                    if (opponent != null)
                    {
                        ProceduralAudio.Play(SoundType.Teleport, 0.9f);
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 2f, 0.2f);

                        // Teleport position
                        float behindX = opponent.transform.position.x - (opponent.facingDirection * 1.2f);
                        transform.position = new Vector3(behindX, opponent.transform.position.y, transform.position.z);
                        SetFacing(opponent.facingDirection);

                        ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 2f, 0.2f);
                        yield return new WaitForSeconds(0.08f);

                        opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 8f, 4f), this, false);
                        ProceduralAudio.Play(SoundType.HitSlash, 1f);
                        ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, 18);
                    }
                    break;

                case SkillId.DarkSurge:
                    // Massive Hadoken blast
                    ProceduralAudio.Play(SoundType.EnergyBlast, 0.95f);
                    GameObject blast = new GameObject("DarkSurgeOrb");
                    blast.transform.position = transform.position + new Vector3(facingDirection * 1f, 0, 0);
                    blast.transform.localScale = Vector3.one * 1.8f;

                    var bsr = blast.AddComponent<SpriteRenderer>();
                    bsr.sprite = ProceduralSprites.GetCircle(128);
                    bsr.color = themeColor;
                    bsr.sortingOrder = 19;

                    CombatProjectile bp = blast.AddComponent<CombatProjectile>();
                    bp.owner = this;
                    bp.damage = skill.damage;
                    bp.velocity = new Vector2(facingDirection * 16f, 0);
                    bp.knockback = new Vector2(facingDirection * 12f, 5f);
                    bp.isPiercing = true;
                    bp.lifetime = 2f;
                    bp.trailColor = themeColor;
                    break;

                case SkillId.CycloneSpin:
                    // Whirlwind multihit
                    ProceduralAudio.Play(SoundType.SwingHeavy, 0.9f);
                    for (int i = 0; i < 6; i++)
                    {
                        if (opponent != null && Vector2.Distance(transform.position, opponent.transform.position) < 3.2f)
                        {
                            // Pull towards center
                            Vector2 pull = (transform.position - opponent.transform.position).normalized * 4f;
                            opponent.GetComponent<Rigidbody2D>().linearVelocity = pull;
                            opponent.TakeDamage(skill.damage / 6, Vector2.zero, this, false);
                            ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, 4);
                        }
                        ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 2.5f, 0.15f);
                        yield return new WaitForSeconds(0.08f);
                    }
                    if (opponent != null && Vector2.Distance(transform.position, opponent.transform.position) < 3.5f)
                    {
                        opponent.TakeDamage(40, new Vector2(facingDirection * 12f, 7f), this, false);
                        ProceduralAudio.Play(SoundType.EnergyBlast, 0.8f);
                    }
                    break;

                case SkillId.MeteorSlam:
                    // Rocket up then crash down
                    _rb.linearVelocity = new Vector2(0, 24f);
                    yield return new WaitForSeconds(0.28f);

                    if (opponent != null)
                    {
                        transform.position = new Vector3(opponent.transform.position.x, transform.position.y, transform.position.z);
                    }
                    _rb.linearVelocity = new Vector2(0, -32f);

                    while (!isGrounded)
                    {
                        yield return null;
                    }

                    ProceduralAudio.Play(SoundType.GroundSlam, 1f);
                    ShadowVFXManager.Instance.SpawnShockwave(transform.position, themeColor, 4.5f, 0.35f);

                    if (opponent != null && Vector2.Distance(transform.position, opponent.transform.position) < 4f)
                    {
                        opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 6f, 16f), this, false);
                        ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, 20);
                    }
                    break;

                case SkillId.ShadowCounter:
                    // Counter stance: wait for attack
                    _bodyRenderer.color = Color.white;
                    float counterTimer = 1.0f;
                    bool triggered = false;
                    while (counterTimer > 0f)
                    {
                        counterTimer -= Time.deltaTime;
                        if (state == FighterState.HitStun)
                        {
                            // Trigger counter!
                            triggered = true;
                            state = FighterState.Idle;
                            break;
                        }
                        yield return null;
                    }

                    if (triggered && opponent != null)
                    {
                        ProceduralAudio.Play(SoundType.Parry, 1f);
                        ProceduralAudio.Play(SoundType.EnergyBlast, 1f);
                        opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 14f, 6f), this, false);
                        ShadowVFXManager.Instance.SpawnDamageNumber(opponent.transform.position, skill.damage, true, true);
                        ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, Color.yellow, 25);
                    }
                    _bodyRenderer.color = new Color(0.08f, 0.08f, 0.1f);
                    break;

                case SkillId.ExecutionLaser:
                    // Devastating full screen laser
                    ProceduralAudio.Play(SoundType.EnergyBlast, 1f);
                    GameObject laser = new GameObject("ExecutionBeam");
                    laser.transform.position = transform.position + new Vector3(facingDirection * 6f, 0, 0);
                    laser.transform.localScale = new Vector3(12f, 1.2f, 1f);

                    var lsr = laser.AddComponent<SpriteRenderer>();
                    lsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    lsr.color = Color.Lerp(themeColor, Color.white, 0.5f);
                    lsr.sortingOrder = 22;

                    // Damage in beam
                    if (opponent != null && Mathf.Abs(opponent.transform.position.y - transform.position.y) < 1.5f)
                    {
                        bool inLaser = (facingDirection > 0 && opponent.transform.position.x > transform.position.x) ||
                                       (facingDirection < 0 && opponent.transform.position.x < transform.position.x);
                        if (inLaser)
                        {
                            opponent.TakeDamage(skill.damage, new Vector2(facingDirection * 15f, 5f), this, false);
                            ShadowVFXManager.Instance.SpawnHitSparks(opponent.transform.position, themeColor, 25);
                        }
                    }

                    Destroy(laser, 0.25f);
                    break;
            }

            yield return new WaitForSeconds(0.12f);
            state = FighterState.Idle;
        }

        // --- DAMAGE & COMBAT REACTIONS ---
        public void TakeDamage(int rawDamage, Vector2 knockback, FighterController attacker, bool canBeParried)
        {
            if (IsInvulnerable || IsDead) return;

            // Check Parry
            if (_isBlocking && canBeParried && (Time.time - _blockStartTime <= PARRY_WINDOW))
            {
                // PERFECT PARRY!
                ProceduralAudio.Play(SoundType.Parry, 1f);
                ShadowVFXManager.Instance.SpawnDamageNumber(transform.position, 0, false, true);
                ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.yellow, 2.5f, 0.2f);

                currentMana = Mathf.Min(maxMana, currentMana + 22f);

                if (attacker != null)
                {
                    attacker.ApplyHitStun(0.45f, -knockback * 0.5f);
                }
                return;
            }

            int finalDamage = rawDamage;
            if (_isBlocking)
            {
                finalDamage = Mathf.RoundToInt(rawDamage * 0.25f);
                currentMana = Mathf.Min(maxMana, currentMana + 10f);
            }

            currentHealth = Mathf.Max(0, currentHealth - finalDamage);
            ShadowVFXManager.Instance.SpawnDamageNumber(transform.position, finalDamage, finalDamage > 100);

            // Apply Knockback & Hitstun
            if (!_isBlocking)
            {
                ApplyHitStun(0.24f, knockback);
            }
            else
            {
                _rb.linearVelocity = knockback * 0.25f;
            }

            if (currentHealth <= 0)
            {
                Die();
            }
        }

        public void ApplyHitStun(float duration, Vector2 knockback)
        {
            StartCoroutine(HitStunRoutine(duration, knockback));
        }

        private IEnumerator HitStunRoutine(float duration, Vector2 knockback)
        {
            state = FighterState.HitStun;
            _rb.linearVelocity = knockback;

            // Flash red
            _bodyRenderer.color = new Color(0.6f, 0.1f, 0.1f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                while (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == MatchState.Paused))
                {
                    yield return null;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            _bodyRenderer.color = new Color(0.08f, 0.08f, 0.1f);
            if (state == FighterState.HitStun)
            {
                state = FighterState.Idle;
            }
        }

        private void Die()
        {
            state = FighterState.Dead;
            ProceduralAudio.Play(SoundType.KO_Gong, 1f);
            ShadowVFXManager.Instance.SpawnShockwave(transform.position, Color.red, 4f, 0.5f);
            _bodyRenderer.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        }

        public void ResetForRound(Vector3 spawnPosition)
        {
            StopAllCoroutines();
            transform.position = spawnPosition;
            currentHealth = maxHealth;
            currentMana = 40f;
            state = FighterState.Idle;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 3.6f;
            }
            _isDashing = false;
            _isBlocking = false;
            _currentComboCount = 0;
            _lastDashTime = -10f;
            _lastSkill1Time = -10f;
            _lastSkill2Time = -10f;
            _jumpsRemaining = maxJumps;
            isGrounded = true;
            _jumpBufferTimer = 0f;

            if (_weaponRenderer != null)
            {
                _weaponRenderer.ResetPosition();
            }

            if (_bodyRenderer != null)
            {
                _bodyRenderer.color = new Color(0.08f, 0.08f, 0.1f);
            }
        }
    }
}
