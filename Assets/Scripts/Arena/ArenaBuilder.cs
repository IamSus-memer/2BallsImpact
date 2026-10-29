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
            // 1. Solid Ground Platform
            GameObject ground = new GameObject("GroundPlatform");
            ground.transform.position = new Vector3(0, groundY, 0);
            ground.transform.localScale = new Vector3(arenaWidth, 1.2f, 1f);

            var gsr = ground.AddComponent<SpriteRenderer>();
            gsr.sprite = ProceduralSprites.GetSolidSquare(32);
            gsr.color = new Color(0.06f, 0.07f, 0.09f);
            gsr.sortingOrder = 1;

            var gcol = ground.AddComponent<BoxCollider2D>();
            gcol.size = new Vector2(1f, 1f);

            // Ground glowing trim / line
            GameObject trim = new GameObject("GroundTrim");
            trim.transform.SetParent(ground.transform, false);
            trim.transform.localPosition = new Vector3(0, 0.52f, 0);
            trim.transform.localScale = new Vector3(1f, 0.06f, 1f);
            var tsr = trim.AddComponent<SpriteRenderer>();
            tsr.sprite = ProceduralSprites.GetSolidSquare(32);
            tsr.color = new Color(0.2f, 0.35f, 0.5f, 0.7f);
            tsr.sortingOrder = 2;

            // 2. Left and Right Boundary Walls
            BuildWall("WallLeft", -arenaWidth * 0.5f, 5f, 1.2f, 20f);
            BuildWall("WallRight", arenaWidth * 0.5f, 5f, 1.2f, 20f);

            // 3. Floating Platforms for Aerial Play
            BuildPlatform("FloatLeft", -6f, -1.2f, 4.5f, 0.3f);
            BuildPlatform("FloatRight", 6f, -1.2f, 4.5f, 0.3f);

            // 4. Background: Giant Blood Moon / Shadow Moon
            GameObject moon = new GameObject("ShadowMoon");
            moon.transform.position = new Vector3(0, 3.5f, 10f);
            moon.transform.localScale = Vector3.one * 11f;

            var msr = moon.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetCircle(256);
            msr.color = new Color(0.95f, 0.25f, 0.3f, 0.35f); // Crimson Moon glow
            msr.sortingOrder = -10;

            GameObject moonGlow = new GameObject("MoonHalo");
            moonGlow.transform.SetParent(moon.transform, false);
            moonGlow.transform.localScale = Vector3.one * 1.8f;
            var mgsr = moonGlow.AddComponent<SpriteRenderer>();
            mgsr.sprite = ProceduralSprites.GetGlowHalo(128);
            mgsr.color = new Color(0.9f, 0.2f, 0.2f, 0.2f);
            mgsr.sortingOrder = -11;

            // 5. Silhouette Dojo Columns / Gates
            BuildSilhouettePillar(-10.5f, 0f, 1f, 12f);
            BuildSilhouettePillar(10.5f, 0f, 1f, 12f);
        }

        private void BuildWall(string name, float x, float y, float width, float height)
        {
            GameObject wall = new GameObject(name);
            wall.transform.position = new Vector3(x, y, 0);
            wall.transform.localScale = new Vector3(width, height, 1f);

            var col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.04f, 0.05f, 0.07f, 0.8f);
            sr.sortingOrder = 0;
        }

        private void BuildPlatform(string name, float x, float y, float width, float height)
        {
            GameObject plat = new GameObject(name);
            plat.transform.position = new Vector3(x, y, 0);
            plat.transform.localScale = new Vector3(width, height, 1f);

            var col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            sr.color = new Color(0.1f, 0.12f, 0.16f);
            sr.sortingOrder = 1;
        }

        private void BuildSilhouettePillar(float x, float y, float width, float height)
        {
            GameObject pillar = new GameObject("Pillar");
            pillar.transform.position = new Vector3(x, y, 0);
            pillar.transform.localScale = new Vector3(width, height, 1f);

            var sr = pillar.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSolidSquare(32);
            sr.color = new Color(0.03f, 0.03f, 0.05f);
            sr.sortingOrder = -2;
        }
    }
}
