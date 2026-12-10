using System;
using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;

namespace ShadowFight2D.Combat
{
    public class CombatProjectile : MonoBehaviour
    {
        public static readonly System.Collections.Generic.List<CombatProjectile> ActiveProjectiles =
            new System.Collections.Generic.List<CombatProjectile>(16);
        private static int _nextNetEntityId = 900000;

        public int NetworkEntityId { get; private set; }
        public FighterController owner;
        public Vector2 velocity;
        public int damage = 40;
        public Vector2 knockback = new Vector2(5f, 2f);
        public float lifetime = 3f;
        public bool isPiercing = false;
        public Color trailColor = Color.cyan;
        public float hitRadius = 0.4f;
        public float spinSpeed = 0f;
        public bool spawnTrail = false;
        public int manaGainOnHit = 0;
        public bool canBeParried = false;

        private float _spawnTime;
        private float _lastHitTime = -10f;
        private float _trailTimer = 0f;

        private void Awake()
        {
            NetworkEntityId = ++_nextNetEntityId;
        }

        private void OnEnable()
        {
            if (NetworkEntityId == 0) NetworkEntityId = ++_nextNetEntityId;
            if (!ActiveProjectiles.Contains(this))
                ActiveProjectiles.Add(this);
        }

        private void OnDisable()
        {
            ActiveProjectiles.Remove(this);
        }

        private void OnDestroy()
        {
            ActiveProjectiles.Remove(this);
        }

        private void Start()
        {
            _spawnTime = Time.time;
        }

        private void Update()
        {
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != Core.MatchState.Fighting))
                return;

            transform.position += (Vector3)(velocity * Time.deltaTime);

            if (Mathf.Abs(spinSpeed) > 0.1f)
            {
                transform.Rotate(0, 0, spinSpeed * Time.deltaTime);
            }
            else if (velocity.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle);
            }

            if (spawnTrail && ShadowVFXManager.Instance != null)
            {
                _trailTimer += Time.deltaTime;
                if (_trailTimer >= 0.04f)
                {
                    _trailTimer = 0f;
                    ShadowVFXManager.Instance.SpawnAfterimage(transform.position, transform.rotation, transform.localScale * 0.75f, trailColor, 0.14f);
                }
            }

            // Check collision with Story non-fighter targets (Elite 5 Astral Twin & 4 Ancient Pillars)
            if (Time.time - _lastHitTime >= 0.25f && owner != null && StoryTargetRegistry.TryDamageAtPoint(transform.position, hitRadius + 0.45f, damage, owner))
            {
                _lastHitTime = Time.time;
                if (manaGainOnHit > 0)
                {
                    owner.currentMana = Mathf.Min(owner.maxMana, owner.currentMana + manaGainOnHit);
                }
                if (!isPiercing)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            // Check collision with other fighters
            if (Time.time - _lastHitTime >= 0.35f)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
                for (int i = 0; i < hits.Length; i++)
                {
                    FighterController fighter = hits[i].GetComponent<FighterController>();
                    if (fighter != null && fighter != owner && !fighter.IsDead && !fighter.isDowned && (owner == null || owner.IsHostileTo(fighter)))
                    {
                        _lastHitTime = Time.time;
                        Vector2 finalKnock = new Vector2(Mathf.Sign(velocity.x) * Mathf.Abs(knockback.x), knockback.y);
                        fighter.TakeDamage(damage, finalKnock, owner, canBeParried);
                        if (owner != null && manaGainOnHit > 0)
                        {
                            owner.currentMana = Mathf.Min(owner.maxMana, owner.currentMana + manaGainOnHit);
                        }

                        if (ShadowVFXManager.Instance != null)
                        {
                            ShadowVFXManager.Instance.SpawnHitSparks(transform.position, trailColor, isPiercing ? 12 : 7);
                            if (isPiercing)
                            {
                                ShadowVFXManager.Instance.SpawnShockwave(transform.position, trailColor, 1.35f, 0.16f);
                            }
                        }
                        ProceduralAudio.Play(SoundType.HitSlash, 0.85f);

                        if (!isPiercing)
                        {
                            Destroy(gameObject);
                            return;
                        }
                    }
                }
            }

            if (Time.time - _spawnTime > lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
