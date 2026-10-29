using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    public static class ProceduralSprites
    {
        private static Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static Sprite GetCircle(int size = 128)
        {
            string key = "circle_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float radius = (size - 2) * 0.5f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01((radius - dist) + 0.5f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetGlowHalo(int size = 128)
        {
            string key = "glow_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float radius = (size - 2) * 0.5f;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float norm = Mathf.Clamp01(dist / radius);
                    float alpha = Mathf.Pow(1f - norm, 2.2f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRoundedRect(int width = 128, int height = 32, int cornerRadius = 8)
        {
            string key = $"roundrect_{width}_{height}_{cornerRadius}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float cx = x < cornerRadius ? cornerRadius : (x > width - 1 - cornerRadius ? width - 1 - cornerRadius : x);
                    float cy = y < cornerRadius ? cornerRadius : (y > height - 1 - cornerRadius ? height - 1 - cornerRadius : y);

                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = (dist <= cornerRadius) ? 1f : Mathf.Clamp01(cornerRadius + 1f - dist);
                    colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSlashCrescent(int size = 128)
        {
            string key = "crescent_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.46f;
            float innerR = size * 0.28f;

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 pos = new Vector2(x, y) - center;
                    float dist = pos.magnitude;
                    float angle = Mathf.Atan2(pos.y, pos.x) * Mathf.Rad2Deg;

                    // Arcs from -30 to +110 deg
                    float alpha = 0f;
                    if (angle >= -30f && angle <= 110f && dist >= innerR && dist <= outerR)
                    {
                        float rSpan = outerR - innerR;
                        float rCenter = (outerR + innerR) * 0.5f;
                        float radialFade = 1f - Mathf.Abs(dist - rCenter) / (rSpan * 0.5f);
                        float angularFade = Mathf.Sin(Mathf.InverseLerp(-30f, 110f, angle) * Mathf.PI);
                        alpha = Mathf.Clamp01(radialFade * angularFade * 1.5f);
                    }
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSolidSquare(int size = 32)
        {
            string key = "solid_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] colors = new Color[size * size];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRing(int size = 128, float thickness = 0.15f)
        {
            string key = $"ring_{size}_{thickness}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float outerR = (size - 2) * 0.5f;
            float innerR = outerR * (1f - thickness);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float outerAlpha = Mathf.Clamp01((outerR - dist) + 0.5f);
                    float innerAlpha = Mathf.Clamp01((dist - innerR) + 0.5f);
                    float alpha = outerAlpha * innerAlpha;
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetGradientVertical(int width = 32, int height = 128)
        {
            string key = $"grad_v_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    colors[y * width + x] = new Color(1f, 1f, 1f, t);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetPetal(int size = 32)
        {
            string key = "petal_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - center.x) / (size * 0.28f);
                    float dy = (y + 0.5f - center.y) / (size * 0.48f);
                    float dist = dx * dx + dy * dy;
                    float alpha = Mathf.Clamp01(1f - dist);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetLantern(int width = 48, int height = 64)
        {
            string key = $"lantern_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f - center.x) / (width * 0.46f);
                    float dy = (y + 0.5f - center.y) / (height * 0.46f);
                    float dist = dx * dx + dy * dy;
                    float alpha = Mathf.Clamp01(1.1f - dist);

                    // Wooden dark caps at top and bottom
                    if (y < 6 || y > height - 7)
                    {
                        colors[y * width + x] = new Color(0.2f, 0.15f, 0.1f, alpha);
                    }
                    else
                    {
                        // Warm red-orange lantern paper body
                        colors[y * width + x] = new Color(1f, 0.35f, 0.15f, alpha);
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }
    }
}
