using UnityEngine;
using ShadowFight2D.Fighters;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Arena
{
    public class CameraFollow2D : MonoBehaviour
    {
        public FighterController p1;
        public FighterController p2;

        public float minZoom = 4.5f;
        public float maxZoom = 8.5f;
        public float zoomLimiter = 12f;
        public float smoothSpeed = 8f;

        private Camera _cam;
        private Vector3 _shakeOffset = Vector3.zero;
        private float _shakeIntensity = 0f;
        private float _shakeDuration = 0f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        private void LateUpdate()
        {
            if (p1 == null || p2 == null) return;
            if (Time.timeScale == 0f || (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState == Core.MatchState.Paused)) return;

            // Target center point
            Vector3 center = (p1.transform.position + p2.transform.position) * 0.5f;
            center.y = Mathf.Max(center.y + 1.2f, 0f);
            center.z = -10f;

            // Target zoom based on distance
            float distance = Vector2.Distance(p1.transform.position, p2.transform.position);
            float targetZoom = Mathf.Lerp(minZoom, maxZoom, distance / zoomLimiter);

            // Smooth move & zoom
            transform.position = Vector3.Lerp(transform.position, center + _shakeOffset, Time.unscaledDeltaTime * smoothSpeed);
            if (_cam != null && _cam.orthographic)
            {
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, targetZoom, Time.unscaledDeltaTime * smoothSpeed);
            }

            // Screen shake dampening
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
            _shakeIntensity = intensity;
            _shakeDuration = duration;
        }
    }

    public class LanternSway : MonoBehaviour
    {
        public float swaySpeed = 1.8f;
        public float swayAmount = 4.5f;
        public float phaseOffset = 0f;
        public SpriteRenderer glowRenderer;
        private float _baseGlowAlpha = 0.35f;

        private void Start()
        {
            if (glowRenderer != null)
            {
                _baseGlowAlpha = glowRenderer.color.a;
            }
        }

        private void Update()
        {
            float angle = Mathf.Sin(Time.time * swaySpeed + phaseOffset) * swayAmount;
            transform.localRotation = Quaternion.Euler(0, 0, angle);

            if (glowRenderer != null)
            {
                // Candlelight flicker
                float flicker = 1f + (Mathf.PerlinNoise(Time.time * 6f, phaseOffset) - 0.5f) * 0.35f;
                Color c = glowRenderer.color;
                c.a = Mathf.Clamp01(_baseGlowAlpha * flicker);
                glowRenderer.color = c;
            }
        }
    }

    public class SakuraParticleDrift : MonoBehaviour
    {
        private struct Petal
        {
            public Transform transform;
            public Vector2 velocity;
            public float rotSpeed;
            public float waveFreq;
            public float waveAmp;
            public float seed;
        }

        private Petal[] _petals;
        public int petalCount = 28;
        public float minX = -15f;
        public float maxX = 15f;
        public float minY = -5f;
        public float maxY = 8f;

        private void Start()
        {
            _petals = new Petal[petalCount];
            Sprite petalSprite = ProceduralSprites.GetPetal(28);

            for (int i = 0; i < petalCount; i++)
            {
                GameObject obj = new GameObject($"Petal_{i}");
                obj.transform.SetParent(transform, false);
                float rx = Random.Range(minX, maxX);
                float ry = Random.Range(minY, maxY);
                obj.transform.position = new Vector3(rx, ry, Random.Range(-1f, 1f));

                float scale = Random.Range(0.2f, 0.45f);
                obj.transform.localScale = new Vector3(scale, scale * 1.5f, 1f);

                var sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = petalSprite;
                // Soft pink / sakura crimson spirit color
                sr.color = Color.Lerp(new Color(1f, 0.55f, 0.7f, 0.65f), new Color(1f, 0.25f, 0.45f, 0.55f), Random.value);
                sr.sortingOrder = Random.value > 0.5f ? 15 : 2;

                _petals[i] = new Petal
                {
                    transform = obj.transform,
                    velocity = new Vector2(Random.Range(1.2f, 2.8f), Random.Range(-0.4f, -1.1f)),
                    rotSpeed = Random.Range(-80f, 80f),
                    waveFreq = Random.Range(1.5f, 3.5f),
                    waveAmp = Random.Range(0.3f, 0.8f),
                    seed = Random.Range(0f, 100f)
                };
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _petals.Length; i++)
            {
                Vector3 p = _petals[i].transform.position;
                float wave = Mathf.Sin(Time.time * _petals[i].waveFreq + _petals[i].seed) * _petals[i].waveAmp;
                p.x += (_petals[i].velocity.x + wave * 0.5f) * dt;
                p.y += (_petals[i].velocity.y + wave * 0.3f) * dt;

                // Wrap around arena bounds
                if (p.x > maxX) p.x = minX;
                if (p.y < minY) p.y = maxY;

                _petals[i].transform.position = p;
                _petals[i].transform.Rotate(0, 0, _petals[i].rotSpeed * dt);
            }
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

    public class ArenaBuilder : MonoBehaviour
    {
        public static ArenaBuilder Instance;

        public float arenaWidth = 24f;
        public float groundY = -4.5f;

        private void Awake()
        {
            Instance = this;
            BuildArena();
        }

        public void BuildArena()
        {
            // 1. Solid Ground Platform & Runic Arena Floor
            BuildGrandArenaGround();

            // 2. Left and Right Boundary Walls with Energy Shield VFX
            BuildBoundaryShield("WallLeft", -arenaWidth * 0.5f, 5f, 1.2f, 22f, Color.cyan);
            BuildBoundaryShield("WallRight", arenaWidth * 0.5f, 5f, 1.2f, 22f, new Color(1f, 0.25f, 0.35f));

            // 3. Floating Platforms (Heavenly Bridges)
            BuildPlatform("FloatLeft", -6.5f, -0.6f, 4.8f, 0.62f, Color.cyan);
            BuildPlatform("FloatRight", 6.5f, -0.6f, 4.8f, 0.62f, new Color(1f, 0.25f, 0.35f));
            BuildPlatform("FloatHighCenter", 0f, 2.4f, 3.6f, 0.55f, Color.yellow);

            // 4. Majestic Oriental Torii Gate & Silhouette Temple Architecture
            BuildToriiSanctuary();

            // 5. Hanging Paper Lanterns (Chochin) with Light Halos
            BuildLantern(-10.2f, 3.8f, 0.8f, 0.2f);
            BuildLantern(-5.5f, 1.8f, 0.75f, 1.1f);
            BuildLantern(5.5f, 1.8f, 0.75f, 2.3f);
            BuildLantern(10.2f, 3.8f, 0.8f, 3.2f);

            // 6. Blood Moon Eclipse & Parallax Misty Mountains
            BuildBloodMoonBackground();

            // 7. Drifting Sakura Petals (Cherry Blossom Spiritual Embers)
            GameObject sakuraObj = new GameObject("SakuraPetalDrift");
            sakuraObj.transform.SetParent(transform, false);
            sakuraObj.AddComponent<SakuraParticleDrift>();

            // 8. Rolling Ground Mist Fog Layers
            BuildMistyGroundFog();
        }

        private void BuildGrandArenaGround()
        {
            GameObject ground = new GameObject("GroundPlatform");
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.4f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.045f, 0.05f, 0.07f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            // Stone Tile Line Details
            GameObject stoneTrim = new GameObject("StoneSlabTrim");
            stoneTrim.transform.SetParent(ground.transform, false);
            stoneTrim.transform.localPosition = new Vector3(0, 0.44f, 0);
            stoneTrim.transform.localScale = new Vector3(1f, 0.12f, 1f);
            var stsr = stoneTrim.AddComponent<SpriteRenderer>();
            stsr.sprite = ProceduralSprites.GetSolidSquare(32);
            stsr.color = new Color(0.12f, 0.14f, 0.18f);
            stsr.sortingOrder = 2;

            // Central Sacred Duel Mandala Ring (Yin-Yang / Duel Circle)
            GameObject duelRing = new GameObject("DuelMandalaRing");
            duelRing.transform.position = new Vector3(0, groundY + 0.72f, 0);
            duelRing.transform.localScale = new Vector3(5.5f, 0.85f, 1f); // Flattened perspective circle
            var drsr = duelRing.AddComponent<SpriteRenderer>();
            drsr.sprite = ProceduralSprites.GetRing(128, 0.12f);
            drsr.color = new Color(0.95f, 0.85f, 0.3f, 0.45f);
            drsr.sortingOrder = 3;

            // Duel Ring Center Sigil
            GameObject sigil = new GameObject("DuelSigil");
            sigil.transform.SetParent(duelRing.transform, false);
            sigil.transform.localScale = Vector3.one * 0.45f;
            var ssr = sigil.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetRing(128, 0.22f);
            ssr.color = new Color(1f, 0.7f, 0.2f, 0.35f);
            ssr.sortingOrder = 3;

            // Bi-Color Floor Neon Trims (Cyan for Left P1, Crimson for Right P2)
            GameObject trimP1 = new GameObject("Trim_Cyan");
            trimP1.transform.position = new Vector3(-arenaWidth * 0.25f, groundY + 0.71f, 0);
            trimP1.transform.localScale = new Vector3(arenaWidth * 0.48f, 0.06f, 1f);
            var t1sr = trimP1.AddComponent<SpriteRenderer>();
            t1sr.sprite = ProceduralSprites.GetSolidSquare(32);
            t1sr.color = new Color(0f, 0.9f, 1f, 0.85f);
            t1sr.sortingOrder = 3;

            GameObject trimP2 = new GameObject("Trim_Crimson");
            trimP2.transform.position = new Vector3(arenaWidth * 0.25f, groundY + 0.71f, 0);
            trimP2.transform.localScale = new Vector3(arenaWidth * 0.48f, 0.06f, 1f);
            var t2sr = trimP2.AddComponent<SpriteRenderer>();
            t2sr.sprite = ProceduralSprites.GetSolidSquare(32);
            t2sr.color = new Color(1f, 0.2f, 0.35f, 0.85f);
            t2sr.sortingOrder = 3;

            // Glossy Dark Mirror Floor Reflection Layer
            GameObject mirrorFloor = new GameObject("MirrorGroundReflection");
            mirrorFloor.transform.position = new Vector3(0, groundY + 0.2f, 0);
            mirrorFloor.transform.localScale = new Vector3(arenaWidth, 0.95f, 1f);
            var msr = mirrorFloor.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            msr.color = new Color(0.12f, 0.16f, 0.25f, 0.22f);
            msr.sortingOrder = 2;
        }

        private void BuildBoundaryShield(string name, float x, float y, float width, float height, Color glowCol)
        {
            GameObject wall = new GameObject(name);
            wall.transform.position = new Vector3(x, y, 0);
            wall.transform.localScale = new Vector3(width, height, 1f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.02f, 0.03f, 0.05f, 0.9f);
            sr.sortingOrder = 4;

            // Glowing Boundary Barrier Shield
            GameObject shield = new GameObject("ShieldBarrier");
            shield.transform.SetParent(wall.transform, false);
            shield.transform.localPosition = new Vector3(x < 0 ? 0.35f : -0.35f, 0, 0);
            shield.transform.localScale = new Vector3(0.18f, 1f, 1f);
            var ssr = shield.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetSolidSquare(32);
            ssr.color = glowCol * 0.4f;
            ssr.sortingOrder = 5;

            var shieldGlow = wall.AddComponent<BoundaryShieldGlow>();
            shieldGlow.barrierRenderer = ssr;
            shieldGlow.baseColor = glowCol * 0.35f;
            shieldGlow.hitColor = glowCol * 1.2f;
        }

        private void BuildPlatform(string name, float x, float y, float width, float height, Color themeColor)
        {
            GameObject plat = new GameObject(name);
            plat.transform.position = new Vector3(x, y, 0);
            plat.transform.localScale = new Vector3(width, height, 1f);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            sr.color = new Color(0.08f, 0.09f, 0.13f);
            sr.sortingOrder = 6;

            // Golden Wooden Bracket Ends (Left & Right)
            BuildBracket(plat.transform, new Vector3(-0.48f, -0.35f, 0), new Vector3(0.08f, 0.7f, 1f));
            BuildBracket(plat.transform, new Vector3(0.48f, -0.35f, 0), new Vector3(0.08f, 0.7f, 1f));

            // Platform Runic Glow Under-line
            GameObject glowLine = new GameObject("PlatformUnderglow");
            glowLine.transform.SetParent(plat.transform, false);
            glowLine.transform.localPosition = new Vector3(0, 0.45f, 0);
            glowLine.transform.localScale = new Vector3(0.92f, 0.18f, 1f);
            var gsr = glowLine.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = themeColor * 0.75f;
            gsr.sortingOrder = 7;
        }

        private void BuildBracket(Transform parent, Vector3 localPos, Vector3 localScale)
        {
            GameObject b = new GameObject("Bracket");
            b.transform.SetParent(parent, false);
            b.transform.localPosition = localPos;
            b.transform.localScale = localScale;
            var sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.85f, 0.65f, 0.2f);
            sr.sortingOrder = 7;
        }

        private void BuildToriiSanctuary()
        {
            // Grand Torii Gate Structure Framing the Arena
            float pX = 10.8f;

            // Left & Right Grand Pillars
            BuildToriiPillar(-pX, 1.2f, 1.15f, 12f);
            BuildToriiPillar(pX, 1.2f, 1.15f, 12f);

            // Upper Curved Crossbeam (Kasagi & Shimaki)
            GameObject topBeam = new GameObject("ToriiTopBeam");
            topBeam.transform.position = new Vector3(0, 7.2f, 0);
            topBeam.transform.localScale = new Vector3(arenaWidth * 1.05f, 0.85f, 1f);
            var tbsr = topBeam.AddComponent<SpriteRenderer>();
            tbsr.sprite = ProceduralSprites.GetRoundedRect(256, 32, 8);
            tbsr.color = new Color(0.05f, 0.05f, 0.07f);
            tbsr.sortingOrder = -2;

            // Golden Arch Roof Ridge Line
            GameObject ridge = new GameObject("ToriiRidgeTrim");
            ridge.transform.SetParent(topBeam.transform, false);
            ridge.transform.localPosition = new Vector3(0, 0.45f, 0);
            ridge.transform.localScale = new Vector3(0.98f, 0.14f, 1f);
            var rsr = ridge.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetSolidSquare(32);
            rsr.color = new Color(0.85f, 0.65f, 0.22f, 0.85f);
            rsr.sortingOrder = -1;

            // Lower Tie Beam (Nuki)
            GameObject nuki = new GameObject("ToriiNukiBeam");
            nuki.transform.position = new Vector3(0, 5.4f, 0);
            nuki.transform.localScale = new Vector3(arenaWidth * 0.94f, 0.55f, 1f);
            var nsr = nuki.AddComponent<SpriteRenderer>();
            nsr.sprite = ProceduralSprites.GetSolidSquare(32);
            nsr.color = new Color(0.04f, 0.04f, 0.06f);
            nsr.sortingOrder = -2;

            // Central Inscription Plaque (Gakuzuka)
            GameObject plaque = new GameObject("ToriiPlaque");
            plaque.transform.position = new Vector3(0, 6.3f, 0);
            plaque.transform.localScale = new Vector3(1.2f, 1.4f, 1f);
            var psr = plaque.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetRoundedRect(64, 64, 6);
            psr.color = new Color(0.75f, 0.15f, 0.2f);
            psr.sortingOrder = -1;

            // Dojo Silhouette Fencing in the background
            for (float fx = -9.5f; fx <= 9.5f; fx += 1.6f)
            {
                if (Mathf.Abs(fx) < 2.5f) continue; // Keep open center
                GameObject fence = new GameObject("DojoFencePost");
                fence.transform.position = new Vector3(fx, -3.2f, 0);
                fence.transform.localScale = new Vector3(0.18f, 1.6f, 1f);
                var fsr = fence.AddComponent<SpriteRenderer>();
                fsr.sprite = ProceduralSprites.GetSolidSquare(32);
                fsr.color = new Color(0.03f, 0.03f, 0.05f);
                fsr.sortingOrder = -3;
            }
        }

        private void BuildToriiPillar(float x, float y, float width, float height)
        {
            GameObject pillar = new GameObject("ToriiPillar");
            pillar.transform.position = new Vector3(x, y, 0);
            pillar.transform.localScale = new Vector3(width, height, 1f);

            var sr = pillar.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.035f, 0.035f, 0.055f);
            sr.sortingOrder = -2;

            // Stone Pedestal Base (Daiishi)
            GameObject baseStone = new GameObject("PillarBaseStone");
            baseStone.transform.SetParent(pillar.transform, false);
            baseStone.transform.localPosition = new Vector3(0, -0.45f, 0);
            baseStone.transform.localScale = new Vector3(1.6f, 0.14f, 1f);
            var bssr = baseStone.AddComponent<SpriteRenderer>();
            bssr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 4);
            bssr.color = new Color(0.12f, 0.14f, 0.18f);
            bssr.sortingOrder = -1;

            // Golden Collar Capital
            GameObject collar = new GameObject("GoldenCollar");
            collar.transform.SetParent(pillar.transform, false);
            collar.transform.localPosition = new Vector3(0, 0.42f, 0);
            collar.transform.localScale = new Vector3(1.4f, 0.08f, 1f);
            var csr = collar.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetSolidSquare(32);
            csr.color = new Color(0.85f, 0.65f, 0.22f);
            csr.sortingOrder = -1;
        }

        private void BuildLantern(float x, float y, float scale, float phase)
        {
            GameObject lanternRoot = new GameObject("HangingLantern");
            lanternRoot.transform.position = new Vector3(x, y, 0);

            // Suspension Rope
            GameObject rope = new GameObject("Rope");
            rope.transform.SetParent(lanternRoot.transform, false);
            rope.transform.localPosition = new Vector3(0, 0.55f, 0);
            rope.transform.localScale = new Vector3(0.04f, 1.1f, 1f);
            var rsr = rope.AddComponent<SpriteRenderer>();
            rsr.sprite = ProceduralSprites.GetSolidSquare(32);
            rsr.color = new Color(0.1f, 0.1f, 0.12f);
            rsr.sortingOrder = 7;

            // Swaying Lantern Body
            GameObject body = new GameObject("LanternBody");
            body.transform.SetParent(lanternRoot.transform, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = Vector3.one * scale;

            var bsr = body.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetLantern(48, 64);
            bsr.sortingOrder = 8;

            // Warm Radiant Light Glow
            GameObject halo = new GameObject("LanternGlow");
            halo.transform.SetParent(body.transform, false);
            halo.transform.localPosition = Vector3.zero;
            halo.transform.localScale = Vector3.one * 3.4f;
            var hsr = halo.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetGlowHalo(128);
            hsr.color = new Color(1f, 0.5f, 0.15f, 0.45f);
            hsr.sortingOrder = 7;

            var sway = body.AddComponent<LanternSway>();
            sway.glowRenderer = hsr;
            sway.phaseOffset = phase;
            sway.swayAmount = 5f;
            sway.swaySpeed = 1.6f;
        }

        private void BuildBloodMoonBackground()
        {
            // Giant Blood Moon Eclipse
            GameObject moon = new GameObject("ShadowMoon");
            moon.transform.position = new Vector3(0, 4.2f, 15f);
            moon.transform.localScale = Vector3.one * 12.5f;

            var msr = moon.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetCircle(256);
            msr.color = new Color(0.95f, 0.22f, 0.28f, 0.42f); // Deep Crimson
            msr.sortingOrder = -12;

            // Moon Inner Glow Corona
            GameObject moonGlow = new GameObject("MoonHaloInner");
            moonGlow.transform.SetParent(moon.transform, false);
            moonGlow.transform.localScale = Vector3.one * 1.55f;
            var mgsr = moonGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = ProceduralSprites.GetGlowHalo(128);
            mgsr.color = new Color(1f, 0.18f, 0.22f, 0.35f);
            mgsr.sortingOrder = -13;

            // Moon Outer Cosmic Aura
            GameObject moonOuter = new GameObject("MoonHaloOuter");
            moonOuter.transform.SetParent(moon.transform, false);
            moonOuter.transform.localScale = Vector3.one * 2.8f;
            var mogsr = moonOuter.AddComponent<SpriteRenderer>();
            mogsr.sprite = ProceduralSprites.GetGlowHalo(128);
            mogsr.color = new Color(0.8f, 0.08f, 0.18f, 0.18f);
            mogsr.sortingOrder = -14;

            // Distant Misty Mountain Layers (Far Silhouette)
            BuildMistyMountains();
        }

        private void BuildMistyMountains()
        {
            float[] mountainXs = { -14f, -7f, 0f, 7f, 14f };
            float[] mountainHeights = { 7f, 9.5f, 8.2f, 10f, 7.5f };

            for (int i = 0; i < mountainXs.Length; i++)
            {
                GameObject mtn = new GameObject($"Mountain_{i}");
                mtn.transform.position = new Vector3(mountainXs[i], 0.5f, 12f);
                mtn.transform.localScale = new Vector3(10f, mountainHeights[i], 1f);

                var sr = mtn.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetGradientVertical(32, 128);
                sr.color = new Color(0.03f, 0.035f, 0.055f, 0.7f);
                sr.sortingOrder = -10;
            }

            // Distant Silhouette Pagoda Tower in the mountains
            GameObject pagoda = new GameObject("DistantPagoda");
            pagoda.transform.position = new Vector3(-8.5f, 1.8f, 11f);
            pagoda.transform.localScale = new Vector3(2.4f, 6.5f, 1f);
            var psr = pagoda.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetSolidSquare(32);
            psr.color = new Color(0.02f, 0.025f, 0.04f, 0.85f);
            psr.sortingOrder = -9;
        }

        private void BuildMistyGroundFog()
        {
            // Layer 1: Ground low fog
            GameObject fog1 = new GameObject("GroundFogLow");
            fog1.transform.position = new Vector3(0, groundY + 0.95f, 0);
            fog1.transform.localScale = new Vector3(arenaWidth * 1.1f, 1.8f, 1f);
            var fsr1 = fog1.AddComponent<SpriteRenderer>();
            fsr1.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            fsr1.color = new Color(0.15f, 0.22f, 0.35f, 0.18f);
            fsr1.sortingOrder = 3;

            // Layer 2: Deep shadow fog behind fighters
            GameObject fog2 = new GameObject("GroundFogDeep");
            fog2.transform.position = new Vector3(0, groundY + 1.6f, 0);
            fog2.transform.localScale = new Vector3(arenaWidth * 1.1f, 2.5f, 1f);
            var fsr2 = fog2.AddComponent<SpriteRenderer>();
            fsr2.sprite = ProceduralSprites.GetGradientVertical(32, 128);
            fsr2.color = new Color(0.2f, 0.1f, 0.25f, 0.12f);
            fsr2.sortingOrder = -1;
        }
    }
}
