using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;
using ShadowFight2D.Audio;

namespace ShadowFight2D.Arena
{
    public class CameraFollow2D : MonoBehaviour
    {
        public FighterController p1;
        public FighterController p2;

        public float minZoom = 5.0f;
        public float maxZoom = 11.2f;
        public float zoomLimiter = 20f;
        public float smoothSpeed = 8f;

        /// <summary>
        /// Boss Raid Spectator / Downed camera focus mode:
        /// -1 = Auto (Alive Party Centroid + Boss), 0..2 = Specific Raid Player + Boss, 3 = Boss Close-up.
        /// </summary>
        public int raidSpectatorFocusMode = -1;

        private Camera _cam;
        private Vector3 _shakeOffset = Vector3.zero;
        private float _shakeIntensity = 0f;
        private float _shakeDuration = 0f;
        private float _zoomPunch = 0f;

        // Cinematic focus lock (used during Final Boss 2.8s Phase 1 -> Phase 2 transformation)
        private Transform _cinematicTarget = null;
        private float _cinematicZoom = 5.0f;
        private bool _cinematicFocusActive = false;

        public bool IsCinematicFocusActive => _cinematicFocusActive && _cinematicTarget != null;

        public void SetCinematicFocus(Transform target, float zoom = 5.0f)
        {
            _cinematicTarget = target;
            _cinematicZoom = Mathf.Clamp(zoom, 3.8f, 12.0f);
            _cinematicFocusActive = target != null;
        }

        public void ClearCinematicFocus()
        {
            _cinematicFocusActive = false;
            _cinematicTarget = null;
        }

        public void CycleRaidSpectatorCamera()
        {
            if (!Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                raidSpectatorFocusMode = -1;
                return;
            }
            int pCount = Raid.BossRaidManager.Instance.RaidPlayers.Count;
            if (raidSpectatorFocusMode < 0)
            {
                raidSpectatorFocusMode = pCount > 0 ? 0 : 3;
            }
            else if (raidSpectatorFocusMode < pCount - 1)
            {
                raidSpectatorFocusMode++;
            }
            else if (raidSpectatorFocusMode < 3)
            {
                raidSpectatorFocusMode = 3;
            }
            else
            {
                raidSpectatorFocusMode = -1;
            }
        }

        public void SetRaidSpectatorCameraMode(int mode)
        {
            if (!Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                raidSpectatorFocusMode = -1;
                return;
            }
            int pCount = Raid.BossRaidManager.Instance.RaidPlayers.Count;
            if (mode >= 0 && mode <= 2 && mode >= pCount)
            {
                raidSpectatorFocusMode = -1;
                return;
            }
            raidSpectatorFocusMode = Mathf.Clamp(mode, -1, 3);
        }

        public string GetRaidSpectatorCameraLabel()
        {
            if (!Raid.BossRaidManager.IsRaidActiveGlobal) return "TOÀN CẢNH";
            var players = Raid.BossRaidManager.Instance.RaidPlayers;
            if (raidSpectatorFocusMode >= 0 && raidSpectatorFocusMode < players.Count && players[raidSpectatorFocusMode] != null)
            {
                FighterController target = players[raidSpectatorFocusMode];
                return $"THEO DÕI: {target.fighterName} (SLOT {target.raidSlotIndex + 1})";
            }
            if (raidSpectatorFocusMode == 3)
            {
                FighterController boss = Raid.BossRaidManager.Instance.RaidBoss;
                string bName = boss != null && !string.IsNullOrEmpty(boss.fighterName) ? boss.fighterName : "BOSS";
                return $"CẬN CẢNH BOSS: {bName}";
            }
            return "TOÀN CẢNH ĐỘI & BOSS";
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        private void LateUpdate()
        {
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == Core.MatchState.Paused)) return;

            if (_cinematicFocusActive && _cinematicTarget != null)
            {
                Vector3 focusCenter = _cinematicTarget.position + new Vector3(0f, 0.95f, 0f);
                focusCenter.z = -10f;
                if (_cam != null && _cam.orthographic)
                {
                    float targetSize = Mathf.Max(3.6f, _cinematicZoom - _zoomPunch * 0.5f);
                    _zoomPunch = Mathf.MoveTowards(_zoomPunch, 0f, Time.unscaledDeltaTime * 5.5f);
                    _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetSize, Time.unscaledDeltaTime * 5.5f);
                    float halfWidth = _cam.orthographicSize * _cam.aspect;
                    float arenaHalf = ArenaBuilder.Instance != null ? ArenaBuilder.Instance.arenaWidth * 0.5f : 17f;
                    float maxCamX = Mathf.Max(0f, arenaHalf - halfWidth * 0.82f);
                    focusCenter.x = Mathf.Clamp(focusCenter.x, -maxCamX, maxCamX);
                }
                transform.position = Vector3.Lerp(transform.position, focusCenter + _shakeOffset, Time.unscaledDeltaTime * 6.5f);
                if (_shakeDuration > 0f)
                {
                    _shakeDuration -= Time.unscaledDeltaTime;
                    _shakeOffset = (Vector3)Random.insideUnitCircle * _shakeIntensity;
                }
                else
                {
                    _shakeOffset = Vector3.zero;
                }
                return;
            }

            Vector3 anchorA;
            Vector3 anchorB;
            if (Raid.BossRaidManager.IsRaidActiveGlobal && Raid.BossRaidManager.Instance.RaidBoss != null)
            {
                FighterController localPlayer = Raid.BossRaidManager.Instance.GetLocalControlledPlayer();
                anchorB = Raid.BossRaidManager.Instance.RaidBoss.transform.position;
                if (localPlayer != null && !localPlayer.IsDead && !localPlayer.isDowned)
                {
                    // Local-focused Boss Raid framing: Local Alive Player + Boss
                    anchorA = localPlayer.transform.position;
                }
                else
                {
                    // Spectator or Downed/Dead player: respect chosen spectator camera focus mode
                    var rPlayers = Raid.BossRaidManager.Instance.RaidPlayers;
                    if (raidSpectatorFocusMode == 3)
                    {
                        anchorA = anchorB;
                    }
                    else if (raidSpectatorFocusMode >= 0 && raidSpectatorFocusMode < rPlayers.Count && rPlayers[raidSpectatorFocusMode] != null)
                    {
                        anchorA = rPlayers[raidSpectatorFocusMode].transform.position;
                    }
                    else
                    {
                        anchorA = Raid.BossRaidManager.Instance.GetAlivePartyCentroid();
                    }
                }
            }
            else
            {
                raidSpectatorFocusMode = -1;
                if (p1 == null || p2 == null) return;
                anchorA = p1.transform.position;
                anchorB = p2.transform.position;
            }

            Vector3 center = (anchorA + anchorB) * 0.5f;
            center.y = Mathf.Max(center.y + 1.25f, 0.2f);
            center.z = -10f;

            bool isWideBossArena = ArenaBuilder.Instance != null
                && (ArenaBuilder.Instance.currentArenaType == Core.ArenaType.ChaosThrone
                    || ArenaBuilder.Instance.currentArenaType == Core.ArenaType.RaidArena);
            float effectiveMinZoom = isWideBossArena ? Mathf.Max(minZoom, 6.2f) : minZoom;
            float effectiveMaxZoom = isWideBossArena ? Mathf.Max(maxZoom, 13.5f) : maxZoom;
            float effectiveZoomLimiter = isWideBossArena ? Mathf.Max(zoomLimiter, 28f) : zoomLimiter;

            float distance = Vector2.Distance(anchorA, anchorB);
            float targetZoom = Mathf.Lerp(effectiveMinZoom, effectiveMaxZoom, distance / effectiveZoomLimiter);
            float punchedZoom = Mathf.Max(effectiveMinZoom * 0.82f, targetZoom - _zoomPunch);
            _zoomPunch = Mathf.MoveTowards(_zoomPunch, 0f, Time.unscaledDeltaTime * 6.5f);

            if (_cam != null && _cam.orthographic)
            {
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, punchedZoom, Time.unscaledDeltaTime * smoothSpeed);
                float halfWidth = _cam.orthographicSize * _cam.aspect;
                float arenaHalf = ArenaBuilder.Instance != null ? ArenaBuilder.Instance.arenaWidth * 0.5f : 17f;
                float maxCamX = Mathf.Max(0f, arenaHalf - halfWidth * 0.82f);
                center.x = Mathf.Clamp(center.x, -maxCamX, maxCamX);
            }

            transform.position = Vector3.Lerp(transform.position, center + _shakeOffset, Time.unscaledDeltaTime * smoothSpeed);

            if (_shakeDuration > 0)
            {
                _shakeDuration -= Time.unscaledDeltaTime;
                _shakeOffset = (Vector3)Random.insideUnitCircle * _shakeIntensity;
            }
            else
            {
                _shakeOffset = Vector3.zero;
            }
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
        }

        public void PunchZoom(float amount = 0.85f)
        {
            _zoomPunch = Mathf.Max(_zoomPunch, amount);
            if (_cam != null && _cam.orthographic)
            {
                // Instant snappy micro-zoom punch inward so the impact is felt on the exact hit frame
                _cam.orthographicSize = Mathf.Max(minZoom * 0.76f, _cam.orthographicSize - amount * 0.65f);
            }
        }

        public void ResetCamera()
        {
            _shakeIntensity = 0f;
            _shakeDuration = 0f;
            _zoomPunch = 0f;
            _shakeOffset = Vector3.zero;
            ClearCinematicFocus();
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && _cam.orthographic)
            {
                _cam.orthographicSize = 8.5f;
            }
            transform.position = new Vector3(0f, 0.2f, -10f);
        }
    }

    public class BoundaryShieldGlow : MonoBehaviour
    {
        public SpriteRenderer barrierRenderer;
        public Color baseColor = new Color(0.1f, 0.35f, 0.8f, 0.15f);
        public Color hitColor = new Color(0.2f, 0.9f, 1f, 0.75f);
        private float _glowTimer = 0f;

        private void Update()
        {
            if (_glowTimer > 0f)
            {
                _glowTimer -= Time.deltaTime * 3.5f;
                if (barrierRenderer != null)
                {
                    barrierRenderer.color = Color.Lerp(baseColor, hitColor, Mathf.Clamp01(_glowTimer));
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            _glowTimer = 1f;
        }
    }

    public class NeonPlatformGlow : MonoBehaviour
    {
        public SpriteRenderer edgeRenderer;
        public SpriteRenderer auraRenderer;
        public Color baseColor = Color.cyan;
        public float pulseSpeed = 2.8f;
        public float phaseOffset = 0f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float pulse = 0.82f + Mathf.Sin(Time.time * pulseSpeed + phaseOffset) * 0.18f;
            if (edgeRenderer != null)
            {
                Color c = Color.Lerp(baseColor, Color.white, 0.55f);
                c.a = Mathf.Clamp01(0.92f * pulse);
                edgeRenderer.color = c;
            }
            if (auraRenderer != null)
            {
                Color ac = baseColor;
                ac.a = Mathf.Clamp01(0.32f + 0.16f * pulse);
                auraRenderer.color = ac;
            }
        }
    }

    public class SkySearchlight : MonoBehaviour
    {
        public float sweepSpeed = 0.42f;
        public float sweepAngle = 24f;
        public float baseAngle = 14f;
        public float phase = 0f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float angle = baseAngle + Mathf.Sin(Time.time * sweepSpeed + phase) * sweepAngle;
            transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }

    public class CyberDataDrift : MonoBehaviour
    {
        private struct DataBit
        {
            public Transform transform;
            public Vector2 velocity;
            public float rotSpeed;
            public float waveFreq;
            public float waveAmp;
            public float seed;
        }

        private DataBit[] _bits;
        public int bitCount = 48;
        public float minX = -18f;
        public float maxX = 18f;
        public float minY = -3.55f;
        public float maxY = 10.5f;
        public int themeMode = 0;

        private void Start()
        {
            _bits = new DataBit[bitCount];
            Sprite squareSprite = ProceduralSprites.GetSolidSquare(32);
            Sprite starSprite = ProceduralSprites.GetDiamondStar(64);
            Sprite circleSprite = ProceduralSprites.GetCircle(32);

            Color[] colors;
            if (themeMode == 1)
            {
                colors = new Color[]
                {
                    new Color(1f, 0.25f, 0.35f, 0.85f),
                    new Color(1f, 0.55f, 0.65f, 0.8f),
                    new Color(1f, 0.82f, 0.28f, 0.75f),
                    new Color(0.95f, 0.15f, 0.25f, 0.8f)
                };
            }
            else if (themeMode == 2)
            {
                colors = new Color[]
                {
                    new Color(0.2f, 1f, 0.75f, 0.8f),
                    new Color(0.15f, 0.9f, 1f, 0.75f),
                    new Color(0.65f, 1f, 0.95f, 0.85f),
                    new Color(0.3f, 0.95f, 0.55f, 0.75f)
                };
            }
            else if (themeMode == 3)
            {
                colors = new Color[]
                {
                    new Color(1f, 0.35f, 0.08f, 0.9f),
                    new Color(1f, 0.65f, 0.12f, 0.85f),
                    new Color(1f, 0.9f, 0.25f, 0.85f),
                    new Color(0.95f, 0.18f, 0.08f, 0.8f)
                };
            }
            else if (themeMode == 4)
            {
                colors = new Color[]
                {
                    new Color(0.75f, 0.35f, 1f, 0.88f),
                    new Color(0.2f, 0.95f, 1f, 0.88f),
                    new Color(1f, 0.45f, 0.85f, 0.85f),
                    new Color(1f, 0.95f, 0.55f, 0.9f)
                };
            }
            else
            {
                colors = new Color[]
                {
                    new Color(0f, 0.95f, 1f, 0.75f),
                    new Color(1f, 0.15f, 0.65f, 0.7f),
                    new Color(0.15f, 1f, 0.75f, 0.65f),
                    new Color(1f, 0.88f, 0.25f, 0.7f),
                    new Color(0.75f, 0.25f, 1f, 0.7f)
                };
            }

            for (int i = 0; i < bitCount; i++)
            {
                GameObject obj = new GameObject($"DataBit_{i}");
                obj.transform.SetParent(transform, false);
                float rx = Random.Range(minX, maxX);
                float ry = Random.Range(minY, maxY);
                obj.transform.position = new Vector3(rx, ry, Random.Range(-1f, 1f));

                float scale = Random.Range(0.09f, 0.24f);
                if (themeMode == 1)
                {
                    obj.transform.localScale = new Vector3(scale * 1.35f, scale * 0.75f, 1f);
                }
                else
                {
                    obj.transform.localScale = Vector3.one * scale;
                }

                var sr = obj.AddComponent<SpriteRenderer>();
                if (themeMode == 1)
                    sr.sprite = (i % 3 == 0) ? starSprite : circleSprite;
                else if (themeMode == 2)
                    sr.sprite = (i % 2 == 0) ? circleSprite : starSprite;
                else
                    sr.sprite = (i % 2 == 0) ? starSprite : squareSprite;

                sr.color = colors[i % colors.Length];
                sr.sortingOrder = (i % 3 == 0) ? 14 : -3;

                Vector2 vel = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(0.75f, 2.1f));
                if (themeMode == 1)
                {
                    vel = new Vector2(Random.Range(-1.35f, -0.35f), Random.Range(-1.25f, -0.45f));
                }
                else if (themeMode == 2)
                {
                    vel = new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.35f, 1.15f));
                }
                else if (themeMode == 3)
                {
                    vel = new Vector2(Random.Range(-0.65f, 0.65f), Random.Range(1.45f, 3.2f));
                }
                else if (themeMode == 4)
                {
                    vel = new Vector2(Random.Range(-0.85f, 0.85f), Random.Range(-0.35f, 0.65f));
                }

                _bits[i] = new DataBit
                {
                    transform = obj.transform,
                    velocity = vel,
                    rotSpeed = Random.Range(-110f, 110f),
                    waveFreq = Random.Range(1.4f, 3.2f),
                    waveAmp = Random.Range(0.3f, 0.8f),
                    seed = Random.Range(0f, 100f)
                };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _bits.Length; i++)
            {
                Vector3 p = _bits[i].transform.position;
                float wave = Mathf.Sin(Time.time * _bits[i].waveFreq + _bits[i].seed) * _bits[i].waveAmp;
                p.x += (_bits[i].velocity.x + wave * 0.45f) * dt;
                p.y += _bits[i].velocity.y * dt;

                if (p.x > maxX) p.x = minX;
                if (p.x < minX) p.x = maxX;
                if (p.y > maxY) p.y = minY;
                if (p.y < minY) p.y = maxY;

                _bits[i].transform.position = p;
                _bits[i].transform.Rotate(0, 0, _bits[i].rotSpeed * dt);
            }
        }
    }

    public class TempleLanternSway : MonoBehaviour
    {
        public float swaySpeed = 2.2f;
        public float swayAngle = 8.5f;
        public float phase = 0f;
        public SpriteRenderer candleHalo;
        public float baseAlpha = 0.42f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float zAngle = Mathf.Sin(Time.time * swaySpeed + phase) * swayAngle;
            transform.localRotation = Quaternion.Euler(0, 0, zAngle);

            if (candleHalo != null)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 3.8f + phase, phase * 1.7f);
                Color c = candleHalo.color;
                c.a = baseAlpha * (0.72f + 0.55f * flicker);
                candleHalo.color = c;
            }
        }
    }

    public class WaterfallStreamRoller : MonoBehaviour
    {
        public Transform[] fallingStrips;
        public float[] baseStripX;
        public SpriteRenderer[] mistRenderers;
        public Transform[] mistTransforms;
        public float topY = 10.6f;
        public float bottomY = -4.2f;
        public float fallSpeed = 6.2f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            if (fallingStrips != null)
            {
                for (int i = 0; i < fallingStrips.Length; i++)
                {
                    if (fallingStrips[i] == null) continue;
                    Vector3 pos = fallingStrips[i].localPosition;
                    pos.y -= (fallSpeed + (i % 3) * 0.85f) * dt;
                    if (pos.y < bottomY)
                    {
                        pos.y = topY;
                    }
                    if (baseStripX != null && i < baseStripX.Length)
                    {
                        float normalizedFall = Mathf.InverseLerp(topY, bottomY, pos.y);
                        float fanOut = 1f + normalizedFall * 0.10f;
                        float waveX = Mathf.Sin(Time.time * 2.2f + pos.y * 0.42f + i * 1.3f) * 0.16f;
                        pos.x = baseStripX[i] * fanOut + waveX;
                    }
                    fallingStrips[i].localPosition = pos;
                }
            }
            if (mistRenderers != null)
            {
                for (int i = 0; i < mistRenderers.Length; i++)
                {
                    if (mistRenderers[i] == null) continue;
                    float pulse = 0.42f + Mathf.Sin(Time.time * 3.0f + i * 1.1f) * 0.15f;
                    Color c = mistRenderers[i].color;
                    c.a = pulse;
                    mistRenderers[i].color = c;

                    if (mistTransforms != null && i < mistTransforms.Length && mistTransforms[i] != null)
                    {
                        float s = 1f + Mathf.Sin(Time.time * 2.2f + i * 0.8f) * 0.14f;
                        mistTransforms[i].localScale = new Vector3(5.4f * s, 2.7f * s, 1f);
                    }
                }
            }
        }
    }

    public class WaterfallPrismAnimator : MonoBehaviour
    {
        public SpriteRenderer[] prismRenderers;
        public float[] baseAlphas;

        private void Update()
        {
            if (Time.timeScale == 0f || prismRenderers == null) return;
            float t = Time.time;
            for (int i = 0; i < prismRenderers.Length; i++)
            {
                if (prismRenderers[i] == null) continue;
                Color c = prismRenderers[i].color;
                float wave = 0.72f + 0.28f * Mathf.Sin(t * 1.35f + i * 0.85f);
                c.a = baseAlphas[i] * wave;
                prismRenderers[i].color = c;
            }
        }
    }

    public class VolcanoEruptionAnimator : MonoBehaviour
    {
        public Transform[] smokeClouds;
        public SpriteRenderer[] smokeRenderers;
        public float[] smokeBaseX;
        public float[] smokePhase;
        public Transform[] rockDebris;
        public float[] debrisBaseX;
        public float[] debrisSpeed;
        public float[] debrisRotSpeed;
        public Transform[] lavaFountains;
        public SpriteRenderer[] fountainRenderers;
        public float[] fountainBaseX;
        public float[] fountainPhase;
        public SpriteRenderer craterGlowRenderer;
        public SpriteRenderer horizonGlowRenderer;
        public float craterY = 5.2f;
        public float topY = 12.5f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float t = Time.time;

            if (craterGlowRenderer != null)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(t * 4.2f) * Mathf.Cos(t * 2.7f);
                craterGlowRenderer.color = new Color(1f, 0.48f + 0.15f * pulse, 0.10f, 0.65f + 0.25f * pulse);
            }

            if (horizonGlowRenderer != null)
            {
                float hPulse = 0.5f + 0.5f * Mathf.Sin(t * 2.1f) * Mathf.Sin(t * 5.3f + 0.8f);
                horizonGlowRenderer.color = new Color(1f, 0.28f + 0.10f * hPulse, 0.05f, 0.38f + 0.18f * hPulse);
            }

            if (lavaFountains != null)
            {
                for (int i = 0; i < lavaFountains.Length; i++)
                {
                    if (lavaFountains[i] == null) continue;
                    float wave = Mathf.Max(0f, Mathf.Sin(t * (3.2f + (i % 3) * 0.65f) + fountainPhase[i]));
                    float burst = Mathf.Pow(wave, 1.4f);
                    float hScale = 0.28f + burst * 1.15f;
                    float wScale = 0.22f + burst * 0.18f;
                    lavaFountains[i].localPosition = new Vector3(fountainBaseX[i], craterY + hScale * 0.45f, 0f);
                    lavaFountains[i].localScale = new Vector3(wScale, hScale, 1f);

                    if (fountainRenderers != null && i < fountainRenderers.Length && fountainRenderers[i] != null)
                    {
                        fountainRenderers[i].color = Color.Lerp(
                            new Color(1f, 0.36f, 0.06f, 0.25f),
                            new Color(1f, 0.90f, 0.34f, 0.85f),
                            burst);
                    }
                }
            }

            if (smokeClouds != null)
            {
                float span = topY - craterY;
                for (int i = 0; i < smokeClouds.Length; i++)
                {
                    if (smokeClouds[i] == null) continue;
                    float cycle = ((t * (0.42f + (i % 3) * 0.10f) + smokePhase[i]) % 1f);
                    float y = craterY + cycle * span;
                    float spread = (i % 2 == 0 ? 1f : -1f) * cycle * (1.8f + (i % 4) * 0.75f);
                    float sway = Mathf.Sin(t * 1.4f + i * 1.3f) * (0.35f + cycle * 0.95f);
                    smokeClouds[i].localPosition = new Vector3(smokeBaseX[i] + spread + sway, y, 0f);

                    float scale = Mathf.Lerp(2.8f, 7.6f, cycle);
                    smokeClouds[i].localScale = new Vector3(scale * 1.25f, scale * 0.95f, 1f);
                    smokeClouds[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.7f + i) * 18f);

                    if (smokeRenderers != null && i < smokeRenderers.Length && smokeRenderers[i] != null)
                    {
                        Color fireCol = new Color(1f, 0.42f, 0.10f, 0.62f);
                        Color ashCol = new Color(0.14f, 0.09f, 0.09f, 0.54f);
                        Color c = (cycle < 0.32f)
                            ? Color.Lerp(fireCol, ashCol, cycle / 0.32f)
                            : ashCol;
                        float fade = (cycle < 0.14f) ? (cycle / 0.14f) : Mathf.Clamp01((1f - cycle) / 0.45f);
                        c.a *= fade;
                        smokeRenderers[i].color = c;
                    }
                }
            }

            if (rockDebris != null)
            {
                for (int i = 0; i < rockDebris.Length; i++)
                {
                    if (rockDebris[i] == null) continue;
                    Vector3 p = rockDebris[i].localPosition;
                    p.y += debrisSpeed[i] * Time.deltaTime;
                    p.x = debrisBaseX[i] + Mathf.Sin(t * 2.1f + i * 1.7f) * 0.55f;
                    if (p.y > topY)
                    {
                        p.y = -3.35f;
                    }
                    rockDebris[i].localPosition = p;
                    rockDebris[i].Rotate(0, 0, debrisRotSpeed[i] * Time.deltaTime);
                }
            }
        }
    }

    public class CosmicStarfieldTwinkler : MonoBehaviour
    {
        public Transform[] stars;
        public SpriteRenderer[] starRenderers;
        public Color[] baseColors;
        public float[] baseScales;
        public float[] speeds;
        public float[] phases;

        private void Update()
        {
            if (Time.timeScale == 0f || stars == null) return;
            float t = Time.time;
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null || starRenderers[i] == null) continue;
                float wave = 0.5f + 0.5f * Mathf.Sin(t * speeds[i] + phases[i]);
                float sparkle = Mathf.Pow(wave, 1.8f);
                float sc = baseScales[i] * Mathf.Lerp(0.55f, 1.38f, sparkle);
                stars[i].localScale = new Vector3(sc, sc, 1f);

                Color c = baseColors[i];
                c.a = Mathf.Lerp(0.18f, c.a, sparkle);
                starRenderers[i].color = c;
            }
        }
    }

    public class CosmicPlatformFloat : MonoBehaviour
    {
        public float baseY;
        public float floatAmplitude = 0.14f;
        public float floatSpeed = 1.8f;
        public float phase = 0f;
        public Transform[] orbitingShards;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float t = Time.time;
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Sin(t * floatSpeed + phase) * floatAmplitude;
            transform.position = p;

            if (orbitingShards != null)
            {
                for (int i = 0; i < orbitingShards.Length; i++)
                {
                    if (orbitingShards[i] != null)
                    {
                        float sway = Mathf.Sin(t * 2.4f + phase + i * 1.5f) * 0.05f;
                        Vector3 lp = orbitingShards[i].localPosition;
                        lp.y = -0.34f + sway;
                        orbitingShards[i].localPosition = lp;
                    }
                }
            }
        }
    }

    public class CosmicNebulaSpinner : MonoBehaviour
    {
        public float rotSpeed = 4f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            transform.Rotate(0, 0, rotSpeed * Time.deltaTime);
        }
    }

    public class CyberHoverTrafficAnimator : MonoBehaviour
    {
        public Transform[] vehicles;
        public float[] speeds;
        public float[] laneY;
        public float wrapHalfWidth = 22f;

        private void Update()
        {
            if (Time.timeScale == 0f || vehicles == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] == null) continue;
                Vector3 p = vehicles[i].localPosition;
                p.x += speeds[i] * dt;
                if (speeds[i] > 0f && p.x > wrapHalfWidth) p.x = -wrapHalfWidth;
                else if (speeds[i] < 0f && p.x < -wrapHalfWidth) p.x = wrapHalfWidth;
                p.y = laneY[i] + Mathf.Sin(t * 2.2f + i * 1.3f) * 0.08f;
                vehicles[i].localPosition = p;
            }
        }
    }

    public class SkyLanternDrifter : MonoBehaviour
    {
        public Transform[] lanterns;
        public SpriteRenderer[] glowRenderers;
        public float[] baseX;
        public float[] riseSpeeds;
        public float[] phases;
        public float bottomY = -3.2f;
        public float topY = 9.8f;

        private void Update()
        {
            if (Time.timeScale == 0f || lanterns == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < lanterns.Length; i++)
            {
                if (lanterns[i] == null) continue;
                Vector3 p = lanterns[i].localPosition;
                p.y += riseSpeeds[i] * dt;
                if (p.y > topY) p.y = bottomY;

                float heightRatio = Mathf.Clamp01((p.y - bottomY) / (topY - bottomY));
                p.x = baseX[i] + Mathf.Sin(t * 1.15f + phases[i]) * (0.45f + heightRatio * 0.45f);
                lanterns[i].localPosition = p;
                lanterns[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.6f + phases[i]) * 5.5f);

                if (glowRenderers != null && i < glowRenderers.Length && glowRenderers[i] != null)
                {
                    float fadeEdge = Mathf.Sin(heightRatio * Mathf.PI);
                    float flicker = 0.78f + 0.22f * Mathf.Sin(t * 4.5f + phases[i] * 2f);
                    Color c = glowRenderers[i].color;
                    c.a = 0.42f * fadeEdge * flicker;
                    glowRenderers[i].color = c;
                }
            }
        }
    }

    public class CosmicShootingStarAnimator : MonoBehaviour
    {
        public Transform[] meteors;
        public SpriteRenderer[] tailRenderers;
        public SpriteRenderer[] headRenderers;
        public Vector2[] startPositions;
        public Vector2[] travelVectors;
        public float[] cycleDurations;
        public float[] phaseOffsets;

        private void Update()
        {
            if (Time.timeScale == 0f || meteors == null) return;
            float t = Time.time;
            for (int i = 0; i < meteors.Length; i++)
            {
                if (meteors[i] == null) continue;
                float cycle = ((t + phaseOffsets[i]) / cycleDurations[i]) % 1f;
                if (cycle < 0.22f)
                {
                    float prog = cycle / 0.22f;
                    Vector2 pos = startPositions[i] + travelVectors[i] * prog;
                    meteors[i].localPosition = new Vector3(pos.x, pos.y, 0f);
                    SetMeteorAlpha(i, Mathf.Sin(prog * Mathf.PI));
                }
                else
                {
                    SetMeteorAlpha(i, 0f);
                }
            }
        }

        private void SetMeteorAlpha(int idx, float alpha)
        {
            if (tailRenderers != null && idx < tailRenderers.Length && tailRenderers[idx] != null)
            {
                Color tc = tailRenderers[idx].color;
                tc.a = alpha * 0.72f;
                tailRenderers[idx].color = tc;
            }
            if (headRenderers != null && idx < headRenderers.Length && headRenderers[idx] != null)
            {
                Color hc = headRenderers[idx].color;
                hc.a = alpha * 0.95f;
                headRenderers[idx].color = hc;
            }
        }
    }

    public class GentleCloudDrifter : MonoBehaviour
    {
        public Transform[] items;
        public float[] baseX;
        public float[] baseY;
        public float[] driftSpeed;
        public float[] bobAmp;
        public float[] phases;
        public float wrapHalfWidth = 24f;

        private void Update()
        {
            if (Time.timeScale == 0f || items == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                Vector3 p = items[i].localPosition;
                if (driftSpeed != null && i < driftSpeed.Length && Mathf.Abs(driftSpeed[i]) > 0.0001f)
                {
                    p.x += driftSpeed[i] * dt;
                    if (driftSpeed[i] > 0f && p.x > wrapHalfWidth) p.x = -wrapHalfWidth;
                    else if (driftSpeed[i] < 0f && p.x < -wrapHalfWidth) p.x = wrapHalfWidth;
                }
                else if (baseX != null && i < baseX.Length)
                {
                    p.x = baseX[i] + Mathf.Sin(t * 0.45f + phases[i]) * 0.25f;
                }

                float by = (baseY != null && i < baseY.Length) ? baseY[i] : p.y;
                float amp = (bobAmp != null && i < bobAmp.Length) ? bobAmp[i] : 0.14f;
                p.y = by + Mathf.Sin(t * 0.95f + phases[i]) * amp;
                items[i].localPosition = p;
            }
        }
    }

    public class VolcanicSmokePlumeAnimator : MonoBehaviour
    {
        public Transform[] smokePuffs;
        public SpriteRenderer[] smokeRenderers;
        public float[] puffPhases;
        public float[] puffSpreadDir;
        public Transform[] emberSparks;
        public SpriteRenderer[] emberRenderers;
        public float[] emberPhases;
        public SpriteRenderer mouthHaloRenderer;
        public float riseHeight = 5.1f;
        public float cycleSpeed = 0.68f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float t = Time.time;

            if (mouthHaloRenderer != null)
            {
                Color mc = mouthHaloRenderer.color;
                mc.a = 0.14f + Mathf.Sin(t * 4.6f) * 0.05f;
                mouthHaloRenderer.color = mc;
            }

            if (smokePuffs != null)
            {
                for (int i = 0; i < smokePuffs.Length; i++)
                {
                    if (smokePuffs[i] == null) continue;
                    float prog = (t * cycleSpeed + puffPhases[i]) % 1f;
                    float scaleX = Mathf.Lerp(0.66f, 3.45f, Mathf.Pow(prog, 0.78f));
                    float scaleY = Mathf.Lerp(0.52f, 2.15f, Mathf.Pow(prog, 0.78f));
                    float halfH = scaleY * 0.45f;
                    float minY = Mathf.Max(0.24f, halfH + 0.05f);
                    float y = Mathf.Lerp(minY, riseHeight, prog);

                    float dir = (puffSpreadDir != null && i < puffSpreadDir.Length) ? puffSpreadDir[i] : 0f;
                    float funnelX = dir * Mathf.Pow(prog, 1.15f) * 1.25f;
                    float sway = Mathf.Sin(t * 2.1f + i * 1.45f) * (0.06f + prog * 0.34f);

                    smokePuffs[i].localPosition = new Vector3(funnelX + sway, y, 0f);
                    smokePuffs[i].localScale = new Vector3(scaleX, scaleY, 1f);
                    smokePuffs[i].localRotation = Quaternion.Euler(0f, 0f, prog * 52f * ((i % 2 == 0) ? 1f : -1f));

                    if (smokeRenderers != null && i < smokeRenderers.Length && smokeRenderers[i] != null)
                    {
                        bool isLightLayer = (i % 2 == 1);
                        Color baseTint = isLightLayer
                            ? new Color(0.86f, 0.70f, 0.56f, 1f)
                            : new Color(0.56f, 0.40f, 0.34f, 1f);
                        Color midSmoke = isLightLayer
                            ? new Color(0.82f, 0.78f, 0.76f, 1f)
                            : new Color(0.48f, 0.44f, 0.44f, 1f);
                        Color upperSmoke = isLightLayer
                            ? new Color(0.76f, 0.74f, 0.75f, 1f)
                            : new Color(0.38f, 0.35f, 0.37f, 1f);

                        Color col = (prog < 0.22f)
                            ? Color.Lerp(baseTint, midSmoke, prog / 0.22f)
                            : Color.Lerp(midSmoke, upperSmoke, (prog - 0.22f) / 0.78f);

                        float fadeIn = Mathf.Clamp01(prog * 6.5f);
                        float fadeOut = Mathf.Clamp01((1f - prog) * 2.4f);
                        float peakA = isLightLayer ? 0.74f : 0.88f;
                        col.a = Mathf.Clamp01(fadeIn * fadeOut * peakA);
                        smokeRenderers[i].color = col;
                    }
                }
            }

            if (emberSparks != null)
            {
                for (int e = 0; e < emberSparks.Length; e++)
                {
                    if (emberSparks[e] == null) continue;
                    float prog = (t * (cycleSpeed * 1.48f) + emberPhases[e]) % 1f;
                    float y = Mathf.Lerp(0.30f, riseHeight * 1.08f, prog);
                    float spread = ((e % 2 == 0) ? 1f : -1f) * (0.25f + (e % 3) * 0.28f) * prog;
                    float x = spread + Mathf.Sin(t * 4.2f + e * 2.1f) * (0.16f + prog * 0.42f);
                    emberSparks[e].localPosition = new Vector3(x, y, 0f);
                    float s = Mathf.Lerp(0.20f, 0.06f, prog);
                    emberSparks[e].localScale = new Vector3(s, s * 1.65f, 1f);

                    if (emberRenderers != null && e < emberRenderers.Length && emberRenderers[e] != null)
                    {
                        Color ec = Color.Lerp(new Color(1f, 0.94f, 0.48f, 1f), new Color(1f, 0.45f, 0.12f, 1f), prog);
                        ec.a = Mathf.Sin(prog * Mathf.PI) * 0.90f;
                        emberRenderers[e].color = ec;
                    }
                }
            }
        }
    }

    public class CenterJumpPadPulse : MonoBehaviour
    {
        public Transform[] risingWaves;
        public SpriteRenderer[] waveRenderers;
        public float[] waveBaseX;
        public float[] wavePhases;
        public SpriteRenderer fieldRenderer;
        public SpriteRenderer stripRenderer;
        public float maxLiftY = 2.15f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float t = Time.time;

            if (fieldRenderer != null)
            {
                Color fc = fieldRenderer.color;
                fc.a = 0.24f + Mathf.Sin(t * 4.2f) * 0.08f;
                fieldRenderer.color = fc;
            }
            if (stripRenderer != null)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(t * 5.5f);
                stripRenderer.color = Color.Lerp(new Color(0.10f, 0.96f, 1f, 0.98f), new Color(0.82f, 1f, 0.48f, 1f), p);
            }
            if (risingWaves != null)
            {
                for (int i = 0; i < risingWaves.Length; i++)
                {
                    if (risingWaves[i] == null) continue;
                    float prog = (t * 0.92f + wavePhases[i]) % 1f;
                    float y = Mathf.Lerp(0.18f, maxLiftY, prog);
                    risingWaves[i].localPosition = new Vector3(waveBaseX[i], y, 0f);
                    float wScale = Mathf.Lerp(1.0f, 0.72f, prog);
                    risingWaves[i].localScale = new Vector3(1.45f * wScale, 0.22f, 1f);

                    if (waveRenderers != null && i < waveRenderers.Length && waveRenderers[i] != null)
                    {
                        Color wc = waveRenderers[i].color;
                        wc.a = Mathf.Sin(prog * Mathf.PI) * 0.72f;
                        waveRenderers[i].color = wc;
                    }
                }
            }
        }
    }

    public class BloodMoonCageAnimator : MonoBehaviour
    {
        public SpriteRenderer[] curtainRenderers;
        public SpriteRenderer[] coreLineRenderers;
        public SpriteRenderer innerFieldRenderer;
        public SpriteRenderer floorAuraRenderer;
        public bool isOccupied = false;

        private float _activeBlend = 0f;

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            float t = Time.time;

            _activeBlend = Mathf.MoveTowards(_activeBlend, isOccupied ? 1f : 0f, dt * 3.8f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * (isOccupied ? 4.2f : 2.2f));
            float boost = 1f + _activeBlend * 0.28f;

            if (curtainRenderers != null)
            {
                for (int i = 0; i < curtainRenderers.Length; i++)
                {
                    if (curtainRenderers[i] == null) continue;
                    Color c = curtainRenderers[i].color;
                    c.a = Mathf.Clamp01((0.18f + 0.06f * pulse) * boost);
                    curtainRenderers[i].color = c;
                }
            }
            if (coreLineRenderers != null)
            {
                for (int i = 0; i < coreLineRenderers.Length; i++)
                {
                    if (coreLineRenderers[i] == null) continue;
                    Color c = Color.Lerp(new Color(1f, 0.34f, 0.16f, 1f), new Color(1f, 0.80f, 0.32f, 1f), pulse * 0.45f + _activeBlend * 0.35f);
                    c.a = Mathf.Clamp01((0.42f + 0.12f * pulse) * boost);
                    coreLineRenderers[i].color = c;
                }
            }
            if (innerFieldRenderer != null)
            {
                Color ic = innerFieldRenderer.color;
                ic.a = Mathf.Clamp01((0.14f + 0.035f * pulse) * boost);
                innerFieldRenderer.color = ic;
            }
            if (floorAuraRenderer != null)
            {
                Color fc = floorAuraRenderer.color;
                fc.a = Mathf.Clamp01((0.12f + 0.035f * pulse) * boost);
                floorAuraRenderer.color = fc;
            }
        }
    }

    public partial class ArenaBuilder : MonoBehaviour
    {
        public static ArenaBuilder Instance;

        public float arenaWidth = 34f;
        public float groundY = -4.5f;
        public float FloorTopY => groundY + 0.70f;
        public Core.ArenaType currentArenaType = Core.ArenaType.CyberCity;

        public List<Collider2D> oneWayPlatforms = new List<Collider2D>();

        private Transform _arenaRoot;

        private Vector2[] _windVentPositions = new Vector2[]
        {
            new Vector2(-13.2f, -3.75f),
            new Vector2(13.2f, -3.75f)
        };
        private Transform[] _windStreamVisuals = new Transform[2];

        private Vector2 _shrinePosition = new Vector2(0f, 4.6f);
        private Transform _shrineOrbTransform;
        private Transform _shrineOuterRingTransform;
        private SpriteRenderer _shrineAuraRenderer;
        private BloodMoonCageAnimator _bloodMoonCage;
        private float _shrinePulseTimer = 0f;
        private float _p1HpAccumulator = 0f;
        private float _p2HpAccumulator = 0f;

        private void Awake()
        {
            Instance = this;
            oneWayPlatforms.Clear();
            BuildArena();
        }

        public void RebuildArena(Core.ArenaType type)
        {
            currentArenaType = type;
            BuildArena();
        }

        public void BuildArena()
        {
            if (_arenaRoot != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_arenaRoot.gameObject);
                }
                else
                {
                    DestroyImmediate(_arenaRoot.gameObject);
                }
            }
            oneWayPlatforms.Clear();
            _shrineOrbTransform = null;
            _shrineOuterRingTransform = null;
            _shrineAuraRenderer = null;
            _bloodMoonCage = null;
            _windStreamVisuals[0] = null;
            _windStreamVisuals[1] = null;
            _p1HpAccumulator = 0f;
            _p2HpAccumulator = 0f;
            ResetStoryMapReferences();
            ResetRaidArenaReferences();

            arenaWidth = (currentArenaType == Core.ArenaType.ChaosThrone || currentArenaType == Core.ArenaType.RaidArena) ? 50f : 34f;

            GameObject rootObj = new GameObject($"ArenaRoot_{currentArenaType}");
            rootObj.transform.SetParent(transform, false);
            _arenaRoot = rootObj.transform;

            switch (currentArenaType)
            {
                case Core.ArenaType.AncientTemple:
                    BuildAncientTempleArena();
                    break;
                case Core.ArenaType.MysticWaterfall:
                    BuildMysticWaterfallArena();
                    break;
                case Core.ArenaType.VolcanicCanyon:
                    BuildVolcanicCanyonArena();
                    break;
                case Core.ArenaType.CosmicGalaxy:
                    BuildCosmicGalaxyArena();
                    break;
                case Core.ArenaType.StoryPath:
                    BuildStoryPathArena(storyPathChapterIndex);
                    break;
                case Core.ArenaType.ChaosThrone:
                    BuildChaosThroneArena();
                    break;
                case Core.ArenaType.RaidArena:
                    BuildRaidArena(raidArenaChapterIndex);
                    break;
                default:
                    BuildCyberCityArena();
                    break;
            }

            BuildArenaSafetyBounds();
        }

        private void BuildArenaSafetyBounds()
        {
            float halfW = arenaWidth * 0.5f;

            GameObject leftGuard = new GameObject("SafetyWallLeft");
            leftGuard.transform.SetParent(_arenaRoot, false);
            leftGuard.transform.position = new Vector3(-halfW - 2.4f, 10f, 0f);
            var lcol = leftGuard.AddComponent<BoxCollider2D>();
            lcol.size = new Vector2(6f, 80f);

            GameObject rightGuard = new GameObject("SafetyWallRight");
            rightGuard.transform.SetParent(_arenaRoot, false);
            rightGuard.transform.position = new Vector3(halfW + 2.4f, 10f, 0f);
            var rcol = rightGuard.AddComponent<BoxCollider2D>();
            rcol.size = new Vector2(6f, 80f);

            GameObject ceiling = new GameObject("SafetyCeiling");
            ceiling.transform.SetParent(_arenaRoot, false);
            ceiling.transform.position = new Vector3(0f, 14.2f, 0f);
            var ccol = ceiling.AddComponent<BoxCollider2D>();
            ccol.size = new Vector2(arenaWidth + 16f, 4f);

            GameObject backupFloor = new GameObject("SafetyFloorBackup");
            backupFloor.transform.SetParent(_arenaRoot, false);
            backupFloor.transform.position = new Vector3(0f, groundY - 0.8f, 0f);
            var fcol = backupFloor.AddComponent<BoxCollider2D>();
            fcol.size = new Vector2(arenaWidth + 24f, 3f);
        }

        private void SetSpriteWorldSize(GameObject obj, Sprite sprite, float worldWidth, float worldHeight)
        {
            if (obj == null) return;
            ProceduralSprites.SetWorldSize(obj.transform, sprite, worldWidth, worldHeight);
        }

        private void BuildFullBleedSky(string name, Color bottomCol, Color midCol, Color topCol, string id)
        {
            GameObject sky = new GameObject(name);
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0f, 7f, 15f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            Sprite skySprite = ProceduralSprites.GetSkyGradientTexture(bottomCol, midCol, topCol, id);
            ssr.sprite = skySprite;
            ssr.color = Color.white;
            ssr.sortingOrder = -16;
            SetSpriteWorldSize(sky, skySprite, 92f, 52f);
        }

        private void BuildSubtleEdgeMarker(string name, float x, Color markerCol)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(_arenaRoot, false);
            marker.transform.position = new Vector3(x, groundY + 4.8f, 0f);
            var msr = marker.AddComponent<SpriteRenderer>();
            Sprite grad = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            msr.sprite = grad;
            msr.color = new Color(markerCol.r, markerCol.g, markerCol.b, 0.24f);
            msr.sortingOrder = 4;
            SetSpriteWorldSize(marker, grad, 0.14f, 8.2f);

            GameObject baseDot = new GameObject("EdgeGroundMarkerGlow");
            baseDot.transform.SetParent(_arenaRoot, false);
            baseDot.transform.position = new Vector3(x, groundY + 0.78f, 0f);
            var bsr = baseDot.AddComponent<SpriteRenderer>();
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            bsr.sprite = halo;
            bsr.color = new Color(markerCol.r, markerCol.g, markerCol.b, 0.48f);
            bsr.sortingOrder = 5;
            SetSpriteWorldSize(baseDot, halo, 1.2f, 0.55f);
        }

        private void BuildCyberCityArena()
        {
            _shrinePosition = new Vector2(0f, 4.6f);
            BuildGrandArenaGround();

            BuildBoundaryShield("WallLeft", -arenaWidth * 0.5f, 5f, 1.2f, 24f, Color.cyan);
            BuildBoundaryShield("WallRight", arenaWidth * 0.5f, 5f, 1.2f, 24f, new Color(1f, 0.2f, 0.55f));

            BuildPlatform("Plat_LowLeft", -9.2f, -1.6f, 5.4f, 0.44f, new Color(0f, 0.95f, 1f));
            BuildPlatform("Plat_LowRight", 9.2f, -1.6f, 5.4f, 0.44f, new Color(1f, 0.15f, 0.55f));
            BuildPlatform("Plat_MidCenter", 0f, 0.6f, 6.8f, 0.44f, new Color(1f, 0.85f, 0.22f));
            BuildPlatform("Plat_HighLeft", -12.4f, 2.4f, 4.2f, 0.44f, new Color(0.1f, 1f, 0.7f));
            BuildPlatform("Plat_HighRight", 12.4f, 2.4f, 4.2f, 0.44f, new Color(0.85f, 0.25f, 1f));
            BuildPlatform("Plat_Apex", 0f, 3.6f, 4.2f, 0.44f, new Color(1f, 0.92f, 0.35f));

            BuildTacticalVent(0, _windVentPositions[0]);
            BuildTacticalVent(1, _windVentPositions[1]);
            BuildCenterSuperJumpPad();
            BuildCentralCyberCore(_shrinePosition);

            BuildCyberCityBackground();

            GameObject dataDriftObj = new GameObject("CyberDataDrift");
            dataDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = dataDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 0;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            _shrinePulseTimer += Time.deltaTime;
            if (_shrineOrbTransform != null)
            {
                _shrineOrbTransform.Rotate(0, 0, 75f * Time.deltaTime);
                float bob = Mathf.Sin(_shrinePulseTimer * 3f) * 0.12f;
                _shrineOrbTransform.position = new Vector3(_shrinePosition.x, _shrinePosition.y + bob, 0);
            }
            if (_shrineOuterRingTransform != null)
            {
                _shrineOuterRingTransform.Rotate(0, 0, -50f * Time.deltaTime);
            }

            for (int i = 0; i < _windStreamVisuals.Length; i++)
            {
                if (_windStreamVisuals[i] != null)
                {
                    float s = 1f + Mathf.Sin(_shrinePulseTimer * 6f + i * 2f) * 0.18f;
                    _windStreamVisuals[i].localScale = new Vector3(1.8f * s, 3.0f, 1f);
                }
            }

            UpdateStoryMapsVisuals();
            UpdateRaidArenaVisuals();

            if (UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState != Core.MatchState.Fighting)
                return;

            if (Raid.BossRaidManager.IsRaidActiveGlobal)
            {
                var rPlayers = Raid.BossRaidManager.Instance.RaidPlayers;
                for (int i = 0; i < rPlayers.Count; i++)
                {
                    ProcessTacticalZonesForFighter(rPlayers[i]);
                }
                ProcessTacticalZonesForFighter(Raid.BossRaidManager.Instance.RaidBoss);
            }
            else if (Core.GameManager.Instance != null)
            {
                if (_bloodMoonCage != null)
                {
                    var p1f = Core.GameManager.Instance.player1;
                    var p2f = Core.GameManager.Instance.player2;
                    bool p1In = p1f != null && !p1f.IsDead && Mathf.Abs(p1f.transform.position.x) <= 5.0f;
                    bool p2In = p2f != null && !p2f.IsDead && Mathf.Abs(p2f.transform.position.x) <= 5.0f;
                    _bloodMoonCage.isOccupied = p1In || p2In;
                }
                ProcessTacticalZonesForFighter(Core.GameManager.Instance.player1);
                ProcessTacticalZonesForFighter(Core.GameManager.Instance.player2);
            }
        }

        private void ProcessTacticalZonesForFighter(FighterController f)
        {
            if (f == null || f.IsDead) return;

            if (!f.isStoryGravityLocked && (f.bossMechanic == null || !f.bossMechanic.isFlying))
            {
                f.SetArenaGravityScale(currentArenaType == Core.ArenaType.CosmicGalaxy ? 0.65f : 1.0f);
            }
            f.dashCooldownMultiplier = 1.0f;
            string buffLabel = "";
            Color buffColor = Color.white;

            if (currentArenaType == Core.ArenaType.StoryPath
                || currentArenaType == Core.ArenaType.ChaosThrone
                || currentArenaType == Core.ArenaType.RaidArena)
            {
                ProcessStoryArenaZonesForFighter(f);
                return;
            }

            if (currentArenaType == Core.ArenaType.AncientTemple)
            {
                bool inBloodAltar = Mathf.Abs(f.transform.position.x) <= 5.0f;
                if (inBloodAltar)
                {
                    f.damageMultiplier = 1.25f;
                    f.speedMultiplier = 1.12f;
                    f.jumpMultiplier = 1.08f;
                    buffLabel = "🔥 +25% DMG  🩸 -2 HP/s";
                    buffColor = new Color(1f, 0.35f, 0.25f);

                    if (f.playerId == Core.PlayerId.Player1)
                    {
                        _p1HpAccumulator -= 2.0f * Time.deltaTime;
                        while (_p1HpAccumulator <= -1f)
                        {
                            _p1HpAccumulator += 1f;
                            if (f.currentHealth > 1) f.currentHealth -= 1;
                        }
                    }
                    else
                    {
                        _p2HpAccumulator -= 2.0f * Time.deltaTime;
                        while (_p2HpAccumulator <= -1f)
                        {
                            _p2HpAccumulator += 1f;
                            if (f.currentHealth > 1) f.currentHealth -= 1;
                        }
                    }
                }
                else
                {
                    f.damageMultiplier = 1.0f;
                    f.speedMultiplier = 1.0f;
                    f.jumpMultiplier = 1.0f;
                }

                float distToAltarOrb = Vector2.Distance(f.transform.position, _shrinePosition);
                if (distToAltarOrb <= 2.1f && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 6.5f * Time.deltaTime);
                    buffLabel = string.IsNullOrEmpty(buffLabel) ? "⚡ +6.5 MP/s" : (buffLabel + "  +6.5 MP/s");
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(1f, 0.25f, 0.2f, 0.55f);
                    }
                }
                f.activeArenaBuffText = buffLabel;
                f.activeArenaBuffColor = buffColor;
                return;
            }

            if (currentArenaType == Core.ArenaType.MysticWaterfall)
            {
                f.damageMultiplier = 1.0f;
                bool inWaterfallStream = Mathf.Abs(f.transform.position.x) <= 4.8f;
                if (inWaterfallStream && f.state != Core.FighterState.HitStun)
                {
                    f.dashCooldownMultiplier = 0.70f;
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 5.5f * Time.deltaTime);
                    bool blockPassiveBossHeal = UI.FightHUD.Instance != null
                        && UI.FightHUD.Instance.isStoryModeMatch
                        && UI.FightHUD.Instance.activeStoryStage != null
                        && UI.FightHUD.Instance.activeStoryStage.IsBossOrElite;

                    if (blockPassiveBossHeal)
                    {
                        buffLabel = "💧 +5.5 MP/s  -30% DASH";
                        buffColor = new Color(0.32f, 1f, 0.75f);
                    }
                    else
                    {
                        buffLabel = "💧 +4 HP/s  -30% DASH";
                        buffColor = new Color(0.32f, 1f, 0.75f);

                        if (f.playerId == Core.PlayerId.Player1)
                        {
                            _p1HpAccumulator += 4.0f * Time.deltaTime;
                            while (_p1HpAccumulator >= 1f)
                            {
                                _p1HpAccumulator -= 1f;
                                if (f.currentHealth < f.maxHealth) f.currentHealth += 1;
                            }
                        }
                        else
                        {
                            _p2HpAccumulator += 4.0f * Time.deltaTime;
                            while (_p2HpAccumulator >= 1f)
                            {
                                _p2HpAccumulator -= 1f;
                                if (f.currentHealth < f.maxHealth) f.currentHealth += 1;
                            }
                        }
                    }
                }

                if (Mathf.Abs(f.transform.position.x) >= 11.2f)
                {
                    f.speedMultiplier = 1.22f;
                    f.jumpMultiplier = 1.25f;
                    buffLabel = "🌿 +22% SPD  +25% JMP";
                    buffColor = new Color(0.55f, 0.96f, 0.45f);
                }
                else
                {
                    f.speedMultiplier = 1.0f;
                    f.jumpMultiplier = 1.0f;
                }
                f.activeArenaBuffText = buffLabel;
                f.activeArenaBuffColor = buffColor;
                return;
            }

            if (currentArenaType == Core.ArenaType.VolcanicCanyon)
            {
                float absX = Mathf.Abs(f.transform.position.x);
                // Matches outer flank ThermalGeyserVent visual mounts at x = ±13.6m (completely clear of all 5 platforms!)
                bool inThermalGeyser = Mathf.Abs(absX - 13.6f) <= 2.0f && f.transform.position.y <= 3.2f;
                if (inThermalGeyser)
                {
                    f.speedMultiplier = 1.30f;
                    f.jumpMultiplier = 1.35f;
                    f.ApplyUpdraftLift(13.8f);
                    buffLabel = "🌋 ĐẨY BỔNG  +30% SPD";
                    buffColor = new Color(1f, 0.62f, 0.18f);
                }
                else
                {
                    f.speedMultiplier = 1.0f;
                    f.jumpMultiplier = 1.0f;
                }

                if (absX <= 4.5f)
                {
                    f.damageMultiplier = 1.12f;
                    buffLabel = "🔥 +12% DMG";
                    buffColor = new Color(1f, 0.48f, 0.15f);
                }
                else
                {
                    f.damageMultiplier = 1.0f;
                }

                float distToMagmaCore = Vector2.Distance(f.transform.position, _shrinePosition);
                if (distToMagmaCore <= 2.1f && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 7.0f * Time.deltaTime);
                    buffLabel = string.IsNullOrEmpty(buffLabel) ? "🔥 +7 MP/s" : (buffLabel + "  +7 MP/s");
                    buffColor = new Color(1f, 0.72f, 0.22f);
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(1f, 0.45f, 0.1f, 0.55f);
                    }
                }
                f.activeArenaBuffText = buffLabel;
                f.activeArenaBuffColor = buffColor;
                return;
            }

            if (currentArenaType == Core.ArenaType.CosmicGalaxy)
            {
                f.damageMultiplier = 1.0f;
                f.speedMultiplier = 1.15f;
                f.jumpMultiplier = 1.18f;
                buffLabel = "🪐 0.65x GRAV  +15% SPD";
                buffColor = new Color(0.75f, 0.58f, 1f);

                float distToNebulaCore = Vector2.Distance(f.transform.position, _shrinePosition);
                if (distToNebulaCore <= 2.2f && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 8.5f * Time.deltaTime);
                    buffLabel = "🪐 0.65x GRAV  ⚡ +8.5 MP/s";
                    buffColor = new Color(0.45f, 0.92f, 1f);
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(0.8f, 0.35f, 1f, 0.55f);
                    }
                }
                f.activeArenaBuffText = buffLabel;
                f.activeArenaBuffColor = buffColor;
                return;
            }

            f.damageMultiplier = 1.0f;
            bool inCenterJumpPad = Mathf.Abs(f.transform.position.x) <= 4.9f && f.transform.position.y <= -2.1f;
            bool inWindVent = false;
            for (int i = 0; i < _windVentPositions.Length; i++)
            {
                float dx = Mathf.Abs(f.transform.position.x - _windVentPositions[i].x);
                float dy = Mathf.Abs(f.transform.position.y - _windVentPositions[i].y);
                if (dx <= 1.45f && dy <= 1.25f)
                {
                    inWindVent = true;
                    break;
                }
            }

            if (inCenterJumpPad)
            {
                f.speedMultiplier = 1.16f;
                f.jumpMultiplier = 1.48f;
                if (f.transform.position.y <= groundY + 1.55f)
                {
                    f.ApplyBouncePad(12.2f);
                }
                buffLabel = "⚡ ĐỆM NHẢY: +48% JMP  +16% SPD";
                buffColor = new Color(0.25f, 1f, 0.90f);
            }
            else if (inWindVent)
            {
                f.speedMultiplier = 1.28f;
                f.jumpMultiplier = 1.38f;
                buffLabel = "⚡ +28% SPD  +38% JMP";
                buffColor = new Color(0.15f, 0.95f, 1f);
            }
            else
            {
                f.speedMultiplier = 1f;
                f.jumpMultiplier = 1f;
            }

            float distToShrine = Vector2.Distance(f.transform.position, _shrinePosition);
            if (distToShrine <= 1.85f && f.state != Core.FighterState.HitStun)
            {
                f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 7.5f * Time.deltaTime);
                buffLabel = string.IsNullOrEmpty(buffLabel) ? "⚡ +7.5 MP/s" : (buffLabel + "  +7.5 MP/s");
                buffColor = new Color(0.25f, 0.95f, 1f);
                if (_shrineAuraRenderer != null)
                {
                    _shrineAuraRenderer.color = new Color(f.themeColor.r, f.themeColor.g, f.themeColor.b, 0.45f);
                }
            }
            f.activeArenaBuffText = buffLabel;
            f.activeArenaBuffColor = buffColor;
        }

        private void BuildTacticalVent(int index, Vector2 pos)
        {
            GameObject vent = new GameObject($"AntiGravPlasmaVent_{index}");
            vent.transform.SetParent(_arenaRoot, false);
            vent.transform.position = new Vector3(pos.x, groundY + 0.72f, 0);

            Color plasmaCol = new Color(0.1f, 0.95f, 1f, 0.95f);

            GameObject groundHalo = new GameObject("VentGroundGlow");
            groundHalo.transform.SetParent(vent.transform, false);
            groundHalo.transform.localPosition = new Vector3(0, 0.2f, 0);
            groundHalo.transform.localScale = new Vector3(3.8f, 1.4f, 1f);
            var ghsr = groundHalo.AddComponent<SpriteRenderer>();
            ghsr.sprite = ProceduralSprites.GetGlowHalo(128);
            ghsr.color = new Color(0f, 0.85f, 1f, 0.45f);
            ghsr.sortingOrder = 3;

            GameObject ventBase = new GameObject("VentBaseGrate");
            ventBase.transform.SetParent(vent.transform, false);
            ventBase.transform.localScale = new Vector3(2.8f, 0.38f, 1f);
            var bsr = ventBase.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 4);
            bsr.color = new Color(0.14f, 0.18f, 0.28f);
            bsr.sortingOrder = 4;

            GameObject ventEdge = new GameObject("VentNeonEdge");
            ventEdge.transform.SetParent(ventBase.transform, false);
            ventEdge.transform.localPosition = new Vector3(0, 0.42f, 0);
            ventEdge.transform.localScale = new Vector3(0.96f, 0.26f, 1f);
            var esr = ventEdge.AddComponent<SpriteRenderer>();
            esr.sprite = ProceduralSprites.GetSolidSquare(32);
            esr.color = plasmaCol;
            esr.sortingOrder = 5;

            GameObject stream = new GameObject("PlasmaUpdraftStream");
            stream.transform.SetParent(vent.transform, false);
            stream.transform.localPosition = new Vector3(0, 1.5f, 0);
            stream.transform.localScale = new Vector3(2.0f, 3.0f, 1f);
            var ssr = stream.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.1f, 0.95f, 1f, 0.32f);
            ssr.sortingOrder = 3;

            _windStreamVisuals[index] = stream.transform;
        }

        private void BuildCenterSuperJumpPad()
        {
            GameObject pad = new GameObject("CenterCyberJumpPad");
            pad.transform.SetParent(_arenaRoot, false);
            pad.transform.position = new Vector3(0f, groundY + 0.72f, 0f);

            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite haloSpr = ProceduralSprites.GetGlowHalo(128);
            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);

            GameObject groundHalo = new GameObject("CenterPadGroundHalo");
            groundHalo.transform.SetParent(pad.transform, false);
            groundHalo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            var ghsr = groundHalo.AddComponent<SpriteRenderer>();
            ghsr.sprite = haloSpr;
            ghsr.color = new Color(0.08f, 0.94f, 1f, 0.44f);
            ghsr.sortingOrder = 2;
            SetSpriteWorldSize(groundHalo, haloSpr, 11.4f, 1.8f);

            GameObject basePlate = new GameObject("CenterPadBasePlate");
            basePlate.transform.SetParent(pad.transform, false);
            basePlate.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var bpsr = basePlate.AddComponent<SpriteRenderer>();
            bpsr.sprite = rr;
            bpsr.color = new Color(0.11f, 0.17f, 0.28f, 0.98f);
            bpsr.sortingOrder = 4;
            SetSpriteWorldSize(basePlate, rr, 9.8f, 0.36f);

            GameObject neonStrip = new GameObject("CenterPadNeonStrip");
            neonStrip.transform.SetParent(pad.transform, false);
            neonStrip.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            var nssr = neonStrip.AddComponent<SpriteRenderer>();
            nssr.sprite = sq;
            nssr.color = new Color(0.14f, 0.98f, 1f, 0.98f);
            nssr.sortingOrder = 5;
            SetSpriteWorldSize(neonStrip, sq, 9.4f, 0.10f);

            float[] endTrimX = { -4.75f, 4.75f };
            for (int e = 0; e < 2; e++)
            {
                GameObject cap = new GameObject($"CenterPadAnchor_{e}");
                cap.transform.SetParent(pad.transform, false);
                cap.transform.localPosition = new Vector3(endTrimX[e], 0.12f, 0f);
                var csr = cap.AddComponent<SpriteRenderer>();
                csr.sprite = sq;
                csr.color = new Color(1f, 0.88f, 0.28f, 0.96f);
                csr.sortingOrder = 6;
                SetSpriteWorldSize(cap, sq, 0.22f, 0.34f);
            }

            GameObject energyField = new GameObject("CenterPadEnergyField");
            energyField.transform.SetParent(pad.transform, false);
            energyField.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            var efsr = energyField.AddComponent<SpriteRenderer>();
            efsr.sprite = upFade;
            efsr.color = new Color(0.14f, 0.96f, 1f, 0.28f);
            efsr.sortingOrder = 3;
            SetSpriteWorldSize(energyField, upFade, 9.2f, 2.35f);

            float[] waveX = { -3.6f, -1.8f, 0f, 1.8f, 3.6f };
            Transform[] waves = new Transform[waveX.Length];
            SpriteRenderer[] waveRends = new SpriteRenderer[waveX.Length];
            float[] wavePhases = new float[waveX.Length];
            for (int i = 0; i < waveX.Length; i++)
            {
                GameObject wObj = new GameObject($"CenterPadPulseWave_{i}");
                wObj.transform.SetParent(pad.transform, false);
                wObj.transform.localPosition = new Vector3(waveX[i], 0.4f, 0f);
                var wsr = wObj.AddComponent<SpriteRenderer>();
                wsr.sprite = rr;
                wsr.color = (i == 2)
                    ? new Color(1f, 0.94f, 0.42f, 0.72f)
                    : new Color(0.22f, 0.98f, 1f, 0.68f);
                wsr.sortingOrder = 4;
                waves[i] = wObj.transform;
                waveRends[i] = wsr;
                wavePhases[i] = i * 0.22f;
            }

            var pulseAnim = pad.AddComponent<CenterJumpPadPulse>();
            pulseAnim.risingWaves = waves;
            pulseAnim.waveRenderers = waveRends;
            pulseAnim.waveBaseX = waveX;
            pulseAnim.wavePhases = wavePhases;
            pulseAnim.fieldRenderer = efsr;
            pulseAnim.stripRenderer = nssr;
            pulseAnim.maxLiftY = 2.15f;
        }

        private void BuildCentralCyberCore(Vector2 pos)
        {
            GameObject core = new GameObject("CyberDataCore");
            core.transform.SetParent(_arenaRoot, false);
            core.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject aura = new GameObject("CoreReactorAura");
            aura.transform.SetParent(core.transform, false);
            aura.transform.localScale = Vector3.one * 3.6f;
            _shrineAuraRenderer = aura.AddComponent<SpriteRenderer>();
            _shrineAuraRenderer.sprite = ProceduralSprites.GetGlowHalo(128);
            _shrineAuraRenderer.color = new Color(0.15f, 0.9f, 1f, 0.45f);
            _shrineAuraRenderer.sortingOrder = 4;

            GameObject crystal = new GameObject("MatrixTesseract");
            crystal.transform.SetParent(core.transform, false);
            crystal.transform.localScale = Vector3.one * 0.85f;
            var csr = crystal.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetDiamondStar(64);
            csr.color = new Color(1f, 0.95f, 0.45f, 1f);
            csr.sortingOrder = 6;

            GameObject ring = new GameObject("ContainmentRing");
            ring.transform.SetParent(crystal.transform, false);
            ring.transform.localScale = Vector3.one * 1.55f;
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetRing(128, 0.12f);
            rsr.color = new Color(0.1f, 0.95f, 1f, 0.85f);
            rsr.sortingOrder = 5;

            GameObject outerRing = new GameObject("OuterGyroRing");
            outerRing.transform.SetParent(core.transform, false);
            outerRing.transform.localScale = Vector3.one * 2.1f;
            var orsr = outerRing.AddComponent<SpriteRenderer>();
            orsr.sprite = ProceduralSprites.GetRing(128, 0.08f);
            orsr.color = new Color(1f, 0.25f, 0.75f, 0.75f);
            orsr.sortingOrder = 5;

            _shrineOrbTransform = crystal.transform;
            _shrineOuterRingTransform = outerRing.transform;
        }

        private void BuildGrandArenaGround()
        {
            GameObject ground = new GameObject("GroundPlatform");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.06f, 0.08f, 0.12f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            GameObject groundDeckBase = new GameObject("CyberDeckBasePlates");
            groundDeckBase.transform.SetParent(ground.transform, false);
            groundDeckBase.transform.localPosition = new Vector3(0, 0.42f, 0);
            groundDeckBase.transform.localScale = new Vector3(1f, 0.16f, 1f);
            var stsr = groundDeckBase.AddComponent<SpriteRenderer>();
            stsr.sprite = ProceduralSprites.GetSolidSquare(32);
            stsr.color = new Color(0.14f, 0.18f, 0.27f);
            stsr.sortingOrder = 2;

            GameObject trimP1Aura = new GameObject("Trim_Cyan_Aura");
            trimP1Aura.transform.SetParent(_arenaRoot, false);
            trimP1Aura.transform.position = new Vector3(-arenaWidth * 0.25f, groundY + 0.65f, 0);
            trimP1Aura.transform.localScale = new Vector3(arenaWidth * 0.49f, 0.45f, 1f);
            var t1asr = trimP1Aura.AddComponent<SpriteRenderer>();
            t1asr.sprite = ProceduralSprites.GetSolidSquare(32);
            t1asr.color = new Color(0f, 0.85f, 1f, 0.28f);
            t1asr.sortingOrder = 2;

            GameObject trimP1 = new GameObject("Trim_Cyan");
            trimP1.transform.SetParent(_arenaRoot, false);
            trimP1.transform.position = new Vector3(-arenaWidth * 0.25f, groundY + 0.71f, 0);
            trimP1.transform.localScale = new Vector3(arenaWidth * 0.49f, 0.12f, 1f);
            var t1sr = trimP1.AddComponent<SpriteRenderer>();
            t1sr.sprite = ProceduralSprites.GetSolidSquare(32);
            t1sr.color = new Color(0f, 0.95f, 1f, 1f);
            t1sr.sortingOrder = 4;

            GameObject trimP2Aura = new GameObject("Trim_Crimson_Aura");
            trimP2Aura.transform.SetParent(_arenaRoot, false);
            trimP2Aura.transform.position = new Vector3(arenaWidth * 0.25f, groundY + 0.65f, 0);
            trimP2Aura.transform.localScale = new Vector3(arenaWidth * 0.49f, 0.45f, 1f);
            var t2asr = trimP2Aura.AddComponent<SpriteRenderer>();
            t2asr.sprite = ProceduralSprites.GetSolidSquare(32);
            t2asr.color = new Color(1f, 0.15f, 0.5f, 0.28f);
            t2asr.sortingOrder = 2;

            GameObject trimP2 = new GameObject("Trim_Crimson");
            trimP2.transform.SetParent(_arenaRoot, false);
            trimP2.transform.position = new Vector3(arenaWidth * 0.25f, groundY + 0.71f, 0);
            trimP2.transform.localScale = new Vector3(arenaWidth * 0.49f, 0.12f, 1f);
            var t2sr = trimP2.AddComponent<SpriteRenderer>();
            t2sr.sprite = ProceduralSprites.GetSolidSquare(32);
            t2sr.color = new Color(1f, 0.18f, 0.55f, 1f);
            t2sr.sortingOrder = 4;

            GameObject centerBox = new GameObject("DuelCenterDeck");
            centerBox.transform.SetParent(_arenaRoot, false);
            centerBox.transform.position = new Vector3(0, groundY + 0.71f, 0);
            centerBox.transform.localScale = new Vector3(6.2f, 0.15f, 1f);
            var cbsr = centerBox.AddComponent<SpriteRenderer>();
            cbsr.sprite = ProceduralSprites.GetSolidSquare(32);
            cbsr.color = new Color(1f, 0.88f, 0.25f, 1f);
            cbsr.sortingOrder = 5;

            GameObject centerStar = new GameObject("CenterDeckStar");
            centerStar.transform.SetParent(centerBox.transform, false);
            centerStar.transform.localPosition = new Vector3(0, 0, 0);
            centerStar.transform.localScale = new Vector3(0.12f, 1.8f, 1f);
            var cssr = centerStar.AddComponent<SpriteRenderer>();
            cssr.sprite = ProceduralSprites.GetDiamondStar(64);
            cssr.color = Color.white;
            cssr.sortingOrder = 6;

            for (float gx = -15f; gx <= 15f; gx += 3f)
            {
                if (Mathf.Abs(gx) < 1f) continue;
                GameObject gridSeam = new GameObject($"GridSeam_{gx}");
                gridSeam.transform.SetParent(_arenaRoot, false);
                gridSeam.transform.position = new Vector3(gx, groundY + 0.25f, 0);
                gridSeam.transform.localScale = new Vector3(0.06f, 0.9f, 1f);
                var gssr = gridSeam.AddComponent<SpriteRenderer>();
                gssr.sprite = ProceduralSprites.GetSolidSquare(32);
                gssr.color = (gx < 0) ? new Color(0f, 0.8f, 1f, 0.55f) : new Color(1f, 0.2f, 0.5f, 0.55f);
                gssr.sortingOrder = 2;

                GameObject seamLed = new GameObject($"SeamLed_{gx}");
                seamLed.transform.SetParent(gridSeam.transform, false);
                seamLed.transform.localPosition = new Vector3(0, 0.42f, 0);
                seamLed.transform.localScale = new Vector3(3f, 0.12f, 1f);
                var slsr = seamLed.AddComponent<SpriteRenderer>();
                slsr.sprite = ProceduralSprites.GetDiamondStar(64);
                slsr.color = Color.white;
                slsr.sortingOrder = 3;
            }

            GameObject mirrorFloor = new GameObject("MirrorGroundReflection");
            mirrorFloor.transform.SetParent(_arenaRoot, false);
            mirrorFloor.transform.position = new Vector3(0, groundY + 0.15f, 0);
            mirrorFloor.transform.localScale = new Vector3(arenaWidth, 1.1f, 1f);
            var msr = mirrorFloor.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            msr.color = new Color(0.12f, 0.22f, 0.4f, 0.38f);
            msr.sortingOrder = 2;
        }

        private void BuildBoundaryShield(string name, float x, float y, float width, float height, Color glowCol)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(_arenaRoot, false);
            wall.transform.position = new Vector3(x, y, 0);
            wall.transform.localScale = new Vector3(width, height, 1f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.04f, 0.05f, 0.09f, 0.95f);
            sr.sortingOrder = 4;

            GameObject shield = new GameObject("ShieldBarrier");
            shield.transform.SetParent(wall.transform, false);
            shield.transform.localPosition = new Vector3(x < 0 ? 0.35f : -0.35f, 0, 0);
            shield.transform.localScale = new Vector3(0.24f, 1f, 1f);
            var ssr = shield.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetSolidSquare(32);
            ssr.color = glowCol;
            ssr.sortingOrder = 5;

            GameObject shieldAura = new GameObject("ShieldAura");
            shieldAura.transform.SetParent(shield.transform, false);
            shieldAura.transform.localPosition = Vector3.zero;
            shieldAura.transform.localScale = new Vector3(2.5f, 1f, 1f);
            var sasr = shieldAura.AddComponent<SpriteRenderer>();
            sasr.sprite = ProceduralSprites.GetSolidSquare(32);
            sasr.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.35f);
            sasr.sortingOrder = 4;

            var shieldGlow = wall.AddComponent<BoundaryShieldGlow>();
            shieldGlow.barrierRenderer = ssr;
            shieldGlow.baseColor = glowCol * 0.75f;
            shieldGlow.hitColor = Color.white;
        }

        private void BuildPlatform(string name, float x, float y, float width, float height, Color themeColor)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(_arenaRoot, false);
            plat.transform.position = new Vector3(x, y, 0);
            plat.transform.localScale = new Vector3(width, height, 1f);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);
            col.usedByEffector = true;

            var effector = plat.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideBounce = false;
            effector.useSideFriction = false;

            oneWayPlatforms.Add(col);

            GameObject aura = new GameObject("PlatformNeonAura");
            aura.transform.SetParent(plat.transform, false);
            aura.transform.localPosition = new Vector3(0, -0.2f, 0);
            aura.transform.localScale = new Vector3(1.22f, 3.2f, 1f);
            var asr = aura.AddComponent<SpriteRenderer>();
            asr.sprite = ProceduralSprites.GetGlowHalo(128);
            asr.color = new Color(themeColor.r, themeColor.g, themeColor.b, 0.38f);
            asr.sortingOrder = 5;

            GameObject border = new GameObject("PlatformNeonBorder");
            border.transform.SetParent(plat.transform, false);
            border.transform.localPosition = Vector3.zero;
            border.transform.localScale = new Vector3(1.025f, 1.18f, 1f);
            var bsr = border.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            bsr.color = themeColor * 1.25f;
            bsr.sortingOrder = 6;

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            sr.color = new Color(0.09f, 0.12f, 0.19f);
            sr.sortingOrder = 7;

            GameObject topLaser = new GameObject("PlatformTopLaser");
            topLaser.transform.SetParent(plat.transform, false);
            topLaser.transform.localPosition = new Vector3(0, 0.44f, 0);
            topLaser.transform.localScale = new Vector3(0.98f, 0.22f, 1f);
            var tlsr = topLaser.AddComponent<SpriteRenderer>();
            tlsr.sprite = ProceduralSprites.GetSolidSquare(32);
            tlsr.color = Color.Lerp(themeColor, Color.white, 0.65f);
            tlsr.sortingOrder = 8;

            GameObject leftAcc = new GameObject("SideAccLeft");
            leftAcc.transform.SetParent(plat.transform, false);
            leftAcc.transform.localPosition = new Vector3(-0.485f, 0, 0);
            leftAcc.transform.localScale = new Vector3(0.045f, 0.85f, 1f);
            var lasr = leftAcc.AddComponent<SpriteRenderer>();
            lasr.sprite = ProceduralSprites.GetSolidSquare(32);
            lasr.color = themeColor;
            lasr.sortingOrder = 8;

            GameObject rightAcc = new GameObject("SideAccRight");
            rightAcc.transform.SetParent(plat.transform, false);
            rightAcc.transform.localPosition = new Vector3(0.485f, 0, 0);
            rightAcc.transform.localScale = new Vector3(0.045f, 0.85f, 1f);
            var rasr = rightAcc.AddComponent<SpriteRenderer>();
            rasr.sprite = ProceduralSprites.GetSolidSquare(32);
            rasr.color = themeColor;
            rasr.sortingOrder = 8;

            BuildAntiGravThruster(plat.transform, new Vector3(-0.38f, -0.42f, 0), themeColor);
            BuildAntiGravThruster(plat.transform, new Vector3(0.38f, -0.42f, 0), themeColor);

            var glowAnim = plat.AddComponent<NeonPlatformGlow>();
            glowAnim.edgeRenderer = tlsr;
            glowAnim.auraRenderer = asr;
            glowAnim.baseColor = themeColor;
            glowAnim.phaseOffset = x * 0.4f;
        }

        private void BuildAntiGravThruster(Transform parent, Vector3 localPos, Color glowCol)
        {
            GameObject thruster = new GameObject("ThrusterPad");
            thruster.transform.SetParent(parent, false);
            thruster.transform.localPosition = localPos;
            thruster.transform.localScale = new Vector3(0.14f, 0.38f, 1f);
            var tsr = thruster.AddComponent<SpriteRenderer>();
            tsr.sprite = ProceduralSprites.GetRoundedRect(32, 32, 4);
            tsr.color = new Color(0.16f, 0.22f, 0.32f);
            tsr.sortingOrder = 7;

            GameObject nozzle = new GameObject("NozzleCore");
            nozzle.transform.SetParent(thruster.transform, false);
            nozzle.transform.localPosition = new Vector3(0, -0.32f, 0);
            nozzle.transform.localScale = new Vector3(0.85f, 0.42f, 1f);
            var nsr = nozzle.AddComponent<SpriteRenderer>();
            nsr.sprite = ProceduralSprites.GetSolidSquare(32);
            nsr.color = Color.Lerp(glowCol, Color.white, 0.55f);
            nsr.sortingOrder = 8;

            GameObject flame = new GameObject("PlasmaJetFlame");
            flame.transform.SetParent(thruster.transform, false);
            flame.transform.localPosition = new Vector3(0, -1.15f, 0);
            flame.transform.localScale = new Vector3(0.92f, 1.9f, 1f);
            var fsr = flame.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            fsr.color = new Color(glowCol.r, glowCol.g, glowCol.b, 0.75f);
            fsr.sortingOrder = 6;
        }

        private void BuildCyberCityBackground()
        {
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);
            Color cyberMag = new Color(0.90f, 0.22f, 0.98f);
            Color cyberFog = new Color(0.05f, 0.14f, 0.28f, 0.24f);
            if (ArenaVisualCraft.TryMountPanoramicArtBackdrop(_arenaRoot, 4, arenaWidth, groundY, cyberFog))
            {
                ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(_arenaRoot, 4, arenaWidth, groundY, neonCyan, cyberMag, cyberFog);
                return;
            }

            GameObject sky = new GameObject("CyberNightSky");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(150f, 19f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.06f, 0.03f, 0.16f, 0.99f);
            ssr.sortingOrder = -16;

            float[] megaX = { -17.2f, -13.8f, -10.4f, -7.0f, -3.5f, 0f, 3.5f, 7.0f, 10.4f, 13.8f, 17.2f };
            float[] megaH = { 13.5f, 16.8f, 14.2f, 18.2f, 15.0f, 19.2f, 14.8f, 17.8f, 13.8f, 16.4f, 13.2f };
            for (int m = 0; m < megaX.Length; m++)
            {
                GameObject mega = new GameObject($"DistantCyberMegastructure_{m}");
                mega.transform.SetParent(_arenaRoot, false);
                mega.transform.position = new Vector3(megaX[m], groundY + megaH[m] * 0.42f, 14.8f);
                mega.transform.localScale = new Vector3(8.2f, megaH[m] / 0.32f, 1f);
                var msr = mega.AddComponent<SpriteRenderer>();
                msr.sprite = ProceduralSprites.GetSolidSquare(32);
                msr.color = new Color(0.05f, 0.06f, 0.15f, 0.84f);
                msr.sortingOrder = -15;

                GameObject spireCap = new GameObject("MegaCrownSpire");
                spireCap.transform.SetParent(_arenaRoot, false);
                spireCap.transform.position = new Vector3(megaX[m], groundY + megaH[m] * 0.92f, 14.8f);
                spireCap.transform.localScale = new Vector3(3.8f, 5.5f, 1f);
                var scsr = spireCap.AddComponent<SpriteRenderer>();
                scsr.sprite = ProceduralSprites.GetSolidSquare(32);
                scsr.color = new Color(0.07f, 0.09f, 0.20f, 0.80f);
                scsr.sortingOrder = -15;

                GameObject dataStrip = new GameObject("MegaNeonDataStrip");
                dataStrip.transform.SetParent(_arenaRoot, false);
                dataStrip.transform.position = new Vector3(megaX[m], groundY + megaH[m] * 0.52f, 14.7f);
                dataStrip.transform.localScale = new Vector3(0.32f, (megaH[m] * 0.62f) / 0.32f, 1f);
                var dssr = dataStrip.AddComponent<SpriteRenderer>();
                dssr.sprite = ProceduralSprites.GetSolidSquare(32);
                dssr.color = (m % 2 == 0)
                    ? new Color(0f, 0.88f, 1f, 0.28f)
                    : new Color(1f, 0.22f, 0.72f, 0.26f);
                dssr.sortingOrder = -15;
            }

            GameObject horizonHaze = new GameObject("CyberHorizonHaze");
            horizonHaze.transform.SetParent(_arenaRoot, false);
            horizonHaze.transform.position = new Vector3(0, -0.8f, 14.5f);
            horizonHaze.transform.localScale = new Vector3(150f, 9.5f, 1f);
            var hhsr = horizonHaze.AddComponent<SpriteRenderer>();
            hhsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            hhsr.color = new Color(0.24f, 0.08f, 0.38f, 0.48f);
            hhsr.sortingOrder = -14;

            for (int i = 0; i < 7; i++)
            {
                float gridY = -3.8f + i * 1.1f;
                GameObject horizonLine = new GameObject($"HorizonGrid_{i}");
                horizonLine.transform.SetParent(_arenaRoot, false);
                horizonLine.transform.position = new Vector3(0, gridY, 14f);
                horizonLine.transform.localScale = new Vector3(145f, 0.16f, 1f);
                var hlsr = horizonLine.AddComponent<SpriteRenderer>();
                hlsr.sprite = ProceduralSprites.GetSolidSquare(32);
                hlsr.color = new Color(0.1f, 0.65f, 0.95f, 0.20f + i * 0.03f);
                hlsr.sortingOrder = -14;
            }

            GameObject trafficRoot = new GameObject("CyberHoverTrafficSystem");
            trafficRoot.transform.SetParent(_arenaRoot, false);
            trafficRoot.transform.position = new Vector3(0, 0, 13.2f);

            int carCount = 14;
            Transform[] cars = new Transform[carCount];
            float[] carSpeeds = new float[carCount];
            float[] carY = new float[carCount];
            float[] highwayY = { 0.4f, 2.3f, 4.4f, 6.5f };

            for (int c = 0; c < carCount; c++)
            {
                int lane = c % highwayY.Length;
                bool goRight = (lane % 2 == 0);
                float dir = goRight ? 1f : -1f;

                GameObject car = new GameObject($"HoverTrafficCar_{c}");
                car.transform.SetParent(trafficRoot.transform, false);
                float startX = -20f + (c * 3.1f) % 40f;
                float yPos = highwayY[lane] + ((c % 3) - 1) * 0.28f;
                car.transform.localPosition = new Vector3(startX, yPos, 0f);

                GameObject trail = new GameObject("LightStreakTrail");
                trail.transform.SetParent(car.transform, false);
                trail.transform.localScale = new Vector3(goRight ? 1.45f : 1.15f, 0.07f, 1f);
                var tsr = trail.AddComponent<SpriteRenderer>();
                tsr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 8);
                tsr.color = goRight
                    ? new Color(0.10f, 0.92f, 1.00f, 0.58f)
                    : new Color(1.00f, 0.22f, 0.58f, 0.55f);
                tsr.sortingOrder = (lane < 2) ? -13 : -12;

                GameObject headLight = new GameObject("HoverHeadlight");
                headLight.transform.SetParent(car.transform, false);
                headLight.transform.localPosition = new Vector3(dir * 0.72f, 0f, 0f);
                headLight.transform.localScale = new Vector3(0.45f, 0.22f, 1f);
                var hlsr = headLight.AddComponent<SpriteRenderer>();
                hlsr.sprite = ProceduralSprites.GetGlowHalo(128);
                hlsr.color = new Color(1f, 0.96f, 0.82f, 0.85f);
                hlsr.sortingOrder = (lane < 2) ? -13 : -12;

                cars[c] = car.transform;
                carSpeeds[c] = dir * (2.8f + (c % 4) * 0.95f);
                carY[c] = yPos;
            }

            var trafficAnim = trafficRoot.AddComponent<CyberHoverTrafficAnimator>();
            trafficAnim.vehicles = cars;
            trafficAnim.speeds = carSpeeds;
            trafficAnim.laneY = carY;
            trafficAnim.wrapHalfWidth = 21.5f;

            BuildSearchlight("Searchlight_0", -13.5f, -1.0f, 20f, 0.38f, new Color(0f, 0.9f, 1f, 0.18f), 0f);
            BuildSearchlight("Searchlight_1", -5.0f, -1.0f, -18f, 0.45f, new Color(1f, 0.2f, 0.7f, 0.16f), 1.8f);
            BuildSearchlight("Searchlight_2", 5.0f, -1.0f, 16f, 0.42f, new Color(0f, 0.85f, 1f, 0.18f), 3.2f);
            BuildSearchlight("Searchlight_3", 13.5f, -1.0f, -22f, 0.39f, new Color(0.85f, 0.2f, 1f, 0.16f), 4.6f);

            float[] towerX = { -16f, -12.5f, -8.5f, -4.5f, 0f, 4.5f, 8.5f, 12.5f, 16f };
            float[] towerHeights = { 10.5f, 14.8f, 11.5f, 16.2f, 12.8f, 15.6f, 11.2f, 14.6f, 10.2f };
            float[] towerWidths = { 3.4f, 4.2f, 3.6f, 4.6f, 4.0f, 4.4f, 3.6f, 4.2f, 3.2f };

            Color[] themeColors = new Color[]
            {
                new Color(0f, 0.95f, 1f),
                new Color(1f, 0.25f, 0.65f),
                new Color(0.2f, 0.85f, 1f),
                new Color(1f, 0.85f, 0.25f),
                new Color(0.8f, 0.25f, 1f)
            };

            for (int i = 0; i < towerX.Length; i++)
            {
                BuildCyberTower(
                    $"Skyscraper_{i}",
                    towerX[i],
                    -4.5f + towerHeights[i] * 0.5f,
                    towerWidths[i],
                    towerHeights[i],
                    themeColors[i % themeColors.Length],
                    i
                );
            }
        }

        private void BuildSearchlight(string name, float x, float y, float baseAngle, float speed, Color beamColor, float phase)
        {
            GameObject lightRoot = new GameObject(name);
            lightRoot.transform.SetParent(_arenaRoot, false);
            lightRoot.transform.position = new Vector3(x, y, 13.5f);

            GameObject beam = new GameObject("BeamCone");
            beam.transform.SetParent(lightRoot.transform, false);
            beam.transform.localPosition = new Vector3(0, 9f, 0);
            beam.transform.localScale = new Vector3(2.8f, 18f, 1f);

            var bsr = beam.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            bsr.color = beamColor;
            bsr.sortingOrder = -14;

            var sl = lightRoot.AddComponent<SkySearchlight>();
            sl.baseAngle = baseAngle;
            sl.sweepSpeed = speed;
            sl.phase = phase;
            sl.sweepAngle = 20f;
        }

        private void BuildCyberTower(string name, float x, float y, float w, float h, Color accentCol, int seed)
        {
            GameObject tower = new GameObject(name);
            tower.transform.SetParent(_arenaRoot, false);
            tower.transform.position = new Vector3(x, y, 12f);
            tower.transform.localScale = new Vector3(w, h, 1f);

            var sr = tower.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.08f, 0.10f, 0.16f, 0.96f);
            sr.sortingOrder = -11;

            GameObject colLeft = new GameObject("PillarBorderLeft");
            colLeft.transform.SetParent(tower.transform, false);
            colLeft.transform.localPosition = new Vector3(-0.485f, 0, 0);
            colLeft.transform.localScale = new Vector3(0.045f, 1.0f, 1f);
            var clsr = colLeft.AddComponent<SpriteRenderer>();
            clsr.sprite = ProceduralSprites.GetSolidSquare(32);
            clsr.color = accentCol * 0.9f;
            clsr.sortingOrder = -9;

            GameObject colRight = new GameObject("PillarBorderRight");
            colRight.transform.SetParent(tower.transform, false);
            colRight.transform.localPosition = new Vector3(0.485f, 0, 0);
            colRight.transform.localScale = new Vector3(0.045f, 1.0f, 1f);
            var crsr = colRight.AddComponent<SpriteRenderer>();
            crsr.sprite = ProceduralSprites.GetSolidSquare(32);
            crsr.color = accentCol * 0.9f;
            crsr.sortingOrder = -9;

            GameObject penthouse = new GameObject("PenthouseTier");
            penthouse.transform.SetParent(tower.transform, false);
            penthouse.transform.localPosition = new Vector3(0, 0.535f, 0);
            penthouse.transform.localScale = new Vector3(0.68f, 0.08f, 1f);
            var psr = penthouse.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 4);
            psr.color = new Color(0.12f, 0.16f, 0.24f);
            psr.sortingOrder = -10;

            GameObject roofTrim = new GameObject("RoofNeonEdge");
            roofTrim.transform.SetParent(penthouse.transform, false);
            roofTrim.transform.localPosition = new Vector3(0, 0.44f, 0);
            roofTrim.transform.localScale = new Vector3(0.96f, 0.22f, 1f);
            var rtsr = roofTrim.AddComponent<SpriteRenderer>();
            rtsr.sprite = ProceduralSprites.GetSolidSquare(32);
            rtsr.color = Color.Lerp(accentCol, Color.white, 0.5f);
            rtsr.sortingOrder = -9;

            GameObject roofAntenna = new GameObject("RooftopAntenna");
            roofAntenna.transform.SetParent(penthouse.transform, false);
            roofAntenna.transform.localPosition = new Vector3(0, 0.95f, 0);
            roofAntenna.transform.localScale = new Vector3(0.06f, 1.1f, 1f);
            var asr = roofAntenna.AddComponent<SpriteRenderer>();
            asr.sprite = ProceduralSprites.GetSolidSquare(32);
            asr.color = new Color(0.25f, 0.32f, 0.45f);
            asr.sortingOrder = -9;

            GameObject beacon = new GameObject("BeaconLight");
            beacon.transform.SetParent(roofAntenna.transform, false);
            beacon.transform.localPosition = new Vector3(0, 0.5f, 0);
            beacon.transform.localScale = new Vector3(4.5f, 0.28f, 1f);
            var bsr = beacon.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetCircle(64);
            bsr.color = accentCol;
            bsr.sortingOrder = -8;

            GameObject beaconHalo = new GameObject("BeaconHalo");
            beaconHalo.transform.SetParent(beacon.transform, false);
            beaconHalo.transform.localScale = Vector3.one * 2.5f;
            var bhsr = beaconHalo.AddComponent<SpriteRenderer>();
            bhsr.sprite = ProceduralSprites.GetGlowHalo(128);
            bhsr.color = new Color(accentCol.r, accentCol.g, accentCol.b, 0.65f);
            bhsr.sortingOrder = -9;

            if (seed % 2 == 1)
            {
                GameObject billboard = new GameObject("HoloBillboard");
                billboard.transform.SetParent(tower.transform, false);
                billboard.transform.localPosition = new Vector3(0, 0.18f, 0);
                billboard.transform.localScale = new Vector3(0.65f, 0.16f, 1f);
                var bbsr = billboard.AddComponent<SpriteRenderer>();
                bbsr.sprite = ProceduralSprites.GetRoundedRect(128, 64, 8);
                bbsr.color = new Color(accentCol.r * 0.35f, accentCol.g * 0.35f, accentCol.b * 0.35f, 0.85f);
                bbsr.sortingOrder = -9;

                GameObject holoLogo = new GameObject("HoloLogo");
                holoLogo.transform.SetParent(billboard.transform, false);
                holoLogo.transform.localScale = Vector3.one * 0.62f;
                var hlsr = holoLogo.AddComponent<SpriteRenderer>();
                hlsr.sprite = (seed % 3 == 0) ? ProceduralSprites.GetDiamondStar(64) : ProceduralSprites.GetRing(128, 0.18f);
                hlsr.color = Color.Lerp(accentCol, Color.white, 0.6f);
                hlsr.sortingOrder = -8;
            }

            GameObject conduit = new GameObject("PowerConduit");
            conduit.transform.SetParent(tower.transform, false);
            conduit.transform.localPosition = new Vector3((seed % 2 == 0) ? 0f : -0.22f, -0.05f, 0);
            conduit.transform.localScale = new Vector3(0.04f, 0.78f, 1f);
            var cdsr = conduit.AddComponent<SpriteRenderer>();
            cdsr.sprite = ProceduralSprites.GetSolidSquare(32);
            cdsr.color = new Color(accentCol.r, accentCol.g, accentCol.b, 0.75f);
            cdsr.sortingOrder = -9;

            int rows = 7;
            int cols = 3;
            for (int r = 0; r < rows; r++)
            {
                GameObject floorBeam = new GameObject($"FloorBeam_{r}");
                floorBeam.transform.SetParent(tower.transform, false);
                floorBeam.transform.localPosition = new Vector3(0, -0.42f + r * 0.12f, 0);
                floorBeam.transform.localScale = new Vector3(0.92f, 0.015f, 1f);
                var fbsr = floorBeam.AddComponent<SpriteRenderer>();
                fbsr.sprite = ProceduralSprites.GetSolidSquare(32);
                fbsr.color = new Color(0.18f, 0.24f, 0.35f, 0.55f);
                fbsr.sortingOrder = -10;

                for (int c = 0; c < cols; c++)
                {
                    if (((seed * 5 + r * 3 + c * 7) % 5) == 0) continue;

                    GameObject win = new GameObject($"Win_{r}_{c}");
                    win.transform.SetParent(tower.transform, false);
                    float wx = -0.3f + c * 0.3f;
                    float wy = -0.38f + r * 0.12f;
                    win.transform.localPosition = new Vector3(wx, wy, 0);
                    win.transform.localScale = new Vector3(0.22f, 0.065f, 1f);
                    var wsr = win.AddComponent<SpriteRenderer>();
                    wsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    Color wc = ((r + c) % 2 == 0) ? accentCol : new Color(1f, 0.88f, 0.35f);
                    wc.a = 0.65f + ((r + c + seed) % 3) * 0.12f;
                    wsr.color = wc;
                    wsr.sortingOrder = -9;
                }
            }
        }

        private void BuildAncientTempleArena()
        {
            _shrinePosition = new Vector2(0f, 4.65f);

            BuildTempleGround();
            BuildSubtleEdgeMarker("TempleEdgeLeft", -arenaWidth * 0.5f + 0.08f, new Color(1f, 0.42f, 0.22f));
            BuildSubtleEdgeMarker("TempleEdgeRight", arenaWidth * 0.5f - 0.08f, new Color(1f, 0.42f, 0.22f));

            BuildTempleWoodPlatform("TemplePlat_LowLeft", -9.5f, -1.35f, 5.4f, 0.44f);
            BuildTempleWoodPlatform("TemplePlat_LowRight", 9.5f, -1.35f, 5.4f, 0.44f);
            BuildTempleWoodPlatform("TemplePlat_MidLeft", -4.8f, 1.25f, 4.8f, 0.44f);
            BuildTempleWoodPlatform("TemplePlat_MidRight", 4.8f, 1.25f, 4.8f, 0.44f);
            BuildTempleWoodPlatform("TemplePlat_BloodAltarApex", 0f, 3.55f, 5.8f, 0.46f);

            BuildBloodMoonShrineOrb(_shrinePosition);
            BuildAncientTempleBackground();

            GameObject sakuraDriftObj = new GameObject("SakuraPetalDrift");
            sakuraDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = sakuraDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 1;
            drift.bitCount = 56;
        }

        private void BuildTempleGround()
        {
            GameObject ground = new GameObject("TempleGroundPlatform");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);

            GameObject subFloor = new GameObject("TempleDeepStoneFoundation");
            subFloor.transform.SetParent(_arenaRoot, false);
            subFloor.transform.position = new Vector3(0f, groundY - 7.3f, 0f);
            var sfsr = subFloor.AddComponent<SpriteRenderer>();
            Sprite skySub = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.05f, 0.015f, 0.02f),
                new Color(0.11f, 0.04f, 0.045f),
                new Color(0.20f, 0.09f, 0.08f),
                "temple_subfloor");
            sfsr.sprite = skySub;
            sfsr.color = Color.white;
            sfsr.sortingOrder = 1;
            SetSpriteWorldSize(subFloor, skySub, 90f, 16.0f);

            GameObject woodDeck = new GameObject("DojoWoodFloorDeck");
            woodDeck.transform.SetParent(_arenaRoot, false);
            woodDeck.transform.position = new Vector3(0f, groundY + 0.42f, 0f);
            var wdsr = woodDeck.AddComponent<SpriteRenderer>();
            wdsr.sprite = sq;
            wdsr.color = new Color(0.32f, 0.11f, 0.08f, 1f);
            wdsr.sortingOrder = 2;
            SetSpriteWorldSize(woodDeck, sq, 88f, 0.56f);

            GameObject deckUnderShadow = new GameObject("DojoDeckUnderTrim");
            deckUnderShadow.transform.SetParent(_arenaRoot, false);
            deckUnderShadow.transform.position = new Vector3(0f, groundY + 0.10f, 0f);
            var dusr = deckUnderShadow.AddComponent<SpriteRenderer>();
            dusr.sprite = sq;
            dusr.color = new Color(0.14f, 0.04f, 0.04f, 1f);
            dusr.sortingOrder = 3;
            SetSpriteWorldSize(deckUnderShadow, sq, 88f, 0.14f);

            GameObject cedarSurface = new GameObject("WarmCedarTopTrim");
            cedarSurface.transform.SetParent(_arenaRoot, false);
            cedarSurface.transform.position = new Vector3(0f, groundY + 0.68f, 0f);
            var gtsr = cedarSurface.AddComponent<SpriteRenderer>();
            gtsr.sprite = sq;
            gtsr.color = new Color(0.76f, 0.48f, 0.22f, 0.96f);
            gtsr.sortingOrder = 4;
            SetSpriteWorldSize(cedarSurface, sq, 88f, 0.08f);

            GameObject altarZoneFloor = new GameObject("BloodMoonAltarMat");
            altarZoneFloor.transform.SetParent(_arenaRoot, false);
            altarZoneFloor.transform.position = new Vector3(0, groundY + 0.70f, 0);
            var azsr = altarZoneFloor.AddComponent<SpriteRenderer>();
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);
            azsr.sprite = rr;
            azsr.color = new Color(0.88f, 0.16f, 0.14f, 0.98f);
            azsr.sortingOrder = 5;
            SetSpriteWorldSize(altarZoneFloor, rr, 10.1f, 0.16f);

            for (int m = -2; m <= 2; m++)
            {
                GameObject mistPuff = new GameObject($"GroundBloodMist_{m}");
                mistPuff.transform.SetParent(_arenaRoot, false);
                mistPuff.transform.position = new Vector3(m * 2.2f, groundY + 1.05f, 0);
                mistPuff.transform.localScale = new Vector3(3.4f, 1.15f, 1f);
                var mpsr = mistPuff.AddComponent<SpriteRenderer>();
                mpsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                mpsr.color = new Color(0.95f, 0.20f, 0.16f, 0.28f);
                mpsr.sortingOrder = 2;
            }

            BuildBloodMoonCageZone();

            BuildStoneLanternPillar("AltarPillar_Left", -5.0f, groundY + 0.7f);
            BuildStoneLanternPillar("AltarPillar_Right", 5.0f, groundY + 0.7f);
            BuildStoneLanternPillar("OuterLantern_Left", -12.5f, groundY + 0.7f);
            BuildStoneLanternPillar("OuterLantern_Right", 12.5f, groundY + 0.7f);

            for (float px = -24f; px <= 24f; px += 2.0f)
            {
                GameObject plankSeam = new GameObject($"WoodPlankSeam_{px}");
                plankSeam.transform.SetParent(_arenaRoot, false);
                plankSeam.transform.position = new Vector3(px, groundY + 0.42f, 0);
                var pssr = plankSeam.AddComponent<SpriteRenderer>();
                pssr.sprite = sq;
                pssr.color = new Color(0.14f, 0.04f, 0.04f, 0.65f);
                pssr.sortingOrder = 3;
                SetSpriteWorldSize(plankSeam, sq, 0.04f, 0.50f);
            }
        }

        private void BuildBloodMoonCageZone()
        {
            GameObject cageRoot = new GameObject("BloodMoonSpiritCage");
            cageRoot.transform.SetParent(_arenaRoot, false);
            cageRoot.transform.position = Vector3.zero;

            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);

            float floorTopY = groundY + 0.72f;
            float cageH = 18.5f;
            float cageMidY = floorTopY + cageH * 0.5f;

            GameObject innerField = new GameObject("BloodCageInnerField");
            innerField.transform.SetParent(cageRoot.transform, false);
            innerField.transform.position = new Vector3(0f, cageMidY, 0f);
            var ifsr = innerField.AddComponent<SpriteRenderer>();
            ifsr.sprite = upFade;
            ifsr.color = new Color(0.95f, 0.34f, 0.28f, 0.15f);
            ifsr.sortingOrder = 1;
            SetSpriteWorldSize(innerField, upFade, 10.0f, cageH);

            GameObject floorAura = new GameObject("BloodCageFloorGlow");
            floorAura.transform.SetParent(cageRoot.transform, false);
            floorAura.transform.position = new Vector3(0f, floorTopY + 1.5f, 0f);
            var fasr = floorAura.AddComponent<SpriteRenderer>();
            fasr.sprite = upFade;
            fasr.color = new Color(0.96f, 0.36f, 0.28f, 0.13f);
            fasr.sortingOrder = 2;
            SetSpriteWorldSize(floorAura, upFade, 10.0f, 3.0f);

            var cageAnim = cageRoot.AddComponent<BloodMoonCageAnimator>();
            cageAnim.curtainRenderers = null;
            cageAnim.coreLineRenderers = null;
            cageAnim.innerFieldRenderer = ifsr;
            cageAnim.floorAuraRenderer = fasr;
            _bloodMoonCage = cageAnim;
        }

        private void BuildStoneLanternPillar(string name, float x, float baseY)
        {
            GameObject lantern = new GameObject(name);
            lantern.transform.SetParent(_arenaRoot, false);
            lantern.transform.position = new Vector3(x, baseY + 0.85f, 0);

            GameObject basePedestal = new GameObject("StonePedestal");
            basePedestal.transform.SetParent(lantern.transform, false);
            basePedestal.transform.localPosition = new Vector3(0, -0.65f, 0);
            basePedestal.transform.localScale = new Vector3(0.75f, 0.32f, 1f);
            var bpsr = basePedestal.AddComponent<SpriteRenderer>();
            bpsr.sprite = ProceduralSprites.GetOrganicRockBoulder(128, 48, 3);
            bpsr.color = new Color(0.38f, 0.34f, 0.32f);
            bpsr.sortingOrder = 3;

            GameObject post = new GameObject("StonePost");
            post.transform.SetParent(lantern.transform, false);
            post.transform.localPosition = new Vector3(0, -0.05f, 0);
            post.transform.localScale = new Vector3(0.32f, 1.25f, 1f);
            var psr = post.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetRoundedRect(32, 64, 4);
            psr.color = new Color(0.42f, 0.38f, 0.36f);
            psr.sortingOrder = 3;

            GameObject chamber = new GameObject("CandleChamber");
            chamber.transform.SetParent(lantern.transform, false);
            chamber.transform.localPosition = new Vector3(0, 0.62f, 0);
            chamber.transform.localScale = new Vector3(0.54f, 0.48f, 1f);
            var chsr = chamber.AddComponent<SpriteRenderer>();
            chsr.sprite = ProceduralSprites.GetRoundedRect(64, 64, 6);
            chsr.color = new Color(1f, 0.72f, 0.28f, 0.95f);
            chsr.sortingOrder = 4;

            GameObject halo = new GameObject("WarmCandleHalo");
            halo.transform.SetParent(chamber.transform, false);
            halo.transform.localScale = Vector3.one * 3.8f;
            var hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetGlowHalo(128);
            hsr.color = new Color(1f, 0.48f, 0.16f, 0.42f);
            hsr.sortingOrder = 3;

            GameObject cap = new GameObject("CurvedStoneRoofCap");
            cap.transform.SetParent(lantern.transform, false);
            cap.transform.localPosition = new Vector3(0, 0.96f, 0);
            cap.transform.localScale = new Vector3(0.62f, 0.52f, 1f);
            var csr = cap.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetCurvedTempleRoof(256, 96);
            csr.color = new Color(0.48f, 0.42f, 0.40f);
            csr.sortingOrder = 5;
        }

        private void BuildTempleWoodPlatform(string name, float x, float y, float width, float height)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(_arenaRoot, false);
            plat.transform.position = new Vector3(x, y, 0);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.usedByEffector = true;

            var effector = plat.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideBounce = false;
            effector.useSideFriction = false;

            oneWayPlatforms.Add(col);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);

            GameObject contrastShadow = new GameObject("PlatformSeparationShadow");
            contrastShadow.transform.SetParent(plat.transform, false);
            contrastShadow.transform.localPosition = new Vector3(0, -0.08f, 0);
            var cssr = contrastShadow.AddComponent<SpriteRenderer>();
            cssr.sprite = rr;
            cssr.color = new Color(0.03f, 0.01f, 0.02f, 0.72f);
            cssr.sortingOrder = 5;
            SetSpriteWorldSize(contrastShadow, rr, width + 0.25f, height + 0.28f);

            GameObject mainBeam = new GameObject("DarkCedarBeam");
            mainBeam.transform.SetParent(plat.transform, false);
            var sr = mainBeam.AddComponent<SpriteRenderer>();
            sr.sprite = rr;
            sr.color = new Color(0.20f, 0.06f, 0.05f, 1f);
            sr.sortingOrder = 7;
            SetSpriteWorldSize(mainBeam, rr, width, height);

            GameObject vermilionBand = new GameObject("LacqueredVermilionBeam");
            vermilionBand.transform.SetParent(plat.transform, false);
            vermilionBand.transform.localPosition = new Vector3(0, 0.02f, 0);
            var vbsr = vermilionBand.AddComponent<SpriteRenderer>();
            vbsr.sprite = sq;
            vbsr.color = new Color(0.66f, 0.14f, 0.11f, 1f);
            vbsr.sortingOrder = 8;
            SetSpriteWorldSize(vermilionBand, sq, width - 0.24f, height * 0.42f);

            float[] bx = { -width * 0.34f, 0f, width * 0.34f };
            for (int b = 0; b < bx.Length; b++)
            {
                GameObject bracket = new GameObject($"TokyoTimberBracket_{b}");
                bracket.transform.SetParent(plat.transform, false);
                bracket.transform.localPosition = new Vector3(bx[b], -height * 0.62f, 0);
                var brsr = bracket.AddComponent<SpriteRenderer>();
                brsr.sprite = rr;
                brsr.color = new Color(0.24f, 0.065f, 0.05f, 1f);
                brsr.sortingOrder = 6;
                SetSpriteWorldSize(bracket, rr, 0.56f, 0.24f);

                GameObject goldPin = new GameObject("BracketGoldStud");
                goldPin.transform.SetParent(plat.transform, false);
                goldPin.transform.localPosition = new Vector3(bx[b], -height * 0.58f, 0);
                var gpsr = goldPin.AddComponent<SpriteRenderer>();
                gpsr.sprite = sq;
                gpsr.color = new Color(0.94f, 0.74f, 0.26f, 1f);
                gpsr.sortingOrder = 7;
                SetSpriteWorldSize(goldPin, sq, 0.14f, 0.08f);
            }

            GameObject topWoodDeck = new GameObject("PolishedCedarWalkableDeck");
            topWoodDeck.transform.SetParent(plat.transform, false);
            topWoodDeck.transform.localPosition = new Vector3(0, height * 0.38f, 0);
            var tgsr = topWoodDeck.AddComponent<SpriteRenderer>();
            tgsr.sprite = rr;
            tgsr.color = new Color(0.88f, 0.64f, 0.26f, 1f);
            tgsr.sortingOrder = 8;
            SetSpriteWorldSize(topWoodDeck, rr, width + 0.12f, 0.14f);

            GameObject goldTopEdge = new GameObject("LuminousGoldWalkwayTrim");
            goldTopEdge.transform.SetParent(plat.transform, false);
            goldTopEdge.transform.localPosition = new Vector3(0, height * 0.48f, 0);
            var gtesr = goldTopEdge.AddComponent<SpriteRenderer>();
            gtesr.sprite = sq;
            gtesr.color = new Color(1.00f, 0.92f, 0.52f, 1f);
            gtesr.sortingOrder = 9;
            SetSpriteWorldSize(goldTopEdge, sq, width + 0.06f, 0.05f);

            float[] endX = { -width * 0.48f, width * 0.48f };
            for (int e = 0; e < 2; e++)
            {
                GameObject endCap = new GameObject($"BrassBeamEndCap_{e}");
                endCap.transform.SetParent(plat.transform, false);
                endCap.transform.localPosition = new Vector3(endX[e], 0.04f, 0);
                var ecsr = endCap.AddComponent<SpriteRenderer>();
                ecsr.sprite = sq;
                ecsr.color = new Color(0.95f, 0.78f, 0.30f, 1f);
                ecsr.sortingOrder = 9;
                SetSpriteWorldSize(endCap, sq, 0.14f, height * 0.88f);
            }

            BuildHangingTempleLantern(plat.transform, new Vector3(-width * 0.42f, -height * 0.48f, 0), x * 0.5f);
            BuildHangingTempleLantern(plat.transform, new Vector3(width * 0.42f, -height * 0.48f, 0), x * 0.5f + 1.4f);
        }

        private void BuildHangingTempleLantern(Transform parent, Vector3 localMountPos, float phase)
        {
            GameObject pivot = new GameObject("HangingLanternPivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localMountPos;

            Sprite lanternSprite = ProceduralSprites.GetLantern(48, 64);
            GameObject body = new GameObject("TraditionalPaperLantern");
            body.transform.SetParent(pivot.transform, false);
            body.transform.localPosition = new Vector3(0, -0.34f, 0);
            var bsr = body.AddComponent<SpriteRenderer>();
            bsr.sprite = lanternSprite;
            bsr.color = Color.white;
            bsr.sortingOrder = 7;
            SetSpriteWorldSize(body, lanternSprite, 0.38f, 0.52f);

            GameObject halo = new GameObject("LanternCandleHalo");
            halo.transform.SetParent(pivot.transform, false);
            halo.transform.localPosition = new Vector3(0, -0.34f, 0);
            var hsr = halo.AddComponent<SpriteRenderer>();
            Sprite haloSprite = ProceduralSprites.GetGlowHalo(128);
            hsr.sprite = haloSprite;
            hsr.color = new Color(1f, 0.45f, 0.15f, 0.36f);
            hsr.sortingOrder = 6;
            SetSpriteWorldSize(halo, haloSprite, 1.35f, 1.35f);

            var sway = pivot.AddComponent<TempleLanternSway>();
            sway.phase = phase;
            sway.swayAngle = 6.5f;
            sway.swaySpeed = 2.1f;
            sway.candleHalo = hsr;
            sway.baseAlpha = 0.36f;
        }

        private void BuildBloodMoonShrineOrb(Vector2 pos)
        {
            GameObject core = new GameObject("BloodMoonAltarRelic");
            core.transform.SetParent(_arenaRoot, false);
            core.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject aura = new GameObject("BloodRelicWarmAura");
            aura.transform.SetParent(core.transform, false);
            aura.transform.localScale = Vector3.one * 3.2f;
            _shrineAuraRenderer = aura.AddComponent<SpriteRenderer>();
            _shrineAuraRenderer.sprite = ProceduralSprites.GetGlowHalo(128);
            _shrineAuraRenderer.color = new Color(1f, 0.32f, 0.15f, 0.38f);
            _shrineAuraRenderer.sortingOrder = 4;

            GameObject taijiRelic = new GameObject("SacredTaijiEmblem");
            taijiRelic.transform.SetParent(core.transform, false);
            taijiRelic.transform.localScale = Vector3.one * 0.92f;
            var csr = taijiRelic.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetTaijiSymbol(128);
            csr.color = new Color(1f, 0.78f, 0.28f, 0.95f);
            csr.sortingOrder = 6;

            _shrineOrbTransform = taijiRelic.transform;
            _shrineOuterRingTransform = null;
        }

        private void BuildAncientTempleBackground()
        {
            Color bloodRed = new Color(0.92f, 0.14f, 0.22f);
            Color moonGold = new Color(1.00f, 0.48f, 0.28f);
            Color bloodFog = new Color(0.28f, 0.03f, 0.06f, 0.24f);
            if (ArenaVisualCraft.TryMountPanoramicArtBackdrop(_arenaRoot, 2, arenaWidth, groundY, bloodFog))
            {
                ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(_arenaRoot, 2, arenaWidth, groundY, bloodRed, moonGold, bloodFog);
                return;
            }

            BuildFullBleedSky(
                "BloodMoonNightSky",
                new Color(0.32f, 0.06f, 0.07f),
                new Color(0.16f, 0.025f, 0.045f),
                new Color(0.05f, 0.01f, 0.025f),
                "ancient_temple");

            GameObject farMountainBack = new GameObject("FarTempleMountainRange_Back");
            farMountainBack.transform.SetParent(_arenaRoot, false);
            farMountainBack.transform.position = new Vector3(0f, 1.4f, 14.8f);
            var fmbsr = farMountainBack.AddComponent<SpriteRenderer>();
            Sprite mtnBack = ProceduralSprites.GetLayeredMountainRange(320, 128, 4);
            fmbsr.sprite = mtnBack;
            fmbsr.color = new Color(0.24f, 0.055f, 0.075f, 0.78f);
            fmbsr.sortingOrder = -15;
            SetSpriteWorldSize(farMountainBack, mtnBack, 58f, 11.5f);

            GameObject crimsonMist = new GameObject("CrimsonHorizonMist");
            crimsonMist.transform.SetParent(_arenaRoot, false);
            crimsonMist.transform.position = new Vector3(0f, 0.5f, 14.5f);
            var cmsr = crimsonMist.AddComponent<SpriteRenderer>();
            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            cmsr.sprite = upFade;
            cmsr.color = new Color(0.56f, 0.10f, 0.10f, 0.42f);
            cmsr.sortingOrder = -15;
            SetSpriteWorldSize(crimsonMist, upFade, 90f, 11.5f);

            GameObject moonGlow = new GameObject("BloodMoonAtmosphericHalo");
            moonGlow.transform.SetParent(_arenaRoot, false);
            moonGlow.transform.position = new Vector3(0, 6.2f, 14f);
            moonGlow.transform.localScale = Vector3.one * 15.2f;
            var mgsr = moonGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = ProceduralSprites.GetGlowHalo(128);
            mgsr.color = new Color(0.88f, 0.18f, 0.12f, 0.42f);
            mgsr.sortingOrder = -14;

            GameObject bloodMoon = new GameObject("Realistic3DBloodMoon");
            bloodMoon.transform.SetParent(_arenaRoot, false);
            bloodMoon.transform.position = new Vector3(0, 6.2f, 13.8f);
            bloodMoon.transform.localScale = Vector3.one * 3.55f;
            var bmsr = bloodMoon.AddComponent<SpriteRenderer>();
            bmsr.sprite = ProceduralSprites.GetRealisticBloodMoon(256);
            bmsr.color = Color.white;
            bmsr.sortingOrder = -13;

            float[] cloudX = { -4.4f, 4.2f };
            float[] cloudY = { 7.1f, 4.8f };
            for (int c = 0; c < 2; c++)
            {
                GameObject moonCloud = new GameObject($"MoonNightCloud_{c}");
                moonCloud.transform.SetParent(_arenaRoot, false);
                moonCloud.transform.position = new Vector3(cloudX[c], cloudY[c], 13.5f);
                moonCloud.transform.localScale = new Vector3(6.2f, 1.35f, 1f);
                var mcsr = moonCloud.AddComponent<SpriteRenderer>();
                mcsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                mcsr.color = new Color(0.24f, 0.05f, 0.07f, 0.54f);
                mcsr.sortingOrder = -12;
            }

            float[] hillX = { -16.5f, 0f, 16.5f };
            float[] hillW = { 24f, 28f, 24f };
            float[] hillH = { 6.2f, 5.2f, 6.2f };
            for (int h = 0; h < 3; h++)
            {
                GameObject hill = new GameObject($"DistantTempleMountain_{h}");
                hill.transform.SetParent(_arenaRoot, false);
                hill.transform.position = new Vector3(hillX[h], groundY + hillH[h] * 0.45f, 13.3f);
                var hsr = hill.AddComponent<SpriteRenderer>();
                Sprite hSprite = ProceduralSprites.GetLayeredMountainRange(320, 128, h + 5);
                hsr.sprite = hSprite;
                hsr.color = new Color(0.11f, 0.025f, 0.038f, 0.96f);
                hsr.sortingOrder = -12;
                SetSpriteWorldSize(hill, hSprite, hillW[h], hillH[h]);

                GameObject pineRidge = new GameObject($"TemplePineForestSilhouette_{h}");
                pineRidge.transform.SetParent(_arenaRoot, false);
                pineRidge.transform.position = new Vector3(hillX[h], groundY + 1.55f, 13.1f);
                var prsr = pineRidge.AddComponent<SpriteRenderer>();
                Sprite pineSprite = ProceduralSprites.GetPineForestSilhouette(256, 96, h + 7);
                prsr.sprite = pineSprite;
                prsr.color = new Color(0.14f, 0.035f, 0.055f, 0.92f);
                prsr.sortingOrder = -12;
                SetSpriteWorldSize(pineRidge, pineSprite, 20f, 2.8f);
            }

            GameObject skyLanternRoot = new GameObject("TempleSkyLanternSystem");
            skyLanternRoot.transform.SetParent(_arenaRoot, false);
            skyLanternRoot.transform.position = new Vector3(0f, 0f, 12.8f);

            int lanternCount = 14;
            Transform[] skyLanterns = new Transform[lanternCount];
            SpriteRenderer[] skyHalos = new SpriteRenderer[lanternCount];
            float[] lanternBaseX = new float[lanternCount];
            float[] lanternSpeeds = new float[lanternCount];
            float[] lanternPhases = new float[lanternCount];

            for (int k = 0; k < lanternCount; k++)
            {
                GameObject slObj = new GameObject($"FloatingSkyLantern_{k}");
                slObj.transform.SetParent(skyLanternRoot.transform, false);
                float lx = -17.5f + k * 2.68f;
                float ly = -2.2f + ((k * 3.7f) % 12.5f);
                slObj.transform.localPosition = new Vector3(lx, ly, 0f);
                float depthScale = (k % 3 == 0) ? 0.52f : ((k % 3 == 1) ? 0.36f : 0.26f);
                slObj.transform.localScale = Vector3.one * depthScale;

                var lBodySr = slObj.AddComponent<SpriteRenderer>();
                lBodySr.sprite = ProceduralSprites.GetLantern(48, 64);
                lBodySr.color = new Color(1f, 0.85f, 0.65f, 0.88f);
                lBodySr.sortingOrder = -12;

                GameObject slHalo = new GameObject("SkyLanternWarmGlow");
                slHalo.transform.SetParent(slObj.transform, false);
                slHalo.transform.localScale = Vector3.one * 2.5f;
                var slHsr = slHalo.AddComponent<SpriteRenderer>();
                slHsr.sprite = ProceduralSprites.GetGlowHalo(128);
                slHsr.color = new Color(1f, 0.42f, 0.12f, 0.36f);
                slHsr.sortingOrder = -12;

                skyLanterns[k] = slObj.transform;
                skyHalos[k] = slHsr;
                lanternBaseX[k] = lx;
                lanternSpeeds[k] = 0.42f + (k % 4) * 0.16f;
                lanternPhases[k] = k * 0.95f;
            }

            var lanternDrifter = skyLanternRoot.AddComponent<SkyLanternDrifter>();
            lanternDrifter.lanterns = skyLanterns;
            lanternDrifter.glowRenderers = skyHalos;
            lanternDrifter.baseX = lanternBaseX;
            lanternDrifter.riseSpeeds = lanternSpeeds;
            lanternDrifter.phases = lanternPhases;
            lanternDrifter.bottomY = -2.8f;
            lanternDrifter.topY = 11.5f;

            BuildGrandAncientPagoda("CentralGrandTempleHall", 0f, groundY + 0.68f, 11.4f, 11.4f, 4, true);
            BuildGrandAncientPagoda("LeftTemplePavilion", -9.6f, groundY + 0.68f, 5.0f, 8.4f, 3, false);
            BuildGrandAncientPagoda("RightTemplePavilion", 9.6f, groundY + 0.68f, 5.0f, 8.4f, 3, false);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite roofSprite = ProceduralSprites.GetCurvedTempleRoof(256, 96);
            for (float fx = -22f; fx <= 22f; fx += 2.6f)
            {
                if (Mathf.Abs(fx) < 5.1f) continue;
                GameObject wallSeg = new GameObject($"CourtyardWall_{fx}");
                wallSeg.transform.SetParent(_arenaRoot, false);
                wallSeg.transform.position = new Vector3(fx, groundY + 1.32f, 12.6f);
                var wssr = wallSeg.AddComponent<SpriteRenderer>();
                wssr.sprite = sq;
                wssr.color = new Color(0.20f, 0.06f, 0.07f, 0.95f);
                wssr.sortingOrder = -11;
                SetSpriteWorldSize(wallSeg, sq, 2.55f, 1.32f);

                GameObject wallTrim = new GameObject("CourtyardWallStoneTrim");
                wallTrim.transform.SetParent(_arenaRoot, false);
                wallTrim.transform.position = new Vector3(fx, groundY + 0.86f, 12.55f);
                var wtsr = wallTrim.AddComponent<SpriteRenderer>();
                wtsr.sprite = sq;
                wtsr.color = new Color(0.26f, 0.16f, 0.16f, 0.95f);
                wtsr.sortingOrder = -11;
                SetSpriteWorldSize(wallTrim, sq, 2.55f, 0.36f);

                GameObject wallRoof = new GameObject("CourtyardWallTile");
                wallRoof.transform.SetParent(_arenaRoot, false);
                wallRoof.transform.position = new Vector3(fx, groundY + 2.12f, 12.5f);
                var wrsr = wallRoof.AddComponent<SpriteRenderer>();
                wrsr.sprite = roofSprite;
                wrsr.color = new Color(0.38f, 0.14f, 0.14f, 0.95f);
                wrsr.sortingOrder = -10;
                SetSpriteWorldSize(wallRoof, roofSprite, 2.95f, 0.56f);
            }
        }

        private void BuildGrandAncientPagoda(string name, float x, float baseY, float width, float height, int tiers, bool isMainHall)
        {
            GameObject pagoda = new GameObject(name);
            pagoda.transform.SetParent(_arenaRoot, false);
            pagoda.transform.position = new Vector3(x, baseY, 12f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 4);
            Sprite shojiSprite = ProceduralSprites.GetRoundedRect(64, 64, 4);
            Sprite roofSprite = ProceduralSprites.GetCurvedTempleRoof(256, 96);

            float terraceH = isMainHall ? 1.15f : 0.85f;
            GameObject stoneTerrace = new GameObject("StoneTerraceBase");
            stoneTerrace.transform.SetParent(pagoda.transform, false);
            stoneTerrace.transform.localPosition = new Vector3(0f, terraceH * 0.5f, 0f);
            var stsr = stoneTerrace.AddComponent<SpriteRenderer>();
            stsr.sprite = rr;
            stsr.color = new Color(0.24f, 0.14f, 0.15f, 0.98f);
            stsr.sortingOrder = -11;
            SetSpriteWorldSize(stoneTerrace, rr, width * 1.06f, terraceH);

            GameObject terraceTop = new GameObject("StoneTerraceLedge");
            terraceTop.transform.SetParent(pagoda.transform, false);
            terraceTop.transform.localPosition = new Vector3(0f, terraceH, 0f);
            var ttsr = terraceTop.AddComponent<SpriteRenderer>();
            ttsr.sprite = sq;
            ttsr.color = new Color(0.36f, 0.22f, 0.20f, 0.98f);
            ttsr.sortingOrder = -10;
            SetSpriteWorldSize(terraceTop, sq, width * 1.12f, 0.18f);

            float usableH = height - terraceH;
            float tierH = usableH / tiers;

            for (int t = 0; t < tiers; t++)
            {
                float taper = isMainHall ? (1f - t * 0.19f) : (1f - t * 0.15f);
                float roofW = width * taper * 1.14f;
                float bodyW = width * taper * 0.76f;
                float bodyH = tierH * 0.98f;
                float tierBottomY = terraceH + t * tierH;
                float bodyCenterY = tierBottomY + bodyH * 0.5f;

                GameObject body = new GameObject($"HallWallBody_{t}");
                body.transform.SetParent(pagoda.transform, false);
                body.transform.localPosition = new Vector3(0f, bodyCenterY, 0f);
                var bsr = body.AddComponent<SpriteRenderer>();
                bsr.sprite = sq;
                bsr.color = isMainHall
                    ? new Color(0.23f, 0.055f, 0.07f, 0.98f)
                    : new Color(0.20f, 0.05f, 0.065f, 0.98f);
                bsr.sortingOrder = -11;
                SetSpriteWorldSize(body, sq, bodyW, bodyH);

                GameObject eaveShadow = new GameObject($"TierEaveBeam_{t}");
                eaveShadow.transform.SetParent(pagoda.transform, false);
                eaveShadow.transform.localPosition = new Vector3(0f, tierBottomY + bodyH - 0.12f, 0f);
                var esr = eaveShadow.AddComponent<SpriteRenderer>();
                esr.sprite = sq;
                esr.color = new Color(0.11f, 0.025f, 0.035f, 0.98f);
                esr.sortingOrder = -10;
                SetSpriteWorldSize(eaveShadow, sq, bodyW * 1.04f, 0.24f);

                GameObject balcony = new GameObject($"TierBalconyRail_{t}");
                balcony.transform.SetParent(pagoda.transform, false);
                balcony.transform.localPosition = new Vector3(0f, tierBottomY + 0.14f, 0f);
                var balsr = balcony.AddComponent<SpriteRenderer>();
                balsr.sprite = sq;
                balsr.color = new Color(0.46f, 0.10f, 0.09f, 0.96f);
                balsr.sortingOrder = -10;
                SetSpriteWorldSize(balcony, sq, bodyW * 1.08f, 0.22f);

                int colCount = isMainHall ? 5 : 4;
                for (int c = 0; c < colCount; c++)
                {
                    float frac = (colCount > 1) ? ((float)c / (colCount - 1) - 0.5f) : 0f;
                    float cx = frac * (bodyW * 0.88f);
                    GameObject colPillar = new GameObject($"VermilionColumn_{t}_{c}");
                    colPillar.transform.SetParent(pagoda.transform, false);
                    colPillar.transform.localPosition = new Vector3(cx, bodyCenterY, 0f);
                    var cpsr = colPillar.AddComponent<SpriteRenderer>();
                    cpsr.sprite = sq;
                    cpsr.color = new Color(0.56f, 0.12f, 0.10f, 0.96f);
                    cpsr.sortingOrder = -10;
                    SetSpriteWorldSize(colPillar, sq, isMainHall ? 0.26f : 0.20f, bodyH);
                }

                int shojiCount = isMainHall ? 3 : 2;
                float shojiW = (bodyW * 0.68f) / shojiCount;
                float shojiH = bodyH * 0.52f;
                for (int s = 0; s < shojiCount; s++)
                {
                    float sFrac = (shojiCount == 1) ? 0f : ((float)s / (shojiCount - 1) - 0.5f);
                    float sx = sFrac * (bodyW * (isMainHall ? 0.54f : 0.44f));
                    GameObject shoji = new GameObject($"ShojiScreen_{t}_{s}");
                    shoji.transform.SetParent(pagoda.transform, false);
                    shoji.transform.localPosition = new Vector3(sx, bodyCenterY - 0.04f, 0f);
                    var shsr = shoji.AddComponent<SpriteRenderer>();
                    shsr.sprite = shojiSprite;
                    shsr.color = new Color(0.92f, 0.56f, 0.20f, 0.72f);
                    shsr.sortingOrder = -10;
                    SetSpriteWorldSize(shoji, shojiSprite, shojiW * 0.78f, shojiH);

                    GameObject hBar = new GameObject("ShojiLatticeH");
                    hBar.transform.SetParent(pagoda.transform, false);
                    hBar.transform.localPosition = new Vector3(sx, bodyCenterY - 0.04f, 0f);
                    var hbsr = hBar.AddComponent<SpriteRenderer>();
                    hbsr.sprite = sq;
                    hbsr.color = new Color(0.24f, 0.06f, 0.06f, 0.92f);
                    hbsr.sortingOrder = -9;
                    SetSpriteWorldSize(hBar, sq, shojiW * 0.78f, 0.06f);

                    GameObject vBar = new GameObject("ShojiLatticeV");
                    vBar.transform.SetParent(pagoda.transform, false);
                    vBar.transform.localPosition = new Vector3(sx, bodyCenterY - 0.04f, 0f);
                    var vbsr = vBar.AddComponent<SpriteRenderer>();
                    vbsr.sprite = sq;
                    vbsr.color = new Color(0.24f, 0.06f, 0.06f, 0.92f);
                    vbsr.sortingOrder = -9;
                    SetSpriteWorldSize(vBar, sq, 0.06f, shojiH);
                }

                float roofH = Mathf.Max(0.95f, tierH * 0.62f);
                GameObject roof = new GameObject($"CurvedPagodaRoof_{t}");
                roof.transform.SetParent(pagoda.transform, false);
                roof.transform.localPosition = new Vector3(0f, tierBottomY + bodyH + roofH * 0.16f, 0f);
                var rsr = roof.AddComponent<SpriteRenderer>();
                rsr.sprite = roofSprite;
                rsr.color = isMainHall
                    ? new Color(0.72f, 0.44f, 0.42f, 0.96f)
                    : new Color(0.68f, 0.42f, 0.40f, 0.96f);
                rsr.sortingOrder = -9;
                SetSpriteWorldSize(roof, roofSprite, roofW, roofH);
            }

            float spireBaseY = terraceH + usableH + 0.55f;
            GameObject spire = new GameObject("PagodaGoldSpire");
            spire.transform.SetParent(pagoda.transform, false);
            spire.transform.localPosition = new Vector3(0f, spireBaseY + 0.65f, 0f);
            var spsr = spire.AddComponent<SpriteRenderer>();
            spsr.sprite = sq;
            spsr.color = new Color(0.88f, 0.65f, 0.24f, 0.95f);
            spsr.sortingOrder = -9;
            SetSpriteWorldSize(spire, sq, 0.14f, 1.45f);

            for (int r = 0; r < 3; r++)
            {
                GameObject ring = new GameObject($"SpireGoldRing_{r}");
                ring.transform.SetParent(pagoda.transform, false);
                ring.transform.localPosition = new Vector3(0f, spireBaseY + 0.28f + r * 0.34f, 0f);
                var rsr = ring.AddComponent<SpriteRenderer>();
                rsr.sprite = sq;
                rsr.color = new Color(0.96f, 0.78f, 0.32f, 0.95f);
                rsr.sortingOrder = -9;
                SetSpriteWorldSize(ring, sq, 0.48f - r * 0.10f, 0.08f);
            }
        }

        private void BuildMysticWaterfallArena()
        {
            _shrinePosition = new Vector2(0f, 4.45f);

            BuildWaterfallGround();
            BuildSubtleEdgeMarker("WaterfallEdgeLeft", -arenaWidth * 0.5f + 0.08f, new Color(0.35f, 0.95f, 0.88f));
            BuildSubtleEdgeMarker("WaterfallEdgeRight", arenaWidth * 0.5f - 0.08f, new Color(0.35f, 0.95f, 0.88f));

            BuildWaterfallStonePlatform("FallPlat_LowLeft", -10.2f, -1.45f, 5.4f, 0.46f, 1);
            BuildWaterfallStonePlatform("FallPlat_LowRight", 10.2f, -1.45f, 5.4f, 0.46f, 2);
            BuildWaterfallStonePlatform("FallPlat_CascadeCenter", 0f, -0.15f, 6.6f, 0.48f, 3);
            BuildWaterfallStonePlatform("FallPlat_HighLeft", -6.4f, 1.95f, 5.0f, 0.46f, 4);
            BuildWaterfallStonePlatform("FallPlat_HighRight", 6.4f, 1.95f, 5.0f, 0.46f, 5);
            BuildWaterfallStonePlatform("FallPlat_Apex", 0f, 3.55f, 4.4f, 0.44f, 6);

            BuildWaterSpiritSpringOrb(_shrinePosition);
            BuildMysticWaterfallBackground();

            GameObject fireflyDriftObj = new GameObject("WaterfallFireflyDrift");
            fireflyDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = fireflyDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 2;
            drift.bitCount = 54;
        }

        private void BuildWaterSpiritSpringOrb(Vector2 pos)
        {
            GameObject core = new GameObject("WaterSpiritSpringRelic");
            core.transform.SetParent(_arenaRoot, false);
            core.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject mistAura = new GameObject("SpringMistHalo");
            mistAura.transform.SetParent(core.transform, false);
            mistAura.transform.localScale = Vector3.one * 3.0f;
            _shrineAuraRenderer = mistAura.AddComponent<SpriteRenderer>();
            _shrineAuraRenderer.sprite = ProceduralSprites.GetSoftSmokePuff(128);
            _shrineAuraRenderer.color = new Color(0.65f, 0.98f, 0.92f, 0.36f);
            _shrineAuraRenderer.sortingOrder = 4;

            GameObject lotus = new GameObject("WaterLotusBloom");
            lotus.transform.SetParent(core.transform, false);
            for (int i = 0; i < 6; i++)
            {
                GameObject petal = new GameObject($"LotusPetal_{i}");
                petal.transform.SetParent(lotus.transform, false);
                float ang = i * 60f;
                petal.transform.localRotation = Quaternion.Euler(0, 0, ang);
                petal.transform.localPosition = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * 0.35f, Mathf.Sin(ang * Mathf.Deg2Rad) * 0.35f, 0);
                petal.transform.localScale = new Vector3(1.4f, 1.8f, 1f);
                var psr = petal.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetPetal(32);
                psr.color = new Color(0.75f, 1f, 0.95f, 0.92f);
                psr.sortingOrder = 6;
            }

            _shrineOrbTransform = lotus.transform;
            _shrineOuterRingTransform = null;
        }

        private void BuildWaterfallGround()
        {
            GameObject ground = new GameObject("WaterfallRiverGround");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);

            GameObject deepWater = new GameObject("WaterfallDeepUnderwaterBase");
            deepWater.transform.SetParent(_arenaRoot, false);
            deepWater.transform.position = new Vector3(0f, groundY - 7.3f, 0f);
            var dwsr = deepWater.AddComponent<SpriteRenderer>();
            Sprite waterDepthGrad = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.02f, 0.08f, 0.11f),
                new Color(0.04f, 0.16f, 0.21f),
                new Color(0.09f, 0.34f, 0.40f),
                "waterfall_underwater");
            dwsr.sprite = waterDepthGrad;
            dwsr.color = Color.white;
            dwsr.sortingOrder = 1;
            SetSpriteWorldSize(deepWater, waterDepthGrad, 92f, 16.0f);

            GameObject waterLagoon = new GameObject("WaterfallMirrorLagoon");
            waterLagoon.transform.SetParent(_arenaRoot, false);
            waterLagoon.transform.position = new Vector3(0, groundY + 0.38f, 0);
            var wlsr = waterLagoon.AddComponent<SpriteRenderer>();
            Sprite lagoonSprite = ProceduralSprites.GetRipplingWaterLagoon(256, 64);
            wlsr.sprite = lagoonSprite;
            wlsr.color = Color.white;
            wlsr.sortingOrder = 2;
            SetSpriteWorldSize(waterLagoon, lagoonSprite, 92f, 0.96f);

            GameObject stoneBridgeDeck = new GameObject("JadeStoneBridgeDeck");
            stoneBridgeDeck.transform.SetParent(_arenaRoot, false);
            stoneBridgeDeck.transform.position = new Vector3(0f, groundY + 0.56f, 0f);
            var sbdsr = stoneBridgeDeck.AddComponent<SpriteRenderer>();
            sbdsr.sprite = sq;
            sbdsr.color = new Color(0.14f, 0.24f, 0.26f, 0.95f);
            sbdsr.sortingOrder = 3;
            SetSpriteWorldSize(stoneBridgeDeck, sq, 90f, 0.28f);

            GameObject jadeTopEdge = new GameObject("JadeWalkableTopSheen");
            jadeTopEdge.transform.SetParent(_arenaRoot, false);
            jadeTopEdge.transform.position = new Vector3(0f, groundY + 0.69f, 0f);
            var jtsr = jadeTopEdge.AddComponent<SpriteRenderer>();
            jtsr.sprite = sq;
            jtsr.color = new Color(0.46f, 0.86f, 0.82f, 0.90f);
            jtsr.sortingOrder = 4;
            SetSpriteWorldSize(jadeTopEdge, sq, 90f, 0.07f);

            for (int r = -9; r <= 9; r++)
            {
                GameObject stoneTile = new GameObject($"BridgeStoneSlab_{r}");
                stoneTile.transform.SetParent(_arenaRoot, false);
                stoneTile.transform.position = new Vector3(r * 2.4f, groundY + 0.58f, 0f);
                var stsr = stoneTile.AddComponent<SpriteRenderer>();
                stsr.sprite = rr;
                stsr.color = new Color(0.20f, 0.34f, 0.35f, 0.92f);
                stsr.sortingOrder = 3;
                SetSpriteWorldSize(stoneTile, rr, 2.05f, 0.24f);

                if (Mathf.Abs(r) >= 4 && r % 2 == 0)
                {
                    GameObject mossStrip = new GameObject("BridgeMossTrim");
                    mossStrip.transform.SetParent(_arenaRoot, false);
                    mossStrip.transform.position = new Vector3(r * 2.4f, groundY + 0.67f, 0f);
                    var msr = mossStrip.AddComponent<SpriteRenderer>();
                    msr.sprite = rr;
                    msr.color = new Color(0.24f, 0.64f, 0.38f, 0.88f);
                    msr.sortingOrder = 4;
                    SetSpriteWorldSize(mossStrip, rr, 1.45f, 0.11f);
                }
            }

            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            float[] causticX = { -14.8f, -10.2f, -5.6f, -1.2f, 3.4f, 8.2f, 13.4f };
            for (int c = 0; c < causticX.Length; c++)
            {
                GameObject ray = new GameObject($"UnderwaterCausticRay_{c}");
                ray.transform.SetParent(_arenaRoot, false);
                ray.transform.position = new Vector3(causticX[c], groundY - 2.2f, 0f);
                ray.transform.localRotation = Quaternion.Euler(0f, 0f, -162f + (c % 2) * 8f);
                var crsr = ray.AddComponent<SpriteRenderer>();
                crsr.sprite = upFade;
                crsr.color = new Color(0.42f, 0.96f, 0.92f, 0.16f + (c % 3) * 0.04f);
                crsr.sortingOrder = 2;
                SetSpriteWorldSize(ray, upFade, 1.85f + (c % 2) * 0.7f, 5.2f);
            }

            float[] rippleY = { groundY - 0.55f, groundY - 1.35f, groundY - 2.35f, groundY - 3.30f };
            for (int w = 0; w < rippleY.Length; w++)
            {
                for (int k = -3; k <= 3; k++)
                {
                    GameObject rip = new GameObject($"UnderwaterWaveRipple_{w}_{k}");
                    rip.transform.SetParent(_arenaRoot, false);
                    float rx = k * 5.6f + (w % 2) * 2.4f;
                    rip.transform.position = new Vector3(rx, rippleY[w], 0f);
                    var rsr = rip.AddComponent<SpriteRenderer>();
                    rsr.sprite = rr;
                    rsr.color = new Color(0.36f, 0.86f, 0.88f, 0.14f - w * 0.025f);
                    rsr.sortingOrder = 2;
                    SetSpriteWorldSize(rip, rr, 3.2f + (Mathf.Abs(k) % 2) * 1.4f, 0.07f);
                }
            }

            for (int p = -7; p <= 7; p++)
            {
                GameObject pebble = new GameObject($"SubmergedRiverPebble_{p}");
                pebble.transform.SetParent(_arenaRoot, false);
                float px = p * 2.75f + ((p % 2 == 0) ? 0.5f : -0.4f);
                float py = groundY - 1.85f - (Mathf.Abs(p * 3) % 4) * 0.45f;
                pebble.transform.position = new Vector3(px, py, 0f);
                var psr = pebble.AddComponent<SpriteRenderer>();
                Sprite rockSpr = ProceduralSprites.GetOrganicRockBoulder(128, 48, Mathf.Abs(p) + 2);
                psr.sprite = rockSpr;
                psr.color = new Color(0.05f, 0.22f, 0.26f, 0.62f);
                psr.sortingOrder = 2;
                SetSpriteWorldSize(pebble, rockSpr, 1.35f + (Mathf.Abs(p) % 3) * 0.55f, 0.48f + (Mathf.Abs(p) % 2) * 0.22f);
            }

            float[] lilyX = { -14.2f, -11.4f, -8.8f, 8.8f, 11.4f, 14.2f };
            Sprite petalSpr = ProceduralSprites.GetPetal(32);
            for (int l = 0; l < lilyX.Length; l++)
            {
                GameObject lilyPad = new GameObject($"FloatingWaterLilyPad_{l}");
                lilyPad.transform.SetParent(_arenaRoot, false);
                lilyPad.transform.position = new Vector3(lilyX[l], groundY - 0.12f - (l % 2) * 0.22f, 0f);
                var lpsr = lilyPad.AddComponent<SpriteRenderer>();
                lpsr.sprite = rr;
                lpsr.color = new Color(0.18f, 0.58f, 0.36f, 0.78f);
                lpsr.sortingOrder = 3;
                SetSpriteWorldSize(lilyPad, rr, 1.35f + (l % 2) * 0.35f, 0.16f);

                if (l % 2 == 0)
                {
                    GameObject bloom = new GameObject($"LilyLotusBloom_{l}");
                    bloom.transform.SetParent(lilyPad.transform, false);
                    bloom.transform.localPosition = new Vector3(0.08f, 0.12f, 0f);
                    var bsr = bloom.AddComponent<SpriteRenderer>();
                    bsr.sprite = petalSpr;
                    bsr.color = new Color(0.96f, 0.78f, 0.88f, 0.88f);
                    bsr.sortingOrder = 4;
                    SetSpriteWorldSize(bloom, petalSpr, 0.28f, 0.22f);
                }
            }
        }

        private void BuildWaterfallStonePlatform(string name, float x, float y, float width, float height, int seed)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(_arenaRoot, false);
            plat.transform.position = new Vector3(x, y, 0);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.usedByEffector = true;

            var effector = plat.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideBounce = false;
            effector.useSideFriction = false;

            oneWayPlatforms.Add(col);

            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 8);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);

            GameObject underShadow = new GameObject("StonePlatUnderShadow");
            underShadow.transform.SetParent(plat.transform, false);
            underShadow.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            var ussr = underShadow.AddComponent<SpriteRenderer>();
            ussr.sprite = rr;
            ussr.color = new Color(0.04f, 0.10f, 0.13f, 0.72f);
            ussr.sortingOrder = 5;
            SetSpriteWorldSize(underShadow, rr, width * 0.90f, height * 1.15f);

            GameObject mainSlab = new GameObject("CarvedJadeStoneSlab");
            mainSlab.transform.SetParent(plat.transform, false);
            var sr = mainSlab.AddComponent<SpriteRenderer>();
            sr.sprite = rr;
            sr.color = new Color(0.18f, 0.29f, 0.32f, 0.98f);
            sr.sortingOrder = 7;
            SetSpriteWorldSize(mainSlab, rr, width, height);

            GameObject mossLip = new GameObject("SmoothForestMossLip");
            mossLip.transform.SetParent(plat.transform, false);
            mossLip.transform.localPosition = new Vector3(0f, height * 0.34f, 0f);
            var mcsr = mossLip.AddComponent<SpriteRenderer>();
            mcsr.sprite = rr;
            mcsr.color = new Color(0.24f, 0.66f, 0.38f, 0.96f);
            mcsr.sortingOrder = 8;
            SetSpriteWorldSize(mossLip, rr, width * 0.98f, 0.15f);

            GameObject topHighlight = new GameObject("SunlitAquaStoneEdge");
            topHighlight.transform.SetParent(plat.transform, false);
            topHighlight.transform.localPosition = new Vector3(0f, height * 0.46f, 0f);
            var thsr = topHighlight.AddComponent<SpriteRenderer>();
            thsr.sprite = sq;
            thsr.color = new Color(0.64f, 0.96f, 0.84f, 0.92f);
            thsr.sortingOrder = 9;
            SetSpriteWorldSize(topHighlight, sq, width * 0.94f, 0.05f);

            float[] vx = { -width * 0.35f, width * 0.35f };
            for (int i = 0; i < vx.Length; i++)
            {
                GameObject vine = new GameObject($"DelicateHangingVine_{i}");
                vine.transform.SetParent(plat.transform, false);
                float vLen = (i == 0) ? 0.58f : 0.42f;
                vine.transform.localPosition = new Vector3(vx[i], -height * 0.45f - vLen * 0.4f, 0f);
                var vsr = vine.AddComponent<SpriteRenderer>();
                Sprite petal = ProceduralSprites.GetPetal(32);
                vsr.sprite = petal;
                vsr.color = new Color(0.22f, 0.62f, 0.34f, 0.85f);
                vsr.sortingOrder = 6;
                SetSpriteWorldSize(vine, petal, 0.12f, vLen);
            }
        }

        private void BuildMysticWaterfallBackground()
        {
            Color jadeCyan = new Color(0.24f, 0.92f, 0.96f);
            Color mistWhite = new Color(0.76f, 1.00f, 0.94f);
            Color waterfallFog = new Color(0.05f, 0.24f, 0.28f, 0.22f);
            if (ArenaVisualCraft.TryMountPanoramicArtBackdrop(_arenaRoot, 1, arenaWidth, groundY, waterfallFog))
            {
                ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(_arenaRoot, 1, arenaWidth, groundY, jadeCyan, mistWhite, waterfallFog);
                return;
            }

            BuildFullBleedSky(
                "MoonlitValleyNightSky",
                new Color(0.18f, 0.44f, 0.52f),
                new Color(0.06f, 0.22f, 0.34f),
                new Color(0.02f, 0.08f, 0.16f),
                "mystic_waterfall_night");

            Sprite halo = ProceduralSprites.GetGlowHalo(128);

            GameObject nightMoonGlow = new GameObject("WaterfallMoonAtmosphericHalo");
            nightMoonGlow.transform.SetParent(_arenaRoot, false);
            nightMoonGlow.transform.position = new Vector3(-11.4f, 8.4f, 14.5f);
            var nmgsr = nightMoonGlow.AddComponent<SpriteRenderer>();
            nmgsr.sprite = halo;
            nmgsr.color = new Color(0.62f, 0.94f, 1.00f, 0.32f);
            nmgsr.sortingOrder = -15;
            SetSpriteWorldSize(nightMoonGlow, halo, 12.5f, 12.5f);

            GameObject nightMoon = new GameObject("WaterfallSilverNightMoon");
            nightMoon.transform.SetParent(_arenaRoot, false);
            nightMoon.transform.position = new Vector3(-11.4f, 8.4f, 14.1f);
            var nmsr = nightMoon.AddComponent<SpriteRenderer>();
            Sprite moonSpr = ProceduralSprites.GetSilverNightMoon(256);
            nmsr.sprite = moonSpr;
            nmsr.color = Color.white;
            nmsr.sortingOrder = -14;
            SetSpriteWorldSize(nightMoon, moonSpr, 4.1f, 4.1f);

            Sprite starDot = ProceduralSprites.GetDiamondStar(64);
            for (int st = 0; st < 26; st++)
            {
                float sx = -20.5f + ((st * 13.7f) % 41.0f);
                float sy = 6.4f + ((st * 5.3f) % 7.2f);
                if (Mathf.Abs(sx) < 6.8f) continue;
                GameObject star = new GameObject($"WaterfallNightStar_{st}");
                star.transform.SetParent(_arenaRoot, false);
                star.transform.position = new Vector3(sx, sy, 14.4f);
                var stsr = star.AddComponent<SpriteRenderer>();
                stsr.sprite = starDot;
                stsr.color = new Color(0.84f, 0.96f, 1f, 0.35f + (st % 4) * 0.14f);
                stsr.sortingOrder = -15;
                float sSize = 0.12f + (st % 3) * 0.06f;
                SetSpriteWorldSize(star, starDot, sSize, sSize);
            }

            GameObject farMountainBack = new GameObject("FarMistyMountainRange_Back");
            farMountainBack.transform.SetParent(_arenaRoot, false);
            farMountainBack.transform.position = new Vector3(0f, 3.0f, 14.8f);
            var fmbsr = farMountainBack.AddComponent<SpriteRenderer>();
            Sprite mtnBack = ProceduralSprites.GetLayeredMountainRange(320, 128, 1);
            fmbsr.sprite = mtnBack;
            fmbsr.color = new Color(0.22f, 0.50f, 0.56f, 0.60f);
            fmbsr.sortingOrder = -15;
            SetSpriteWorldSize(farMountainBack, mtnBack, 68f, 14.5f);

            float[] midRidgeX = { -16.5f, 16.5f };
            for (int mr = 0; mr < 2; mr++)
            {
                GameObject midRidge = new GameObject($"FarMistyMountainRange_Mid_{mr}");
                midRidge.transform.SetParent(_arenaRoot, false);
                midRidge.transform.position = new Vector3(midRidgeX[mr], 1.6f, 14.6f);
                var mrsr = midRidge.AddComponent<SpriteRenderer>();
                Sprite mtnMid = ProceduralSprites.GetLayeredMountainRange(320, 128, mr + 2);
                mrsr.sprite = mtnMid;
                mrsr.color = new Color(0.14f, 0.36f, 0.42f, 0.80f);
                mrsr.sortingOrder = -14;
                SetSpriteWorldSize(midRidge, mtnMid, 38f, 11.5f);
            }

            GameObject morningHaze = new GameObject("GoldenValleyMorningHaze");
            morningHaze.transform.SetParent(_arenaRoot, false);
            morningHaze.transform.position = new Vector3(0f, 1.2f, 14.2f);
            var mhsr = morningHaze.AddComponent<SpriteRenderer>();
            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            mhsr.sprite = upFade;
            mhsr.color = new Color(0.54f, 0.90f, 0.88f, 0.34f);
            mhsr.sortingOrder = -14;
            SetSpriteWorldSize(morningHaze, upFade, 92f, 12.0f);

            GameObject centerGorgeBackdrop = new GameObject("WaterfallWetGorgeBackdrop");
            centerGorgeBackdrop.transform.SetParent(_arenaRoot, false);
            centerGorgeBackdrop.transform.position = new Vector3(0f, 3.8f, 13.6f);
            var cgbsr = centerGorgeBackdrop.AddComponent<SpriteRenderer>();
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            cgbsr.sprite = sq;
            cgbsr.color = new Color(0.08f, 0.18f, 0.22f, 0.94f);
            cgbsr.sortingOrder = -13;
            SetSpriteWorldSize(centerGorgeBackdrop, sq, 15.8f, 18.0f);

            float[] sideCliffX = { -16.8f, 16.8f };
            for (int sc = 0; sc < 2; sc++)
            {
                GameObject gorgeCliff = new GameObject($"GorgeFramingCliff_{sc}");
                gorgeCliff.transform.SetParent(_arenaRoot, false);
                gorgeCliff.transform.position = new Vector3(sideCliffX[sc], 2.4f, 13.2f);
                var gcsr = gorgeCliff.AddComponent<SpriteRenderer>();
                Sprite cliffSprite = ProceduralSprites.GetLayeredMountainRange(320, 128, sc + 11);
                gcsr.sprite = cliffSprite;
                gcsr.color = new Color(0.09f, 0.20f, 0.24f, 0.98f);
                gcsr.sortingOrder = -13;
                SetSpriteWorldSize(gorgeCliff, cliffSprite, 28f, 15.5f);
            }

            float[] bambooX = { -15.2f, -13.6f, -12.1f, -10.5f, -9.1f, 9.1f, 10.5f, 12.1f, 13.6f, 15.2f };
            Sprite petalSprite = ProceduralSprites.GetPetal(32);
            for (int b = 0; b < bambooX.Length; b++)
            {
                GameObject stalk = new GameObject($"ValleyBambooStalk_{b}");
                stalk.transform.SetParent(_arenaRoot, false);
                float bh = 6.2f + (b % 3) * 1.45f;
                float tilt = (bambooX[b] < 0f ? -1f : 1f) * (2.5f + (b % 3) * 2.2f);
                stalk.transform.position = new Vector3(bambooX[b], groundY + 0.65f + bh * 0.5f, 12.5f);
                stalk.transform.localRotation = Quaternion.Euler(0, 0, tilt);
                var bsr = stalk.AddComponent<SpriteRenderer>();
                bsr.sprite = sq;
                bsr.color = new Color(0.16f, 0.44f, 0.28f, 0.84f);
                bsr.sortingOrder = -11;
                SetSpriteWorldSize(stalk, sq, 0.14f, bh);

                for (int lf = 0; lf < 3; lf++)
                {
                    GameObject leaf = new GameObject($"BambooLeafCluster_{lf}");
                    leaf.transform.SetParent(_arenaRoot, false);
                    float ly = groundY + 0.65f + bh * (0.52f + lf * 0.19f);
                    float lDir = (lf % 2 == 0) ? 1f : -1f;
                    leaf.transform.position = new Vector3(bambooX[b] + lDir * 0.36f, ly, 12.4f);
                    leaf.transform.localRotation = Quaternion.Euler(0, 0, lDir * 56f);
                    var lfsr = leaf.AddComponent<SpriteRenderer>();
                    lfsr.sprite = petalSprite;
                    lfsr.color = new Color(0.24f, 0.66f, 0.36f, 0.86f);
                    lfsr.sortingOrder = -11;
                    SetSpriteWorldSize(leaf, petalSprite, 0.22f, 0.65f);
                }
            }

            GameObject waterfallRoot = new GameObject("GrandCentralWaterfall");
            waterfallRoot.transform.SetParent(_arenaRoot, false);
            waterfallRoot.transform.position = new Vector3(0, 0, 12f);

            GameObject mainSheet = new GameObject("ContinuousSmoothWaterfallSheet");
            mainSheet.transform.SetParent(waterfallRoot.transform, false);
            mainSheet.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            var mssr = mainSheet.AddComponent<SpriteRenderer>();
            Sprite sheetSprite = ProceduralSprites.GetSmoothWaterfallBackdrop(256, 256);
            mssr.sprite = sheetSprite;
            mssr.color = Color.white;
            mssr.sortingOrder = -12;
            SetSpriteWorldSize(mainSheet, sheetSprite, 14.2f, 16.8f);

            int stripCount = 12;
            Transform[] strips = new Transform[stripCount];
            float[] baseX = new float[stripCount];
            for (int i = 0; i < stripCount; i++)
            {
                int colIdx = i % 6;
                int tierIdx = i / 6;
                GameObject strip = new GameObject($"SilkyWaterfallRibbon_{i}");
                strip.transform.SetParent(waterfallRoot.transform, false);

                float sx = -5.2f + colIdx * 2.08f;
                float sy = -2.2f + tierIdx * 7.8f + (colIdx % 2) * 2.4f;
                baseX[i] = sx;

                strip.transform.localPosition = new Vector3(sx, sy, 0f);
                var stsr = strip.AddComponent<SpriteRenderer>();
                Sprite ribSprite = ProceduralSprites.GetWaterfallStreakRibbon(128, 256, (i % 4) + 1);
                stsr.sprite = ribSprite;
                stsr.color = new Color(0.92f, 0.99f, 1f, 0.56f);
                stsr.sortingOrder = -10;
                SetSpriteWorldSize(strip, ribSprite, 2.85f, 8.8f);
                strips[i] = strip.transform;
            }

            int mistCount = 7;
            SpriteRenderer[] mists = new SpriteRenderer[mistCount];
            Transform[] mistTrans = new Transform[mistCount];
            for (int m = 0; m < mistCount; m++)
            {
                GameObject splashMist = new GameObject($"WaterfallFoamCloud_{m}");
                splashMist.transform.SetParent(waterfallRoot.transform, false);
                float mx = -6.2f + m * 2.05f;
                splashMist.transform.localPosition = new Vector3(mx, groundY + 1.15f + (m % 2) * 0.25f, 0);
                splashMist.transform.localScale = new Vector3(5.0f, 2.2f, 1f);
                var smsr = splashMist.AddComponent<SpriteRenderer>();
                smsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                smsr.color = new Color(0.90f, 0.99f, 1f, 0.46f);
                smsr.sortingOrder = -9;
                mists[m] = smsr;
                mistTrans[m] = splashMist.transform;
            }

            Color[] prismCols =
            {
                new Color(1.00f, 0.56f, 0.42f, 0.11f),
                new Color(0.55f, 1.00f, 0.68f, 0.10f),
                new Color(0.48f, 0.78f, 1.00f, 0.11f)
            };
            SpriteRenderer[] prismRends = new SpriteRenderer[prismCols.Length];
            float[] prismAlphas = new float[prismCols.Length];
            GameObject prismRoot = new GameObject("WaterfallPrismMist");
            prismRoot.transform.SetParent(waterfallRoot.transform, false);
            prismRoot.transform.localPosition = new Vector3(0f, groundY + 0.75f, 0f);
            for (int p = 0; p < prismCols.Length; p++)
            {
                GameObject arc = new GameObject($"RainbowPrismArc_{p}");
                arc.transform.SetParent(prismRoot.transform, false);
                float sc = 9.8f - p * 0.65f;
                arc.transform.localScale = new Vector3(sc * 1.25f, sc * 0.70f, 1f);
                arc.transform.localRotation = Quaternion.Euler(0, 0, 50f);
                var psr = arc.AddComponent<SpriteRenderer>();
                psr.sprite = ProceduralSprites.GetSlashCrescent(128);
                psr.color = prismCols[p];
                psr.sortingOrder = -8;
                prismRends[p] = psr;
                prismAlphas[p] = prismCols[p].a;
            }
            var prismAnim = prismRoot.AddComponent<WaterfallPrismAnimator>();
            prismAnim.prismRenderers = prismRends;
            prismAnim.baseAlphas = prismAlphas;

            float[] rayX = { -9.5f, -3.6f, 2.4f, 8.8f };
            for (int r = 0; r < rayX.Length; r++)
            {
                GameObject sunRay = new GameObject($"NaturalSunRayShaft_{r}");
                sunRay.transform.SetParent(_arenaRoot, false);
                sunRay.transform.position = new Vector3(rayX[r], 4.0f, 11.5f);
                sunRay.transform.localRotation = Quaternion.Euler(0, 0, -24f);
                var rsr = sunRay.AddComponent<SpriteRenderer>();
                rsr.sprite = upFade;
                rsr.color = new Color(1f, 0.96f, 0.78f, 0.11f);
                rsr.sortingOrder = -8;
                SetSpriteWorldSize(sunRay, upFade, 2.4f, 22f);
            }

            var roller = waterfallRoot.AddComponent<WaterfallStreamRoller>();
            roller.fallingStrips = strips;
            roller.baseStripX = baseX;
            roller.mistRenderers = mists;
            roller.mistTransforms = mistTrans;
            roller.topY = 12.6f;
            roller.bottomY = -3.4f;
            roller.fallSpeed = 5.4f;

            GameObject upperValleySkyRoot = new GameObject("WaterfallUpperSkyClouds");
            upperValleySkyRoot.transform.SetParent(_arenaRoot, false);
            upperValleySkyRoot.transform.position = new Vector3(0f, 0f, 12.7f);

            float[] vCloudX = { -15.2f, -11.4f, -8.8f, 8.8f, 11.4f, 15.2f, -13.6f, 13.6f, 8.4f, 12.6f, 16.2f, -9.4f };
            float[] vCloudY = { 5.7f, 6.2f, 4.4f, 4.5f, 6.2f, 5.6f, 3.2f, 3.2f, 8.6f, 9.8f, 8.0f, 7.3f };
            float[] vCloudW = { 13.8f, 12.2f, 9.8f, 10.2f, 12.4f, 13.8f, 12.8f, 12.8f, 11.4f, 13.6f, 12.2f, 9.6f };
            float[] vCloudH = { 3.7f, 3.2f, 2.7f, 2.7f, 3.3f, 3.7f, 2.4f, 2.4f, 2.9f, 3.5f, 3.1f, 2.3f };
            Sprite cloudPuff = ProceduralSprites.GetSoftSmokePuff(128);
            Transform[] cloudItems = new Transform[vCloudX.Length];
            float[] cBaseX = new float[vCloudX.Length];
            float[] cBaseY = new float[vCloudX.Length];
            float[] cSpeed = new float[vCloudX.Length];
            float[] cBob = new float[vCloudX.Length];
            float[] cPhase = new float[vCloudX.Length];

            for (int c = 0; c < vCloudX.Length; c++)
            {
                GameObject cloudGroup = new GameObject($"ValleyMistCloudBank_{c}");
                cloudGroup.transform.SetParent(upperValleySkyRoot.transform, false);
                cloudGroup.transform.localPosition = new Vector3(vCloudX[c], vCloudY[c], 0f);

                GameObject shadowBase = new GameObject("CloudUnderShadow");
                shadowBase.transform.SetParent(cloudGroup.transform, false);
                shadowBase.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                var sbsr = shadowBase.AddComponent<SpriteRenderer>();
                sbsr.sprite = cloudPuff;
                sbsr.color = (c < 6)
                    ? new Color(0.42f, 0.72f, 0.78f, 0.44f)
                    : new Color(0.46f, 0.80f, 0.82f, 0.30f);
                sbsr.sortingOrder = -12;
                SetSpriteWorldSize(shadowBase, cloudPuff, vCloudW[c], vCloudH[c]);

                GameObject mainCrest = new GameObject("CloudSunlitCrest");
                mainCrest.transform.SetParent(cloudGroup.transform, false);
                mainCrest.transform.localPosition = new Vector3(-vCloudW[c] * 0.08f, 0.28f, 0f);
                var mcsr = mainCrest.AddComponent<SpriteRenderer>();
                mcsr.sprite = cloudPuff;
                mcsr.color = (c < 6)
                    ? new Color(0.88f, 0.99f, 0.98f, 0.56f)
                    : new Color(0.76f, 0.96f, 0.95f, 0.36f);
                mcsr.sortingOrder = -11;
                SetSpriteWorldSize(mainCrest, cloudPuff, vCloudW[c] * 0.78f, vCloudH[c] * 0.76f);

                GameObject sidePlume = new GameObject("CloudSideBillow");
                sidePlume.transform.SetParent(cloudGroup.transform, false);
                sidePlume.transform.localPosition = new Vector3(vCloudW[c] * 0.22f, 0.06f, 0f);
                var spsr = sidePlume.AddComponent<SpriteRenderer>();
                spsr.sprite = cloudPuff;
                spsr.color = (c < 6)
                    ? new Color(0.80f, 0.97f, 0.96f, 0.46f)
                    : new Color(0.66f, 0.92f, 0.92f, 0.28f);
                spsr.sortingOrder = -11;
                SetSpriteWorldSize(sidePlume, cloudPuff, vCloudW[c] * 0.58f, vCloudH[c] * 0.68f);

                cloudItems[c] = cloudGroup.transform;
                cBaseX[c] = vCloudX[c];
                cBaseY[c] = vCloudY[c];
                cSpeed[c] = (c < 6) ? (0.18f + (c % 3) * 0.08f) : 0.12f;
                cBob[c] = 0.16f;
                cPhase[c] = c * 1.05f;
            }

            var cloudDrift = upperValleySkyRoot.AddComponent<GentleCloudDrifter>();
            cloudDrift.items = cloudItems;
            cloudDrift.baseX = cBaseX;
            cloudDrift.baseY = cBaseY;
            cloudDrift.driftSpeed = cSpeed;
            cloudDrift.bobAmp = cBob;
            cloudDrift.phases = cPhase;
            cloudDrift.wrapHalfWidth = 23f;

            float[] birdX = { -13.2f, -11.9f, -10.8f, 10.6f, 11.8f, 13.1f };
            float[] birdY = { 5.9f, 5.45f, 6.15f, 5.8f, 6.2f, 5.4f };
            Sprite wingSpr = ProceduralSprites.GetSlashCrescent(128);
            for (int bd = 0; bd < birdX.Length; bd++)
            {
                GameObject bird = new GameObject($"ValleyDistantBird_{bd}");
                bird.transform.SetParent(_arenaRoot, false);
                bird.transform.position = new Vector3(birdX[bd], birdY[bd], 12.6f);
                bird.transform.localRotation = Quaternion.Euler(0f, 0f, -135f);
                var bsr = bird.AddComponent<SpriteRenderer>();
                bsr.sprite = wingSpr;
                bsr.color = new Color(0.08f, 0.24f, 0.28f, 0.68f);
                bsr.sortingOrder = -11;
                SetSpriteWorldSize(bird, wingSpr, 0.62f + (bd % 2) * 0.18f, 0.26f);
            }
        }

        private void BuildVolcanicCanyonArena()
        {
            _shrinePosition = new Vector2(0f, 4.35f);

            BuildVolcanicGround();
            BuildSubtleEdgeMarker("VolcanoEdgeLeft", -arenaWidth * 0.5f + 0.08f, new Color(1f, 0.42f, 0.10f));
            BuildSubtleEdgeMarker("VolcanoEdgeRight", arenaWidth * 0.5f - 0.08f, new Color(1f, 0.42f, 0.10f));

            // 5 balanced anti-stuck volcanic platforms in a clean open pyramid layout:
            // - 12.8m wide open central ground lane for Elite 3 ForgeQuake & Magma Geysers
            // - Clear vertical step spacing (2.15m -> 2.50m -> 2.20m) with zero overhang above Thermal Geyser vents!
            BuildVolcanicBasaltPlatform("LavaPlat_LowLeft", -8.6f, -1.65f, 4.4f, 0.46f, 1);
            BuildVolcanicBasaltPlatform("LavaPlat_LowRight", 8.6f, -1.65f, 4.4f, 0.46f, 2);
            BuildVolcanicBasaltPlatform("LavaPlat_MidLeft", -4.2f, 0.85f, 3.8f, 0.46f, 3);
            BuildVolcanicBasaltPlatform("LavaPlat_MidRight", 4.2f, 0.85f, 3.8f, 0.46f, 4);
            BuildVolcanicBasaltPlatform("LavaPlat_CraterApex", 0f, 3.05f, 4.4f, 0.46f, 5);

            // Outer flank Thermal Geyser vents placed under completely open sky (x = ±13.6m, clear of all platforms!)
            BuildThermalGeyserVent(0, new Vector2(-13.6f, -3.75f));
            BuildThermalGeyserVent(1, new Vector2(13.6f, -3.75f));
            BuildVolcanicMagmaCore(_shrinePosition);
            BuildVolcanicCanyonBackground();

            GameObject emberDriftObj = new GameObject("VolcanicEmberDrift");
            emberDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = emberDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 3;
            drift.bitCount = 60;
        }

        private void BuildVolcanicGround()
        {
            GameObject ground = new GameObject("VolcanicBasaltGround");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);

            GameObject subEarth = new GameObject("VolcanicDeepSubEarth");
            subEarth.transform.SetParent(_arenaRoot, false);
            subEarth.transform.position = new Vector3(0f, groundY - 7.3f, 0f);
            var sesr = subEarth.AddComponent<SpriteRenderer>();
            Sprite earthGrad = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.04f, 0.01f, 0.015f),
                new Color(0.11f, 0.03f, 0.025f),
                new Color(0.20f, 0.06f, 0.04f),
                "volcano_subearth");
            sesr.sprite = earthGrad;
            sesr.color = Color.white;
            sesr.sortingOrder = 1;
            SetSpriteWorldSize(subEarth, earthGrad, 92f, 16.0f);

            GameObject basaltDeck = new GameObject("BasaltWalkableDeck");
            basaltDeck.transform.SetParent(_arenaRoot, false);
            basaltDeck.transform.position = new Vector3(0f, groundY + 0.40f, 0f);
            var bdsr = basaltDeck.AddComponent<SpriteRenderer>();
            bdsr.sprite = sq;
            bdsr.color = new Color(0.13f, 0.055f, 0.05f, 1f);
            bdsr.sortingOrder = 2;
            SetSpriteWorldSize(basaltDeck, sq, 90f, 0.62f);

            GameObject magmaSubSeam = new GameObject("SubtleMagmaGlowSeam");
            magmaSubSeam.transform.SetParent(_arenaRoot, false);
            magmaSubSeam.transform.position = new Vector3(0f, groundY + 0.10f, 0f);
            var mssr = magmaSubSeam.AddComponent<SpriteRenderer>();
            mssr.sprite = sq;
            mssr.color = new Color(0.75f, 0.22f, 0.05f, 0.65f);
            mssr.sortingOrder = 3;
            SetSpriteWorldSize(magmaSubSeam, sq, 90f, 0.08f);

            GameObject emberTopLip = new GameObject("ScorchedBasaltTopEdge");
            emberTopLip.transform.SetParent(_arenaRoot, false);
            emberTopLip.transform.position = new Vector3(0f, groundY + 0.69f, 0f);
            var etsr = emberTopLip.AddComponent<SpriteRenderer>();
            etsr.sprite = sq;
            etsr.color = new Color(0.95f, 0.42f, 0.10f, 0.92f);
            etsr.sortingOrder = 4;
            SetSpriteWorldSize(emberTopLip, sq, 90f, 0.07f);

            for (int r = -9; r <= 9; r++)
            {
                GameObject basaltSlab = new GameObject($"BasaltFloorTile_{r}");
                basaltSlab.transform.SetParent(_arenaRoot, false);
                basaltSlab.transform.position = new Vector3(r * 2.5f, groundY + 0.46f, 0f);
                var bsr = basaltSlab.AddComponent<SpriteRenderer>();
                bsr.sprite = rr;
                bsr.color = new Color(0.18f, 0.085f, 0.07f, 0.94f);
                bsr.sortingOrder = 3;
                SetSpriteWorldSize(basaltSlab, rr, 2.15f, 0.36f);

                GameObject emberCrack = new GameObject("FloorEmberSeam");
                emberCrack.transform.SetParent(_arenaRoot, false);
                emberCrack.transform.position = new Vector3(r * 2.5f + 1.25f, groundY + 0.48f, 0f);
                var ecsr = emberCrack.AddComponent<SpriteRenderer>();
                ecsr.sprite = sq;
                ecsr.color = new Color(1f, 0.46f, 0.08f, 0.72f);
                ecsr.sortingOrder = 3;
                SetSpriteWorldSize(emberCrack, sq, 0.07f, 0.34f);
            }
        }

        private void BuildThermalGeyserVent(int index, Vector2 pos)
        {
            GameObject geyser = new GameObject($"ThermalMagmaGeyser_{index}");
            geyser.transform.SetParent(_arenaRoot, false);
            geyser.transform.position = new Vector3(pos.x, groundY + 0.70f, 0);

            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);
            Sprite smokeSpr = ProceduralSprites.GetSoftSmokePuff(128);
            Sprite sparkSpr = ProceduralSprites.GetDiamondStar(64);
            Sprite haloSpr = ProceduralSprites.GetGlowHalo(128);

            GameObject ventRim = new GameObject("ObsidianGeyserVentRim");
            ventRim.transform.SetParent(geyser.transform, false);
            ventRim.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            var vrsr = ventRim.AddComponent<SpriteRenderer>();
            vrsr.sprite = rr;
            vrsr.color = new Color(0.19f, 0.08f, 0.06f, 0.98f);
            vrsr.sortingOrder = 4;
            SetSpriteWorldSize(ventRim, rr, 2.75f, 0.28f);

            GameObject lavaMouth = new GameObject("GeyserMoltenMouth");
            lavaMouth.transform.SetParent(geyser.transform, false);
            lavaMouth.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            var lmsr = lavaMouth.AddComponent<SpriteRenderer>();
            lmsr.sprite = rr;
            lmsr.color = new Color(1f, 0.70f, 0.22f, 0.92f);
            lmsr.sortingOrder = 5;
            SetSpriteWorldSize(lavaMouth, rr, 1.95f, 0.12f);

            GameObject mouthGlow = new GameObject("GeyserMouthHeatGlow");
            mouthGlow.transform.SetParent(geyser.transform, false);
            mouthGlow.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            var mgsr = mouthGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = haloSpr;
            mgsr.color = new Color(1f, 0.52f, 0.14f, 0.16f);
            mgsr.sortingOrder = 2;
            SetSpriteWorldSize(mouthGlow, haloSpr, 2.4f, 0.95f);

            int puffCount = 14;
            Transform[] puffs = new Transform[puffCount];
            SpriteRenderer[] puffRends = new SpriteRenderer[puffCount];
            float[] puffPhases = new float[puffCount];
            float[] puffDirs = new float[puffCount];
            for (int p = 0; p < puffCount; p++)
            {
                GameObject puff = new GameObject($"ThermalSmokePuff_{p}");
                puff.transform.SetParent(geyser.transform, false);
                puff.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                var psr = puff.AddComponent<SpriteRenderer>();
                psr.sprite = smokeSpr;
                psr.color = new Color(0.75f, 0.70f, 0.68f, 0.80f);
                psr.sortingOrder = (p % 2 == 0) ? 3 : 4;
                puffs[p] = puff.transform;
                puffRends[p] = psr;
                puffPhases[p] = p / (float)puffCount + index * 0.35f;
                int lane = p % 5;
                puffDirs[p] = (lane == 0) ? -1f : ((lane == 1) ? 1f : ((lane == 2) ? -0.45f : ((lane == 3) ? 0.45f : 0f)));
            }

            int sparkCount = 6;
            Transform[] sparks = new Transform[sparkCount];
            SpriteRenderer[] sparkRends = new SpriteRenderer[sparkCount];
            float[] sparkPhases = new float[sparkCount];
            for (int s = 0; s < sparkCount; s++)
            {
                GameObject spark = new GameObject($"ThermalSmokeEmber_{s}");
                spark.transform.SetParent(geyser.transform, false);
                spark.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                var ssr = spark.AddComponent<SpriteRenderer>();
                ssr.sprite = sparkSpr;
                ssr.color = new Color(1f, 0.92f, 0.48f, 0.90f);
                ssr.sortingOrder = 5;
                sparks[s] = spark.transform;
                sparkRends[s] = ssr;
                sparkPhases[s] = s / (float)sparkCount + index * 0.22f;
            }

            var plumeAnim = geyser.AddComponent<VolcanicSmokePlumeAnimator>();
            plumeAnim.smokePuffs = puffs;
            plumeAnim.smokeRenderers = puffRends;
            plumeAnim.puffPhases = puffPhases;
            plumeAnim.puffSpreadDir = puffDirs;
            plumeAnim.emberSparks = sparks;
            plumeAnim.emberRenderers = sparkRends;
            plumeAnim.emberPhases = sparkPhases;
            plumeAnim.mouthHaloRenderer = mgsr;
            plumeAnim.riseHeight = 5.1f;
            plumeAnim.cycleSpeed = 0.68f;

            _windStreamVisuals[index] = null;
        }

        private void BuildVolcanicBasaltPlatform(string name, float x, float y, float width, float height, int seed)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(_arenaRoot, false);
            plat.transform.position = new Vector3(x, y, 0);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.usedByEffector = true;

            var effector = plat.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideBounce = false;
            effector.useSideFriction = false;

            oneWayPlatforms.Add(col);

            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);

            GameObject underGlow = new GameObject("PlatformEmberUnderGlow");
            underGlow.transform.SetParent(plat.transform, false);
            underGlow.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            var ugsr = underGlow.AddComponent<SpriteRenderer>();
            ugsr.sprite = rr;
            ugsr.color = new Color(0.95f, 0.30f, 0.05f, 0.28f);
            ugsr.sortingOrder = 5;
            SetSpriteWorldSize(underGlow, rr, width + 0.22f, height + 0.24f);

            GameObject basaltBody = new GameObject("ObsidianBasaltSlab");
            basaltBody.transform.SetParent(plat.transform, false);
            var sr = basaltBody.AddComponent<SpriteRenderer>();
            sr.sprite = rr;
            sr.color = new Color(0.16f, 0.075f, 0.065f, 0.98f);
            sr.sortingOrder = 7;
            SetSpriteWorldSize(basaltBody, rr, width, height);

            GameObject underBevel = new GameObject("BasaltUnderBevel");
            underBevel.transform.SetParent(plat.transform, false);
            underBevel.transform.localPosition = new Vector3(0f, -height * 0.32f, 0f);
            var ubsr = underBevel.AddComponent<SpriteRenderer>();
            ubsr.sprite = rr;
            ubsr.color = new Color(0.09f, 0.035f, 0.035f, 0.98f);
            ubsr.sortingOrder = 6;
            SetSpriteWorldSize(underBevel, rr, width * 0.86f, height * 0.55f);

            GameObject magmaLip = new GameObject("MoltenEmberWalkEdge");
            magmaLip.transform.SetParent(plat.transform, false);
            magmaLip.transform.localPosition = new Vector3(0f, height * 0.36f, 0f);
            var mlsr = magmaLip.AddComponent<SpriteRenderer>();
            mlsr.sprite = rr;
            mlsr.color = new Color(0.96f, 0.38f, 0.07f, 0.96f);
            mlsr.sortingOrder = 8;
            SetSpriteWorldSize(magmaLip, rr, width * 0.97f, 0.13f);

            GameObject hotLine = new GameObject("SolarEmberTopTrim");
            hotLine.transform.SetParent(plat.transform, false);
            hotLine.transform.localPosition = new Vector3(0f, height * 0.47f, 0f);
            var hlsr = hotLine.AddComponent<SpriteRenderer>();
            hlsr.sprite = sq;
            hlsr.color = new Color(1.00f, 0.84f, 0.30f, 0.94f);
            hlsr.sortingOrder = 9;
            SetSpriteWorldSize(hotLine, sq, width * 0.92f, 0.045f);
        }

        private void BuildVolcanicMagmaCore(Vector2 pos)
        {
            GameObject core = new GameObject("VolcanicFlameSigilShrine");
            core.transform.SetParent(_arenaRoot, false);
            core.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject aura = new GameObject("FlameSigilHeatAura");
            aura.transform.SetParent(core.transform, false);
            aura.transform.localScale = Vector3.one * 3.2f;
            _shrineAuraRenderer = aura.AddComponent<SpriteRenderer>();
            _shrineAuraRenderer.sprite = ProceduralSprites.GetGlowHalo(128);
            _shrineAuraRenderer.color = new Color(1f, 0.38f, 0.06f, 0.52f);
            _shrineAuraRenderer.sortingOrder = 4;

            GameObject outerSigil = new GameObject("OuterBlazingFlameCrest");
            outerSigil.transform.SetParent(core.transform, false);
            outerSigil.transform.localScale = Vector3.one * 1.85f;
            var ossr = outerSigil.AddComponent<SpriteRenderer>();
            ossr.sprite = ProceduralSprites.GetBlazingFlameSigil(128);
            ossr.color = new Color(1f, 0.45f, 0.08f, 0.88f);
            ossr.sortingOrder = 5;

            GameObject innerSigil = new GameObject("InnerSolarFireSigil");
            innerSigil.transform.SetParent(core.transform, false);
            innerSigil.transform.localScale = Vector3.one * 1.15f;
            var issr = innerSigil.AddComponent<SpriteRenderer>();
            issr.sprite = ProceduralSprites.GetBlazingFlameSigil(128);
            issr.color = new Color(1f, 0.92f, 0.42f, 0.98f);
            issr.sortingOrder = 6;

            _shrineOrbTransform = innerSigil.transform;
            _shrineOuterRingTransform = outerSigil.transform;
        }

        private void BuildVolcanicCanyonBackground()
        {
            Color moltenOrange = new Color(1.00f, 0.42f, 0.10f);
            Color emberGold = new Color(1.00f, 0.80f, 0.26f);
            Color lavaFog = new Color(0.32f, 0.08f, 0.03f, 0.24f);
            if (ArenaVisualCraft.TryMountPanoramicArtBackdrop(_arenaRoot, 3, arenaWidth, groundY, lavaFog))
            {
                ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(_arenaRoot, 3, arenaWidth, groundY, moltenOrange, emberGold, lavaFog);
                return;
            }

            BuildFullBleedSky(
                "VolcanicAshStormSky",
                new Color(0.62f, 0.16f, 0.05f),
                new Color(0.28f, 0.055f, 0.045f),
                new Color(0.08f, 0.015f, 0.025f),
                "volcanic_canyon");

            GameObject farVolcanicChain = new GameObject("FarScorchedMountainChain_Back");
            farVolcanicChain.transform.SetParent(_arenaRoot, false);
            farVolcanicChain.transform.position = new Vector3(0f, 1.8f, 14.8f);
            var fvcsr = farVolcanicChain.AddComponent<SpriteRenderer>();
            Sprite mtnChain = ProceduralSprites.GetLayeredMountainRange(320, 128, 7);
            fvcsr.sprite = mtnChain;
            fvcsr.color = new Color(0.26f, 0.065f, 0.05f, 0.72f);
            fvcsr.sortingOrder = -15;
            SetSpriteWorldSize(farVolcanicChain, mtnChain, 68f, 13.5f);

            GameObject magmaGlow = new GameObject("CalderaHorizonGlow");
            magmaGlow.transform.SetParent(_arenaRoot, false);
            magmaGlow.transform.position = new Vector3(0f, 1.8f, 14.6f);
            var mgsr = magmaGlow.AddComponent<SpriteRenderer>();
            Sprite upFade = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            mgsr.sprite = upFade;
            mgsr.color = new Color(1f, 0.34f, 0.06f, 0.46f);
            mgsr.sortingOrder = -15;
            SetSpriteWorldSize(magmaGlow, upFade, 92f, 13.0f);

            Sprite panoramaVolcano = ProceduralSprites.GetVolcanicPanorama2D(768, 320);

            GameObject upperVolcanoDecor = new GameObject("VolcanicUpperSkyDecor");
            upperVolcanoDecor.transform.SetParent(_arenaRoot, false);
            upperVolcanoDecor.transform.position = new Vector3(0f, 0f, 12.9f);

            Sprite ashPuff = ProceduralSprites.GetSoftSmokePuff(128);
            float[] ashX = { -14.2f, -9.6f, -5.6f, 5.2f, 8.6f, 13.8f, -11.8f, 6.8f, 11.8f };
            float[] ashY = { 5.4f, 6.1f, 5.6f, 5.8f, 6.2f, 5.3f, 4.1f, 4.3f, 4.2f };
            float[] ashW = { 8.2f, 7.2f, 6.4f, 7.6f, 8.4f, 8.0f, 6.2f, 6.8f, 6.2f };
            float[] ashH = { 2.4f, 2.05f, 1.85f, 2.15f, 2.35f, 2.25f, 1.65f, 1.85f, 1.65f };
            float[] cragX = { -12.6f, -9.2f, -6.2f, 5.2f, 12.4f };
            float[] cragY = { 4.5f, 5.45f, 4.75f, 3.85f, 4.55f };
            float[] cragW = { 2.4f, 1.65f, 1.45f, 1.45f, 2.35f };
            float[] cragH = { 1.05f, 0.78f, 0.68f, 0.68f, 1.02f };

            int totalSkyDecor = ashX.Length + cragX.Length;
            Transform[] ashItems = new Transform[totalSkyDecor];
            float[] aBaseX = new float[totalSkyDecor];
            float[] aBaseY = new float[totalSkyDecor];
            float[] aSpeed = new float[totalSkyDecor];
            float[] aBob = new float[totalSkyDecor];
            float[] aPhase = new float[totalSkyDecor];

            for (int ac = 0; ac < ashX.Length; ac++)
            {
                GameObject ashCloud = new GameObject($"VolcanicAshCloud_{ac}");
                ashCloud.transform.SetParent(upperVolcanoDecor.transform, false);
                ashCloud.transform.localPosition = new Vector3(ashX[ac], ashY[ac], 0f);
                var acsr = ashCloud.AddComponent<SpriteRenderer>();
                acsr.sprite = ashPuff;
                acsr.color = (ac < 6)
                    ? new Color(0.24f, 0.10f, 0.09f, 0.58f)
                    : new Color(0.74f, 0.28f, 0.10f, 0.26f);
                acsr.sortingOrder = -11;
                SetSpriteWorldSize(ashCloud, ashPuff, ashW[ac], ashH[ac]);

                ashItems[ac] = ashCloud.transform;
                aBaseX[ac] = ashX[ac];
                aBaseY[ac] = ashY[ac];
                aSpeed[ac] = (ac % 2 == 0) ? 0.20f : -0.14f;
                aBob[ac] = 0.16f;
                aPhase[ac] = ac * 0.95f;
            }

            Sprite emberHaloSpr = ProceduralSprites.GetGlowHalo(128);
            for (int cr = 0; cr < cragX.Length; cr++)
            {
                GameObject crag = new GameObject($"FloatingObsidianCrag_{cr}");
                crag.transform.SetParent(upperVolcanoDecor.transform, false);
                crag.transform.localPosition = new Vector3(cragX[cr], cragY[cr], 0f);
                crag.transform.localRotation = Quaternion.Euler(0f, 0f, (cr % 2 == 0) ? -9f : 11f);
                var crsr = crag.AddComponent<SpriteRenderer>();
                Sprite rockSpr = ProceduralSprites.GetOrganicRockBoulder(192, 64, cr + 9);
                crsr.sprite = rockSpr;
                crsr.color = new Color(0.22f, 0.09f, 0.08f, 0.94f);
                crsr.sortingOrder = -10;
                SetSpriteWorldSize(crag, rockSpr, cragW[cr], cragH[cr]);

                GameObject cragGlow = new GameObject($"CragEmberHalo_{cr}");
                cragGlow.transform.SetParent(crag.transform, false);
                cragGlow.transform.localPosition = new Vector3(0f, -0.18f, 0f);
                var cgsr = cragGlow.AddComponent<SpriteRenderer>();
                cgsr.sprite = emberHaloSpr;
                cgsr.color = new Color(1f, 0.42f, 0.08f, 0.36f);
                cgsr.sortingOrder = -11;
                SetSpriteWorldSize(cragGlow, emberHaloSpr, 1.65f, 1.15f);

                int idx = ashX.Length + cr;
                ashItems[idx] = crag.transform;
                aBaseX[idx] = cragX[cr];
                aBaseY[idx] = cragY[cr];
                aSpeed[idx] = 0f;
                aBob[idx] = 0.24f;
                aPhase[idx] = cr * 1.45f;
            }

            GameObject volcanicBlazingSun = new GameObject("VolcanicBlazingSolarCore");
            volcanicBlazingSun.transform.SetParent(_arenaRoot, false);
            volcanicBlazingSun.transform.position = new Vector3(8.2f, 5.75f, 13.1f);
            var vbsr = volcanicBlazingSun.AddComponent<SpriteRenderer>();
            Sprite blazingSunSpr = ProceduralSprites.GetBlazingVolcanicSun(256);
            vbsr.sprite = blazingSunSpr;
            vbsr.color = Color.white;
            vbsr.sortingOrder = -12;
            SetSpriteWorldSize(volcanicBlazingSun, blazingSunSpr, 5.2f, 5.2f);
            var sunSpin = volcanicBlazingSun.AddComponent<CosmicNebulaSpinner>();
            sunSpin.rotSpeed = 5.5f;

            GameObject solarFlareHalo = new GameObject("VolcanicBlazingSolarHalo");
            solarFlareHalo.transform.SetParent(volcanicBlazingSun.transform, false);
            var ehsr = solarFlareHalo.AddComponent<SpriteRenderer>();
            ehsr.sprite = emberHaloSpr;
            ehsr.color = new Color(1.00f, 0.48f, 0.08f, 0.46f);
            ehsr.sortingOrder = -13;
            SetSpriteWorldSize(solarFlareHalo, emberHaloSpr, 10.5f, 10.5f);

            var ashDrift = upperVolcanoDecor.AddComponent<GentleCloudDrifter>();
            ashDrift.items = ashItems;
            ashDrift.baseX = aBaseX;
            ashDrift.baseY = aBaseY;
            ashDrift.driftSpeed = aSpeed;
            ashDrift.bobAmp = aBob;
            ashDrift.phases = aPhase;
            ashDrift.wrapHalfWidth = 22f;

            GameObject mainVolcano = new GameObject("SeamlessVolcanicPanorama2D");
            mainVolcano.transform.SetParent(_arenaRoot, false);
            mainVolcano.transform.position = new Vector3(0f, groundY + 6.4f, 13.4f);
            var mvsr = mainVolcano.AddComponent<SpriteRenderer>();
            mvsr.sprite = panoramaVolcano;
            mvsr.color = Color.white;
            mvsr.sortingOrder = -13;
            SetSpriteWorldSize(mainVolcano, panoramaVolcano, 48.0f, 14.8f);

            float summitY = groundY + 6.4f + 14.8f * 0.35f;

            GameObject craterGlow = new GameObject("CalderaEruptionFireGlow");
            craterGlow.transform.SetParent(_arenaRoot, false);
            craterGlow.transform.position = new Vector3(0f, summitY + 0.15f, 13.2f);
            var clsr = craterGlow.AddComponent<SpriteRenderer>();
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            clsr.sprite = halo;
            clsr.color = new Color(1f, 0.45f, 0.10f, 0.42f);
            clsr.sortingOrder = -12;
            SetSpriteWorldSize(craterGlow, halo, 6.2f, 3.1f);

            GameObject eruptionRoot = new GameObject("VolcanoSmokeAndDebrisSystem");
            eruptionRoot.transform.SetParent(_arenaRoot, false);
            eruptionRoot.transform.position = new Vector3(0f, 0f, 12.8f);

            float[] jetX = { -0.82f, -0.40f, 0f, 0.40f, 0.82f };
            Transform[] fountainTrans = new Transform[jetX.Length];
            SpriteRenderer[] fountainRends = new SpriteRenderer[jetX.Length];
            float[] fountainPhases = new float[jetX.Length];
            for (int f = 0; f < jetX.Length; f++)
            {
                GameObject jet = new GameObject($"CalderaLavaFountainJet_{f}");
                jet.transform.SetParent(eruptionRoot.transform, false);
                jet.transform.localPosition = new Vector3(jetX[f], summitY, 0f);
                jet.transform.localRotation = Quaternion.Euler(0, 0, -jetX[f] * 8f);
                var jsr = jet.AddComponent<SpriteRenderer>();
                jsr.sprite = ProceduralSprites.GetWaterfallStreakRibbon(128, 256, f + 2);
                jsr.sortingOrder = -12;
                fountainTrans[f] = jet.transform;
                fountainRends[f] = jsr;
                fountainPhases[f] = f * 1.15f;
            }

            int smokeCount = 12;
            Transform[] smokeTrans = new Transform[smokeCount];
            SpriteRenderer[] smokeRends = new SpriteRenderer[smokeCount];
            float[] smokeBaseX = new float[smokeCount];
            float[] smokePhase = new float[smokeCount];

            for (int i = 0; i < smokeCount; i++)
            {
                GameObject smoke = new GameObject($"VolcanicEruptionSmokeCloud_{i}");
                smoke.transform.SetParent(eruptionRoot.transform, false);
                float bx = -1.6f + (i % 5) * 0.8f;
                smokeBaseX[i] = bx;
                smokePhase[i] = i * (1f / smokeCount);
                smoke.transform.localPosition = new Vector3(bx, summitY, 0f);
                var smsr = smoke.AddComponent<SpriteRenderer>();
                smsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                smsr.sortingOrder = -11;
                smokeTrans[i] = smoke.transform;
                smokeRends[i] = smsr;
            }

            int debrisCount = 14;
            Transform[] debrisTrans = new Transform[debrisCount];
            float[] debrisBaseX = new float[debrisCount];
            float[] debrisSpeed = new float[debrisCount];
            float[] debrisRot = new float[debrisCount];

            for (int d = 0; d < debrisCount; d++)
            {
                GameObject rock = new GameObject($"FlyingVolcanicScoriaDebris_{d}");
                rock.transform.SetParent(eruptionRoot.transform, false);
                float dx = -15.0f + d * 2.3f;
                float dy = -3.1f + ((d * 5) % 11) * 1.05f;
                debrisBaseX[d] = dx;
                debrisSpeed[d] = 1.25f + (d % 4) * 0.55f;
                debrisRot[d] = (d % 2 == 0 ? 1f : -1f) * (45f + (d % 5) * 28f);

                rock.transform.localPosition = new Vector3(dx, dy, 0f);
                float rScale = 0.22f + (d % 3) * 0.11f;
                rock.transform.localScale = new Vector3(rScale * 1.35f, rScale * 0.85f, 1f);
                var rsr = rock.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, d + 1);
                rsr.color = (d % 3 == 0)
                    ? new Color(1f, 0.50f, 0.10f, 0.88f)
                    : new Color(0.24f, 0.11f, 0.09f, 0.86f);
                rsr.sortingOrder = -10;
                debrisTrans[d] = rock.transform;
            }

            var eruptAnim = eruptionRoot.AddComponent<VolcanoEruptionAnimator>();
            eruptAnim.smokeClouds = smokeTrans;
            eruptAnim.smokeRenderers = smokeRends;
            eruptAnim.smokeBaseX = smokeBaseX;
            eruptAnim.smokePhase = smokePhase;
            eruptAnim.rockDebris = debrisTrans;
            eruptAnim.debrisBaseX = debrisBaseX;
            eruptAnim.debrisSpeed = debrisSpeed;
            eruptAnim.debrisRotSpeed = debrisRot;
            eruptAnim.lavaFountains = fountainTrans;
            eruptAnim.fountainRenderers = fountainRends;
            eruptAnim.fountainBaseX = jetX;
            eruptAnim.fountainPhase = fountainPhases;
            eruptAnim.craterGlowRenderer = clsr;
            eruptAnim.horizonGlowRenderer = mgsr;
            eruptAnim.craterY = summitY;
            eruptAnim.topY = summitY + 7.5f;
        }

        private void BuildCosmicGalaxyArena()
        {
            _shrinePosition = new Vector2(0f, 4.95f);

            BuildCosmicGround();
            BuildSubtleEdgeMarker("CosmicEdgeLeft", -arenaWidth * 0.5f + 0.08f, new Color(0.42f, 0.85f, 1f));
            BuildSubtleEdgeMarker("CosmicEdgeRight", arenaWidth * 0.5f - 0.08f, new Color(0.78f, 0.42f, 1f));

            BuildCosmicMeteorPlatform("CosmicPlat_LowLeft", -8.8f, -1.35f, 5.2f, 0.46f, new Color(0.25f, 0.88f, 1f), 1);
            BuildCosmicMeteorPlatform("CosmicPlat_LowRight", 8.8f, -1.35f, 5.2f, 0.46f, new Color(0.82f, 0.35f, 1f), 2);
            BuildCosmicMeteorPlatform("CosmicPlat_CenterNebula", 0f, 0.55f, 6.5f, 0.48f, new Color(0.95f, 0.42f, 0.85f), 3);
            BuildCosmicMeteorPlatform("CosmicPlat_HighLeft", -11.5f, 2.55f, 4.7f, 0.46f, new Color(0.35f, 0.78f, 1f), 4);
            BuildCosmicMeteorPlatform("CosmicPlat_HighRight", 11.5f, 2.55f, 4.7f, 0.46f, new Color(0.72f, 0.38f, 1f), 5);
            BuildCosmicMeteorPlatform("CosmicPlat_AstralApex", 0f, 3.85f, 4.6f, 0.44f, new Color(1f, 0.88f, 0.42f), 6);

            BuildCosmicSingularityShrine(_shrinePosition);
            BuildCosmicGalaxyBackground();

            GameObject starDriftObj = new GameObject("CosmicStardustDrift");
            starDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = starDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 4;
            drift.bitCount = 68;
        }

        private void BuildCosmicGround()
        {
            GameObject ground = new GameObject("CosmicAsteroidBridge");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 6);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);

            GameObject subAbyss = new GameObject("CosmicDeepAbyssFloorGradient");
            subAbyss.transform.SetParent(_arenaRoot, false);
            subAbyss.transform.position = new Vector3(0f, groundY - 7.3f, 0f);
            var sasr = subAbyss.AddComponent<SpriteRenderer>();
            Sprite subGrad = ProceduralSprites.GetSkyGradientTexture(
                new Color(0.012f, 0.006f, 0.038f),
                new Color(0.032f, 0.016f, 0.095f),
                new Color(0.085f, 0.045f, 0.21f),
                "cosmic_subabyss");
            sasr.sprite = subGrad;
            sasr.color = new Color(1f, 1f, 1f, 0.90f);
            sasr.sortingOrder = 1;
            SetSpriteWorldSize(subAbyss, subGrad, 92f, 16.0f);

            GameObject bridgeDeck = new GameObject("AstralObsidianRunway");
            bridgeDeck.transform.SetParent(_arenaRoot, false);
            bridgeDeck.transform.position = new Vector3(0f, groundY + 0.42f, 0f);
            var bdsr = bridgeDeck.AddComponent<SpriteRenderer>();
            bdsr.sprite = sq;
            bdsr.color = new Color(0.08f, 0.06f, 0.17f, 0.98f);
            bdsr.sortingOrder = 2;
            SetSpriteWorldSize(bridgeDeck, sq, 92f, 0.56f);

            GameObject underEnergyLine = new GameObject("AstralUnderDeckLine");
            underEnergyLine.transform.SetParent(_arenaRoot, false);
            underEnergyLine.transform.position = new Vector3(0f, groundY + 0.12f, 0f);
            var uelsr = underEnergyLine.AddComponent<SpriteRenderer>();
            uelsr.sprite = sq;
            uelsr.color = new Color(0.45f, 0.28f, 0.85f, 0.58f);
            uelsr.sortingOrder = 3;
            SetSpriteWorldSize(underEnergyLine, sq, 92f, 0.07f);

            GameObject topEnergyEdge = new GameObject("AstralStarlightTopTrim");
            topEnergyEdge.transform.SetParent(_arenaRoot, false);
            topEnergyEdge.transform.position = new Vector3(0f, groundY + 0.69f, 0f);
            var tesr = topEnergyEdge.AddComponent<SpriteRenderer>();
            tesr.sprite = sq;
            tesr.color = new Color(0.46f, 0.84f, 1.00f, 0.92f);
            tesr.sortingOrder = 4;
            SetSpriteWorldSize(topEnergyEdge, sq, 92f, 0.07f);

            for (int r = -9; r <= 9; r++)
            {
                GameObject deckPlate = new GameObject($"AstralDeckPlate_{r}");
                deckPlate.transform.SetParent(_arenaRoot, false);
                deckPlate.transform.position = new Vector3(r * 2.6f, groundY + 0.46f, 0f);
                var dpsr = deckPlate.AddComponent<SpriteRenderer>();
                dpsr.sprite = rr;
                dpsr.color = new Color(0.13f, 0.10f, 0.26f, 0.94f);
                dpsr.sortingOrder = 3;
                SetSpriteWorldSize(deckPlate, rr, 2.25f, 0.34f);

                if (r % 2 == 0)
                {
                    GameObject nodeGlow = new GameObject("AstralDeckEnergyNode");
                    nodeGlow.transform.SetParent(_arenaRoot, false);
                    nodeGlow.transform.position = new Vector3(r * 2.6f, groundY + 0.12f, 0f);
                    var ngsr = nodeGlow.AddComponent<SpriteRenderer>();
                    ngsr.sprite = halo;
                    ngsr.color = (r % 4 == 0)
                        ? new Color(0.28f, 0.82f, 1.00f, 0.42f)
                        : new Color(0.75f, 0.36f, 1.00f, 0.42f);
                    ngsr.sortingOrder = 3;
                    SetSpriteWorldSize(nodeGlow, halo, 2.2f, 0.65f);
                }
            }
        }

        private void BuildCosmicSingularityShrine(Vector2 pos)
        {
            GameObject core = new GameObject("AstralSingularityShrine");
            core.transform.SetParent(_arenaRoot, false);
            core.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject nebulaCloud = new GameObject("SingularityNebulaCloud");
            nebulaCloud.transform.SetParent(core.transform, false);
            nebulaCloud.transform.localScale = Vector3.one * 3.6f;
            _shrineAuraRenderer = nebulaCloud.AddComponent<SpriteRenderer>();
            _shrineAuraRenderer.sprite = ProceduralSprites.GetSoftSmokePuff(128);
            _shrineAuraRenderer.color = new Color(0.45f, 0.22f, 0.85f, 0.45f);
            _shrineAuraRenderer.sortingOrder = 4;

            GameObject starCore = new GameObject("SupernovaStarCore");
            starCore.transform.SetParent(core.transform, false);
            starCore.transform.localScale = Vector3.one * 1.15f;
            var scsr = starCore.AddComponent<SpriteRenderer>();
            scsr.sprite = ProceduralSprites.GetDiamondStar(64);
            scsr.color = new Color(0.85f, 0.96f, 1f, 0.98f);
            scsr.sortingOrder = 6;

            GameObject asteroidRing = new GameObject("OrbitingCrystalAsteroids");
            asteroidRing.transform.SetParent(core.transform, false);
            for (int i = 0; i < 5; i++)
            {
                float ang = i * 72f * Mathf.Deg2Rad;
                GameObject rocklet = new GameObject($"AstralCrystallet_{i}");
                rocklet.transform.SetParent(asteroidRing.transform, false);
                rocklet.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.15f, Mathf.Sin(ang) * 1.15f, 0);
                rocklet.transform.localScale = new Vector3(0.42f, 0.26f, 1f);
                rocklet.transform.localRotation = Quaternion.Euler(0, 0, i * 72f);
                var rlsr = rocklet.AddComponent<SpriteRenderer>();
                rlsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, i + 6);
                rlsr.color = (i % 2 == 0) ? new Color(0.35f, 0.85f, 1f, 0.92f) : new Color(0.82f, 0.42f, 1f, 0.92f);
                rlsr.sortingOrder = 5;
            }

            _shrineOrbTransform = starCore.transform;
            _shrineOuterRingTransform = asteroidRing.transform;
        }

        private void BuildCosmicMeteorPlatform(string name, float x, float y, float width, float height, Color crystalColor, int seed)
        {
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(_arenaRoot, false);
            plat.transform.position = new Vector3(x, y, 0);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            col.usedByEffector = true;

            var effector = plat.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useSideBounce = false;
            effector.useSideFriction = false;

            oneWayPlatforms.Add(col);

            Sprite rr = ProceduralSprites.GetRoundedRect(128, 32, 8);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            Sprite halo = ProceduralSprites.GetGlowHalo(128);
            Sprite diamond = ProceduralSprites.GetDiamondStar(64);

            GameObject stardustMist = new GameObject("AsteroidStardustMist");
            stardustMist.transform.SetParent(plat.transform, false);
            stardustMist.transform.localPosition = new Vector3(0f, -0.08f, 0f);
            var smsr = stardustMist.AddComponent<SpriteRenderer>();
            smsr.sprite = halo;
            smsr.color = new Color(crystalColor.r, crystalColor.g, crystalColor.b, 0.24f);
            smsr.sortingOrder = 5;
            SetSpriteWorldSize(stardustMist, halo, width + 1.2f, height + 0.85f);

            GameObject mainDeck = new GameObject("AstralObsidianDeck");
            mainDeck.transform.SetParent(plat.transform, false);
            var sr = mainDeck.AddComponent<SpriteRenderer>();
            sr.sprite = rr;
            sr.color = new Color(0.13f, 0.11f, 0.25f, 0.98f);
            sr.sortingOrder = 7;
            SetSpriteWorldSize(mainDeck, rr, width, height);

            GameObject underBevel = new GameObject("AstralUnderHull");
            underBevel.transform.SetParent(plat.transform, false);
            underBevel.transform.localPosition = new Vector3(0f, -height * 0.30f, 0f);
            var ubsr = underBevel.AddComponent<SpriteRenderer>();
            ubsr.sprite = rr;
            ubsr.color = new Color(0.07f, 0.05f, 0.15f, 0.98f);
            ubsr.sortingOrder = 6;
            SetSpriteWorldSize(underBevel, rr, width * 0.84f, height * 0.55f);

            GameObject crystalEdge = new GameObject("AstralCrystalWalkEdge");
            crystalEdge.transform.SetParent(plat.transform, false);
            crystalEdge.transform.localPosition = new Vector3(0f, height * 0.36f, 0f);
            var cesr = crystalEdge.AddComponent<SpriteRenderer>();
            cesr.sprite = rr;
            cesr.color = Color.Lerp(new Color(0.24f, 0.22f, 0.42f), crystalColor, 0.72f);
            cesr.sortingOrder = 8;
            SetSpriteWorldSize(crystalEdge, rr, width * 0.96f, 0.12f);

            GameObject starTrim = new GameObject("AstralLuminousTopTrim");
            starTrim.transform.SetParent(plat.transform, false);
            starTrim.transform.localPosition = new Vector3(0f, height * 0.47f, 0f);
            var stsr = starTrim.AddComponent<SpriteRenderer>();
            stsr.sprite = sq;
            stsr.color = Color.Lerp(crystalColor, Color.white, 0.55f);
            stsr.sortingOrder = 9;
            SetSpriteWorldSize(starTrim, sq, width * 0.90f, 0.045f);

            float[] cx = { -width * 0.34f, 0f, width * 0.34f };
            Transform[] shardTrans = new Transform[cx.Length];
            for (int i = 0; i < cx.Length; i++)
            {
                GameObject shard = new GameObject($"AstralCrystalShard_{i}");
                shard.transform.SetParent(plat.transform, false);
                shard.transform.localPosition = new Vector3(cx[i], -0.34f, 0f);
                var shsr = shard.AddComponent<SpriteRenderer>();
                shsr.sprite = diamond;
                shsr.color = Color.Lerp(crystalColor, Color.white, 0.35f);
                shsr.sortingOrder = 8;
                SetSpriteWorldSize(shard, diamond, 0.20f, 0.28f);
                shardTrans[i] = shard.transform;
            }

            var floater = plat.AddComponent<CosmicPlatformFloat>();
            floater.baseY = y;
            floater.floatAmplitude = 0.11f;
            floater.floatSpeed = 1.75f;
            floater.phase = x * 0.5f;
            floater.orbitingShards = shardTrans;
        }

        private void BuildCosmicGalaxyBackground()
        {
            Color astralBlue = new Color(0.56f, 0.86f, 1.00f);
            Color starGold = new Color(1.00f, 0.84f, 0.34f);
            Color spaceFog = new Color(0.08f, 0.06f, 0.24f, 0.22f);
            if (ArenaVisualCraft.TryMountPanoramicArtBackdrop(_arenaRoot, 5, arenaWidth, groundY, spaceFog))
            {
                ArenaVisualCraft.EnhanceArenaAtmosphereAndVFX(_arenaRoot, 5, arenaWidth, groundY, astralBlue, starGold, spaceFog);
                return;
            }

            BuildFullBleedSky(
                "DeepSpaceVoidBackdrop",
                new Color(0.065f, 0.028f, 0.155f),
                new Color(0.026f, 0.012f, 0.072f),
                new Color(0.008f, 0.004f, 0.028f),
                "cosmic_galaxy");

            GameObject milkyWayRoot = new GameObject("CosmicMilkyWayBand");
            milkyWayRoot.transform.SetParent(_arenaRoot, false);
            milkyWayRoot.transform.position = new Vector3(0f, 2.8f, 14.6f);
            milkyWayRoot.transform.localRotation = Quaternion.Euler(0, 0, 19f);

            for (int mw = -7; mw <= 7; mw++)
            {
                float mx = mw * 3.4f;
                float curveY = Mathf.Sin(mw * 0.42f) * 0.55f;

                GameObject mwGlow = new GameObject($"MilkyWayGlowPuff_{mw}");
                mwGlow.transform.SetParent(milkyWayRoot.transform, false);
                mwGlow.transform.localPosition = new Vector3(mx, curveY, 0f);
                float coreFocus = Mathf.Clamp01(1f - Mathf.Abs(mw) / 8.5f);
                mwGlow.transform.localScale = new Vector3(9.2f, 3.4f + coreFocus * 1.9f, 1f);
                var mwgsr = mwGlow.AddComponent<SpriteRenderer>();
                mwgsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                mwgsr.color = (mw % 2 == 0)
                    ? new Color(0.28f, 0.48f, 0.95f, 0.14f + coreFocus * 0.12f)
                    : new Color(0.65f, 0.28f, 0.88f, 0.13f + coreFocus * 0.11f);
                mwgsr.sortingOrder = -15;

                if (Mathf.Abs(mw) <= 4)
                {
                    GameObject coreGold = new GameObject($"GalacticCoreAmber_{mw}");
                    coreGold.transform.SetParent(milkyWayRoot.transform, false);
                    coreGold.transform.localPosition = new Vector3(mx * 0.85f, curveY + 0.12f, 0f);
                    coreGold.transform.localScale = new Vector3(5.8f, 1.85f, 1f);
                    var cgsr = coreGold.AddComponent<SpriteRenderer>();
                    cgsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                    cgsr.color = new Color(1.0f, 0.82f, 0.52f, 0.12f * coreFocus);
                    cgsr.sortingOrder = -14;

                    GameObject dustLane = new GameObject($"GalacticDarkDustRift_{mw}");
                    dustLane.transform.SetParent(milkyWayRoot.transform, false);
                    dustLane.transform.localPosition = new Vector3(mx + 0.4f, curveY - 0.08f, 0f);
                    dustLane.transform.localScale = new Vector3(4.8f, 0.85f, 1f);
                    var dlsr = dustLane.AddComponent<SpriteRenderer>();
                    dlsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                    dlsr.color = new Color(0.02f, 0.01f, 0.05f, 0.42f);
                    dlsr.sortingOrder = -14;
                }
            }

            GameObject shootingStarRoot = new GameObject("CosmicShootingStarSystem");
            shootingStarRoot.transform.SetParent(_arenaRoot, false);
            shootingStarRoot.transform.position = new Vector3(0f, 0f, 13.9f);

            int meteorCount = 4;
            Transform[] meteorTrans = new Transform[meteorCount];
            SpriteRenderer[] meteorTails = new SpriteRenderer[meteorCount];
            SpriteRenderer[] meteorHeads = new SpriteRenderer[meteorCount];
            Vector2[] mStarts =
            {
                new Vector2(-11.5f, 9.5f),
                new Vector2(8.5f, 10.0f),
                new Vector2(-2.0f, 10.2f),
                new Vector2(15.5f, 8.8f)
            };
            Vector2[] mVectors =
            {
                new Vector2(12.5f, -6.2f),
                new Vector2(-13.0f, -6.4f),
                new Vector2(11.4f, -5.6f),
                new Vector2(-11.8f, -5.8f)
            };
            float[] mCycles = { 5.2f, 6.8f, 7.6f, 6.1f };
            float[] mPhases = { 0.8f, 2.7f, 4.9f, 1.9f };

            for (int m = 0; m < meteorCount; m++)
            {
                GameObject mObj = new GameObject($"ShootingStarMeteor_{m}");
                mObj.transform.SetParent(shootingStarRoot.transform, false);
                float angle = Mathf.Atan2(mVectors[m].y, mVectors[m].x) * Mathf.Rad2Deg;
                mObj.transform.localRotation = Quaternion.Euler(0, 0, angle);

                GameObject mTail = new GameObject("MeteorLuminousTail");
                mTail.transform.SetParent(mObj.transform, false);
                mTail.transform.localPosition = new Vector3(-1.35f, 0f, 0f);
                mTail.transform.localScale = new Vector3(2.8f, 0.09f, 1f);
                mTail.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var mtsr = mTail.AddComponent<SpriteRenderer>();
                mtsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
                mtsr.color = (m % 2 == 0)
                    ? new Color(0.55f, 0.92f, 1.00f, 0f)
                    : new Color(0.95f, 0.78f, 1.00f, 0f);
                mtsr.sortingOrder = -13;

                GameObject mHead = new GameObject("MeteorSparkHead");
                mHead.transform.SetParent(mObj.transform, false);
                mHead.transform.localScale = Vector3.one * 0.28f;
                var mhsr = mHead.AddComponent<SpriteRenderer>();
                mhsr.sprite = ProceduralSprites.GetDiamondStar(64);
                mhsr.color = new Color(1f, 0.98f, 0.92f, 0f);
                mhsr.sortingOrder = -13;

                meteorTrans[m] = mObj.transform;
                meteorTails[m] = mtsr;
                meteorHeads[m] = mhsr;
            }

            var shootAnim = shootingStarRoot.AddComponent<CosmicShootingStarAnimator>();
            shootAnim.meteors = meteorTrans;
            shootAnim.tailRenderers = meteorTails;
            shootAnim.headRenderers = meteorHeads;
            shootAnim.startPositions = mStarts;
            shootAnim.travelVectors = mVectors;
            shootAnim.cycleDurations = mCycles;
            shootAnim.phaseOffsets = mPhases;

            GameObject nebulaCluster = new GameObject("OrganicDeepSpaceNebulaClouds");
            nebulaCluster.transform.SetParent(_arenaRoot, false);
            nebulaCluster.transform.position = new Vector3(0.5f, 3.2f, 14.4f);

            Vector3[] nebPos = {
                new Vector3(-8.5f, 2.2f, 0),
                new Vector3(0f, 0f, 0),
                new Vector3(8.8f, -0.8f, 0),
                new Vector3(-3.8f, -2.2f, 0),
                new Vector3(5.4f, 1.4f, 0)
            };
            Vector3[] nebScale = {
                new Vector3(13.5f, 7.2f, 1f),
                new Vector3(14.5f, 8.2f, 1f),
                new Vector3(12.8f, 6.8f, 1f),
                new Vector3(11.5f, 5.8f, 1f),
                new Vector3(11.2f, 6.2f, 1f)
            };
            Color[] nebCols = {
                new Color(0.18f, 0.05f, 0.42f, 0.22f),
                new Color(0.32f, 0.06f, 0.48f, 0.18f),
                new Color(0.05f, 0.24f, 0.42f, 0.20f),
                new Color(0.42f, 0.08f, 0.38f, 0.15f),
                new Color(0.14f, 0.30f, 0.56f, 0.18f)
            };

            for (int n = 0; n < nebPos.Length; n++)
            {
                GameObject cloud = new GameObject($"NebulaDustCloud_{n}");
                cloud.transform.SetParent(nebulaCluster.transform, false);
                cloud.transform.localPosition = nebPos[n];
                cloud.transform.localScale = nebScale[n];
                cloud.transform.localRotation = Quaternion.Euler(0, 0, -18f + n * 12f);
                var ncsr = cloud.AddComponent<SpriteRenderer>();
                ncsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                ncsr.color = nebCols[n];
                ncsr.sortingOrder = -14;
            }

            GameObject starfieldRoot = new GameObject("TwinklingDeepSpaceStarfield");
            starfieldRoot.transform.SetParent(_arenaRoot, false);
            starfieldRoot.transform.position = new Vector3(0, 0, 14.0f);

            int totalStars = 260;
            Transform[] starTransforms = new Transform[totalStars];
            SpriteRenderer[] starRenderers = new SpriteRenderer[totalStars];
            Color[] starColors = new Color[totalStars];
            float[] starScales = new float[totalStars];
            float[] starSpeeds = new float[totalStars];
            float[] starPhases = new float[totalStars];

            Color[] spectralPalette = {
                new Color(0.72f, 0.88f, 1.00f, 0.95f),
                new Color(0.98f, 0.98f, 1.00f, 0.92f),
                new Color(1.00f, 0.92f, 0.72f, 0.90f),
                new Color(1.00f, 0.78f, 0.65f, 0.88f),
                new Color(0.62f, 0.95f, 1.00f, 0.94f)
            };

            for (int i = 0; i < totalStars; i++)
            {
                GameObject star = new GameObject($"TwinklingStar_{i}");
                star.transform.SetParent(starfieldRoot.transform, false);

                float hx = Mathf.Sin(i * 12.9898f + 4.1414f) * 43758.5453f;
                float fracX = hx - Mathf.Floor(hx);
                float hy = Mathf.Sin(i * 78.233f + 9.415f) * 28461.321f;
                float fracY = hy - Mathf.Floor(hy);

                float sx = Mathf.Lerp(-32f, 32f, fracX);
                float sy = Mathf.Lerp(-12f, 20f, fracY);
                star.transform.localPosition = new Vector3(sx, sy, 0);

                bool isBrightStar = (i % 9 == 0);
                float baseSc = isBrightStar
                    ? (0.15f + (i % 3) * 0.045f)
                    : (0.045f + (i % 5) * 0.018f);

                star.transform.localScale = Vector3.one * baseSc;
                var stsr = star.AddComponent<SpriteRenderer>();
                stsr.sprite = isBrightStar
                    ? ProceduralSprites.GetDiamondStar(64)
                    : ProceduralSprites.GetGlowHalo(128);

                Color sc = spectralPalette[i % spectralPalette.Length];
                stsr.color = sc;
                stsr.sortingOrder = -14;

                starTransforms[i] = star.transform;
                starRenderers[i] = stsr;
                starColors[i] = sc;
                starScales[i] = baseSc;
                starSpeeds[i] = 1.6f + (i % 7) * 0.72f;
                starPhases[i] = i * 0.83f;
            }

            var twinkler = starfieldRoot.AddComponent<CosmicStarfieldTwinkler>();
            twinkler.stars = starTransforms;
            twinkler.starRenderers = starRenderers;
            twinkler.baseColors = starColors;
            twinkler.baseScales = starScales;
            twinkler.speeds = starSpeeds;
            twinkler.phases = starPhases;

            BuildMainRingedGasGiant(new Vector3(-11.4f, 5.2f, 13.5f));
            BuildDistantExoplanets();
        }

        private void BuildMainRingedGasGiant(Vector3 pos)
        {
            GameObject planetRoot = new GameObject("Textured3DRingedGasGiant");
            planetRoot.transform.SetParent(_arenaRoot, false);
            planetRoot.transform.position = pos;

            GameObject atmoHalo = new GameObject("GasGiantAtmosphereLimbGlow");
            atmoHalo.transform.SetParent(planetRoot.transform, false);
            atmoHalo.transform.localScale = Vector3.one * 5.2f;
            var ahsr = atmoHalo.AddComponent<SpriteRenderer>();
            ahsr.sprite = ProceduralSprites.GetGlowHalo(128);
            ahsr.color = new Color(0.22f, 0.65f, 1.0f, 0.28f);
            ahsr.sortingOrder = -13;

            GameObject planetWithRings = new GameObject("Integrated3DRingedGasGiant");
            planetWithRings.transform.SetParent(planetRoot.transform, false);
            planetWithRings.transform.localScale = Vector3.one * 4.25f;
            var pbsr = planetWithRings.AddComponent<SpriteRenderer>();
            pbsr.sprite = ProceduralSprites.GetRealisticRingedGasGiant(384, 256);
            pbsr.color = Color.white;
            pbsr.sortingOrder = -12;
        }

        private void BuildDistantExoplanets()
        {
            GameObject crimsonPlanet = new GameObject("DistantCrimsonAmberPlanet");
            crimsonPlanet.transform.SetParent(_arenaRoot, false);
            crimsonPlanet.transform.position = new Vector3(11.8f, 5.6f, 13.6f);
            crimsonPlanet.transform.localScale = Vector3.one * 2.15f;
            var cpsr = crimsonPlanet.AddComponent<SpriteRenderer>();
            cpsr.sprite = ProceduralSprites.GetTexturedGasGiant(256, 1);
            cpsr.color = Color.white;
            cpsr.sortingOrder = -13;

            GameObject iceGiant = new GameObject("HighOrbitIceTealPlanet");
            iceGiant.transform.SetParent(_arenaRoot, false);
            iceGiant.transform.position = new Vector3(-4.8f, 6.85f, 13.7f);
            iceGiant.transform.localScale = Vector3.one * 1.35f;
            var igsr = iceGiant.AddComponent<SpriteRenderer>();
            igsr.sprite = ProceduralSprites.GetTexturedGasGiant(256, 2);
            igsr.color = Color.white;
            igsr.sortingOrder = -13;

            GameObject rightCenterRinged = new GameObject("MidRightVioletRingedExoplanet");
            rightCenterRinged.transform.SetParent(_arenaRoot, false);
            rightCenterRinged.transform.position = new Vector3(5.6f, 0.72f, 13.5f);
            rightCenterRinged.transform.localRotation = Quaternion.Euler(0, 0, -24f);

            GameObject rcHalo = new GameObject("VioletExoplanetAura");
            rcHalo.transform.SetParent(rightCenterRinged.transform, false);
            rcHalo.transform.localScale = Vector3.one * 3.1f;
            var rchsr = rcHalo.AddComponent<SpriteRenderer>();
            rchsr.sprite = ProceduralSprites.GetGlowHalo(128);
            rchsr.color = new Color(0.58f, 0.34f, 0.98f, 0.28f);
            rchsr.sortingOrder = -14;

            GameObject rcBody = new GameObject("VioletRingedBody");
            rcBody.transform.SetParent(rightCenterRinged.transform, false);
            rcBody.transform.localScale = Vector3.one * 1.92f;
            var rcbsr = rcBody.AddComponent<SpriteRenderer>();
            rcbsr.sprite = ProceduralSprites.GetRealisticRingedGasGiant(384, 256);
            rcbsr.color = new Color(0.84f, 0.70f, 1.00f, 0.92f);
            rcbsr.sortingOrder = -13;

            GameObject companionMoon = new GameObject("VioletPlanetOrbitingMoon");
            companionMoon.transform.SetParent(_arenaRoot, false);
            companionMoon.transform.position = new Vector3(7.65f, 1.95f, 13.6f);
            companionMoon.transform.localScale = Vector3.one * 0.62f;
            var cmsr = companionMoon.AddComponent<SpriteRenderer>();
            cmsr.sprite = ProceduralSprites.GetRealisticBloodMoon(256);
            cmsr.color = new Color(0.74f, 0.86f, 1.00f, 0.88f);
            cmsr.sortingOrder = -13;

            GameObject craterMoon = new GameObject("LowHorizonCrateredLunarBody");
            craterMoon.transform.SetParent(_arenaRoot, false);
            craterMoon.transform.position = new Vector3(13.6f, 0.85f, 13.7f);
            craterMoon.transform.localScale = Vector3.one * 1.45f;
            var lmsr = craterMoon.AddComponent<SpriteRenderer>();
            lmsr.sprite = ProceduralSprites.GetRealisticBloodMoon(256);
            lmsr.color = new Color(0.62f, 0.72f, 0.88f, 0.90f);
            lmsr.sortingOrder = -13;
        }
    }
}
