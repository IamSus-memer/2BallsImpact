using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;

namespace ShadowFight2D.Story
{
    /// <summary>
    /// Active-healing pickup ("Ngọc Sinh Khí") spawned near an Elite or Final Boss
    /// after every 450 cumulative damage dealt by the player.
    /// Lasts 5.0s and restores +75 HP when collected, rewarding aggressive positioning.
    /// </summary>
    public class StoryHealOrb : MonoBehaviour
    {
        private static readonly List<StoryHealOrb> _activeOrbs = new List<StoryHealOrb>();

        public FighterController targetPlayer;
        public int healAmount = 75;
        public float lifetime = 5.0f;
        public float pickupRadius = 1.45f;

        private float _elapsed = 0f;
        private Vector3 _basePosition;
        private SpriteRenderer _coreRenderer;
        private SpriteRenderer _ringRenderer;
        private SpriteRenderer _haloRenderer;
        private Transform _orbitTransform;

        public static int ActiveCount
        {
            get
            {
                _activeOrbs.RemoveAll(o => o == null);
                return _activeOrbs.Count;
            }
        }

        public static void ClearAllOrbs()
        {
            for (int i = _activeOrbs.Count - 1; i >= 0; i--)
            {
                if (_activeOrbs[i] != null && _activeOrbs[i].gameObject != null)
                {
                    if (Application.isPlaying) Destroy(_activeOrbs[i].gameObject);
                    else DestroyImmediate(_activeOrbs[i].gameObject);
                }
            }
            _activeOrbs.Clear();
        }

        public static void AppendRaidEntitySnapshots(List<Network.RaidWorldEntityNet> list)
        {
            if (list == null) return;
            for (int i = _activeOrbs.Count - 1; i >= 0; i--)
            {
                StoryHealOrb orb = _activeOrbs[i];
                if (orb == null) { _activeOrbs.RemoveAt(i); continue; }
                list.Add(new Network.RaidWorldEntityNet
                {
                    entityId = orb.GetEntityId().GetHashCode(),
                    kind = Network.RaidWorldEntityKind.HealOrb,
                    position = orb.transform.position,
                    rotZ = 0f,
                    radius = orb.pickupRadius,
                    hp = orb.healAmount,
                    maxHp = orb.healAmount,
                    flags = 0
                });
            }
        }

        public static StoryHealOrb SpawnNearBoss(Vector3 bossPosition, FighterController player, int healHp = 75, float duration = 5.0f)
        {
            if (player == null) return null;

            // Keep at most 2 orbs on the field at once to avoid screen clutter
            _activeOrbs.RemoveAll(o => o == null);
            if (_activeOrbs.Count >= 2 && _activeOrbs[0] != null)
            {
                if (Application.isPlaying) Destroy(_activeOrbs[0].gameObject);
                else DestroyImmediate(_activeOrbs[0].gameObject);
                _activeOrbs.RemoveAt(0);
            }

            // Pick a risky position near the Boss (between 1.8m and 3.4m horizontally from Boss)
            float side = (player.transform.position.x >= bossPosition.x) ? 1f : -1f;
            if (Random.value < 0.35f) side = -side;
            float offsetX = side * Random.Range(1.8f, 3.4f);

            float halfW = Arena.ArenaBuilder.Instance != null ? (Arena.ArenaBuilder.Instance.arenaWidth * 0.5f - 2.0f) : 14.5f;
            float groundY = Arena.ArenaBuilder.Instance != null ? Arena.ArenaBuilder.Instance.groundY : -4.5f;

            float spawnX = Mathf.Clamp(bossPosition.x + offsetX, -halfW, halfW);
            float spawnY = Mathf.Clamp(groundY + Random.Range(1.15f, 2.25f), groundY + 1.0f, groundY + 2.6f);

            GameObject go = new GameObject("StoryHealOrb");
            go.transform.position = new Vector3(spawnX, spawnY, 0f);

            StoryHealOrb orb = go.AddComponent<StoryHealOrb>();
            orb.targetPlayer = player;
            orb.healAmount = healHp;
            orb.lifetime = duration;
            orb._basePosition = go.transform.position;
            orb.BuildVisuals();

            _activeOrbs.Add(orb);

            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnShockwave(go.transform.position, new Color(0.28f, 1f, 0.58f), 2.1f, 0.25f);
                ShadowVFXManager.Instance.SpawnStatusText(go.transform.position + Vector3.up * 0.5f, "NGỌC SINH KHÍ!", new Color(0.35f, 1f, 0.62f));
            }
            ProceduralAudio.Play(SoundType.MenuClick, 0.55f, 1.45f);

            return orb;
        }

        private void BuildVisuals()
        {
            Color emerald = new Color(0.22f, 0.96f, 0.54f, 1f);
            Color goldCore = new Color(0.95f, 1f, 0.72f, 1f);

            // Outer soft glow halo
            GameObject halo = new GameObject("HealHalo");
            halo.transform.SetParent(transform, false);
            halo.transform.localScale = Vector3.one * 1.9f;
            _haloRenderer = halo.AddComponent<SpriteRenderer>();
            _haloRenderer.sprite = ProceduralSprites.GetGlowHalo(128);
            _haloRenderer.color = new Color(emerald.r, emerald.g, emerald.b, 0.48f);
            _haloRenderer.sortingOrder = 14;

            // Spinning emerald ring
            GameObject ring = new GameObject("HealRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = Vector3.one * 0.92f;
            _ringRenderer = ring.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = ProceduralSprites.GetRing(128, 0.16f);
            _ringRenderer.color = emerald;
            _ringRenderer.sortingOrder = 15;
            _orbitTransform = ring.transform;

            // Bright jade core
            GameObject core = new GameObject("HealCore");
            core.transform.SetParent(transform, false);
            core.transform.localScale = Vector3.one * 0.52f;
            _coreRenderer = core.AddComponent<SpriteRenderer>();
            _coreRenderer.sprite = ProceduralSprites.GetCircle(64);
            _coreRenderer.color = goldCore;
            _coreRenderer.sortingOrder = 16;

            // Plus / star cross inside core
            GameObject star = new GameObject("HealStar");
            star.transform.SetParent(core.transform, false);
            star.transform.localScale = Vector3.one * 0.85f;
            var ssr = star.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetDiamondStar(64);
            ssr.color = Color.white;
            ssr.sortingOrder = 17;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != MatchState.Fighting)
                return;

            _elapsed += Time.deltaTime;
            if (_elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            // Gentle float & spin
            float bob = Mathf.Sin(_elapsed * 4.5f) * 0.18f;
            transform.position = _basePosition + new Vector3(0f, bob, 0f);
            if (_orbitTransform != null)
            {
                _orbitTransform.Rotate(0f, 0f, 150f * Time.deltaTime);
            }

            // Flicker warning during last 1.3s
            float timeLeft = lifetime - _elapsed;
            float alpha = 1f;
            if (timeLeft < 1.3f)
            {
                alpha = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(_elapsed * 18f));
            }
            if (_coreRenderer != null)
            {
                Color c = _coreRenderer.color;
                c.a = alpha;
                _coreRenderer.color = c;
            }
            if (_ringRenderer != null)
            {
                Color c = _ringRenderer.color;
                c.a = alpha;
                _ringRenderer.color = c;
            }
            if (_haloRenderer != null)
            {
                Color c = _haloRenderer.color;
                c.a = 0.48f * alpha;
                _haloRenderer.color = c;
            }

            // Check collection by player (supports 1..3 alive human players in Co-op Boss Raid)
            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var raidPlayers = Raid.BossRaidManager.Instance.RaidPlayers;
                for (int i = 0; i < raidPlayers.Count; i++)
                {
                    FighterController rp = raidPlayers[i];
                    if (rp == null || rp.IsDead || rp.isDowned) continue;
                    if (Vector2.Distance(transform.position, rp.transform.position) <= pickupRadius)
                    {
                        Collect(rp);
                        return;
                    }
                }
            }
            else if (targetPlayer != null && !targetPlayer.IsDead)
            {
                float dist = Vector2.Distance(transform.position, targetPlayer.transform.position);
                if (dist <= pickupRadius)
                {
                    Collect(targetPlayer);
                }
            }
        }

        private void Collect(FighterController collector)
        {
            if (collector != null && !collector.IsDead && !collector.isDowned)
            {
                collector.HealHealth(healAmount, true, $"+{healAmount} HP");
            }
            if (ShadowVFXManager.Instance != null)
            {
                ShadowVFXManager.Instance.SpawnHealBurst(transform.position, new Color(0.24f, 1f, 0.56f), 1.9f);
            }
            ProceduralAudio.Play(SoundType.HealChime, 0.78f, 1.15f);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            _activeOrbs.Remove(this);
        }
    }
}
