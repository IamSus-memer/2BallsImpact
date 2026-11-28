using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    public class ShadowVFXManager : MonoBehaviour
    {
        private static ShadowVFXManager _instance;
        private Coroutine _hitStopCoroutine;

        public static ShadowVFXManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("ShadowVFXManager");
                    _instance = go.AddComponent<ShadowVFXManager>();
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        public void TriggerHitStop(float duration = 0.055f)
        {
            if (UI.FightHUD.Instance != null && UI.FightHUD.Instance.matchState != Core.MatchState.Fighting)
                return;

            if (_hitStopCoroutine != null)
            {
                StopCoroutine(_hitStopCoroutine);
            }
            _hitStopCoroutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = 0.06f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (UI.FightHUD.Instance == null || UI.FightHUD.Instance.matchState == Core.MatchState.Fighting)
            {
                Time.timeScale = 1f;
            }
            _hitStopCoroutine = null;
        }

        public void SpawnSlashArc(Vector3 position, int facingDir, float angleZ, Color color, float scale = 1.6f, float duration = 0.18f)
        {
            GameObject slash = new GameObject("SlashArcVFX");
            slash.transform.position = position;
            slash.transform.localScale = new Vector3(facingDir * scale, scale, 1f);
            slash.transform.rotation = Quaternion.Euler(0, 0, angleZ * facingDir);

            SpriteRenderer sr = slash.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetSlashCrescent(128);
            sr.color = Color.Lerp(color, Color.white, 0.35f);
            sr.sortingOrder = 19;

            StartCoroutine(AnimateSlashArc(slash, sr, facingDir, scale, duration));
        }

        private IEnumerator AnimateSlashArc(GameObject obj, SpriteRenderer sr, int facingDir, float baseScale, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            Vector3 startPos = obj.transform.position;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float s = baseScale * Mathf.Lerp(0.8f, 1.28f, t);
                obj.transform.localScale = new Vector3(facingDir * s, s, 1f);
                obj.transform.position = startPos + new Vector3(facingDir * t * 0.45f, 0, 0);
                sr.color = new Color(init.r, init.g, init.b, 1f - t * t);
                yield return null;
            }
            Destroy(obj);
        }

        public void SpawnGroundDebris(Vector3 position, Color color, int count = 10)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject rock = new GameObject("GroundDebris");
                rock.transform.position = position + new Vector3(Random.Range(-1.2f, 1.2f), 0.1f, 0);
                float sz = Random.Range(0.14f, 0.32f);
                rock.transform.localScale = new Vector3(sz, sz * 0.75f, 1f);

                SpriteRenderer sr = rock.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetRoundedRect(32, 32, 4);
                sr.color = i % 2 == 0 ? Color.Lerp(color, Color.white, 0.25f) : new Color(0.22f, 0.25f, 0.32f);
                sr.sortingOrder = 18;

                Vector2 vel = new Vector2(Random.Range(-7.5f, 7.5f), Random.Range(6.5f, 13.5f));
                StartCoroutine(AnimateDebrisChunk(rock, sr, vel));
            }
        }

        private IEnumerator AnimateDebrisChunk(GameObject chunk, SpriteRenderer sr, Vector2 velocity)
        {
            float elapsed = 0f;
            float life = Random.Range(0.32f, 0.55f);
            float rotSpeed = Random.Range(-360f, 360f);
            Vector3 pos = chunk.transform.position;

            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                velocity += Vector2.down * 28f * Time.deltaTime;
                pos += (Vector3)velocity * Time.deltaTime;
                chunk.transform.position = pos;
                chunk.transform.Rotate(0, 0, rotSpeed * Time.deltaTime);

                float t = elapsed / life;
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t * t);
                yield return null;
            }
            Destroy(chunk);
        }

        public void SpawnMultiLayerBeam(Vector3 origin, int facingDir, Color color, float duration = 0.32f)
        {
            GameObject beamRoot = new GameObject("ExecutionMultiBeam");
            beamRoot.transform.position = origin + new Vector3(facingDir * 8.5f, 0, 0);

            GameObject outer = new GameObject("BeamOuter");
            outer.transform.SetParent(beamRoot.transform, false);
            outer.transform.localScale = new Vector3(17f, 2.2f, 1f);
            var osr = outer.AddComponent<SpriteRenderer>();
            osr.sprite = ProceduralSprites.GetSolidSquare(32);
            osr.color = new Color(color.r, color.g, color.b, 0.45f);
            osr.sortingOrder = 21;

            GameObject mid = new GameObject("BeamMid");
            mid.transform.SetParent(beamRoot.transform, false);
            mid.transform.localScale = new Vector3(17f, 1.25f, 1f);
            var msr = mid.AddComponent<SpriteRenderer>();
            msr.sprite = ProceduralSprites.GetSolidSquare(32);
            msr.color = Color.Lerp(color, Color.white, 0.45f);
            msr.sortingOrder = 22;

            GameObject core = new GameObject("BeamCore");
            core.transform.SetParent(beamRoot.transform, false);
            core.transform.localScale = new Vector3(17f, 0.48f, 1f);
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetSolidSquare(32);
            csr.color = Color.white;
            csr.sortingOrder = 23;

            GameObject flare = new GameObject("BeamMuzzleFlare");
            flare.transform.SetParent(beamRoot.transform, false);
            flare.transform.localPosition = new Vector3(-facingDir * 8.1f, 0, 0);
            flare.transform.localScale = Vector3.one * 3.2f;
            var fsr = flare.AddComponent<SpriteRenderer>();
            fsr.sprite = ProceduralSprites.GetDiamondStar(64);
            fsr.color = Color.white;
            fsr.sortingOrder = 24;

            StartCoroutine(AnimateBeam(beamRoot, outer.transform, mid.transform, core.transform, duration));
        }

        private IEnumerator AnimateBeam(GameObject root, Transform outer, Transform mid, Transform core, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float widthFactor = Mathf.Sin((1f - t) * Mathf.PI * 0.5f);
                outer.localScale = new Vector3(17f, 2.2f * widthFactor, 1f);
                mid.localScale = new Vector3(17f, 1.25f * widthFactor, 1f);
                core.localScale = new Vector3(17f, 0.48f * widthFactor, 1f);
                yield return null;
            }
            Destroy(root);
        }

        // --- DASH AFTERIMAGE GHOST ---
        public void SpawnAfterimage(Vector3 position, Quaternion rotation, Vector3 scale, Color color, float lifetime = 0.25f)
        {
            GameObject ghost = new GameObject("DashGhost");
            ghost.transform.position = position;
            ghost.transform.rotation = rotation;
            ghost.transform.localScale = scale;

            SpriteRenderer sr = ghost.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetCircle(128);
            sr.color = new Color(color.r, color.g, color.b, 0.5f);
            sr.sortingOrder = 5;

            StartCoroutine(FadeAndDestroy(ghost, sr, lifetime));
        }

        private IEnumerator FadeAndDestroy(GameObject obj, SpriteRenderer sr, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(init.a, 0f, elapsed / duration);
                sr.color = new Color(init.r, init.g, init.b, a);
                yield return null;
            }
            Destroy(obj);
        }

        // --- HIT SPARKS / PARTICLES ---
        public void SpawnHitSparks(Vector3 position, Color color, int count = 8)
        {
            for (int i = 0; i < count; i++)
            {
                GameObject spark = new GameObject("Spark");
                spark.transform.position = position;
                spark.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);

                SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
                sr.sprite = ProceduralSprites.GetCircle(64);
                sr.color = Color.Lerp(color, Color.white, 0.5f);
                sr.sortingOrder = 20;

                Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(5f, 12f);
                StartCoroutine(AnimateSpark(spark, sr, vel));
            }
        }

        private IEnumerator AnimateSpark(GameObject spark, SpriteRenderer sr, Vector2 velocity)
        {
            float elapsed = 0f;
            float life = Random.Range(0.15f, 0.3f);
            Vector3 pos = spark.transform.position;

            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                velocity += Vector2.down * 15f * Time.deltaTime; // gravity
                pos += (Vector3)velocity * Time.deltaTime;
                spark.transform.position = pos;

                float t = elapsed / life;
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t);
                yield return null;
            }
            Destroy(spark);
        }

        // --- SHOCKWAVE EXPANDING RING ---
        public void SpawnShockwave(Vector3 position, Color color, float maxRadius = 3f, float duration = 0.35f)
        {
            GameObject ring = new GameObject("Shockwave");
            ring.transform.position = position;

            SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSprites.GetGlowHalo(128);
            sr.color = color;
            sr.sortingOrder = 8;

            StartCoroutine(AnimateShockwave(ring, sr, maxRadius, duration));
        }

        private IEnumerator AnimateShockwave(GameObject ring, SpriteRenderer sr, float maxRadius, float duration)
        {
            float elapsed = 0f;
            Color init = sr.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float scale = Mathf.Lerp(0.2f, maxRadius * 2f, Mathf.Sqrt(t));
                ring.transform.localScale = new Vector3(scale, scale * 0.7f, 1f);

                float alpha = Mathf.Lerp(init.a, 0f, t);
                sr.color = new Color(init.r, init.g, init.b, alpha);
                yield return null;
            }
            Destroy(ring);
        }

        // --- FLOATING DAMAGE TEXT ---
        public void SpawnDamageNumber(Vector3 position, int damage, bool isCrit = false, bool isParry = false)
        {
            GameObject txtObj = new GameObject("DamageText");
            txtObj.transform.position = position + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.4f, 0.8f), 0f);

            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.12f;
            tm.fontSize = isCrit ? 48 : 36;
            tm.fontStyle = FontStyle.Bold;

            if (isParry)
            {
                tm.text = "PARRY!";
                tm.color = Color.yellow;
            }
            else if (isCrit)
            {
                tm.text = $"CRIT! -{damage}";
                tm.color = new Color(1f, 0.2f, 0.2f);
            }
            else
            {
                tm.text = $"-{damage}";
                tm.color = Color.white;
            }

            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            mr.sortingOrder = 30;

            StartCoroutine(AnimateDamageText(txtObj, tm));
        }

        public void SpawnStatusText(Vector3 position, string message, Color color)
        {
            GameObject txtObj = new GameObject("StatusText");
            txtObj.transform.position = position + new Vector3(0f, 0.95f, 0f);

            TextMesh tm = txtObj.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.095f;
            tm.fontSize = 34;
            tm.fontStyle = FontStyle.Bold;
            tm.text = message;
            tm.color = color;

            MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
            mr.sortingOrder = 31;

            StartCoroutine(AnimateDamageText(txtObj, tm));
        }

        private IEnumerator AnimateDamageText(GameObject obj, TextMesh tm)
        {
            float duration = 0.65f;
            float elapsed = 0f;
            Vector3 startPos = obj.transform.position;
            Vector3 endPos = startPos + Vector3.up * 1.5f + Vector3.right * Random.Range(-0.4f, 0.4f);
            Color initColor = tm.color;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                obj.transform.position = Vector3.Lerp(startPos, endPos, Mathf.Sin(t * Mathf.PI * 0.5f));
                tm.color = new Color(initColor.r, initColor.g, initColor.b, 1f - (t * t));
                yield return null;
            }
            Destroy(obj);
        }
    }
}
