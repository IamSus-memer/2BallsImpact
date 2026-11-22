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

        private Camera _cam;
        private Vector3 _shakeOffset = Vector3.zero;
        private float _shakeIntensity = 0f;
        private float _shakeDuration = 0f;
        private float _zoomPunch = 0f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        private void LateUpdate()
        {
            if (p1 == null || p2 == null) return;
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == Core.MatchState.Paused)) return;

            Vector3 center = (p1.transform.position + p2.transform.position) * 0.5f;
            center.y = Mathf.Max(center.y + 1.25f, 0.2f);
            center.z = -10f;

            float distance = Vector2.Distance(p1.transform.position, p2.transform.position);
            float targetZoom = Mathf.Lerp(minZoom, maxZoom, distance / zoomLimiter);
            float punchedZoom = Mathf.Max(minZoom * 0.82f, targetZoom - _zoomPunch);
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
        public float minY = -5f;
        public float maxY = 9.5f;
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
        public SpriteRenderer craterGlowRenderer;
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

            if (smokeClouds != null)
            {
                float span = topY - craterY;
                for (int i = 0; i < smokeClouds.Length; i++)
                {
                    if (smokeClouds[i] == null) continue;
                    float cycle = ((t * (1.15f + (i % 3) * 0.28f) + smokePhase[i]) % 1f);
                    float y = craterY + cycle * span;
                    float spread = (i % 2 == 0 ? 1f : -1f) * cycle * (1.2f + (i % 4) * 0.65f);
                    float sway = Mathf.Sin(t * 1.8f + i * 1.3f) * (0.35f + cycle * 0.85f);
                    smokeClouds[i].localPosition = new Vector3(smokeBaseX[i] + spread + sway, y, 0f);

                    float scale = Mathf.Lerp(2.2f, 6.2f, cycle);
                    smokeClouds[i].localScale = new Vector3(scale * 1.25f, scale * 0.95f, 1f);
                    smokeClouds[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.7f + i) * 18f);

                    if (smokeRenderers != null && i < smokeRenderers.Length && smokeRenderers[i] != null)
                    {
                        Color fireCol = new Color(1f, 0.38f, 0.08f, 0.68f);
                        Color ashCol = new Color(0.16f, 0.11f, 0.10f, 0.58f);
                        Color c = (cycle < 0.35f)
                            ? Color.Lerp(fireCol, ashCol, cycle / 0.35f)
                            : ashCol;
                        float fade = (cycle < 0.15f) ? (cycle / 0.15f) : Mathf.Clamp01((1f - cycle) / 0.45f);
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
                        p.y = -3.8f;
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
                        float sway = Mathf.Sin(t * 2.4f + phase + i * 1.5f) * 0.06f;
                        Vector3 lp = orbitingShards[i].localPosition;
                        lp.y = -0.65f + sway;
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

    public class ArenaBuilder : MonoBehaviour
    {
        public static ArenaBuilder Instance;

        public float arenaWidth = 34f;
        public float groundY = -4.5f;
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
                Destroy(_arenaRoot.gameObject);
            }
            oneWayPlatforms.Clear();
            _shrineOrbTransform = null;
            _shrineOuterRingTransform = null;
            _shrineAuraRenderer = null;
            _windStreamVisuals[0] = null;
            _windStreamVisuals[1] = null;
            _p1HpAccumulator = 0f;
            _p2HpAccumulator = 0f;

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
                default:
                    BuildCyberCityArena();
                    break;
            }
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

            if (UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState != Core.MatchState.Fighting)
                return;

            if (Core.GameManager.Instance != null)
            {
                ProcessTacticalZonesForFighter(Core.GameManager.Instance.player1);
                ProcessTacticalZonesForFighter(Core.GameManager.Instance.player2);
            }
        }

        private void ProcessTacticalZonesForFighter(FighterController f)
        {
            if (f == null || f.IsDead) return;

            f.SetArenaGravityScale(currentArenaType == Core.ArenaType.CosmicGalaxy ? 0.65f : 1.0f);

            if (currentArenaType == Core.ArenaType.AncientTemple)
            {
                bool inBloodAltar = Mathf.Abs(f.transform.position.x) <= 5.0f;
                if (inBloodAltar)
                {
                    f.damageMultiplier = 1.25f;
                    f.speedMultiplier = 1.12f;
                    f.jumpMultiplier = 1.08f;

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
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(1f, 0.25f, 0.2f, 0.55f);
                    }
                }
                return;
            }

            if (currentArenaType == Core.ArenaType.MysticWaterfall)
            {
                f.damageMultiplier = 1.0f;
                bool inWaterfallStream = Mathf.Abs(f.transform.position.x) <= 4.8f;
                if (inWaterfallStream && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 5.5f * Time.deltaTime);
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

                if (Mathf.Abs(f.transform.position.x) >= 11.2f)
                {
                    f.speedMultiplier = 1.22f;
                    f.jumpMultiplier = 1.25f;
                }
                else
                {
                    f.speedMultiplier = 1.0f;
                    f.jumpMultiplier = 1.0f;
                }
                return;
            }

            if (currentArenaType == Core.ArenaType.VolcanicCanyon)
            {
                float absX = Mathf.Abs(f.transform.position.x);
                bool inThermalGeyser = Mathf.Abs(absX - 11.8f) <= 2.1f && f.transform.position.y <= 3.2f;
                if (inThermalGeyser)
                {
                    f.speedMultiplier = 1.30f;
                    f.jumpMultiplier = 1.35f;
                    f.ApplyUpdraftLift(13.8f);
                }
                else
                {
                    f.speedMultiplier = 1.0f;
                    f.jumpMultiplier = 1.0f;
                }

                f.damageMultiplier = (absX <= 4.5f) ? 1.12f : 1.0f;

                float distToMagmaCore = Vector2.Distance(f.transform.position, _shrinePosition);
                if (distToMagmaCore <= 2.1f && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 7.0f * Time.deltaTime);
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(1f, 0.45f, 0.1f, 0.55f);
                    }
                }
                return;
            }

            if (currentArenaType == Core.ArenaType.CosmicGalaxy)
            {
                f.damageMultiplier = 1.0f;
                f.speedMultiplier = 1.15f;
                f.jumpMultiplier = 1.18f;

                float distToNebulaCore = Vector2.Distance(f.transform.position, _shrinePosition);
                if (distToNebulaCore <= 2.2f && f.state != Core.FighterState.HitStun)
                {
                    f.currentMana = Mathf.Min(f.maxMana, f.currentMana + 8.5f * Time.deltaTime);
                    if (_shrineAuraRenderer != null)
                    {
                        _shrineAuraRenderer.color = new Color(0.8f, 0.35f, 1f, 0.55f);
                    }
                }
                return;
            }

            f.damageMultiplier = 1.0f;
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

            if (inWindVent)
            {
                f.speedMultiplier = 1.28f;
                f.jumpMultiplier = 1.38f;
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
                if (_shrineAuraRenderer != null)
                {
                    _shrineAuraRenderer.color = new Color(f.themeColor.r, f.themeColor.g, f.themeColor.b, 0.45f);
                }
            }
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
            GameObject sky = new GameObject("CyberNightSky");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(arenaWidth * 1.6f, 20f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.08f, 0.04f, 0.18f, 0.98f);
            ssr.sortingOrder = -16;

            GameObject horizonHaze = new GameObject("CyberHorizonHaze");
            horizonHaze.transform.SetParent(_arenaRoot, false);
            horizonHaze.transform.position = new Vector3(0, -1.8f, 14.5f);
            horizonHaze.transform.localScale = new Vector3(arenaWidth * 1.5f, 6.5f, 1f);
            var hhsr = horizonHaze.AddComponent<SpriteRenderer>();
            hhsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            hhsr.color = new Color(0.22f, 0.08f, 0.35f, 0.45f);
            hhsr.sortingOrder = -15;

            for (int i = 0; i < 7; i++)
            {
                float gridY = -3.8f + i * 1.1f;
                GameObject horizonLine = new GameObject($"HorizonGrid_{i}");
                horizonLine.transform.SetParent(_arenaRoot, false);
                horizonLine.transform.position = new Vector3(0, gridY, 14f);
                horizonLine.transform.localScale = new Vector3(arenaWidth * 1.4f, 0.05f, 1f);
                var hlsr = horizonLine.AddComponent<SpriteRenderer>();
                hlsr.sprite = ProceduralSprites.GetSolidSquare(32);
                hlsr.color = new Color(0.1f, 0.65f, 0.95f, 0.22f + i * 0.035f);
                hlsr.sortingOrder = -15;
            }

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
            _shrinePosition = new Vector2(0f, 3.95f);

            BuildTempleGround();
            BuildTempleBoundaryGatePillar("WallLeft", -arenaWidth * 0.5f, 5f, 1.2f, 24f);
            BuildTempleBoundaryGatePillar("WallRight", arenaWidth * 0.5f, 5f, 1.2f, 24f);

            BuildTempleWoodPlatform("TemplePlat_LowLeft", -9.5f, -1.35f, 5.4f, 0.46f);
            BuildTempleWoodPlatform("TemplePlat_LowRight", 9.5f, -1.35f, 5.4f, 0.46f);
            BuildTempleWoodPlatform("TemplePlat_MidLeft", -4.8f, 0.75f, 4.8f, 0.46f);
            BuildTempleWoodPlatform("TemplePlat_MidRight", 4.8f, 0.75f, 4.8f, 0.46f);
            BuildTempleWoodPlatform("TemplePlat_BloodAltarApex", 0f, 2.75f, 5.8f, 0.50f);

            BuildBloodMoonShrineOrb(_shrinePosition);
            BuildAncientTempleBackground();

            GameObject sakuraDriftObj = new GameObject("SakuraPetalDrift");
            sakuraDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = sakuraDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 1;
            drift.bitCount = 58;
        }

        private void BuildTempleBoundaryGatePillar(string name, float x, float y, float width, float height)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(_arenaRoot, false);
            wall.transform.position = new Vector3(x, y, 0);
            wall.transform.localScale = new Vector3(width, height, 1f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.24f, 0.06f, 0.05f, 0.98f);
            sr.sortingOrder = 4;

            GameObject goldBand = new GameObject("PillarGoldRing");
            goldBand.transform.SetParent(wall.transform, false);
            goldBand.transform.localPosition = new Vector3(0, -0.25f, 0);
            goldBand.transform.localScale = new Vector3(1.08f, 0.04f, 1f);
            var gbsr = goldBand.AddComponent<SpriteRenderer>();
            gbsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gbsr.color = new Color(0.92f, 0.68f, 0.22f);
            gbsr.sortingOrder = 5;
        }

        private void BuildTempleGround()
        {
            GameObject ground = new GameObject("TempleGroundPlatform");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.12f, 0.05f, 0.04f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            GameObject stoneBase = new GameObject("TempleStoneFoundation");
            stoneBase.transform.SetParent(ground.transform, false);
            stoneBase.transform.localPosition = new Vector3(0, 0.15f, 0);
            stoneBase.transform.localScale = new Vector3(1f, 0.45f, 1f);
            var sbsr = stoneBase.AddComponent<SpriteRenderer>();
            sbsr.sprite = ProceduralSprites.GetSolidSquare(32);
            sbsr.color = new Color(0.22f, 0.14f, 0.12f);
            sbsr.sortingOrder = 2;

            GameObject woodDeck = new GameObject("DojoWoodFloor");
            woodDeck.transform.SetParent(ground.transform, false);
            woodDeck.transform.localPosition = new Vector3(0, 0.44f, 0);
            woodDeck.transform.localScale = new Vector3(1f, 0.16f, 1f);
            var wdsr = woodDeck.AddComponent<SpriteRenderer>();
            wdsr.sprite = ProceduralSprites.GetSolidSquare(32);
            wdsr.color = new Color(0.38f, 0.14f, 0.09f);
            wdsr.sortingOrder = 3;

            GameObject tatamiSurface = new GameObject("WarmCedarTopTrim");
            tatamiSurface.transform.SetParent(_arenaRoot, false);
            tatamiSurface.transform.position = new Vector3(0, groundY + 0.70f, 0);
            tatamiSurface.transform.localScale = new Vector3(arenaWidth * 0.99f, 0.09f, 1f);
            var gtsr = tatamiSurface.AddComponent<SpriteRenderer>();
            gtsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gtsr.color = new Color(0.82f, 0.54f, 0.24f, 0.95f);
            gtsr.sortingOrder = 4;

            GameObject altarZoneFloor = new GameObject("BloodMoonAltarMat");
            altarZoneFloor.transform.SetParent(_arenaRoot, false);
            altarZoneFloor.transform.position = new Vector3(0, groundY + 0.72f, 0);
            altarZoneFloor.transform.localScale = new Vector3(10.0f, 0.13f, 1f);
            var azsr = altarZoneFloor.AddComponent<SpriteRenderer>();
            azsr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            azsr.color = new Color(0.75f, 0.12f, 0.12f, 0.98f);
            azsr.sortingOrder = 5;

            for (int m = -2; m <= 2; m++)
            {
                GameObject mistPuff = new GameObject($"GroundBloodMist_{m}");
                mistPuff.transform.SetParent(_arenaRoot, false);
                mistPuff.transform.position = new Vector3(m * 2.1f, groundY + 1.05f, 0);
                mistPuff.transform.localScale = new Vector3(3.6f, 1.3f, 1f);
                var mpsr = mistPuff.AddComponent<SpriteRenderer>();
                mpsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                mpsr.color = new Color(0.85f, 0.16f, 0.14f, 0.22f);
                mpsr.sortingOrder = 2;
            }

            BuildStoneLanternPillar("AltarPillar_Left", -5.0f, groundY + 0.7f);
            BuildStoneLanternPillar("AltarPillar_Right", 5.0f, groundY + 0.7f);
            BuildStoneLanternPillar("OuterLantern_Left", -12.5f, groundY + 0.7f);
            BuildStoneLanternPillar("OuterLantern_Right", 12.5f, groundY + 0.7f);

            for (float px = -15.5f; px <= 15.5f; px += 1.8f)
            {
                GameObject plankSeam = new GameObject($"WoodPlankSeam_{px}");
                plankSeam.transform.SetParent(_arenaRoot, false);
                plankSeam.transform.position = new Vector3(px, groundY + 0.42f, 0);
                plankSeam.transform.localScale = new Vector3(0.06f, 0.52f, 1f);
                var pssr = plankSeam.AddComponent<SpriteRenderer>();
                pssr.sprite = ProceduralSprites.GetSolidSquare(32);
                pssr.color = new Color(0.16f, 0.06f, 0.04f, 0.75f);
                pssr.sortingOrder = 4;
            }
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

            GameObject contrastShadow = new GameObject("PlatformSeparationShadow");
            contrastShadow.transform.SetParent(plat.transform, false);
            contrastShadow.transform.localPosition = new Vector3(0, -0.25f, 0);
            contrastShadow.transform.localScale = new Vector3(1.06f, 2.35f, 1f);
            var cssr = contrastShadow.AddComponent<SpriteRenderer>();
            cssr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 8);
            cssr.color = new Color(0.03f, 0.01f, 0.02f, 0.85f);
            cssr.sortingOrder = 5;

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 4);
            sr.color = new Color(0.18f, 0.05f, 0.04f, 1f);
            sr.sortingOrder = 7;

            GameObject vermilionBand = new GameObject("LacqueredVermilionBeam");
            vermilionBand.transform.SetParent(plat.transform, false);
            vermilionBand.transform.localPosition = new Vector3(0, 0.05f, 0);
            vermilionBand.transform.localScale = new Vector3(0.96f, 0.42f, 1f);
            var vbsr = vermilionBand.AddComponent<SpriteRenderer>();
            vbsr.sprite = ProceduralSprites.GetSolidSquare(32);
            vbsr.color = new Color(0.68f, 0.12f, 0.10f, 1f);
            vbsr.sortingOrder = 8;

            float[] bx = { -0.35f, 0f, 0.35f };
            for (int b = 0; b < bx.Length; b++)
            {
                GameObject bracket = new GameObject($"TokyoTimberBracket_{b}");
                bracket.transform.SetParent(plat.transform, false);
                bracket.transform.localPosition = new Vector3(bx[b], -0.68f, 0);
                bracket.transform.localScale = new Vector3(0.16f, 0.65f, 1f);
                var brsr = bracket.AddComponent<SpriteRenderer>();
                brsr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 4);
                brsr.color = new Color(0.26f, 0.07f, 0.05f, 1f);
                brsr.sortingOrder = 6;

                GameObject goldPin = new GameObject("BracketGoldStud");
                goldPin.transform.SetParent(bracket.transform, false);
                goldPin.transform.localPosition = new Vector3(0, 0.12f, 0);
                goldPin.transform.localScale = new Vector3(0.45f, 0.28f, 1f);
                var gpsr = goldPin.AddComponent<SpriteRenderer>();
                gpsr.sprite = ProceduralSprites.GetSolidSquare(32);
                gpsr.color = new Color(0.96f, 0.78f, 0.28f, 1f);
                gpsr.sortingOrder = 7;
            }

            GameObject topWoodDeck = new GameObject("PolishedCedarWalkableDeck");
            topWoodDeck.transform.SetParent(plat.transform, false);
            topWoodDeck.transform.localPosition = new Vector3(0, 0.44f, 0);
            topWoodDeck.transform.localScale = new Vector3(1.02f, 0.32f, 1f);
            var tgsr = topWoodDeck.AddComponent<SpriteRenderer>();
            tgsr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 4);
            tgsr.color = new Color(0.95f, 0.72f, 0.28f, 1f);
            tgsr.sortingOrder = 8;

            GameObject goldTopEdge = new GameObject("LuminousGoldWalkwayTrim");
            goldTopEdge.transform.SetParent(plat.transform, false);
            goldTopEdge.transform.localPosition = new Vector3(0, 0.56f, 0);
            goldTopEdge.transform.localScale = new Vector3(1.02f, 0.12f, 1f);
            var gtesr = goldTopEdge.AddComponent<SpriteRenderer>();
            gtesr.sprite = ProceduralSprites.GetSolidSquare(32);
            gtesr.color = new Color(1.00f, 0.95f, 0.58f, 1f);
            gtesr.sortingOrder = 9;

            float[] endX = { -0.49f, 0.49f };
            for (int e = 0; e < 2; e++)
            {
                GameObject endCap = new GameObject($"BrassBeamEndCap_{e}");
                endCap.transform.SetParent(plat.transform, false);
                endCap.transform.localPosition = new Vector3(endX[e], 0.18f, 0);
                endCap.transform.localScale = new Vector3(0.045f, 0.92f, 1f);
                var ecsr = endCap.AddComponent<SpriteRenderer>();
                ecsr.sprite = ProceduralSprites.GetSolidSquare(32);
                ecsr.color = new Color(0.98f, 0.82f, 0.32f, 1f);
                ecsr.sortingOrder = 9;
            }

            BuildHangingTempleLantern(plat.transform, new Vector3(-0.43f, -0.45f, 0), x * 0.5f);
            BuildHangingTempleLantern(plat.transform, new Vector3(0.43f, -0.45f, 0), x * 0.5f + 1.4f);
        }

        private void BuildHangingTempleLantern(Transform parent, Vector3 localMountPos, float phase)
        {
            GameObject pivot = new GameObject("HangingLanternPivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localMountPos;

            GameObject body = new GameObject("TraditionalPaperLantern");
            body.transform.SetParent(pivot.transform, false);
            body.transform.localPosition = new Vector3(0, -0.95f, 0);
            body.transform.localScale = new Vector3(0.18f, 2.2f, 1f);
            var bsr = body.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetLantern(48, 64);
            bsr.color = Color.white;
            bsr.sortingOrder = 7;

            GameObject halo = new GameObject("LanternCandleHalo");
            halo.transform.SetParent(body.transform, false);
            halo.transform.localScale = Vector3.one * 2.4f;
            var hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetGlowHalo(128);
            hsr.color = new Color(1f, 0.45f, 0.15f, 0.42f);
            hsr.sortingOrder = 6;

            var sway = pivot.AddComponent<TempleLanternSway>();
            sway.phase = phase;
            sway.swayAngle = 6.5f;
            sway.swaySpeed = 2.1f;
            sway.candleHalo = hsr;
            sway.baseAlpha = 0.42f;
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
            GameObject sky = new GameObject("BloodMoonNightSky");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(arenaWidth * 1.6f, 20f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.11f, 0.02f, 0.04f, 0.99f);
            ssr.sortingOrder = -16;

            GameObject crimsonMist = new GameObject("CrimsonHorizonMist");
            crimsonMist.transform.SetParent(_arenaRoot, false);
            crimsonMist.transform.position = new Vector3(0, -1.4f, 14.5f);
            crimsonMist.transform.localScale = new Vector3(arenaWidth * 1.5f, 8.0f, 1f);
            var cmsr = crimsonMist.AddComponent<SpriteRenderer>();
            cmsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            cmsr.color = new Color(0.45f, 0.08f, 0.10f, 0.38f);
            cmsr.sortingOrder = -15;

            GameObject moonGlow = new GameObject("BloodMoonAtmosphericHalo");
            moonGlow.transform.SetParent(_arenaRoot, false);
            moonGlow.transform.position = new Vector3(0, 4.4f, 14f);
            moonGlow.transform.localScale = Vector3.one * 13.5f;
            var mgsr = moonGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = ProceduralSprites.GetGlowHalo(128);
            mgsr.color = new Color(0.88f, 0.18f, 0.12f, 0.38f);
            mgsr.sortingOrder = -14;

            GameObject bloodMoon = new GameObject("Realistic3DBloodMoon");
            bloodMoon.transform.SetParent(_arenaRoot, false);
            bloodMoon.transform.position = new Vector3(0, 4.4f, 13.8f);
            bloodMoon.transform.localScale = Vector3.one * 3.1f;
            var bmsr = bloodMoon.AddComponent<SpriteRenderer>();
            bmsr.sprite = ProceduralSprites.GetRealisticBloodMoon(256);
            bmsr.color = Color.white;
            bmsr.sortingOrder = -13;

            float[] cloudX = { -3.2f, 2.8f };
            float[] cloudY = { 5.4f, 3.2f };
            for (int c = 0; c < 2; c++)
            {
                GameObject moonCloud = new GameObject($"MoonNightCloud_{c}");
                moonCloud.transform.SetParent(_arenaRoot, false);
                moonCloud.transform.position = new Vector3(cloudX[c], cloudY[c], 13.5f);
                moonCloud.transform.localScale = new Vector3(5.8f, 1.4f, 1f);
                var mcsr = moonCloud.AddComponent<SpriteRenderer>();
                mcsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                mcsr.color = new Color(0.24f, 0.05f, 0.07f, 0.65f);
                mcsr.sortingOrder = -12;
            }

            float[] hillX = { -12f, 0f, 12f };
            float[] hillW = { 16f, 20f, 16f };
            float[] hillH = { 5.5f, 4.8f, 5.5f };
            for (int h = 0; h < 3; h++)
            {
                GameObject hill = new GameObject($"DistantTempleMountain_{h}");
                hill.transform.SetParent(_arenaRoot, false);
                hill.transform.position = new Vector3(hillX[h], groundY + hillH[h] * 0.35f, 13.2f);
                hill.transform.localScale = new Vector3(hillW[h], hillH[h], 1f);
                var hsr = hill.AddComponent<SpriteRenderer>();
                hsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, h + 1);
                hsr.color = new Color(0.09f, 0.02f, 0.03f, 0.95f);
                hsr.sortingOrder = -12;
            }

            BuildGrandAncientPagoda("CentralGrandTempleHall", 0f, groundY + 0.6f, 9.8f, 9.2f, 3, true);
            BuildGrandAncientPagoda("LeftTemplePavilion", -12.2f, groundY + 0.6f, 5.4f, 9.8f, 4, false);
            BuildGrandAncientPagoda("RightTemplePavilion", 12.2f, groundY + 0.6f, 5.4f, 9.8f, 4, false);

            GameObject depthVeil = new GameObject("TempleAtmosphericSeparationVeil");
            depthVeil.transform.SetParent(_arenaRoot, false);
            depthVeil.transform.position = new Vector3(0, 1.2f, 11.5f);
            depthVeil.transform.localScale = new Vector3(arenaWidth * 1.5f, 14f, 1f);
            var dvsr = depthVeil.AddComponent<SpriteRenderer>();
            dvsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            dvsr.color = new Color(0.08f, 0.02f, 0.04f, 0.36f);
            dvsr.sortingOrder = -8;

            for (float fx = -16f; fx <= 16f; fx += 2.2f)
            {
                if (Mathf.Abs(fx) < 5.5f) continue;
                GameObject wallSeg = new GameObject($"CourtyardWall_{fx}");
                wallSeg.transform.SetParent(_arenaRoot, false);
                wallSeg.transform.position = new Vector3(fx, groundY + 1.15f, 12.6f);
                wallSeg.transform.localScale = new Vector3(2.15f, 1.3f, 1f);
                var wssr = wallSeg.AddComponent<SpriteRenderer>();
                wssr.sprite = ProceduralSprites.GetSolidSquare(32);
                wssr.color = new Color(0.16f, 0.05f, 0.06f, 0.92f);
                wssr.sortingOrder = -11;

                GameObject wallRoof = new GameObject("CourtyardWallTile");
                wallRoof.transform.SetParent(wallSeg.transform, false);
                wallRoof.transform.localPosition = new Vector3(0, 0.55f, 0);
                wallRoof.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                var wrsr = wallRoof.AddComponent<SpriteRenderer>();
                wrsr.sprite = ProceduralSprites.GetCurvedTempleRoof(256, 96);
                wrsr.color = new Color(0.28f, 0.08f, 0.09f, 0.90f);
                wrsr.sortingOrder = -10;
            }
        }

        private void BuildGrandAncientPagoda(string name, float x, float baseY, float width, float height, int tiers, bool isMainHall)
        {
            GameObject pagoda = new GameObject(name);
            pagoda.transform.SetParent(_arenaRoot, false);
            pagoda.transform.position = new Vector3(x, baseY, 12f);

            GameObject stoneTerrace = new GameObject("StoneTerraceBase");
            stoneTerrace.transform.SetParent(pagoda.transform, false);
            stoneTerrace.transform.localPosition = new Vector3(0, 0.45f, 0);
            stoneTerrace.transform.localScale = new Vector3(width * 0.95f, 0.9f, 1f);
            var stsr = stoneTerrace.AddComponent<SpriteRenderer>();
            stsr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 4);
            stsr.color = new Color(0.18f, 0.11f, 0.12f, 0.92f);
            stsr.sortingOrder = -11;

            float tierH = height / tiers;
            for (int t = 0; t < tiers; t++)
            {
                float taper = isMainHall ? (1f - t * 0.22f) : (1f - t * 0.16f);
                float w = width * taper;
                float ty = 0.85f + (t + 0.45f) * tierH;

                GameObject body = new GameObject($"HallWall_{t}");
                body.transform.SetParent(pagoda.transform, false);
                body.transform.localPosition = new Vector3(0, ty, 0);
                body.transform.localScale = new Vector3(w * 0.68f, tierH * 0.78f, 1f);
                var bsr = body.AddComponent<SpriteRenderer>();
                bsr.sprite = ProceduralSprites.GetSolidSquare(32);
                bsr.color = new Color(0.13f, 0.04f, 0.05f, 0.92f);
                bsr.sortingOrder = -11;

                int colCount = isMainHall ? 4 : 2;
                for (int c = 0; c < colCount; c++)
                {
                    float cx = -0.42f + (colCount > 1 ? c * (0.84f / (colCount - 1)) : 0f);
                    GameObject colPillar = new GameObject($"VermilionColumn_{t}_{c}");
                    colPillar.transform.SetParent(body.transform, false);
                    colPillar.transform.localPosition = new Vector3(cx, 0, 0);
                    colPillar.transform.localScale = new Vector3(0.06f, 1.0f, 1f);
                    var cpsr = colPillar.AddComponent<SpriteRenderer>();
                    cpsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    cpsr.color = new Color(0.38f, 0.08f, 0.08f, 0.88f);
                    cpsr.sortingOrder = -10;
                }

                int shojiCount = isMainHall ? 3 : 1;
                for (int s = 0; s < shojiCount; s++)
                {
                    float sx = (shojiCount == 1) ? 0f : (-0.28f + s * 0.28f);
                    GameObject shoji = new GameObject($"ShojiScreen_{t}_{s}");
                    shoji.transform.SetParent(body.transform, false);
                    shoji.transform.localPosition = new Vector3(sx, -0.05f, 0);
                    shoji.transform.localScale = new Vector3(isMainHall ? 0.18f : 0.42f, 0.58f, 1f);
                    var shsr = shoji.AddComponent<SpriteRenderer>();
                    shsr.sprite = ProceduralSprites.GetRoundedRect(64, 64, 4);
                    shsr.color = new Color(0.76f, 0.44f, 0.16f, 0.52f);
                    shsr.sortingOrder = -10;

                    GameObject lattice = new GameObject("ShojiWoodLattice");
                    lattice.transform.SetParent(shoji.transform, false);
                    lattice.transform.localScale = new Vector3(1f, 0.08f, 1f);
                    var ltsr = lattice.AddComponent<SpriteRenderer>();
                    ltsr.sprite = ProceduralSprites.GetSolidSquare(32);
                    ltsr.color = new Color(0.20f, 0.05f, 0.05f, 0.85f);
                    ltsr.sortingOrder = -9;
                }

                GameObject roof = new GameObject($"CurvedPagodaRoof_{t}");
                roof.transform.SetParent(pagoda.transform, false);
                roof.transform.localPosition = new Vector3(0, ty + tierH * 0.42f, 0);
                roof.transform.localScale = new Vector3(w * 0.48f, tierH * 0.68f, 1f);
                var rsr = roof.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.GetCurvedTempleRoof(256, 96);
                rsr.color = isMainHall
                    ? new Color(0.52f, 0.34f, 0.36f, 0.78f)
                    : new Color(0.62f, 0.44f, 0.42f, 0.85f);
                rsr.sortingOrder = -9;
            }

            GameObject spire = new GameObject("PagodaGoldSpire");
            spire.transform.SetParent(pagoda.transform, false);
            spire.transform.localPosition = new Vector3(0, 0.9f + height + 0.65f, 0);
            spire.transform.localScale = new Vector3(0.22f, 1.6f, 1f);
            var spsr = spire.AddComponent<SpriteRenderer>();
            spsr.sprite = ProceduralSprites.GetSolidSquare(32);
            spsr.color = new Color(0.68f, 0.48f, 0.22f, 0.82f);
            spsr.sortingOrder = -10;
        }

        private void BuildMysticWaterfallArena()
        {
            _shrinePosition = new Vector2(0f, 4.45f);

            BuildWaterfallGround();
            BuildWaterfallCliffBoundary("WallLeft", -arenaWidth * 0.5f, 5f, 1.4f, 24f, 1);
            BuildWaterfallCliffBoundary("WallRight", arenaWidth * 0.5f, 5f, 1.4f, 24f, 2);

            BuildWaterfallStonePlatform("FallPlat_LowLeft", -10.2f, -1.45f, 5.4f, 0.58f, 1);
            BuildWaterfallStonePlatform("FallPlat_LowRight", 10.2f, -1.45f, 5.4f, 0.58f, 2);
            BuildWaterfallStonePlatform("FallPlat_CascadeCenter", 0f, -0.15f, 6.6f, 0.62f, 3);
            BuildWaterfallStonePlatform("FallPlat_HighLeft", -6.4f, 1.95f, 5.0f, 0.56f, 4);
            BuildWaterfallStonePlatform("FallPlat_HighRight", 6.4f, 1.95f, 5.0f, 0.56f, 5);
            BuildWaterfallStonePlatform("FallPlat_Apex", 0f, 3.55f, 4.4f, 0.54f, 6);

            BuildWaterSpiritSpringOrb(_shrinePosition);
            BuildMysticWaterfallBackground();

            GameObject fireflyDriftObj = new GameObject("WaterfallFireflyDrift");
            fireflyDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = fireflyDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 2;
            drift.bitCount = 56;
        }

        private void BuildWaterfallCliffBoundary(string name, float x, float y, float width, float height, int seed)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(_arenaRoot, false);
            wall.transform.position = new Vector3(x, y, 0);
            wall.transform.localScale = new Vector3(width, height, 1f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.11f, 0.19f, 0.21f, 0.98f);
            sr.sortingOrder = 4;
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

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.08f, 0.16f, 0.18f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            GameObject waterLagoon = new GameObject("NaturalRiverLagoon");
            waterLagoon.transform.SetParent(_arenaRoot, false);
            waterLagoon.transform.position = new Vector3(0, groundY + 0.58f, 0);
            waterLagoon.transform.localScale = new Vector3(arenaWidth, 0.38f, 1f);
            var wlsr = waterLagoon.AddComponent<SpriteRenderer>();
            wlsr.sprite = ProceduralSprites.GetSolidSquare(32);
            wlsr.color = new Color(0.14f, 0.58f, 0.62f, 0.88f);
            wlsr.sortingOrder = 2;

            for (int r = -7; r <= 7; r++)
            {
                GameObject boulder = new GameObject($"RiverbedBoulder_{r}");
                boulder.transform.SetParent(_arenaRoot, false);
                boulder.transform.position = new Vector3(r * 2.3f, groundY + 0.52f, 0);
                boulder.transform.localScale = new Vector3(1.55f, 0.68f, 1f);
                var bsr = boulder.AddComponent<SpriteRenderer>();
                bsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 1);
                bsr.color = new Color(0.28f, 0.38f, 0.36f);
                bsr.sortingOrder = 3;

                GameObject moss = new GameObject("BoulderMossCap");
                moss.transform.SetParent(boulder.transform, false);
                moss.transform.localPosition = new Vector3(0, 0.22f, 0);
                moss.transform.localScale = new Vector3(0.92f, 0.45f, 1f);
                var msr = moss.AddComponent<SpriteRenderer>();
                msr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 5);
                msr.color = new Color(0.26f, 0.68f, 0.34f);
                msr.sortingOrder = 4;
            }
        }

        private void BuildWaterfallStonePlatform(string name, float x, float y, float width, float height, int seed)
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

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed);
            sr.color = new Color(0.32f, 0.40f, 0.42f);
            sr.sortingOrder = 7;

            GameObject lowerRock = new GameObject("NaturalUnderBoulder");
            lowerRock.transform.SetParent(plat.transform, false);
            lowerRock.transform.localPosition = new Vector3(0.04f, -0.52f, 0);
            lowerRock.transform.localScale = new Vector3(0.74f, 0.95f, 1f);
            var lrsr = lowerRock.AddComponent<SpriteRenderer>();
            lrsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 3);
            lrsr.color = new Color(0.20f, 0.27f, 0.30f);
            lrsr.sortingOrder = 6;

            GameObject mossTurf = new GameObject("LushForestMossTurf");
            mossTurf.transform.SetParent(plat.transform, false);
            mossTurf.transform.localPosition = new Vector3(0, 0.34f, 0);
            mossTurf.transform.localScale = new Vector3(0.98f, 0.56f, 1f);
            var mcsr = mossTurf.AddComponent<SpriteRenderer>();
            mcsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 7);
            mcsr.color = new Color(0.28f, 0.74f, 0.36f);
            mcsr.sortingOrder = 8;

            GameObject sunlitGrass = new GameObject("SunlitMossTopHighlight");
            sunlitGrass.transform.SetParent(plat.transform, false);
            sunlitGrass.transform.localPosition = new Vector3(0, 0.45f, 0);
            sunlitGrass.transform.localScale = new Vector3(0.92f, 0.24f, 1f);
            var sgsr = sunlitGrass.AddComponent<SpriteRenderer>();
            sgsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 9);
            sgsr.color = new Color(0.62f, 0.92f, 0.42f);
            sgsr.sortingOrder = 9;

            float[] vx = { -0.38f, -0.14f, 0.18f, 0.39f };
            for (int i = 0; i < vx.Length; i++)
            {
                GameObject vine = new GameObject($"NaturalHangingVine_{i}");
                vine.transform.SetParent(plat.transform, false);
                float vLen = (i % 2 == 0) ? 1.55f : 1.05f;
                vine.transform.localPosition = new Vector3(vx[i], -0.45f - vLen * 0.35f, 0);
                vine.transform.localScale = new Vector3(0.06f, vLen * 1.4f, 1f);
                var vsr = vine.AddComponent<SpriteRenderer>();
                vsr.sprite = ProceduralSprites.GetPetal(32);
                vsr.color = new Color(0.22f, 0.62f, 0.30f, 0.92f);
                vsr.sortingOrder = 6;
            }
        }

        private void BuildMysticWaterfallBackground()
        {
            GameObject sky = new GameObject("SunlitValleySky");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(arenaWidth * 1.6f, 20f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.08f, 0.28f, 0.34f, 0.99f);
            ssr.sortingOrder = -16;

            GameObject morningHaze = new GameObject("GoldenValleyMorningHaze");
            morningHaze.transform.SetParent(_arenaRoot, false);
            morningHaze.transform.position = new Vector3(0, 2.2f, 14.5f);
            morningHaze.transform.localScale = new Vector3(arenaWidth * 1.5f, 12.0f, 1f);
            var mhsr = morningHaze.AddComponent<SpriteRenderer>();
            mhsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            mhsr.color = new Color(0.32f, 0.72f, 0.68f, 0.35f);
            mhsr.sortingOrder = -15;

            GameObject centerGorgeWall = new GameObject("WaterfallWetGorgeCliff");
            centerGorgeWall.transform.SetParent(_arenaRoot, false);
            centerGorgeWall.transform.position = new Vector3(0, 2.2f, 13.5f);
            centerGorgeWall.transform.localScale = new Vector3(17.5f, 13.5f, 1f);
            var cgwsr = centerGorgeWall.AddComponent<SpriteRenderer>();
            cgwsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, 15);
            cgwsr.color = new Color(0.09f, 0.17f, 0.19f, 0.96f);
            cgwsr.sortingOrder = -14;

            float[] ledgeX = { -4.6f, -1.6f, 1.6f, 4.6f };
            float[] ledgeY = { 2.8f, -0.4f, 1.8f, -1.2f };
            for (int l = 0; l < ledgeX.Length; l++)
            {
                GameObject rockLedge = new GameObject($"WetCliffRockOutcrop_{l}");
                rockLedge.transform.SetParent(_arenaRoot, false);
                rockLedge.transform.position = new Vector3(ledgeX[l], ledgeY[l], 13.2f);
                rockLedge.transform.localScale = new Vector3(2.8f, 1.8f, 1f);
                var rlsr = rockLedge.AddComponent<SpriteRenderer>();
                rlsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, l + 9);
                rlsr.color = new Color(0.13f, 0.23f, 0.25f, 0.95f);
                rlsr.sortingOrder = -13;

                GameObject ledgeMoss = new GameObject("OutcropMossCap");
                ledgeMoss.transform.SetParent(rockLedge.transform, false);
                ledgeMoss.transform.localPosition = new Vector3(0, 0.32f, 0);
                ledgeMoss.transform.localScale = new Vector3(0.92f, 0.38f, 1f);
                var lmsr = ledgeMoss.AddComponent<SpriteRenderer>();
                lmsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, l + 12);
                lmsr.color = new Color(0.22f, 0.56f, 0.30f, 0.90f);
                lmsr.sortingOrder = -13;
            }

            float[] cliffX = { -14.5f, -10.2f, 10.2f, 14.5f };
            float[] cliffY = { -1.0f, 1.8f, 1.8f, -1.0f };
            float[] cliffW = { 6.5f, 5.6f, 5.6f, 6.5f };
            float[] cliffH = { 8.5f, 10.8f, 10.8f, 8.5f };
            for (int i = 0; i < cliffX.Length; i++)
            {
                GameObject cliff = new GameObject($"NaturalValleyRockCliff_{i}");
                cliff.transform.SetParent(_arenaRoot, false);
                cliff.transform.position = new Vector3(cliffX[i], cliffY[i], 13f);
                cliff.transform.localScale = new Vector3(cliffW[i], cliffH[i], 1f);
                var csr = cliff.AddComponent<SpriteRenderer>();
                csr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, i + 2);
                csr.color = new Color(0.14f, 0.24f, 0.26f, 0.98f);
                csr.sortingOrder = -13;

                GameObject canopy = new GameObject($"ForestTreeCanopy_{i}");
                canopy.transform.SetParent(_arenaRoot, false);
                canopy.transform.position = new Vector3(cliffX[i], cliffY[i] + cliffH[i] * 0.42f, 12.8f);
                canopy.transform.localScale = new Vector3(cliffW[i] * 0.95f, 3.4f, 1f);
                var fcsr = canopy.AddComponent<SpriteRenderer>();
                fcsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                fcsr.color = new Color(0.16f, 0.48f, 0.28f, 0.92f);
                fcsr.sortingOrder = -12;
            }

            GameObject waterfallRoot = new GameObject("GrandCentralWaterfall");
            waterfallRoot.transform.SetParent(_arenaRoot, false);
            waterfallRoot.transform.position = new Vector3(0, 0, 12f);

            float[] columnX = { -6.2f, -3.1f, 0f, 3.1f, 6.2f };
            float[] columnW = { 1.95f, 2.25f, 2.65f, 2.25f, 1.95f };

            for (int v = 0; v < columnX.Length; v++)
            {
                GameObject veil = new GameObject($"SpacedWaterfallBackdropColumn_{v}");
                veil.transform.SetParent(waterfallRoot.transform, false);
                veil.transform.localPosition = new Vector3(columnX[v], 2.5f, 0);
                veil.transform.localScale = new Vector3(columnW[v], 6.4f, 1f);
                var vsr = veil.AddComponent<SpriteRenderer>();
                vsr.sprite = ProceduralSprites.GetWavyWaterfallVeil(128, 256, v + 1);
                vsr.color = new Color(0.68f, 0.95f, 0.98f, 0.30f);
                vsr.sortingOrder = -12;
            }

            int stripCount = 10;
            Transform[] strips = new Transform[stripCount];
            float[] baseX = new float[stripCount];
            for (int i = 0; i < stripCount; i++)
            {
                int colIdx = i % 5;
                int tierIdx = i / 5;
                GameObject strip = new GameObject($"LongWideCascadeStream_{i}");
                strip.transform.SetParent(waterfallRoot.transform, false);

                float sx = columnX[colIdx];
                float sy = -3.6f + tierIdx * 7.4f + (colIdx % 2) * 2.2f;
                baseX[i] = sx;

                strip.transform.localPosition = new Vector3(sx, sy, 0);
                float wScale = columnW[colIdx] * 1.12f;
                strip.transform.localScale = new Vector3(wScale, 4.4f, 1f);

                var stsr = strip.AddComponent<SpriteRenderer>();
                stsr.sprite = ProceduralSprites.GetWavyWaterfallVeil(128, 256, (i % 4) + 1);
                stsr.color = new Color(0.88f, 0.99f, 1f, 0.62f);
                stsr.sortingOrder = -10;
                strips[i] = strip.transform;
            }

            int mistCount = 7;
            SpriteRenderer[] mists = new SpriteRenderer[mistCount];
            Transform[] mistTrans = new Transform[mistCount];
            for (int m = 0; m < mistCount; m++)
            {
                GameObject splashMist = new GameObject($"WaterfallFoamCloud_{m}");
                splashMist.transform.SetParent(waterfallRoot.transform, false);
                float mx = -6.6f + m * 2.2f;
                splashMist.transform.localPosition = new Vector3(mx, groundY + 1.20f + (m % 2) * 0.35f, 0);
                splashMist.transform.localScale = new Vector3(5.4f, 2.7f, 1f);
                var smsr = splashMist.AddComponent<SpriteRenderer>();
                smsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                smsr.color = new Color(0.92f, 0.99f, 1f, 0.52f);
                smsr.sortingOrder = -9;
                mists[m] = smsr;
                mistTrans[m] = splashMist.transform;
            }

            float[] rayX = { -8.5f, -2.5f, 3.8f, 9.5f };
            for (int r = 0; r < rayX.Length; r++)
            {
                GameObject sunRay = new GameObject($"NaturalSunRayShaft_{r}");
                sunRay.transform.SetParent(_arenaRoot, false);
                sunRay.transform.position = new Vector3(rayX[r], 2.5f, 11.5f);
                sunRay.transform.localScale = new Vector3(2.8f, 18f, 1f);
                sunRay.transform.localRotation = Quaternion.Euler(0, 0, -24f);
                var rsr = sunRay.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
                rsr.color = new Color(1f, 0.96f, 0.76f, 0.14f);
                rsr.sortingOrder = -8;
            }

            var roller = waterfallRoot.AddComponent<WaterfallStreamRoller>();
            roller.fallingStrips = strips;
            roller.baseStripX = baseX;
            roller.mistRenderers = mists;
            roller.mistTransforms = mistTrans;
            roller.topY = 10.6f;
            roller.bottomY = -4.2f;
            roller.fallSpeed = 6.2f;
        }

        private void BuildVolcanicCanyonArena()
        {
            _shrinePosition = new Vector2(0f, 4.65f);

            BuildVolcanicGround();
            BuildVolcanicCanyonWallBarrier("LeftCanyonCragWall", -arenaWidth * 0.5f, 1);
            BuildVolcanicCanyonWallBarrier("RightCanyonCragWall", arenaWidth * 0.5f, -1);

            BuildVolcanicBasaltPlatform("LavaPlat_LowLeft", -5.2f, -1.5f, 5.2f, 0.65f, 1);
            BuildVolcanicBasaltPlatform("LavaPlat_LowRight", 5.2f, -1.5f, 5.2f, 0.65f, 2);
            BuildVolcanicBasaltPlatform("LavaPlat_MidLeft", -10.8f, 0.65f, 4.9f, 0.65f, 3);
            BuildVolcanicBasaltPlatform("LavaPlat_MidRight", 10.8f, 0.65f, 4.9f, 0.65f, 4);
            BuildVolcanicBasaltPlatform("LavaPlat_HighCenter", 0f, 1.85f, 6.4f, 0.68f, 5);
            BuildVolcanicBasaltPlatform("LavaPlat_CraterApex", 0f, 3.65f, 4.4f, 0.62f, 6);

            BuildThermalGeyserVent(0, new Vector2(-11.8f, -3.75f));
            BuildThermalGeyserVent(1, new Vector2(11.8f, -3.75f));
            BuildVolcanicMagmaCore(_shrinePosition);
            BuildVolcanicCanyonBackground();

            GameObject emberDriftObj = new GameObject("VolcanicEmberDrift");
            emberDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = emberDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 3;
            drift.bitCount = 68;
        }

        private void BuildVolcanicCanyonWallBarrier(string name, float x, int sideDir)
        {
            GameObject wallObj = new GameObject(name);
            wallObj.transform.SetParent(_arenaRoot, false);
            wallObj.transform.position = new Vector3(x, 5f, 0);
            var col = wallObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.2f, 24f);

            float[] cragY = { -3.2f, -0.8f, 1.8f, 4.2f };
            for (int i = 0; i < cragY.Length; i++)
            {
                GameObject crag = new GameObject($"WallBasaltCrag_{i}");
                crag.transform.SetParent(_arenaRoot, false);
                crag.transform.position = new Vector3(x + sideDir * 0.45f, cragY[i], 0);
                crag.transform.localScale = new Vector3(2.6f, 3.2f, 1f);
                crag.transform.localRotation = Quaternion.Euler(0, 0, sideDir * (72f + (i % 2) * 14f));
                var csr = crag.AddComponent<SpriteRenderer>();
                csr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, i + 10);
                csr.color = new Color(0.16f, 0.08f, 0.06f);
                csr.sortingOrder = 5;
            }
        }

        private void BuildVolcanicGround()
        {
            GameObject ground = new GameObject("VolcanicBasaltGround");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.09f, 0.04f, 0.03f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            GameObject magmaRiver = new GameObject("UndergroundMagmaRiver");
            magmaRiver.transform.SetParent(_arenaRoot, false);
            magmaRiver.transform.position = new Vector3(0, groundY + 0.52f, 0);
            magmaRiver.transform.localScale = new Vector3(arenaWidth * 0.98f, 0.36f, 1f);
            var mrsr = magmaRiver.AddComponent<SpriteRenderer>();
            mrsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            mrsr.color = new Color(1f, 0.36f, 0.06f, 0.95f);
            mrsr.sortingOrder = 2;

            for (int r = -5; r <= 5; r++)
            {
                GameObject slab = new GameObject($"ScorchedFloorBoulder_{r}");
                slab.transform.SetParent(_arenaRoot, false);
                slab.transform.position = new Vector3(r * 3.05f, groundY + 0.56f, 0);
                slab.transform.localScale = new Vector3(3.45f, 0.62f, 1f);
                var ssr = slab.AddComponent<SpriteRenderer>();
                ssr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 2);
                ssr.color = new Color(0.18f, 0.09f, 0.07f);
                ssr.sortingOrder = 3;

                GameObject lavaPool = new GameObject("MoltenCrackPool");
                lavaPool.transform.SetParent(slab.transform, false);
                lavaPool.transform.localPosition = new Vector3(0, -0.24f, 0);
                lavaPool.transform.localScale = new Vector3(0.88f, 0.35f, 1f);
                var lpsr = lavaPool.AddComponent<SpriteRenderer>();
                lpsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 6);
                lpsr.color = new Color(1f, 0.55f, 0.10f, 0.92f);
                lpsr.sortingOrder = 4;
            }
        }

        private void BuildThermalGeyserVent(int index, Vector2 pos)
        {
            GameObject geyser = new GameObject($"ThermalMagmaGeyser_{index}");
            geyser.transform.SetParent(_arenaRoot, false);
            geyser.transform.position = new Vector3(pos.x, groundY + 0.72f, 0);

            GameObject crater = new GameObject("NaturalGeyserRockMound");
            crater.transform.SetParent(geyser.transform, false);
            crater.transform.localScale = new Vector3(3.6f, 0.78f, 1f);
            var csr = crater.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, index + 8);
            csr.color = new Color(0.20f, 0.09f, 0.07f);
            csr.sortingOrder = 4;

            GameObject lavaRim = new GameObject("GeyserMoltenMagmaMouth");
            lavaRim.transform.SetParent(crater.transform, false);
            lavaRim.transform.localPosition = new Vector3(0, 0.25f, 0);
            lavaRim.transform.localScale = new Vector3(0.76f, 0.42f, 1f);
            var lrsr = lavaRim.AddComponent<SpriteRenderer>();
            lrsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, index + 12);
            lrsr.color = new Color(1f, 0.78f, 0.18f, 0.98f);
            lrsr.sortingOrder = 5;

            GameObject plume = new GameObject("ThermalSmokeAndFirePlume");
            plume.transform.SetParent(geyser.transform, false);
            plume.transform.localPosition = new Vector3(0, 2.2f, 0);
            plume.transform.localScale = new Vector3(2.8f, 4.8f, 1f);
            var psr = plume.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetWavyWaterfallVeil(128, 256, index + 5);
            psr.color = new Color(1f, 0.42f, 0.08f, 0.48f);
            psr.sortingOrder = 3;

            for (int p = 0; p < 3; p++)
            {
                GameObject smokePuff = new GameObject($"GeyserSmokePuff_{p}");
                smokePuff.transform.SetParent(plume.transform, false);
                smokePuff.transform.localPosition = new Vector3((p - 1) * 0.18f, -0.25f + p * 0.32f, 0);
                smokePuff.transform.localScale = new Vector3(0.85f + p * 0.25f, 0.45f + p * 0.12f, 1f);
                var spsr = smokePuff.AddComponent<SpriteRenderer>();
                spsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                spsr.color = (p == 0)
                    ? new Color(1f, 0.52f, 0.12f, 0.58f)
                    : new Color(0.28f, 0.15f, 0.12f, 0.45f);
                spsr.sortingOrder = 3;
            }

            _windStreamVisuals[index] = plume.transform;
        }

        private void BuildVolcanicBasaltPlatform(string name, float x, float y, float width, float height, int seed)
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

            GameObject heatSmoke = new GameObject("PlatformHeatSmoke");
            heatSmoke.transform.SetParent(plat.transform, false);
            heatSmoke.transform.localPosition = new Vector3(0, -0.35f, 0);
            heatSmoke.transform.localScale = new Vector3(1.18f, 2.2f, 1f);
            var hssr = heatSmoke.AddComponent<SpriteRenderer>();
            hssr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
            hssr.color = new Color(1f, 0.32f, 0.06f, 0.34f);
            hssr.sortingOrder = 5;

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed);
            sr.color = new Color(0.18f, 0.10f, 0.08f);
            sr.sortingOrder = 7;

            GameObject cragUnder = new GameObject("JaggedObsidianUnderbelly");
            cragUnder.transform.SetParent(plat.transform, false);
            cragUnder.transform.localPosition = new Vector3(-0.03f, -0.54f, 0);
            cragUnder.transform.localScale = new Vector3(0.76f, 0.92f, 1f);
            var cusr = cragUnder.AddComponent<SpriteRenderer>();
            cusr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 4);
            cusr.color = new Color(0.11f, 0.05f, 0.04f);
            cusr.sortingOrder = 6;

            GameObject magmaCrust = new GameObject("MoltenLavaCrustTop");
            magmaCrust.transform.SetParent(plat.transform, false);
            magmaCrust.transform.localPosition = new Vector3(0, 0.32f, 0);
            magmaCrust.transform.localScale = new Vector3(0.95f, 0.45f, 1f);
            var mcsr = magmaCrust.AddComponent<SpriteRenderer>();
            mcsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 9);
            mcsr.color = new Color(1f, 0.44f, 0.08f, 0.96f);
            mcsr.sortingOrder = 8;

            GameObject whiteHotSeam = new GameObject("WhiteHotLavaCoreSeam");
            whiteHotSeam.transform.SetParent(plat.transform, false);
            whiteHotSeam.transform.localPosition = new Vector3(0, 0.42f, 0);
            whiteHotSeam.transform.localScale = new Vector3(0.86f, 0.20f, 1f);
            var whsr = whiteHotSeam.AddComponent<SpriteRenderer>();
            whsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 11);
            whsr.color = new Color(1f, 0.88f, 0.28f, 0.95f);
            whsr.sortingOrder = 9;

            float[] dripX = { -0.34f, -0.05f, 0.28f };
            for (int i = 0; i < dripX.Length; i++)
            {
                GameObject lavaDrip = new GameObject($"DrippingMoltenSlag_{i}");
                lavaDrip.transform.SetParent(plat.transform, false);
                float dLen = (i == 1) ? 1.15f : 0.82f;
                lavaDrip.transform.localPosition = new Vector3(dripX[i], -0.45f - dLen * 0.28f, 0);
                lavaDrip.transform.localScale = new Vector3(0.065f, dLen, 1f);
                var ldsr = lavaDrip.AddComponent<SpriteRenderer>();
                ldsr.sprite = ProceduralSprites.GetPetal(32);
                ldsr.color = new Color(1f, 0.52f, 0.10f, 0.92f);
                ldsr.sortingOrder = 8;
            }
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
            GameObject sky = new GameObject("VolcanicAshStormSky");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(arenaWidth * 1.6f, 20f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            ssr.color = new Color(0.14f, 0.03f, 0.02f, 0.99f);
            ssr.sortingOrder = -16;

            GameObject magmaGlow = new GameObject("CalderaHorizonGlow");
            magmaGlow.transform.SetParent(_arenaRoot, false);
            magmaGlow.transform.position = new Vector3(0, -0.4f, 14.5f);
            magmaGlow.transform.localScale = new Vector3(arenaWidth * 1.5f, 10.5f, 1f);
            var mgsr = magmaGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            mgsr.color = new Color(1f, 0.28f, 0.04f, 0.48f);
            mgsr.sortingOrder = -15;

            float[] sideVolcanoX = { -12.6f, 12.6f };
            for (int sv = 0; sv < 2; sv++)
            {
                GameObject sideVolcano = new GameObject($"FlankingVolcanoCone_{sv}");
                sideVolcano.transform.SetParent(_arenaRoot, false);
                sideVolcano.transform.position = new Vector3(sideVolcanoX[sv], groundY + 3.25f, 13.8f);
                sideVolcano.transform.localScale = new Vector3(6.8f, 3.65f, 1f);
                var svsr = sideVolcano.AddComponent<SpriteRenderer>();
                svsr.sprite = ProceduralSprites.GetVolcanoPeakWithCaldera(256, 192);
                svsr.color = new Color(0.65f, 0.50f, 0.48f, 0.92f);
                svsr.sortingOrder = -14;
            }

            GameObject mainVolcano = new GameObject("GrandCentralEruptingVolcano");
            mainVolcano.transform.SetParent(_arenaRoot, false);
            mainVolcano.transform.position = new Vector3(0, groundY + 4.75f, 13.5f);
            mainVolcano.transform.localScale = new Vector3(11.6f, 5.25f, 1f);
            var mvsr = mainVolcano.AddComponent<SpriteRenderer>();
            mvsr.sprite = ProceduralSprites.GetVolcanoPeakWithCaldera(256, 192);
            mvsr.color = Color.white;
            mvsr.sortingOrder = -13;

            GameObject craterLavaPool = new GameObject("CalderaBoilingLavaPool");
            craterLavaPool.transform.SetParent(_arenaRoot, false);
            craterLavaPool.transform.position = new Vector3(0, 4.18f, 13.3f);
            craterLavaPool.transform.localScale = new Vector3(2.85f, 0.65f, 1f);
            var clpsr = craterLavaPool.AddComponent<SpriteRenderer>();
            clpsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, 14);
            clpsr.color = new Color(1f, 0.86f, 0.28f, 0.96f);
            clpsr.sortingOrder = -12;

            GameObject craterGlow = new GameObject("CalderaEruptionFireGlow");
            craterGlow.transform.SetParent(_arenaRoot, false);
            craterGlow.transform.position = new Vector3(0, 4.35f, 13.2f);
            craterGlow.transform.localScale = new Vector3(7.5f, 4.2f, 1f);
            var clsr = craterGlow.AddComponent<SpriteRenderer>();
            clsr.sprite = ProceduralSprites.GetGlowHalo(128);
            clsr.color = new Color(1f, 0.48f, 0.08f, 0.82f);
            clsr.sortingOrder = -12;

            GameObject eruptionRoot = new GameObject("VolcanoSmokeAndDebrisSystem");
            eruptionRoot.transform.SetParent(_arenaRoot, false);
            eruptionRoot.transform.position = new Vector3(0, 0, 12.8f);

            int smokeCount = 14;
            Transform[] smokeTrans = new Transform[smokeCount];
            SpriteRenderer[] smokeRends = new SpriteRenderer[smokeCount];
            float[] smokeBaseX = new float[smokeCount];
            float[] smokePhase = new float[smokeCount];

            for (int i = 0; i < smokeCount; i++)
            {
                GameObject smoke = new GameObject($"VolcanicEruptionSmokeCloud_{i}");
                smoke.transform.SetParent(eruptionRoot.transform, false);
                float bx = (i < 10)
                    ? (-1.4f + (i % 5) * 0.7f)
                    : ((i % 2 == 0) ? -12.6f : 12.6f);
                smokeBaseX[i] = bx;
                smokePhase[i] = i * (1f / smokeCount);
                smoke.transform.localPosition = new Vector3(bx, 4.1f, 0);
                var smsr = smoke.AddComponent<SpriteRenderer>();
                smsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
                smsr.sortingOrder = -11;
                smokeTrans[i] = smoke.transform;
                smokeRends[i] = smsr;
            }

            int debrisCount = 18;
            Transform[] debrisTrans = new Transform[debrisCount];
            float[] debrisBaseX = new float[debrisCount];
            float[] debrisSpeed = new float[debrisCount];
            float[] debrisRot = new float[debrisCount];

            for (int d = 0; d < debrisCount; d++)
            {
                GameObject rock = new GameObject($"FlyingVolcanicScoriaDebris_{d}");
                rock.transform.SetParent(eruptionRoot.transform, false);
                float dx = -14.5f + d * 1.7f;
                float dy = -3.2f + ((d * 5) % 11) * 0.95f;
                debrisBaseX[d] = dx;
                debrisSpeed[d] = 1.4f + (d % 4) * 0.65f;
                debrisRot[d] = (d % 2 == 0 ? 1f : -1f) * (45f + (d % 5) * 28f);

                rock.transform.localPosition = new Vector3(dx, dy, 0);
                float rScale = 0.24f + (d % 3) * 0.14f;
                rock.transform.localScale = new Vector3(rScale * 1.35f, rScale * 0.85f, 1f);
                var rsr = rock.AddComponent<SpriteRenderer>();
                rsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, d + 1);
                rsr.color = (d % 3 == 0)
                    ? new Color(1f, 0.48f, 0.10f, 0.92f)
                    : new Color(0.24f, 0.11f, 0.09f, 0.92f);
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
            eruptAnim.craterGlowRenderer = clsr;
            eruptAnim.craterY = 3.9f;
            eruptAnim.topY = 9.6f;
        }

        private void BuildCosmicGalaxyArena()
        {
            _shrinePosition = new Vector2(0f, 4.95f);

            BuildCosmicGround();
            BuildCosmicBoundaryBelt("LeftAsteroidBeltWall", -arenaWidth * 0.5f, 1);
            BuildCosmicBoundaryBelt("RightAsteroidBeltWall", arenaWidth * 0.5f, -1);

            BuildCosmicMeteorPlatform("CosmicPlat_LowLeft", -8.8f, -1.35f, 5.2f, 0.62f, new Color(0.25f, 0.88f, 1f), 1);
            BuildCosmicMeteorPlatform("CosmicPlat_LowRight", 8.8f, -1.35f, 5.2f, 0.62f, new Color(0.82f, 0.35f, 1f), 2);
            BuildCosmicMeteorPlatform("CosmicPlat_CenterNebula", 0f, 0.55f, 6.5f, 0.65f, new Color(0.95f, 0.42f, 0.85f), 3);
            BuildCosmicMeteorPlatform("CosmicPlat_HighLeft", -11.5f, 2.55f, 4.7f, 0.60f, new Color(0.35f, 0.78f, 1f), 4);
            BuildCosmicMeteorPlatform("CosmicPlat_HighRight", 11.5f, 2.55f, 4.7f, 0.60f, new Color(0.72f, 0.38f, 1f), 5);
            BuildCosmicMeteorPlatform("CosmicPlat_AstralApex", 0f, 3.85f, 4.6f, 0.60f, new Color(1f, 0.88f, 0.42f), 6);

            BuildCosmicSingularityShrine(_shrinePosition);
            BuildCosmicGalaxyBackground();

            GameObject starDriftObj = new GameObject("CosmicStardustDrift");
            starDriftObj.transform.SetParent(_arenaRoot, false);
            var drift = starDriftObj.AddComponent<CyberDataDrift>();
            drift.themeMode = 4;
            drift.bitCount = 72;
        }

        private void BuildCosmicBoundaryBelt(string name, float x, int sideDir)
        {
            GameObject wallObj = new GameObject(name);
            wallObj.transform.SetParent(_arenaRoot, false);
            wallObj.transform.position = new Vector3(x, 5f, 0);
            var col = wallObj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.2f, 24f);

            float[] astY = { -2.8f, 0.2f, 3.2f, 6.0f };
            for (int i = 0; i < astY.Length; i++)
            {
                GameObject ast = new GameObject($"BorderAsteroidRock_{i}");
                ast.transform.SetParent(_arenaRoot, false);
                ast.transform.position = new Vector3(x + sideDir * 0.45f, astY[i], 0);
                ast.transform.localScale = new Vector3(1.65f, 0.95f, 1f);
                ast.transform.localRotation = Quaternion.Euler(0, 0, i * 37f);
                var asr = ast.AddComponent<SpriteRenderer>();
                asr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, i + 14);
                asr.color = new Color(0.14f, 0.12f, 0.24f);
                asr.sortingOrder = 5;
            }
        }

        private void BuildCosmicGround()
        {
            GameObject ground = new GameObject("CosmicAsteroidBridge");
            ground.transform.SetParent(_arenaRoot, false);
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.03f, 0.02f, 0.07f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            for (int r = -5; r <= 5; r++)
            {
                GameObject meteorSlab = new GameObject($"GroundMeteoriteSlab_{r}");
                meteorSlab.transform.SetParent(_arenaRoot, false);
                meteorSlab.transform.position = new Vector3(r * 3.05f, groundY + 0.52f, 0);
                meteorSlab.transform.localScale = new Vector3(3.45f, 0.64f, 1f);
                var msr = meteorSlab.AddComponent<SpriteRenderer>();
                msr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 4);
                msr.color = new Color(0.14f, 0.12f, 0.24f);
                msr.sortingOrder = 3;

                GameObject crystalVein = new GameObject("MeteoriteCrystalCrust");
                crystalVein.transform.SetParent(meteorSlab.transform, false);
                crystalVein.transform.localPosition = new Vector3(0, 0.24f, 0);
                crystalVein.transform.localScale = new Vector3(0.86f, 0.28f, 1f);
                var cvsr = crystalVein.AddComponent<SpriteRenderer>();
                cvsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, Mathf.Abs(r) + 9);
                cvsr.color = (r % 2 == 0)
                    ? new Color(0.28f, 0.62f, 0.92f, 0.75f)
                    : new Color(0.58f, 0.32f, 0.88f, 0.75f);
                cvsr.sortingOrder = 4;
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

            GameObject stardustMist = new GameObject("AsteroidStardustMist");
            stardustMist.transform.SetParent(plat.transform, false);
            stardustMist.transform.localPosition = new Vector3(0, -0.28f, 0);
            stardustMist.transform.localScale = new Vector3(1.18f, 2.2f, 1f);
            var smsr = stardustMist.AddComponent<SpriteRenderer>();
            smsr.sprite = ProceduralSprites.GetSoftSmokePuff(128);
            smsr.color = new Color(crystalColor.r * 0.7f, crystalColor.g * 0.7f, crystalColor.b * 0.85f, 0.26f);
            smsr.sortingOrder = 5;

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed);
            sr.color = new Color(0.16f, 0.14f, 0.26f);
            sr.sortingOrder = 7;

            GameObject underCrag = new GameObject("DeepMeteoriteUnderbelly");
            underCrag.transform.SetParent(plat.transform, false);
            underCrag.transform.localPosition = new Vector3(0.03f, -0.52f, 0);
            underCrag.transform.localScale = new Vector3(0.74f, 0.90f, 1f);
            var ucsr = underCrag.AddComponent<SpriteRenderer>();
            ucsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 5);
            ucsr.color = new Color(0.09f, 0.07f, 0.16f);
            ucsr.sortingOrder = 6;

            GameObject crystalCrust = new GameObject("MeteoriteMineralRidge");
            crystalCrust.transform.SetParent(plat.transform, false);
            crystalCrust.transform.localPosition = new Vector3(0, 0.32f, 0);
            crystalCrust.transform.localScale = new Vector3(0.92f, 0.42f, 1f);
            var ccsr = crystalCrust.AddComponent<SpriteRenderer>();
            ccsr.sprite = ProceduralSprites.GetOrganicRockBoulder(192, 64, seed + 8);
            ccsr.color = Color.Lerp(new Color(0.22f, 0.20f, 0.36f), crystalColor, 0.55f);
            ccsr.sortingOrder = 8;

            float[] cx = { -0.38f, -0.12f, 0.16f, 0.39f };
            Transform[] shardTrans = new Transform[cx.Length];
            for (int i = 0; i < cx.Length; i++)
            {
                GameObject shard = new GameObject($"AstralCrystalShard_{i}");
                shard.transform.SetParent(plat.transform, false);
                shard.transform.localPosition = new Vector3(cx[i], -0.65f, 0);
                shard.transform.localScale = new Vector3(0.08f, (i % 2 == 0) ? 0.95f : 0.68f, 1f);
                shard.transform.localRotation = Quaternion.Euler(0, 0, (i - 1.5f) * 14f);
                var shsr = shard.AddComponent<SpriteRenderer>();
                shsr.sprite = ProceduralSprites.GetPetal(32);
                shsr.color = Color.Lerp(crystalColor, Color.white, 0.32f);
                shsr.sortingOrder = 8;
                shardTrans[i] = shard.transform;
            }

            var floater = plat.AddComponent<CosmicPlatformFloat>();
            floater.baseY = y;
            floater.floatAmplitude = 0.12f;
            floater.floatSpeed = 1.75f;
            floater.phase = x * 0.5f;
            floater.orbitingShards = shardTrans;
        }

        private void BuildCosmicGalaxyBackground()
        {
            GameObject sky = new GameObject("PitchBlackDeepSpaceVoid");
            sky.transform.SetParent(_arenaRoot, false);
            sky.transform.position = new Vector3(0, 5.5f, 15f);
            sky.transform.localScale = new Vector3(arenaWidth * 1.6f, 20f, 1f);
            var ssr = sky.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetSolidSquare(32);
            ssr.color = new Color(0.012f, 0.006f, 0.032f, 1f);
            ssr.sortingOrder = -16;

            GameObject horizonVoid = new GameObject("DeepIndigoSpaceGradient");
            horizonVoid.transform.SetParent(_arenaRoot, false);
            horizonVoid.transform.position = new Vector3(0, 2.0f, 14.8f);
            horizonVoid.transform.localScale = new Vector3(arenaWidth * 1.6f, 16f, 1f);
            var hvsr = horizonVoid.AddComponent<SpriteRenderer>();
            hvsr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            hvsr.color = new Color(0.05f, 0.02f, 0.12f, 0.55f);
            hvsr.sortingOrder = -15;

            GameObject nebulaCluster = new GameObject("OrganicDeepSpaceNebulaClouds");
            nebulaCluster.transform.SetParent(_arenaRoot, false);
            nebulaCluster.transform.position = new Vector3(0.5f, 3.2f, 14.4f);

            Vector3[] nebPos = {
                new Vector3(-4.5f, 1.2f, 0),
                new Vector3(0f, 0f, 0),
                new Vector3(4.8f, -0.8f, 0),
                new Vector3(-1.8f, -1.6f, 0),
                new Vector3(2.6f, 1.8f, 0)
            };
            Vector3[] nebScale = {
                new Vector3(11.5f, 6.2f, 1f),
                new Vector3(13.5f, 7.5f, 1f),
                new Vector3(10.8f, 5.8f, 1f),
                new Vector3(9.5f, 4.8f, 1f),
                new Vector3(10.2f, 5.4f, 1f)
            };
            Color[] nebCols = {
                new Color(0.18f, 0.05f, 0.42f, 0.22f),
                new Color(0.32f, 0.06f, 0.48f, 0.18f),
                new Color(0.05f, 0.24f, 0.42f, 0.20f),
                new Color(0.42f, 0.08f, 0.38f, 0.15f),
                new Color(0.10f, 0.32f, 0.52f, 0.16f)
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

            int totalStars = 165;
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

                float sx = Mathf.Lerp(-16.8f, 16.8f, fracX);
                float sy = Mathf.Lerp(-3.6f, 9.8f, fracY);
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
