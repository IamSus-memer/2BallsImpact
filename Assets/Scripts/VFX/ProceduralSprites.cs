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

        public static Sprite GetHorn(int size = 64)
        {
            string key = "horn_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float t = (float)y / (size - 1);
                float centerX = size * (0.42f + 0.22f * t * t);
                float halfWidth = size * 0.26f * (1f - t * 0.88f);
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Abs(x - centerX);
                    float alpha = Mathf.Clamp01(halfWidth - dist + 0.8f);
                    if (y < 3) alpha *= (y / 3f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.1f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetTaijiSymbol(int size = 128)
        {
            string key = "taiji_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float r = (size - 4) * 0.5f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Vector2 topC = c + new Vector2(0, r * 0.5f);
            Vector2 botC = c - new Vector2(0, r * 0.5f);
            float halfR = r * 0.5f;
            float dotR = r * 0.15f;

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float dCenter = Vector2.Distance(p, c);
                    if (dCenter > r + 1f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    float edgeAlpha = Mathf.Clamp01(r - dCenter + 0.5f);
                    float dTop = Vector2.Distance(p, topC);
                    float dBot = Vector2.Distance(p, botC);

                    bool isBright = p.x > c.x;
                    if (dTop < halfR) isBright = true;
                    else if (dBot < halfR) isBright = false;

                    if (dTop < dotR) isBright = false;
                    else if (dBot < dotR) isBright = true;

                    bool isRim = dCenter > r - 2.5f;
                    float brightness = isRim ? 1f : (isBright ? 0.95f : 0.12f);
                    float alpha = isRim ? edgeAlpha : (isBright ? edgeAlpha * 0.85f : edgeAlpha * 0.45f);
                    colors[y * size + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetDiamondStar(int size = 64)
        {
            string key = "diamond_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = size * 0.5f;
            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) / (half * 0.88f);
                    float dy = Mathf.Abs(y + 0.5f - half) / (half * 0.88f);
                    float starDist = Mathf.Pow(dx, 0.65f) + Mathf.Pow(dy, 0.65f);
                    float alpha = Mathf.Clamp01((1f - starDist) * 2.5f);
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetKatanaBlade(int width = 128, int height = 32)
        {
            string key = $"katanablade_{width}_{height}";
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
                    float tx = (float)x / (width - 1);
                    float curveOffset = tx * tx * (height * 0.22f);
                    float tipTaper = tx > 0.78f ? Mathf.InverseLerp(1f, 0.78f, tx) : 1f;
                    float bladeThick = (height * 0.34f) * Mathf.Max(0.12f, tipTaper);
                    float centerY = (height * 0.38f) + curveOffset;

                    float dy = y - centerY;
                    if (Mathf.Abs(dy) <= bladeThick)
                    {
                        float alpha = Mathf.Clamp01(bladeThick - Mathf.Abs(dy) + 0.6f);
                        bool isSharpEdge = dy < 0f;
                        float b = isSharpEdge ? 1.0f : 0.38f;
                        colors[y * width + x] = new Color(b, b, b, alpha);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.05f, 0.45f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSpearHead(int width = 96, int height = 48)
        {
            string key = $"spearhead_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float midY = height * 0.5f;
            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dy = Mathf.Abs(y + 0.5f - midY);

                    float mainProfile = tx < 0.25f
                        ? Mathf.Lerp(height * 0.12f, height * 0.32f, tx / 0.25f)
                        : Mathf.Lerp(height * 0.32f, 0f, (tx - 0.25f) / 0.75f);

                    float wingProfile = (tx >= 0.1f && tx <= 0.62f)
                        ? Mathf.Sin(Mathf.InverseLerp(0.1f, 0.62f, tx) * Mathf.PI) * (height * 0.46f)
                        : 0f;

                    float maxHalfH = Mathf.Max(mainProfile, wingProfile);
                    float alpha = Mathf.Clamp01(maxHalfH - dy + 0.7f);
                    float ridge = dy < height * 0.06f ? 1f : 0.85f;
                    colors[y * width + x] = new Color(ridge, ridge, ridge, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.15f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetShuriken(int size = 64)
        {
            string key = "shuriken_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = size * 0.5f;
            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / (half * 0.92f);
                    float r = p.magnitude;
                    float ax = Mathf.Abs(p.x);
                    float ay = Mathf.Abs(p.y);

                    float bladeX = Mathf.Clamp01((1f - ax) * 1.4f - ay * 3.2f);
                    float bladeY = Mathf.Clamp01((1f - ay) * 1.4f - ax * 3.2f);
                    float body = Mathf.Max(bladeX, bladeY);
                    if (r < 0.35f) body = Mathf.Max(body, 1f);

                    float hole = Mathf.Clamp01((r - 0.14f) * 12f);
                    float alpha = Mathf.Clamp01(body * 2f) * hole;
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRoninHat(int width = 128, int height = 48)
        {
            string key = $"roninhat_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                float halfSpan = Mathf.Lerp(width * 0.48f, width * 0.05f, Mathf.Pow(ty, 0.82f));
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - width * 0.5f);
                    float curveY = (dx / (width * 0.48f)) * (height * 0.14f);
                    float effectiveY = y + curveY;
                    if (dx <= halfSpan && effectiveY >= height * 0.12f)
                    {
                        float edgeAlpha = Mathf.Clamp01(halfSpan - dx + 0.8f);
                        bool isRim = ty < 0.22f || Mathf.Abs(ty - 0.55f) < 0.05f;
                        bool isWeave = ((x / 6 + y / 4) % 2 == 0);
                        float b = isRim ? 1.0f : (isWeave ? 0.68f : 0.48f);
                        colors[y * width + x] = new Color(b, b, b, edgeAlpha);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.2f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetDemonMask(int width = 96, int height = 64)
        {
            string key = $"demonmask_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            float halfW = width * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f - halfW) / (halfW * 0.9f);
                    float ax = Mathf.Abs(nx);
                    float jawBottom = ax * ax * 0.28f;
                    float jawTop = 0.65f + Mathf.Cos(ax * Mathf.PI * 1.5f) * 0.18f;

                    bool inJaw = ax <= 0.92f && ty >= jawBottom && ty <= jawTop;
                    float fangCenter1 = 0.34f;
                    float fangCenter2 = 0.68f;
                    float fang1H = Mathf.Max(0f, (1f - Mathf.Abs(ax - fangCenter1) / 0.11f)) * 0.92f;
                    float fang2H = Mathf.Max(0f, (1f - Mathf.Abs(ax - fangCenter2) / 0.09f)) * 0.78f;
                    bool inFang = (ty >= 0.25f && (ty <= fang1H || ty <= fang2H));

                    if (inFang)
                    {
                        colors[y * width + x] = new Color(1f, 1f, 1f, 0.98f);
                    }
                    else if (inJaw)
                    {
                        bool isBorder = ty < jawBottom + 0.1f || ty > jawTop - 0.08f;
                        float b = isBorder ? 0.9f : 0.32f;
                        colors[y * width + x] = new Color(b, b, b, 0.92f);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetBaguaRing(int size = 128)
        {
            string key = "baguaring_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float half = size * 0.5f;
            float maxR = (size - 4) * 0.5f;
            Color[] colors = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 d = new Vector2(x + 0.5f - half, y + 0.5f - half);
                    float r = d.magnitude / maxR;
                    if (r < 0.68f || r > 1.0f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    float angle = (Mathf.Atan2(d.y, d.x) + Mathf.PI) / (2f * Mathf.PI) * 8f;
                    float segFrac = angle - Mathf.Floor(angle);
                    bool isGap = segFrac < 0.14f || segFrac > 0.86f;
                    bool isInnerRim = r >= 0.68f && r <= 0.73f;
                    bool isOuterRim = r >= 0.95f && r <= 1.0f;
                    bool isTrigramBar = !isGap && ((r >= 0.76f && r <= 0.80f) || (r >= 0.83f && r <= 0.87f) || (r >= 0.90f && r <= 0.93f));

                    if (isInnerRim || isOuterRim || isTrigramBar)
                    {
                        float b = (isInnerRim || isOuterRim) ? 1f : 0.85f;
                        colors[y * size + x] = new Color(b, b, b, 0.92f);
                    }
                    else
                    {
                        colors[y * size + x] = new Color(0.2f, 0.2f, 0.2f, 0.22f);
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetMechaWing(int width = 96, int height = 64)
        {
            string key = $"mechawing_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float lowerBound = tx * 0.42f;
                    float upperBound = 0.38f + tx * 0.58f;
                    if (ty >= lowerBound && ty <= upperBound && tx <= 0.96f)
                    {
                        bool isEdge = (ty - lowerBound < 0.08f) || (upperBound - ty < 0.08f) || tx > 0.88f;
                        bool isCoreVent = Mathf.Abs(ty - (lowerBound + upperBound) * 0.5f) < 0.07f && tx > 0.18f && tx < 0.82f;
                        float b = (isEdge || isCoreVent) ? 1.0f : 0.35f;
                        float a = isCoreVent ? 1.0f : 0.88f;
                        colors[y * width + x] = new Color(b, b, b, a);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.08f, 0.25f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetCrown(int width = 96, int height = 56)
        {
            string key = $"crown_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    if (tx < 0.06f || tx > 0.94f)
                    {
                        colors[y * width + x] = Color.clear;
                        continue;
                    }

                    float normX = (tx - 0.06f) / 0.88f;
                    float wave = Mathf.Abs(Mathf.Sin(normX * Mathf.PI * 5f));
                    float centerBoost = 1f - Mathf.Abs(normX - 0.5f) * 0.55f;
                    float peakH = (0.28f + Mathf.Pow(wave, 1.4f) * 0.68f) * centerBoost;

                    if (ty >= 0.08f && ty <= peakH)
                    {
                        bool isRim = ty < 0.22f || ty > peakH - 0.09f;
                        float b = isRim ? 1f : 0.78f;
                        colors[y * width + x] = new Color(b, b, b, 0.95f);
                    }
                    else
                    {
                        colors[y * width + x] = Color.clear;
                    }
                }
            }
            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.1f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRealisticBloodMoon(int size = 256)
        {
            string key = $"blood_moon_real_{size}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;
            Vector2[] craterCenters = new Vector2[]
            {
                new Vector2(-0.22f, 0.18f),
                new Vector2(0.28f, 0.24f),
                new Vector2(-0.12f, -0.28f),
                new Vector2(0.18f, -0.14f),
                new Vector2(-0.34f, -0.08f),
                new Vector2(0.05f, 0.34f),
                new Vector2(0.32f, -0.30f)
            };
            float[] craterRadii = { 0.16f, 0.12f, 0.18f, 0.11f, 0.09f, 0.10f, 0.08f };

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    if (dist > radius + 2f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(radius - dist + 1.2f);
                    Vector2 normP = p / radius;
                    float rSq = Mathf.Clamp01(normP.sqrMagnitude);
                    float z = Mathf.Sqrt(1f - rSq);

                    float n1 = Mathf.PerlinNoise((normP.x + 1.5f) * 2.4f, (normP.y + 1.5f) * 2.4f);
                    float n2 = Mathf.PerlinNoise((normP.x + 3.2f) * 5.8f, (normP.y + 3.2f) * 5.8f);
                    float maria = Mathf.Clamp01((n1 * 0.7f + n2 * 0.3f - 0.42f) * 2.4f);

                    float craterShade = 0f;
                    float craterRim = 0f;
                    for (int c = 0; c < craterCenters.Length; c++)
                    {
                        float cd = Vector2.Distance(normP, craterCenters[c]) / craterRadii[c];
                        if (cd < 1.15f)
                        {
                            if (cd < 0.82f)
                            {
                                craterShade += (1f - cd / 0.82f) * 0.35f;
                            }
                            else
                            {
                                float rimFactor = 1f - Mathf.Abs(cd - 0.96f) / 0.19f;
                                craterRim += Mathf.Clamp01(rimFactor) * 0.28f;
                            }
                        }
                    }

                    Vector3 normal = new Vector3(normP.x, normP.y, z).normalized;
                    Vector3 lightDir = new Vector3(-0.28f, 0.32f, 0.90f).normalized;
                    float lambert = Mathf.Clamp01(Vector3.Dot(normal, lightDir) * 0.85f + 0.25f);
                    float limb = Mathf.Pow(z, 0.48f);

                    Color darkMariaCol = new Color(0.38f, 0.06f, 0.07f);
                    Color baseBloodCol = new Color(0.86f, 0.22f, 0.14f);
                    Color brightHighland = new Color(1.0f, 0.56f, 0.28f);

                    Color surf = Color.Lerp(baseBloodCol, darkMariaCol, maria * 0.78f);
                    surf = Color.Lerp(surf, brightHighland, Mathf.Clamp01((1f - maria) * 0.45f + craterRim));
                    surf = Color.Lerp(surf, new Color(0.22f, 0.03f, 0.04f), Mathf.Clamp01(craterShade));

                    float finalLight = lambert * (0.35f + 0.65f * limb);
                    Color finalCol = surf * finalLight;
                    finalCol.r = Mathf.Clamp01(finalCol.r + (1f - z) * 0.18f);
                    finalCol.a = alpha;
                    colors[y * size + x] = finalCol;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetCurvedTempleRoof(int width = 256, int height = 96)
        {
            string key = $"temple_roof_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dx = Mathf.Abs(tx - 0.5f) * 2f;

                    float eaveFlip = Mathf.Pow(Mathf.Max(0f, dx - 0.55f) / 0.45f, 2.2f) * 0.42f;
                    float botY = 0.14f + eaveFlip;
                    float slopeDrop = Mathf.Pow(dx, 1.35f) * 0.58f;
                    float topY = 0.86f - slopeDrop + eaveFlip * 1.18f;

                    if (dx > 0.96f || ty < botY || ty > topY)
                    {
                        colors[y * width + x] = Color.clear;
                        continue;
                    }

                    float span = Mathf.Max(0.02f, topY - botY);
                    float localV = (ty - botY) / span;
                    float tileRib = Mathf.Sin(dx * 42f * Mathf.PI) * 0.08f;

                    Color tileDark = new Color(0.14f, 0.05f, 0.06f);
                    Color tileMid = new Color(0.28f, 0.08f, 0.09f);
                    Color goldTrim = new Color(0.95f, 0.72f, 0.22f);

                    Color c = Color.Lerp(tileDark, tileMid, Mathf.Clamp01(localV + tileRib));
                    if (localV < 0.16f || localV > 0.86f)
                    {
                        c = Color.Lerp(c, goldTrim, 0.78f);
                    }
                    colors[y * width + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetOrganicRockBoulder(int width = 192, int height = 64, int seed = 1)
        {
            string key = $"organic_rock_{width}_{height}_{seed}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float sOffset = seed * 17.3f;
            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dx = Mathf.Abs(tx - 0.5f) * 2f;

                    float topNoise = (Mathf.PerlinNoise(tx * 6.5f + sOffset, 1.2f) - 0.5f) * 0.08f;
                    float topBound = 0.88f + topNoise - Mathf.Pow(Mathf.Max(0f, dx - 0.78f) / 0.22f, 2f) * 0.28f;

                    float underTaper = Mathf.Pow(dx, 1.45f) * 0.48f;
                    float cragNoise = (Mathf.PerlinNoise(tx * 9.5f + sOffset, 4.7f) - 0.5f) * 0.22f;
                    float botBound = 0.12f + underTaper + cragNoise;

                    if (dx > 0.97f || ty > topBound || ty < botBound)
                    {
                        colors[y * width + x] = Color.clear;
                        continue;
                    }

                    float facet = Mathf.PerlinNoise(tx * 8.0f + sOffset, ty * 5.0f + sOffset);
                    float strata = Mathf.Sin((ty * 4.5f + facet * 0.8f) * Mathf.PI) * 0.12f;
                    float vRatio = Mathf.Clamp01((ty - botBound) / Mathf.Max(0.05f, topBound - botBound));
                    float shade = Mathf.Clamp01(0.42f + vRatio * 0.48f + (facet - 0.5f) * 0.28f + strata);

                    colors[y * width + x] = new Color(shade, shade, shade, 1f);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetVolcanoPeakWithCaldera(int width = 256, int height = 192)
        {
            string key = $"volcano_caldera_v2_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float signedX = (tx - 0.5f) * 2f;
                    float dx = Mathf.Abs(signedX);

                    float slopeNoise = (Mathf.PerlinNoise(tx * 8.5f + 1.7f, ty * 5.5f) - 0.5f) * 0.055f;
                    float ridgeJag = (Mathf.PerlinNoise(tx * 18f, 0.5f) - 0.5f) * 0.025f;
                    float slopeDist = Mathf.Max(0f, dx - 0.16f) / 0.84f;
                    float mountainProfile = 0.90f - Mathf.Pow(slopeDist, 1.28f) * 0.88f + slopeNoise + ridgeJag;

                    if (dx < 0.18f)
                    {
                        float normCrater = dx / 0.18f;
                        float craterDip = (1f - normCrater * normCrater) * 0.10f;
                        mountainProfile = 0.89f - craterDip + ridgeJag * 0.6f;
                    }

                    if (ty > mountainProfile)
                    {
                        colors[y * width + x] = Color.clear;
                        continue;
                    }

                    float n1 = Mathf.PerlinNoise(tx * 12f + 2.1f, ty * 10f + 1.3f);
                    float n2 = Mathf.PerlinNoise(tx * 26f + 5.4f, ty * 22f + 3.7f);
                    float ridgeShade = Mathf.Clamp01(0.45f + (n1 - 0.5f) * 0.85f + (n2 - 0.5f) * 0.35f);

                    Color darkObsidian = new Color(0.06f, 0.03f, 0.03f);
                    Color warmBasalt = new Color(0.20f, 0.09f, 0.07f);
                    Color baseRock = Color.Lerp(darkObsidian, warmBasalt, ridgeShade);

                    float centerRidgeFactor = Mathf.Exp(-dx * 4.5f) * 0.25f;
                    baseRock = Color.Lerp(baseRock, new Color(0.28f, 0.11f, 0.07f), centerRidgeFactor * n1);

                    float distFromTop = mountainProfile - ty;
                    if (dx < 0.21f && distFromTop < 0.12f)
                    {
                        float rimGlow = Mathf.Pow(1f - (distFromTop / 0.12f), 1.4f);
                        float radial = 1f - Mathf.Clamp01(dx / 0.21f);
                        float lavaPoolIntensity = Mathf.Clamp01(rimGlow * (0.65f + 0.55f * radial));
                        Color magmaCol = Color.Lerp(new Color(0.95f, 0.22f, 0.03f), new Color(1f, 0.94f, 0.42f), lavaPoolIntensity);
                        baseRock = Color.Lerp(baseRock, magmaCol, lavaPoolIntensity);
                    }

                    float fallProgress = Mathf.Clamp01((0.86f - ty) / 0.86f);
                    float w1 = (Mathf.PerlinNoise(ty * 9.5f + 1.2f, tx * 6.0f) - 0.5f) * 0.09f;
                    float w2 = (Mathf.PerlinNoise(ty * 11.0f + 7.4f, tx * 6.5f) - 0.5f) * 0.09f;

                    float pathLeft = -0.07f - Mathf.Pow(fallProgress, 1.25f) * 0.38f + w1;
                    float pathRight = 0.07f + Mathf.Pow(fallProgress, 1.25f) * 0.40f + w2;
                    float pathCenter = 0.01f + Mathf.Sin(ty * 13f) * 0.045f + w1 * 0.6f;

                    float dLeft = Mathf.Abs(signedX - pathLeft);
                    float dRight = Mathf.Abs(signedX - pathRight);
                    float dCenter = (ty > 0.36f) ? Mathf.Abs(signedX - pathCenter) : 1f;

                    float dForkLeft = (ty < 0.58f)
                        ? Mathf.Abs(signedX - (pathLeft + (0.58f - ty) * 0.32f - w2 * 0.5f))
                        : 1f;
                    float dForkRight = (ty < 0.52f)
                        ? Mathf.Abs(signedX - (pathRight - (0.52f - ty) * 0.28f + w1 * 0.5f))
                        : 1f;

                    float minStream = Mathf.Min(dLeft, Mathf.Min(dRight, Mathf.Min(dCenter, Mathf.Min(dForkLeft, dForkRight))));
                    float pulseNoise = 0.65f + 0.35f * Mathf.PerlinNoise(tx * 16f, ty * 18f);
                    float streamWidth = (0.008f + (1f - ty) * 0.006f) * (0.85f + 0.3f * n2);

                    if (minStream < streamWidth * 2.2f && ty < 0.86f)
                    {
                        float normDist = minStream / streamWidth;
                        if (normDist < 1f)
                        {
                            float coreFactor = (1f - normDist) * pulseNoise;
                            Color lavaStreamCol = Color.Lerp(new Color(0.95f, 0.24f, 0.03f), new Color(1f, 0.92f, 0.32f), coreFactor * coreFactor);
                            baseRock = Color.Lerp(baseRock, lavaStreamCol, Mathf.Clamp01(coreFactor * 1.35f));
                        }
                        else
                        {
                            float bankGlow = (1f - (normDist - 1f) / 1.2f) * 0.45f * pulseNoise;
                            baseRock = Color.Lerp(baseRock, new Color(0.85f, 0.18f, 0.02f), Mathf.Clamp01(bankGlow));
                        }
                    }

                    float edgeSoft = Mathf.Clamp01((mountainProfile - ty) * 32f);
                    colors[y * width + x] = new Color(baseRock.r, baseRock.g, baseRock.b, edgeSoft);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetBlazingFlameSigil(int size = 128)
        {
            string key = $"blazing_flame_sigil_{size}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;
            Color[] colors = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = (new Vector2(x + 0.5f, y + 0.5f) - center) / maxR;
                    float r = p.magnitude;
                    if (r > 1f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    float angle = Mathf.Atan2(p.y, p.x);
                    float swirlAngle = angle + r * 2.6f;

                    float tongues8 = Mathf.Pow(Mathf.Sin(swirlAngle * 4f) * 0.5f + 0.5f, 1.6f);
                    float tongues4 = Mathf.Pow(Mathf.Cos(angle * 2f - r * 1.8f) * 0.5f + 0.5f, 2.2f);
                    float flameNoise = Mathf.PerlinNoise((p.x + 2f) * 4.5f, (p.y + 2f) * 4.5f);

                    float reach = 0.46f + tongues8 * 0.34f + tongues4 * 0.16f + (flameNoise - 0.5f) * 0.12f;
                    if (p.y > 0f)
                    {
                        reach += p.y * 0.12f;
                    }

                    float runeRing = Mathf.Exp(-Mathf.Pow((r - 0.54f) / 0.032f, 2f)) * 0.85f;
                    float innerCore = Mathf.Clamp01(1f - r / 0.32f);
                    float flameBody = Mathf.Clamp01((reach - r) / 0.24f);

                    float intensity = Mathf.Clamp01(Mathf.Max(flameBody, runeRing) + innerCore * 0.85f);
                    if (intensity <= 0.01f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    Color deepCrimson = new Color(0.88f, 0.14f, 0.02f);
                    Color brightOrange = new Color(1.00f, 0.52f, 0.06f);
                    Color solarGold = new Color(1.00f, 0.95f, 0.48f);

                    Color col = (intensity < 0.55f)
                        ? Color.Lerp(deepCrimson, brightOrange, intensity / 0.55f)
                        : Color.Lerp(brightOrange, solarGold, (intensity - 0.55f) / 0.45f);

                    if (innerCore > 0.45f)
                    {
                        col = Color.Lerp(col, Color.white, (innerCore - 0.45f) / 0.55f);
                    }

                    float alpha = Mathf.Clamp01(intensity * 1.15f) * Mathf.Clamp01((1f - r) * 5f);
                    col.a = alpha;
                    colors[y * size + x] = col;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetRealisticRingedGasGiant(int width = 384, int height = 256)
        {
            string key = $"ringed_gas_giant_3d_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
            float planetR = height * 0.33f;

            float tiltAngle = 23f * Mathf.Deg2Rad;
            float cosA = Mathf.Cos(tiltAngle);
            float sinA = Mathf.Sin(tiltAngle);
            float ringAspect = 0.27f;

            Color c1 = new Color(0.14f, 0.36f, 0.80f);
            Color c2 = new Color(0.36f, 0.76f, 0.96f);
            Color c3 = new Color(0.88f, 0.68f, 0.36f);
            Color stormCol = new Color(0.98f, 0.88f, 0.58f);
            Color atmoCol = new Color(0.35f, 0.82f, 1.00f);
            Vector3 sunDir = new Vector3(0.58f, 0.38f, 0.72f).normalized;

            Color[] colors = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector2 pix = new Vector2(x + 0.5f, y + 0.5f) - center;
                    Vector2 p = pix / planetR;

                    float dist = p.magnitude;
                    float planetAlpha = Mathf.Clamp01((1f - dist) * planetR + 0.8f);
                    Color planetCol = Color.clear;

                    float rotX = p.x * cosA + p.y * sinA;
                    float rotY = -p.x * sinA + p.y * cosA;

                    if (planetAlpha > 0f)
                    {
                        float rSq = Mathf.Clamp01(p.sqrMagnitude);
                        float z = Mathf.Sqrt(1f - rSq);

                        float turb = Mathf.PerlinNoise((rotX + 2f) * 3.8f, (rotY + 2f) * 6.5f) * 0.22f;
                        float bandWave = Mathf.Sin((rotY + turb) * 14f) * 0.5f + 0.5f;
                        float fineBand = Mathf.Sin((rotY - turb * 0.6f) * 32f) * 0.5f + 0.5f;

                        Color surf = Color.Lerp(c1, c2, bandWave);
                        surf = Color.Lerp(surf, c3, fineBand * 0.42f);

                        Vector2 stormCenter = new Vector2(0.20f, -0.10f);
                        float stormDist = Vector2.Distance(new Vector2(rotX, rotY * 1.6f), stormCenter);
                        if (stormDist < 0.25f)
                        {
                            float sf = 1f - (stormDist / 0.25f);
                            surf = Color.Lerp(surf, stormCol, sf * 0.78f);
                        }

                        Vector3 normal = new Vector3(p.x, p.y, z).normalized;
                        float ndotl = Mathf.Clamp01(Vector3.Dot(normal, sunDir) + 0.12f);
                        float terminator = Mathf.SmoothStep(0.04f, 0.85f, ndotl);

                        if (rotY < -0.08f && rotY > -0.46f)
                        {
                            terminator *= 0.68f;
                        }

                        Color litCol = surf * (0.08f + 0.92f * terminator);
                        float atmoRim = Mathf.Pow(1f - z, 2.4f) * Mathf.Clamp01(ndotl + 0.25f);
                        litCol = Color.Lerp(litCol, atmoCol, atmoRim * 0.65f);
                        litCol.a = planetAlpha;
                        planetCol = litCol;
                    }

                    float ringPlaneY = rotY / ringAspect;
                    float ringRadius = Mathf.Sqrt(rotX * rotX + ringPlaneY * ringPlaneY);
                    Color ringCol = Color.clear;

                    if (ringRadius >= 1.24f && ringRadius <= 2.38f)
                    {
                        float tRing = (ringRadius - 1.24f) / (2.38f - 1.24f);
                        float innerEdge = Mathf.Clamp01((ringRadius - 1.24f) * 18f);
                        float outerEdge = Mathf.Clamp01((2.38f - ringRadius) * 14f);

                        float cassiniGap = 1f - Mathf.Exp(-Mathf.Pow((tRing - 0.58f) / 0.038f, 2f)) * 0.82f;
                        float innerGap = 1f - Mathf.Exp(-Mathf.Pow((tRing - 0.24f) / 0.022f, 2f)) * 0.55f;

                        float fineGrooves = Mathf.Sin(tRing * 68f) * 0.5f + 0.5f;
                        float medBands = Mathf.Sin(tRing * 22f + 0.8f) * 0.5f + 0.5f;

                        Color rCyan = new Color(0.52f, 0.86f, 0.98f);
                        Color rGold = new Color(0.96f, 0.82f, 0.52f);
                        Color rIce = new Color(0.82f, 0.92f, 1.00f);

                        Color rBase = (tRing < 0.58f)
                            ? Color.Lerp(rCyan, rGold, medBands * 0.85f)
                            : Color.Lerp(rGold, rIce, (tRing - 0.58f) / 0.42f);

                        rBase = Color.Lerp(rBase, Color.white, fineGrooves * 0.22f);

                        if (rotY > 0f && rotX < -0.15f && Mathf.Abs(rotY) < 0.85f)
                        {
                            float shadowFactor = Mathf.SmoothStep(-0.15f, -0.55f, rotX);
                            rBase *= (1f - shadowFactor * 0.68f);
                        }

                        float density = (tRing < 0.58f) ? 0.86f : 0.64f;
                        float rAlpha = innerEdge * outerEdge * cassiniGap * innerGap * density * (0.82f + 0.18f * fineGrooves);
                        rBase.a = Mathf.Clamp01(rAlpha);
                        ringCol = rBase;
                    }

                    bool isFrontRing = (rotY < 0f);
                    Color finalCol;
                    if (isFrontRing)
                    {
                        float outA = ringCol.a + planetCol.a * (1f - ringCol.a);
                        if (outA > 0.001f)
                        {
                            finalCol = (ringCol * ringCol.a + planetCol * planetCol.a * (1f - ringCol.a)) / outA;
                            finalCol.a = outA;
                        }
                        else
                        {
                            finalCol = Color.clear;
                        }
                    }
                    else
                    {
                        float outA = planetCol.a + ringCol.a * (1f - planetCol.a);
                        if (outA > 0.001f)
                        {
                            finalCol = (planetCol * planetCol.a + ringCol * ringCol.a * (1f - planetCol.a)) / outA;
                            finalCol.a = outA;
                        }
                        else
                        {
                            finalCol = Color.clear;
                        }
                    }

                    colors[y * width + x] = finalCol;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetTexturedGasGiant(int size = 256, int paletteSeed = 0)
        {
            string key = $"gas_giant_{size}_{paletteSeed}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;

            Color c1, c2, c3, stormCol, atmoCol;
            if (paletteSeed == 1)
            {
                c1 = new Color(0.78f, 0.28f, 0.14f);
                c2 = new Color(0.95f, 0.55f, 0.25f);
                c3 = new Color(0.45f, 0.14f, 0.08f);
                stormCol = new Color(1f, 0.82f, 0.45f);
                atmoCol = new Color(1f, 0.6f, 0.3f);
            }
            else if (paletteSeed == 2)
            {
                c1 = new Color(0.18f, 0.72f, 0.82f);
                c2 = new Color(0.55f, 0.35f, 0.92f);
                c3 = new Color(0.08f, 0.32f, 0.52f);
                stormCol = new Color(0.65f, 0.98f, 1f);
                atmoCol = new Color(0.4f, 0.9f, 1f);
            }
            else
            {
                c1 = new Color(0.16f, 0.38f, 0.82f);
                c2 = new Color(0.38f, 0.76f, 0.96f);
                c3 = new Color(0.88f, 0.68f, 0.35f);
                stormCol = new Color(0.98f, 0.88f, 0.58f);
                atmoCol = new Color(0.35f, 0.82f, 1f);
            }

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    if (dist > radius + 2f)
                    {
                        colors[y * size + x] = Color.clear;
                        continue;
                    }

                    float alpha = Mathf.Clamp01(radius - dist + 1.2f);
                    Vector2 normP = p / radius;
                    float rSq = Mathf.Clamp01(normP.sqrMagnitude);
                    float z = Mathf.Sqrt(1f - rSq);

                    float rotX = normP.x * 0.92f - normP.y * 0.38f;
                    float rotY = normP.x * 0.38f + normP.y * 0.92f;

                    float turb = Mathf.PerlinNoise((rotX + 2f) * 3.8f, (rotY + 2f) * 6.5f) * 0.22f;
                    float bandWave = Mathf.Sin((rotY + turb) * 14f) * 0.5f + 0.5f;
                    float fineBand = Mathf.Sin((rotY - turb * 0.6f) * 32f) * 0.5f + 0.5f;

                    Color surf = Color.Lerp(c1, c2, bandWave);
                    surf = Color.Lerp(surf, c3, fineBand * 0.42f);

                    Vector2 stormCenter = new Vector2(0.22f, -0.12f);
                    float stormDist = Vector2.Distance(new Vector2(rotX, rotY * 1.6f), stormCenter);
                    if (stormDist < 0.26f)
                    {
                        float sf = 1f - (stormDist / 0.26f);
                        surf = Color.Lerp(surf, stormCol, sf * 0.78f);
                    }

                    Vector3 normal = new Vector3(normP.x, normP.y, z).normalized;
                    Vector3 sunDir = new Vector3(0.58f, 0.38f, 0.72f).normalized;
                    float ndotl = Mathf.Clamp01(Vector3.Dot(normal, sunDir) + 0.12f);
                    float terminator = Mathf.SmoothStep(0.04f, 0.85f, ndotl);

                    Color litCol = surf * (0.08f + 0.92f * terminator);
                    float atmoRim = Mathf.Pow(1f - z, 2.4f) * Mathf.Clamp01(ndotl + 0.25f);
                    litCol = Color.Lerp(litCol, atmoCol, atmoRim * 0.65f);
                    litCol.a = alpha;
                    colors[y * size + x] = litCol;
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetSoftSmokePuff(int size = 128)
        {
            string key = $"soft_smoke_puff_{size}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            Vector2[] lobes = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(-0.24f, -0.06f),
                new Vector2(0.24f, -0.04f),
                new Vector2(-0.12f, 0.20f),
                new Vector2(0.14f, 0.18f)
            };
            float[] lobeR = { 0.38f, 0.30f, 0.30f, 0.28f, 0.28f };

            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 normP = (new Vector2(x + 0.5f, y + 0.5f) - center) / (size * 0.5f);
                    float density = 0f;
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        float d = Vector2.Distance(normP, lobes[i]) / lobeR[i];
                        if (d < 1f)
                        {
                            float w = 1f - d * d;
                            density = Mathf.Max(density, w * w);
                        }
                    }

                    float noise = Mathf.PerlinNoise((normP.x + 2f) * 3.2f, (normP.y + 2f) * 3.2f);
                    float alpha = Mathf.Clamp01(density * (0.65f + 0.55f * noise));
                    float shade = Mathf.Clamp01(0.72f + normP.y * 0.22f + (noise - 0.5f) * 0.18f);
                    colors[y * size + x] = new Color(shade, shade, shade, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetWavyWaterfallVeil(int width = 128, int height = 256, int seed = 0)
        {
            string key = $"waterfall_veil_{width}_{height}_{seed}";
            if (_cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            float sOff = seed * 11.7f;
            Color[] colors = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                float spread = 0.72f + (1f - ty) * 0.26f;
                float curveShift = Mathf.Sin(ty * Mathf.PI * 2.5f + sOff) * 0.08f;

                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dx = Mathf.Abs((tx - 0.5f - curveShift) * 2f) / spread;
                    if (dx >= 1f)
                    {
                        colors[y * width + x] = Color.clear;
                        continue;
                    }

                    float edgeFade = Mathf.Pow(1f - dx * dx, 1.4f);
                    float n1 = Mathf.PerlinNoise(tx * 9.5f + sOff, ty * 4.2f + sOff);
                    float n2 = Mathf.PerlinNoise(tx * 18.0f + sOff, ty * 8.5f + sOff);
                    float ribbons = Mathf.Clamp01(0.45f + n1 * 0.45f + n2 * 0.25f);
                    float vFade = Mathf.Sin(Mathf.Clamp01(ty * 1.15f) * Mathf.PI * 0.85f + 0.15f);

                    float alpha = Mathf.Clamp01(edgeFade * ribbons * (0.55f + 0.45f * vFade));
                    float whiteness = Mathf.Clamp01(0.68f + ribbons * 0.32f);
                    colors[y * width + x] = new Color(whiteness, 0.96f + whiteness * 0.04f, 1f, alpha);
                }
            }

            tex.SetPixels(colors);
            tex.Apply();

            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = sprite;
            return sprite;
        }

        // ==========================================
        //  UPGRADED COMBAT & SKILL VFX SPRITES
        // ==========================================

        public static Sprite GetSlashStreak(int width = 192, int height = 48)
        {
            string key = $"slashstreak_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[width * height];
            float hy = height * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dy = Mathf.Abs(y + 0.5f - hy) / hy;
                    float widthFade = 1f - Mathf.Clamp01(dy / (0.12f + 0.88f * (1f - tx)));
                    float lenFade = Mathf.Pow(tx, 0.45f) * Mathf.Pow(1f - tx, 0.12f);
                    float alpha = Mathf.Clamp01(widthFade * lenFade * 1.85f);
                    colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.15f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetImpactBurst(int size = 128, int rays = 20)
        {
            string key = $"impactburst_{size}_{rays}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.5f - 1f;
            float innerR = size * 0.14f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    float alpha = 0f;
                    if (dist >= innerR && dist <= outerR)
                    {
                        float angle = Mathf.Atan2(p.y, p.x);
                        float stepAngle = Mathf.PI * 2f / rays;
                        float modAngle = ((angle % stepAngle) + stepAngle) % stepAngle;
                        float halfStep = stepAngle * 0.5f;
                        float diff = Mathf.Abs(modAngle - halfStep);
                        float rayFade = Mathf.Clamp01(1f - diff / (halfStep * 0.42f));
                        float radialFade = Mathf.Pow(1f - Mathf.Clamp01((dist - innerR) / (outerR - innerR)), 0.75f);
                        alpha = rayFade * radialFade;
                    }
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetFlameTongue(int width = 48, int height = 128)
        {
            string key = $"flame_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[width * height];
            float hw = width * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float ty = (float)y / (height - 1);
                float spread = hw * (0.7f - 0.65f * ty);
                float waveShift = Mathf.Sin(ty * Mathf.PI * 3.2f) * hw * 0.08f;
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f - hw + waveShift) / Mathf.Max(spread, 0.5f);
                    float gauss = Mathf.Exp(-dx * dx * 2.8f);
                    float tipFade = Mathf.Clamp01(1f - ty * ty);
                    float baseFade = Mathf.Clamp01(ty * 3f);
                    colors[y * width + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(gauss * tipFade * baseFade));
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetLightningBolt(int width = 48, int height = 192)
        {
            string key = $"lightning_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[width * height];
            float[] cx = new float[height];
            float hw = width * 0.5f;
            float curX = hw;
            float speed = 0f;
            for (int y = height - 1; y >= 0; y--)
            {
                float ty = 1f - (float)y / (height - 1);
                speed += (Mathf.PerlinNoise(ty * 7.3f, 0.5f) - 0.5f) * 2.5f;
                speed *= 0.72f;
                curX = Mathf.Clamp(curX + speed, 2f, width - 3f);
                cx[y] = curX;
            }
            float coreW = width * 0.065f;
            float glowW = width * 0.32f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - cx[y]);
                    float coreA = Mathf.Clamp01(1f - dx / coreW);
                    float glowA = Mathf.Clamp01(1f - dx / glowW) * 0.55f;
                    float alpha = Mathf.Max(coreA, glowA);
                    colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetDustRing(int size = 128)
        {
            string key = $"dustring_{size}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float peakR = size * 0.36f;
            float sigma = size * 0.09f;
            Color[] colors = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float dR = dist - peakR;
                    float alpha = Mathf.Exp(-(dR * dR) / (2f * sigma * sigma));
                    colors[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetEnergyStreak(int width = 128, int height = 24)
        {
            string key = $"energystreak_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[width * height];
            float hy = height * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float tx = (float)x / (width - 1);
                    float dy = Mathf.Abs(y + 0.5f - hy) / hy;
                    float alpha = Mathf.Clamp01((1f - dy * dy) * (1f - tx * tx * tx));
                    colors[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(1f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        public static Sprite GetHexShield(int size = 128)
        {
            string key = "hex_shield_" + size;
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] colors = new Color[size * size];
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float dist = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);
                    // Hexagon formula: r = R * cos(pi/6) / cos((angle mod pi/3) - pi/6)
                    float segAngle = Mathf.PI / 3f;
                    float modAngle = ((angle % segAngle) + segAngle) % segAngle;
                    float hexDist = dist * Mathf.Cos(modAngle - segAngle * 0.5f) / Mathf.Cos(segAngle * 0.5f);

                    float alpha = 0f;
                    if (hexDist <= radius)
                    {
                        float rim = Mathf.Clamp01((radius - hexDist) / (radius * 0.15f));
                        float rimAlpha = 1f - rim;
                        float bodyAlpha = 0.22f * (1f - (dist / radius) * 0.5f);
                        alpha = Mathf.Clamp01(rimAlpha + bodyAlpha);
                    }
                    colors[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(colors);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }
    }
}
