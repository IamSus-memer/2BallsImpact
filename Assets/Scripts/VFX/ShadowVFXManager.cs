using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    public class ShadowVFXManager : MonoBehaviour
    {
        private static ShadowVFXManager _instance;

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
