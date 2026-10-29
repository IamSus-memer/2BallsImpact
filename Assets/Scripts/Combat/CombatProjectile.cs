using System;
using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;

namespace ShadowFight2D.Combat
{
    public class CombatProjectile : MonoBehaviour
    {
        public FighterController owner;
        public Vector2 velocity;
        public int damage = 40;
        public Vector2 knockback = new Vector2(5f, 2f);
        public float lifetime = 3f;
        public bool isPiercing = false;
        public Color trailColor = Color.cyan;
        public float hitRadius = 0.4f;

        private float _spawnTime;

        private void Start()
        {
            _spawnTime = Time.time;
        }

        private void Update()
        {
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == Core.MatchState.Paused))
                return;

            transform.position += (Vector3)(velocity * Time.deltaTime);

            // Rotate along velocity
            if (velocity.sqrMagnitude > 0.01f)
            {
                float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0, 0, angle);
            }

            // Check collision with other fighters
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                FighterController fighter = hits[i].GetComponent<FighterController>();
                if (fighter != null && fighter != owner && !fighter.IsDead)
                {
                    Vector2 finalKnock = new Vector2(Mathf.Sign(velocity.x) * Mathf.Abs(knockback.x), knockback.y);
                    fighter.TakeDamage(damage, finalKnock, owner, false);

                    ShadowVFXManager.Instance.SpawnHitSparks(transform.position, trailColor, 10);
                    ProceduralAudio.Play(SoundType.HitSlash, 0.8f);

                    if (!isPiercing)
                    {
                        Destroy(gameObject);
                        return;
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
