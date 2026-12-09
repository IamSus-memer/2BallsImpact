using UnityEngine;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// High-craft V4 procedural vector/geometric sprite suite for all 5 Elites & Final Boss (P1 & P2).
    /// Drawn mathematically at 256px RGBA32 with smooth anti-aliased silhouettes, metallic bevel shading,
    /// and crisp rim highlights so every part locks seamlessly onto the 2D Shadow-Sphere aesthetic!
    /// </summary>
    public static partial class ProceduralSprites
    {
        private static float SmoothStep01(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b, out float projT)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) { projT = 0f; return Vector2.Distance(p, a); }
            projT = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * projT);
        }

        private static void BlendPixel(Color[] buf, int idx, Color src)
        {
            if (src.a <= 0.001f) return;
            Color dst = buf[idx];
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.001f) return;
            buf[idx] = new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA
            );
        }

        // ============================================================
        // 1. ELITE 1 — ĐẠI SƯ HUYNH: IMPERIAL DAOIST IMMORTAL KASA HAT
        // ============================================================
        public static Sprite GetDaoistConicalHat(int width = 256, int height = 128)
        {
            string key = $"boss_craft_daoist_hat_v2_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color deepLacquer = new Color(0.03f, 0.14f, 0.20f, 1f);
            Color royalJade = new Color(0.08f, 0.44f, 0.52f, 1f);
            Color spiritJade = new Color(0.32f, 0.94f, 0.98f, 1f);
            Color pureGold = new Color(1.00f, 0.84f, 0.30f, 1f);
            Color burnishedGold = new Color(0.76f, 0.54f, 0.14f, 1f);
            Color darkEdge = new Color(0.015f, 0.05f, 0.09f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height; // 0 bottom .. 1 top
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f; // -1 .. 1
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // Sweeping xianxia pagoda-curved kasa brim:
                    // Gentle downward arch in the center, graceful upturned eave flare near outer tips
                    float eaveUpturn = 0.085f * Mathf.Pow(Mathf.Clamp01((ax - 0.55f) / 0.43f), 1.8f);
                    float lowerCurve = 0.16f + 0.09f * (1f - ax * ax) + eaveUpturn;

                    // Two-tier stepped silhouette: sweeping outer brim + raised inner Daoist crown dome
                    float outerSlope = 0.62f * Mathf.Pow(Mathf.Max(0f, 1f - ax / 0.98f), 1.25f) + 0.21f + eaveUpturn * 0.9f;
                    float innerDome = ax < 0.44f
                        ? 0.24f * Mathf.Pow(Mathf.Max(0f, 1f - (ax / 0.44f) * (ax / 0.44f)), 0.72f) + 0.56f
                        : 0f;
                    float upperCurve = Mathf.Max(outerSlope, innerDome);

                    float maskTop = 1f - SmoothStep01(upperCurve - 0.022f, upperCurve + 0.014f, ny);
                    float maskBot = SmoothStep01(lowerCurve - 0.022f, lowerCurve + 0.014f, ny);
                    float maskSide = 1f - SmoothStep01(0.95f, 0.985f, ax);
                    float hatMask = maskTop * maskBot * maskSide;

                    if (hatMask > 0.01f)
                    {
                        float hFrac = Mathf.Clamp01((ny - lowerCurve) / Mathf.Max(0.05f, upperCurve - lowerCurve));

                        // Fine lacquered radial bamboo ribs + subtle specular sheen across the dome
                        float rib = 0.5f + 0.5f * Mathf.Sin(ax * 48f + hFrac * 4.5f);
                        float sheen = Mathf.Exp(-Mathf.Pow((nx + 0.22f) * 2.8f, 2f)) * 0.22f;
                        float bevelShade = Mathf.Lerp(0.76f, 1.16f, 1f - ax * 0.55f) * Mathf.Lerp(0.84f, 1.18f, hFrac);

                        Color col = Color.Lerp(deepLacquer, royalJade, hFrac * 0.78f + rib * 0.18f) * bevelShade;
                        col += new Color(sheen * 0.45f, sheen * 0.95f, sheen, 0f);

                        // Tier-1 carved gold cloud-scroll band along the middle of the outer brim
                        float lowerBand = SmoothStep01(0.24f, 0.28f, hFrac) * (1f - SmoothStep01(0.35f, 0.39f, hFrac));
                        if (lowerBand > 0.01f)
                        {
                            float fret = 0.5f + 0.5f * Mathf.Sin(nx * 42f);
                            Color bandCol = Color.Lerp(burnishedGold, pureGold, 0.45f + 0.55f * fret);
                            col = Color.Lerp(col, bandCol, lowerBand * 0.92f);
                        }

                        // Tier-2 royal gold crown collar ring where inner dome meets brim
                        float collarDist = Mathf.Abs(ny - 0.56f);
                        float crownCollar = (1f - SmoothStep01(0.018f, 0.036f, collarDist)) * (1f - SmoothStep01(0.38f, 0.46f, ax));
                        if (crownCollar > 0.01f)
                        {
                            col = Color.Lerp(col, pureGold, crownCollar * 0.95f);
                        }

                        // Center front golden crest diamond emblem on the upper dome
                        float emblemDist = Mathf.Abs(nx * 5.2f) + Mathf.Abs((ny - 0.67f) * 7.2f);
                        float emblemMask = 1f - SmoothStep01(0.45f, 0.58f, emblemDist);
                        if (emblemMask > 0.01f)
                        {
                            Color embCol = emblemDist < 0.22f ? spiritJade : pureGold;
                            col = Color.Lerp(col, embCol, emblemMask * 0.95f);
                        }

                        // Luminous spirit-jade brim trim + thin gold inner piping along bottom edge
                        float brimJade = 1f - SmoothStep01(0.0f, 0.11f, hFrac);
                        float brimGold = SmoothStep01(0.09f, 0.12f, hFrac) * (1f - SmoothStep01(0.15f, 0.18f, hFrac));
                        col = Color.Lerp(col, spiritJade, brimJade * 0.90f);
                        col = Color.Lerp(col, pureGold, brimGold * 0.85f);

                        // Crisp dark lacquer outline for sharp silhouette readability
                        float rimOut = Mathf.Max(
                            1f - SmoothStep01(0f, 0.048f, upperCurve - ny),
                            1f - SmoothStep01(0f, 0.042f, ny - lowerCurve));
                        col = Color.Lerp(col, darkEdge, rimOut * 0.58f);
                        col.a = hatMask;
                        BlendPixel(px, idx, col);
                    }

                    // 3-Petal Golden Lotus Crown + Luminous Jade Spirit Orb at Apex (ny 0.74..0.99)
                    // Center lotus spire petal
                    float cpX = nx * 7.2f;
                    float cpY = (ny - 0.85f) * 6.8f;
                    float centerPetal = Mathf.Sqrt(cpX * cpX + cpY * cpY * 0.55f);
                    float cpMask = (1f - SmoothStep01(0.42f, 0.56f, centerPetal)) * SmoothStep01(0.75f, 0.79f, ny);
                    if (cpMask > 0.01f)
                    {
                        Color lc = Color.Lerp(burnishedGold, pureGold, Mathf.Clamp01(1f - centerPetal));
                        lc.a = cpMask;
                        BlendPixel(px, idx, lc);
                    }

                    // Left & Right splayed lotus petals
                    float spX = (ax - 0.095f) * 8.5f;
                    float spY = (ny - 0.81f) * 7.8f;
                    float sidePetal = Mathf.Sqrt((spX - spY * 0.35f) * (spX - spY * 0.35f) + spY * spY * 0.65f);
                    float spMask = (1f - SmoothStep01(0.36f, 0.50f, sidePetal)) * SmoothStep01(0.74f, 0.78f, ny);
                    if (spMask > 0.01f)
                    {
                        Color slc = Color.Lerp(burnishedGold, pureGold, Mathf.Clamp01(1f - sidePetal));
                        slc.a = spMask;
                        BlendPixel(px, idx, slc);
                    }

                    // Luminous Jade Spirit Jewel cradled inside the Lotus Crown
                    float orbDist = Mathf.Sqrt((nx * 10.5f) * (nx * 10.5f) + ((ny - 0.88f) * 9.0f) * ((ny - 0.88f) * 9.0f));
                    float orbMask = 1f - SmoothStep01(0.34f, 0.48f, orbDist);
                    if (orbMask > 0.01f)
                    {
                        Color jc = Color.Lerp(spiritJade, Color.white, Mathf.Clamp01(1f - orbDist * 2.1f) * 0.75f);
                        jc.a = orbMask;
                        BlendPixel(px, idx, jc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.24f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 2. ELITE 2 — THỦ LĨNH HUYẾT NGUYỆT: ONI SAMURAI WAR MASK
        // ============================================================
        public static Sprite GetOniWarMask(int width = 192, int height = 160)
        {
            string key = $"boss_craft_oni_mask_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color obsidian = new Color(0.08f, 0.02f, 0.04f, 1f);
            Color deepBlood = new Color(0.56f, 0.03f, 0.08f, 1f);
            Color crimson = new Color(0.95f, 0.14f, 0.22f, 1f);
            Color ivoryFang = new Color(0.98f, 0.94f, 0.88f, 1f);
            Color gold = new Color(0.98f, 0.78f, 0.26f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f; // -1 .. 1
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // Angular hexagonal Oni faceplate silhouette
                    float jawW = Mathf.Lerp(0.46f, 0.86f, SmoothStep01(-0.85f, 0.10f, ny));
                    float browW = Mathf.Lerp(0.86f, 0.62f, SmoothStep01(0.10f, 0.72f, ny));
                    float maxW = ny < 0.10f ? jawW : browW;
                    float browDip = 0.72f - 0.16f * (1f - SmoothStep01(0f, 0.42f, ax));
                    float chinCurve = -0.82f + 0.18f * ax * ax;

                    float inMask = (1f - SmoothStep01(maxW - 0.05f, maxW + 0.02f, ax))
                                 * (1f - SmoothStep01(browDip - 0.05f, browDip + 0.02f, ny))
                                 * SmoothStep01(chinCurve - 0.05f, chinCurve + 0.02f, ny);

                    if (inMask > 0.01f)
                    {
                        float centerRidge = 1f - SmoothStep01(0f, 0.22f, ax);
                        Color col = Color.Lerp(deepBlood, crimson, 0.45f + centerRidge * 0.35f);
                        // Dark cheek armor plating
                        float cheek = SmoothStep01(0.32f, 0.45f, ax) * (1f - SmoothStep01(0.18f, 0.32f, ny));
                        col = Color.Lerp(col, obsidian, cheek * 0.72f);
                        // Sharp gold brow & nose bridge filigree
                        float browTrim = SmoothStep01(browDip - 0.16f, browDip - 0.08f, ny);
                        col = Color.Lerp(col, gold, browTrim * 0.78f);
                        // Outer crisp bevel rim
                        float edgeDist = Mathf.Min(maxW - ax, Mathf.Min(browDip - ny, ny - chinCurve));
                        if (edgeDist < 0.08f) col = Color.Lerp(obsidian, crimson, edgeDist / 0.08f);

                        // Fierce dark mouth recess (-0.52.. -0.18)
                        float mouthW = 0.48f - 0.14f * Mathf.Abs(ny + 0.36f) * 3f;
                        float inMouth = (1f - SmoothStep01(mouthW - 0.04f, mouthW + 0.02f, ax))
                                      * SmoothStep01(-0.54f, -0.48f, ny)
                                      * (1f - SmoothStep01(-0.22f, -0.16f, ny));
                        col = Color.Lerp(col, obsidian, inMouth * 0.95f);

                        // Curved ivory Oni fangs protruding upward from lower jaw corners
                        for (int s = -1; s <= 1; s += 2)
                        {
                            float dFang = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.34f, -0.52f), new Vector2(s * 0.26f, -0.10f), out float ft);
                            float fw = Mathf.Lerp(0.085f, 0.018f, ft);
                            float fa = 1f - SmoothStep01(fw - 0.02f, fw + 0.015f, dFang);
                            if (fa > 0.01f) col = Color.Lerp(col, ivoryFang, fa);
                        }

                        // Glowing slanted demonic eyes cutouts (+0.08 .. +0.34)
                        float eyeY = 0.20f + (ax - 0.20f) * 0.42f;
                        float inEye = SmoothStep01(0.16f, 0.22f, ax) * (1f - SmoothStep01(0.56f, 0.64f, ax))
                                    * (1f - SmoothStep01(0.06f, 0.11f, Mathf.Abs(ny - eyeY)));
                        if (inEye > 0.01f) col = Color.Lerp(col, new Color(1f, 0.88f, 0.35f, 1f), inEye);

                        col.a = inMask;
                        BlendPixel(px, idx, col);
                    }

                    // Swept Crimson Demon Horns rising from top brow
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float dH1 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.38f, 0.56f), new Vector2(s * 0.78f, 0.94f), out float ht);
                        float hw = Mathf.Lerp(0.14f, 0.025f, ht);
                        float ha = 1f - SmoothStep01(hw - 0.025f, hw + 0.02f, dH1);
                        if (ha > 0.01f)
                        {
                            Color hc = Color.Lerp(deepBlood, crimson, ht * 0.7f);
                            if (ht > 0.72f) hc = Color.Lerp(hc, gold, (ht - 0.72f) * 2.5f);
                            hc.a = ha;
                            BlendPixel(px, idx, hc);
                        }
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 3. ELITE 3 — TỔNG QUẢN LÒ RÈN: OBSIDIAN-MOLTEN WARLORD HELM
        // ============================================================
        public static Sprite GetForgeWarHelm(int width = 256, int height = 192)
        {
            string key = $"boss_craft_forge_helm_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color basalt = new Color(0.11f, 0.09f, 0.09f, 1f);
            Color forgedSteel = new Color(0.24f, 0.21f, 0.20f, 1f);
            Color moltenOrange = new Color(1.00f, 0.42f, 0.08f, 1f);
            Color forgeGold = new Color(1.00f, 0.78f, 0.18f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // Heavy Curved Bull/Anvil Horns sweeping out & upward
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float d1 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.42f, 0.18f), new Vector2(s * 0.84f, 0.34f), out float t1);
                        float d2 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.82f, 0.34f), new Vector2(s * 0.74f, 0.90f), out float t2);
                        float w1 = Mathf.Lerp(0.16f, 0.11f, t1);
                        float w2 = Mathf.Lerp(0.11f, 0.025f, t2);
                        float a1 = 1f - SmoothStep01(w1 - 0.025f, w1 + 0.02f, d1);
                        float a2 = 1f - SmoothStep01(w2 - 0.025f, w2 + 0.02f, d2);
                        float ha = Mathf.Max(a1, a2);
                        if (ha > 0.01f)
                        {
                            float tipHeat = a2 > a1 ? SmoothStep01(0.35f, 0.95f, t2) : 0f;
                            Color hc = Color.Lerp(basalt, forgedSteel, 0.45f);
                            hc = Color.Lerp(hc, moltenOrange, tipHeat * 0.85f);
                            hc = Color.Lerp(hc, forgeGold, SmoothStep01(0.75f, 1.0f, t2) * 0.75f);
                            hc.a = ha;
                            BlendPixel(px, idx, hc);
                        }
                    }

                    // Heavy Angular Warlord Dome & Cheek Guards
                    float domeR = Mathf.Sqrt((nx / 0.54f) * (nx / 0.54f) + ((ny - 0.04f) / 0.62f) * ((ny - 0.04f) / 0.62f));
                    float domeMask = (1f - SmoothStep01(0.95f, 1.02f, domeR)) * SmoothStep01(-0.56f, -0.48f, ny);
                    // Extended iron cheek/jaw plates
                    float cheekMask = SmoothStep01(0.22f, 0.28f, ax) * (1f - SmoothStep01(0.54f, 0.60f, ax))
                                    * SmoothStep01(-0.76f, -0.68f, ny) * (1f - SmoothStep01(-0.08f, 0.02f, ny));
                    float helmA = Mathf.Max(domeMask, cheekMask);

                    if (helmA > 0.01f)
                    {
                        float metallic = 0.5f + 0.5f * Mathf.Cos(ax * 3.8f);
                        Color hc = Color.Lerp(basalt, forgedSteel, metallic * 0.7f + Mathf.Clamp01(ny) * 0.25f);
                        // Central gold forged brow ridge
                        float ridge = (1f - SmoothStep01(0.05f, 0.11f, ax)) * SmoothStep01(-0.10f, 0.62f, ny);
                        hc = Color.Lerp(hc, forgeGold, ridge * 0.88f);
                        // Molten fiery T-visor slit
                        float visorH = (1f - SmoothStep01(0.38f, 0.44f, ax)) * (1f - SmoothStep01(0.055f, 0.095f, Mathf.Abs(ny + 0.06f)));
                        float visorV = (1f - SmoothStep01(0.055f, 0.095f, ax)) * SmoothStep01(-0.46f, -0.40f, ny) * (1f - SmoothStep01(-0.04f, 0.02f, ny));
                        float visor = Mathf.Max(visorH, visorV);
                        if (visor > 0.01f)
                        {
                            Color vc = Color.Lerp(moltenOrange, forgeGold, 0.55f);
                            hc = Color.Lerp(hc, vc, visor);
                        }
                        // Gold rivets along brow band
                        float browBand = 1f - SmoothStep01(0.04f, 0.075f, Mathf.Abs(ny - 0.14f));
                        hc = Color.Lerp(hc, forgeGold, browBand * 0.65f);

                        hc.a = helmA;
                        BlendPixel(px, idx, hc);
                    }

                    // Towering Central Golden Anvil Crown Crest at Top
                    float crestW = Mathf.Lerp(0.18f, 0.04f, SmoothStep01(0.45f, 0.94f, ny));
                    float crestA = (1f - SmoothStep01(crestW - 0.02f, crestW + 0.02f, ax))
                                 * SmoothStep01(0.42f, 0.48f, ny)
                                 * (1f - SmoothStep01(0.90f, 0.96f, ny));
                    if (crestA > 0.01f)
                    {
                        Color cc = Color.Lerp(moltenOrange, forgeGold, SmoothStep01(0.45f, 0.88f, ny));
                        cc.a = crestA;
                        BlendPixel(px, idx, cc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.42f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 4. ELITE 4 — THỐNG LĨNH CYBER: TITAN MECHA SAMURAI HELM
        // ============================================================
        public static Sprite GetCyberSamuraiHelm(int width = 256, int height = 176)
        {
            string key = $"boss_craft_cyber_helm_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color darkAlloy = new Color(0.09f, 0.13f, 0.19f, 1f);
            Color titanSilver = new Color(0.56f, 0.68f, 0.78f, 1f);
            Color neonCyan = new Color(0.05f, 0.95f, 1.00f, 1f);
            Color plasmaViolet = new Color(0.52f, 0.36f, 1.00f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // Swept Mecha Kabuto Neck/Side Flaps (sleek geometric wings)
                    float flapTop = 0.25f - (ax - 0.35f) * 0.55f;
                    float flapBot = -0.58f + (ax - 0.35f) * 0.25f;
                    float flapA = SmoothStep01(0.32f, 0.38f, ax) * (1f - SmoothStep01(0.84f, 0.90f, ax))
                                * SmoothStep01(flapBot - 0.04f, flapBot + 0.02f, ny)
                                * (1f - SmoothStep01(flapTop - 0.04f, flapTop + 0.02f, ny));
                    if (flapA > 0.01f)
                    {
                        Color fc = Color.Lerp(darkAlloy, titanSilver, 0.38f);
                        float edgeLine = 1f - SmoothStep01(0.02f, 0.07f, Mathf.Abs(ny - flapBot - 0.06f));
                        fc = Color.Lerp(fc, neonCyan, edgeLine * 0.85f);
                        fc.a = flapA;
                        BlendPixel(px, idx, fc);
                    }

                    // Angular Hexagonal Helmet Shell
                    float shellW = Mathf.Lerp(0.56f, 0.38f, SmoothStep01(-0.15f, 0.62f, ny));
                    float shellA = (1f - SmoothStep01(shellW - 0.03f, shellW + 0.02f, ax))
                                 * SmoothStep01(-0.34f, -0.26f, ny)
                                 * (1f - SmoothStep01(0.56f, 0.64f, ny));
                    if (shellA > 0.01f)
                    {
                        float spec = 1f - SmoothStep01(0f, 0.45f, ax);
                        Color sc = Color.Lerp(darkAlloy, titanSilver, spec * 0.62f + Mathf.Clamp01(ny) * 0.25f);
                        // Sleek glowing cyan visor band across lower front
                        float visorY = -0.06f - ax * 0.14f;
                        float visorA = (1f - SmoothStep01(0.44f, 0.50f, ax))
                                     * (1f - SmoothStep01(0.07f, 0.11f, Mathf.Abs(ny - visorY)));
                        sc = Color.Lerp(sc, neonCyan, visorA * 0.96f);
                        // Plasma-violet hairline top accent
                        float topLine = 1f - SmoothStep01(0.02f, 0.06f, Mathf.Abs(ny - 0.44f));
                        sc = Color.Lerp(sc, plasmaViolet, topLine * 0.72f);
                        sc.a = shellA;
                        BlendPixel(px, idx, sc);
                    }

                    // Iconic Sharp Neon-Cyan V-Crest Samurai Antenna Blades
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float dV = DistToSegment(new Vector2(nx, ny), new Vector2(0f, 0.24f), new Vector2(s * 0.78f, 0.92f), out float vt);
                        float vw = Mathf.Lerp(0.11f, 0.022f, vt);
                        float va = 1f - SmoothStep01(vw - 0.02f, vw + 0.018f, dV);
                        if (va > 0.01f)
                        {
                            Color vc = Color.Lerp(titanSilver, neonCyan, 0.45f + vt * 0.55f);
                            vc.a = va;
                            BlendPixel(px, idx, vc);
                        }
                    }

                    // Center Diamond Sensor Node
                    float dCen = Mathf.Abs(nx) * 1.4f + Mathf.Abs(ny - 0.24f) * 1.1f;
                    float cenA = 1f - SmoothStep01(0.11f, 0.16f, dCen);
                    if (cenA > 0.01f)
                    {
                        Color cc = Color.Lerp(neonCyan, Color.white, 0.45f);
                        cc.a = cenA;
                        BlendPixel(px, idx, cc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.42f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 5. ELITE 5 — HỘ VỆ TINH TÚ: FACELESS MYSTERIOUS COSMIC ENTITY CROWN & VEIL
        //    (Zero human/girl traits — pure enigmatic celestial astrolabe & eclipse shroud)
        // ============================================================
        public static Sprite GetAstralVeilCrown(int width = 256, int height = 192)
        {
            string key = $"boss_craft_astral_veil_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color deepCosmos = new Color(0.03f, 0.04f, 0.10f, 1f);
            Color shroudBlue = new Color(0.10f, 0.18f, 0.36f, 1f);
            Color iceBlue = new Color(0.58f, 0.88f, 1.00f, 1f);
            Color eventGold = new Color(0.98f, 0.76f, 0.26f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // 1. Floating Golden Eclipse Astrolabe Halo Arc behind the entity
                    float rHalo = Mathf.Sqrt(nx * nx + (ny - 0.10f) * (ny - 0.10f));
                    float haloRing = (1f - SmoothStep01(0.035f, 0.068f, Mathf.Abs(rHalo - 0.74f)))
                                   * SmoothStep01(-0.35f, 0.05f, ny);
                    if (haloRing > 0.01f)
                    {
                        Color hc = Color.Lerp(eventGold, Color.white, 0.25f);
                        hc.a = haloRing * 0.94f;
                        BlendPixel(px, idx, hc);
                    }

                    // 2. Enigmatic Pointed Celestial Hood / Mantle Framing Top & Sides
                    float hoodOuterW = Mathf.Lerp(0.68f, 0.06f, SmoothStep01(-0.55f, 0.62f, ny));
                    float hoodInnerW = Mathf.Lerp(0.42f, 0.0f, SmoothStep01(-0.55f, 0.32f, ny));
                    float inHood = (1f - SmoothStep01(hoodOuterW - 0.04f, hoodOuterW + 0.02f, ax))
                                 * SmoothStep01(-0.62f, -0.52f, ny)
                                 * (1f - SmoothStep01(0.58f, 0.66f, ny));
                    // Hollow mysterious void interior where the sphere sits
                    float hollowCore = (1f - SmoothStep01(hoodInnerW - 0.04f, hoodInnerW + 0.03f, ax))
                                     * SmoothStep01(-0.58f, -0.45f, ny)
                                     * (1f - SmoothStep01(0.24f, 0.34f, ny));
                    float shroudA = inHood * (1f - hollowCore * 0.75f);
                    if (shroudA > 0.01f)
                    {
                        float rim = 1f - SmoothStep01(0f, 0.12f, hoodOuterW - ax);
                        Color sc = Color.Lerp(deepCosmos, shroudBlue, 0.45f + rim * 0.45f);
                        sc = Color.Lerp(sc, iceBlue, rim * 0.55f);
                        // Gold inner edge lining
                        float innerRim = SmoothStep01(0.15f, 0.55f, hollowCore) * (1f - SmoothStep01(0.55f, 0.85f, hollowCore));
                        sc = Color.Lerp(sc, eventGold, innerRim * 0.90f);
                        sc.a = shroudA;
                        BlendPixel(px, idx, sc);
                    }

                    // 3. Geometric 3-Spire Celestial Crown & Crescent Eclipse Sigil Above Hood
                    float dCen = DistToSegment(new Vector2(nx, ny), new Vector2(0f, 0.46f), new Vector2(0f, 0.94f), out float ct);
                    float cw = Mathf.Lerp(0.08f, 0.015f, ct);
                    float ca = 1f - SmoothStep01(cw - 0.018f, cw + 0.015f, dCen);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float dSide = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.22f, 0.38f), new Vector2(s * 0.52f, 0.78f), out float st);
                        float sw = Mathf.Lerp(0.065f, 0.015f, st);
                        ca = Mathf.Max(ca, 1f - SmoothStep01(sw - 0.018f, sw + 0.015f, dSide));
                    }
                    if (ca > 0.01f)
                    {
                        Color spCol = Color.Lerp(eventGold, iceBlue, SmoothStep01(0.45f, 0.92f, ny) * 0.55f);
                        spCol.a = ca;
                        BlendPixel(px, idx, spCol);
                    }

                    // 4. Mysterious Glowing Star-Diamond Third-Eye Sigil on Forehead Veil
                    float dGem = Mathf.Abs(nx) * 1.45f + Mathf.Abs(ny - 0.42f) * 1.15f;
                    float gemA = 1f - SmoothStep01(0.09f, 0.14f, dGem);
                    if (gemA > 0.01f)
                    {
                        Color gc = Color.Lerp(iceBlue, Color.white, 0.55f);
                        gc.a = gemA;
                        BlendPixel(px, idx, gc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.40f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 6. FINAL BOSS P1 — HOÀNG ĐẾ PHÁN QUYẾT: SUPREME IMPERIAL CROWN
        // ============================================================
        public static Sprite GetImperialDragonCrown(int width = 256, int height = 144)
        {
            string key = $"boss_craft_emperor_crown_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color deepGold = new Color(0.68f, 0.44f, 0.08f, 1f);
            Color royalGold = new Color(1.00f, 0.84f, 0.24f, 1f);
            Color brightGold = new Color(1.00f, 0.96f, 0.72f, 1f);
            Color crimsonVelvet = new Color(0.68f, 0.06f, 0.16f, 1f);
            Color shadowGem = new Color(0.76f, 0.24f, 1.00f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    float ax = Mathf.Abs(nx);
                    int idx = y * width + x;

                    // Curved Imperial Diadem Base Band
                    float bandY = -0.52f + ax * ax * 0.18f;
                    float bandA = (1f - SmoothStep01(0.66f, 0.72f, ax))
                                * SmoothStep01(bandY - 0.18f, bandY - 0.12f, ny)
                                * (1f - SmoothStep01(bandY + 0.18f, bandY + 0.24f, ny));
                    if (bandA > 0.01f)
                    {
                        float spec = 1f - ax * 0.55f;
                        Color bc = Color.Lerp(deepGold, royalGold, spec);
                        // Crimson royal velvet inlay strip inside the band
                        float inlay = 1f - SmoothStep01(0.05f, 0.09f, Mathf.Abs(ny - bandY));
                        bc = Color.Lerp(bc, crimsonVelvet, inlay * 0.85f);
                        bc.a = bandA;
                        BlendPixel(px, idx, bc);
                    }

                    // 5 Grand Golden Spires (Tall Center Spire + 2 Mid Spires + 2 Swept Dragon-Wing Outer Finials)
                    float spireA = 0f;
                    float spireShade = 0f;

                    float d0 = DistToSegment(new Vector2(nx, ny), new Vector2(0f, -0.35f), new Vector2(0f, 0.92f), out float t0);
                    float a0 = 1f - SmoothStep01(Mathf.Lerp(0.16f, 0.025f, t0) - 0.02f, Mathf.Lerp(0.16f, 0.025f, t0) + 0.02f, d0);
                    if (a0 > spireA) { spireA = a0; spireShade = t0; }

                    for (int s = -1; s <= 1; s += 2)
                    {
                        float d1 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.30f, -0.34f), new Vector2(s * 0.42f, 0.66f), out float t1);
                        float a1 = 1f - SmoothStep01(Mathf.Lerp(0.13f, 0.022f, t1) - 0.02f, Mathf.Lerp(0.13f, 0.022f, t1) + 0.02f, d1);
                        if (a1 > spireA) { spireA = a1; spireShade = t1 * 0.9f; }

                        float d2 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.56f, -0.30f), new Vector2(s * 0.86f, 0.46f), out float t2);
                        float a2 = 1f - SmoothStep01(Mathf.Lerp(0.11f, 0.022f, t2) - 0.02f, Mathf.Lerp(0.11f, 0.022f, t2) + 0.02f, d2);
                        if (a2 > spireA) { spireA = a2; spireShade = t2 * 0.82f; }
                    }

                    if (spireA > 0.01f)
                    {
                        Color sc = Color.Lerp(deepGold, royalGold, 0.40f + spireShade * 0.60f);
                        sc = Color.Lerp(sc, brightGold, SmoothStep01(0.65f, 1f, spireShade) * 0.65f);
                        sc.a = spireA;
                        BlendPixel(px, idx, sc);
                    }

                    // Glowing Cracked Purple Ảnh Tâm Ngọc Diamond Socket in Center
                    float dGem = Mathf.Abs(nx) * 1.35f + Mathf.Abs(ny + 0.14f) * 0.95f;
                    float gemA = 1f - SmoothStep01(0.16f, 0.22f, dGem);
                    if (gemA > 0.01f)
                    {
                        Color gc = Color.Lerp(shadowGem, Color.white, Mathf.Clamp01(1f - dGem * 4.5f) * 0.65f);
                        gc.a = gemA;
                        BlendPixel(px, idx, gc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.22f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 7. FINAL BOSS P1 — FLOWING ROYAL IMPERIAL CAPE (Pivot at Shoulder Top-Right!)
        // ============================================================
        public static Sprite GetImperialCape(int width = 256, int height = 192)
        {
            string key = $"boss_craft_imperial_cape_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color deepCrimson = new Color(0.38f, 0.02f, 0.09f, 1f);
            Color royalCrimson = new Color(0.76f, 0.07f, 0.18f, 1f);
            Color velvetHighlight = new Color(0.94f, 0.20f, 0.30f, 1f);
            Color royalGold = new Color(1.00f, 0.84f, 0.26f, 1f);

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height; // 0 bottom hem .. 1 top shoulder
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width; // 0 trailing tip .. 1 shoulder mount
                    int idx = y * width + x;

                    // Sweeping flowing mantle silhouette streaming leftward & slightly downward from shoulder (1.0, 0.82)
                    float wave = Mathf.Sin(u * 7.2f) * 0.045f * (1f - u);
                    float topEdge = Mathf.Lerp(0.56f, 0.90f, Mathf.Pow(u, 0.65f)) + wave;
                    float botEdge = Mathf.Lerp(0.08f, 0.62f, Mathf.Pow(u, 1.35f)) + wave * 1.4f;
                    // Dramatic scalloped/regal swallowtail trailing edge near u = 0
                    float leftCutoff = 0.05f + 0.07f * Mathf.Sin(v * Mathf.PI * 3.5f);

                    float maskTop = 1f - SmoothStep01(topEdge - 0.03f, topEdge + 0.02f, v);
                    float maskBot = SmoothStep01(botEdge - 0.03f, botEdge + 0.02f, v);
                    float maskLeft = SmoothStep01(leftCutoff - 0.025f, leftCutoff + 0.02f, u);
                    float maskRight = 1f - SmoothStep01(0.95f, 0.99f, u);
                    float capeA = maskTop * maskBot * maskLeft * maskRight;

                    if (capeA > 0.01f)
                    {
                        float hFrac = Mathf.Clamp01((v - botEdge) / Mathf.Max(0.08f, topEdge - botEdge));
                        // Sculpted silk drape folds running along the cape
                        float fold = 0.5f + 0.5f * Mathf.Sin(hFrac * 15f - u * 6f);
                        Color col = Color.Lerp(deepCrimson, royalCrimson, 0.35f + fold * 0.55f);
                        col = Color.Lerp(col, velvetHighlight, Mathf.Pow(fold, 3f) * 0.45f * (0.4f + 0.6f * u));

                        // Ornate Royal Gold Trim along bottom hem, top edge, and trailing edge
                        float botTrim = 1f - SmoothStep01(0.02f, 0.13f, hFrac);
                        float topTrim = SmoothStep01(0.88f, 0.97f, hFrac);
                        float tailTrim = 1f - SmoothStep01(0.04f, 0.14f, u - leftCutoff);
                        float goldTrim = Mathf.Max(botTrim, Mathf.Max(topTrim * 0.85f, tailTrim * 0.9f));
                        col = Color.Lerp(col, royalGold, goldTrim * 0.92f);

                        col.a = capeA;
                        BlendPixel(px, idx, col);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            // Pivot at right-upper shoulder attachment so cape rotates & waves naturally behind Boss P1!
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.96f, 0.78f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 8. FINAL BOSS P2 — CHÚA TỂ HỖN MANG: SHATTERED VOID SOVEREIGN HORNS
        // ============================================================
        public static Sprite GetVoidSovereignHorns(int width = 256, int height = 160)
        {
            string key = $"boss_craft_void_horns_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color obsidian = new Color(0.05f, 0.01f, 0.08f, 1f);
            Color voidPurple = new Color(0.58f, 0.12f, 0.98f, 1f);
            Color voidCrimson = new Color(0.98f, 0.12f, 0.46f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width) * 2f - 1f;
                    int idx = y * width + x;

                    // Towering Jagged Swept Demonic Crown-Horns (2 main huge outer horns + 2 inner spikes)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float d1 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.28f, -0.58f), new Vector2(s * 0.72f, -0.05f), out float t1);
                        float d2 = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.70f, -0.05f), new Vector2(s * 0.90f, 0.88f), out float t2);
                        float w1 = Mathf.Lerp(0.18f, 0.12f, t1);
                        float w2 = Mathf.Lerp(0.12f, 0.022f, t2);
                        float a1 = 1f - SmoothStep01(w1 - 0.025f, w1 + 0.02f, d1);
                        float a2 = 1f - SmoothStep01(w2 - 0.025f, w2 + 0.02f, d2);
                        float ha = Mathf.Max(a1, a2);
                        if (ha > 0.01f)
                        {
                            float glow = a2 > a1 ? SmoothStep01(0.25f, 1.0f, t2) : t1 * 0.25f;
                            // Glowing crimson energy edge along inner horn curve
                            Color hc = Color.Lerp(obsidian, voidPurple, glow * 0.65f);
                            hc = Color.Lerp(hc, voidCrimson, SmoothStep01(0.55f, 1f, glow) * 0.92f);
                            hc.a = ha;
                            BlendPixel(px, idx, hc);
                        }

                        // Secondary sharp crown spikes
                        float dIn = DistToSegment(new Vector2(nx, ny), new Vector2(s * 0.16f, -0.54f), new Vector2(s * 0.34f, 0.42f), out float tin);
                        float win = Mathf.Lerp(0.10f, 0.02f, tin);
                        float ain = 1f - SmoothStep01(win - 0.02f, win + 0.018f, dIn);
                        if (ain > 0.01f)
                        {
                            Color ic = Color.Lerp(obsidian, voidCrimson, 0.35f + tin * 0.65f);
                            ic.a = ain;
                            BlendPixel(px, idx, ic);
                        }
                    }

                    // Floating Central Shattered Chaos Diamond
                    float dDia = Mathf.Abs(nx) * 1.45f + Mathf.Abs(ny - 0.26f) * 0.85f;
                    float diaA = 1f - SmoothStep01(0.22f, 0.28f, dDia);
                    if (diaA > 0.01f)
                    {
                        Color dc = Color.Lerp(voidCrimson, Color.white, Mathf.Clamp01(1f - dDia * 3.5f) * 0.70f);
                        dc.a = diaA;
                        BlendPixel(px, idx, dc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.22f), 100f);
            _cache[key] = spr;
            return spr;
        }

        // ============================================================
        // 9. FINAL BOSS P2 — ARTICULATED DEMONIC VOID WING (Pivot at Wing-Root!)
        // ============================================================
        public static Sprite GetDemonWing(int width = 256, int height = 192)
        {
            string key = $"boss_craft_demon_wing_{width}_{height}";
            if (_cache.TryGetValue(key, out var cached) && cached != null) return cached;

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] px = new Color[width * height];

            Color obsidianBone = new Color(0.06f, 0.015f, 0.09f, 1f);
            Color membraneDark = new Color(0.16f, 0.02f, 0.14f, 0.94f);
            Color membraneCrimson = new Color(0.68f, 0.05f, 0.28f, 0.92f);
            Color veinGlow = new Color(1.00f, 0.18f, 0.52f, 1f);
            Color violetEdge = new Color(0.62f, 0.16f, 1.00f, 1f);

            // Wing skeleton control points in normalized [0..1] space (root at left-lower 0.08, 0.36; spreads right/up!)
            Vector2 root = new Vector2(0.08f, 0.36f);
            Vector2 elbow = new Vector2(0.46f, 0.84f);
            Vector2 thumbClaw = new Vector2(0.49f, 0.96f);
            Vector2 tipOuter = new Vector2(0.96f, 0.68f);
            Vector2 fingerMid = new Vector2(0.84f, 0.30f);
            Vector2 fingerLow = new Vector2(0.56f, 0.10f);
            Vector2 tailAnchor = new Vector2(0.24f, 0.16f);

            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    int idx = y * width + x;
                    Vector2 p = new Vector2(u, v);

                    // 1. Bat-wing scalloped membrane silhouette bounded by leading arm (root -> elbow -> tipOuter)
                    //    and 3 curved scalloped arches along the bottom trailing edge
                    float topLine;
                    if (u < elbow.x)
                    {
                        float t = Mathf.Clamp01((u - root.x) / Mathf.Max(0.01f, elbow.x - root.x));
                        topLine = Mathf.Lerp(root.y, elbow.y, Mathf.Pow(t, 0.82f));
                    }
                    else
                    {
                        float t = Mathf.Clamp01((u - elbow.x) / Mathf.Max(0.01f, tipOuter.x - elbow.x));
                        topLine = Mathf.Lerp(elbow.y, tipOuter.y, t * t * 0.4f + t * 0.6f);
                    }

                    // Scalloped bat-membrane trailing curve with 3 dramatic concave cutouts between wing fingers
                    float botLine;
                    if (u < tailAnchor.x)
                    {
                        float t = Mathf.Clamp01((u - root.x) / Mathf.Max(0.01f, tailAnchor.x - root.x));
                        botLine = Mathf.Lerp(root.y - 0.04f, tailAnchor.y, t) + Mathf.Sin(t * Mathf.PI) * 0.05f;
                    }
                    else if (u < fingerLow.x)
                    {
                        float t = (u - tailAnchor.x) / (fingerLow.x - tailAnchor.x);
                        botLine = Mathf.Lerp(tailAnchor.y, fingerLow.y, t) + Mathf.Sin(t * Mathf.PI) * 0.13f;
                    }
                    else if (u < fingerMid.x)
                    {
                        float t = (u - fingerLow.x) / (fingerMid.x - fingerLow.x);
                        botLine = Mathf.Lerp(fingerLow.y, fingerMid.y, t) + Mathf.Sin(t * Mathf.PI) * 0.16f;
                    }
                    else
                    {
                        float t = Mathf.Clamp01((u - fingerMid.x) / Mathf.Max(0.01f, tipOuter.x - fingerMid.x));
                        botLine = Mathf.Lerp(fingerMid.y, tipOuter.y, t) + Mathf.Sin(t * Mathf.PI) * 0.14f;
                    }

                    float memMask = SmoothStep01(root.x - 0.02f, root.x + 0.02f, u)
                                  * (1f - SmoothStep01(tipOuter.x - 0.02f, tipOuter.x + 0.02f, u))
                                  * (1f - SmoothStep01(topLine - 0.02f, topLine + 0.015f, v))
                                  * SmoothStep01(botLine - 0.02f, botLine + 0.018f, v);

                    if (memMask > 0.01f)
                    {
                        float hFrac = Mathf.Clamp01((v - botLine) / Mathf.Max(0.05f, topLine - botLine));
                        Color mc = Color.Lerp(membraneCrimson, membraneDark, 0.25f + hFrac * 0.65f);
                        // Glowing void-crimson rim along scalloped lower edge
                        float botGlow = 1f - SmoothStep01(0.0f, 0.16f, hFrac);
                        mc = Color.Lerp(mc, veinGlow, botGlow * 0.65f);
                        mc.a = memMask * 0.92f;
                        BlendPixel(px, idx, mc);
                    }

                    // 2. Sharp Obsidian Bone Ribs + Thumb Spur Claw + Blazing Energy Veins
                    float boneA = 0f;
                    float veinA = 0f;
                    Vector2[,] segs = {
                        { root, elbow },
                        { elbow, tipOuter },
                        { elbow, thumbClaw },
                        { elbow, fingerMid },
                        { elbow, fingerLow },
                        { root, tailAnchor }
                    };
                    float[] wStart = { 0.050f, 0.042f, 0.030f, 0.026f, 0.024f, 0.026f };
                    float[] wEnd =   { 0.042f, 0.012f, 0.008f, 0.009f, 0.009f, 0.010f };

                    for (int s = 0; s < segs.GetLength(0); s++)
                    {
                        float d = DistToSegment(p, segs[s, 0], segs[s, 1], out float st);
                        float bw = Mathf.Lerp(wStart[s], wEnd[s], st);
                        float ba = 1f - SmoothStep01(bw - 0.010f, bw + 0.008f, d);
                        float va = 1f - SmoothStep01(bw * 0.28f, bw * 0.56f, d);
                        if (ba > boneA) boneA = ba;
                        if (va > veinA) veinA = va;
                    }

                    if (boneA > 0.01f)
                    {
                        Color bc = Color.Lerp(obsidianBone, violetEdge, veinA * 0.45f);
                        bc = Color.Lerp(bc, veinGlow, veinA * 0.70f);
                        bc.a = boneA;
                        BlendPixel(px, idx, bc);
                    }
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            // Pivot cleanly at wing root so Left & Right demon wings spread and flap powerfully!
            var spr = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.08f, 0.36f), 100f);
            _cache[key] = spr;
            return spr;
        }
    }
}
