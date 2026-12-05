using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Arena
{
    /// <summary>
    /// Smooth 2D Fighting-Game Camera Parallax layer for panoramic Arena backdrops & distant architecture.
    /// Zero allocation in LateUpdate; safely ignores EditMode or missing cameras.
    /// </summary>
    public class ArenaParallaxLayer : MonoBehaviour
    {
        public float parallaxX = 0.24f;
        public float parallaxY = 0.08f;
        public Vector3 baseLocalPos;
        private Camera _cam;

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 cp = _cam.transform.position;
            transform.localPosition = new Vector3(
                baseLocalPos.x + cp.x * parallaxX,
                baseLocalPos.y + cp.y * parallaxY,
                baseLocalPos.z
            );
        }
    }

    /// <summary>
    /// Standard 2D Fighting-Game Arena Visual Craft Builder (V2):
    /// - Replaces flat solid-color box floors & platforms with sculpted architectural material tiles
    ///   (carved stone masonry, blood-rune slab, molten obsidian, cyber circuit plate, astral marble,
    ///    imperial gold-marble, and void-cracked basalt) + HDR URP-bloomed rim trim.
    /// - Supports plug-and-play panoramic PNG backdrops from Assets/Resources/Art/Arenas/ with Parallax.
    /// - Layers installed 512x512 CC0 Kenney VFX PNGs (light shafts, magic circles, nebula swirls, volumetric mist)
    ///   and real Unity ParticleSystem atmospheric emitters per chapter theme.
    /// Strictly places all SpriteRenderers on child visuals — NEVER mutates BoxCollider2D root scales!
    /// </summary>
    public static class ArenaVisualCraft
    {
        private static readonly Dictionary<string, Sprite> _tileCache = new Dictionary<string, Sprite>();

        public static string GetArenaArtKey(int themeId)
        {
            switch (themeId)
            {
                case 1: return "arena_ch1_bamboo_gate";
                case 2: return "arena_ch2_blood_shrine";
                case 3: return "arena_ch3_obsidian_forge";
                case 4: return "arena_ch4_neon_citadel";
                case 5: return "arena_ch5_astral_sanctum";
                case 6: return "arena_ch6_palace_intact";
                default: return "arena_ch6_chaos_ruined";
            }
        }

        /// <summary>
        /// Plug-and-play Panoramic PNG Arena Backdrop with smooth Camera Parallax.
        /// Returns true if a full high-res PNG backdrop was loaded & mounted.
        /// </summary>
        public static bool TryMountPanoramicArtBackdrop(Transform parent, int themeId, float arenaWidth, float groundY, Color depthFogColor)
        {
            if (parent == null) return false;
            string key = GetArenaArtKey(themeId);
            Sprite artSpr = ArtAssetLoader.LoadArenaSprite(key);
            if (artSpr == null) return false;

            GameObject obj = new GameObject($"ArenaArtBackdrop_{key}");
            obj.transform.SetParent(parent, false);
            float drawW = Mathf.Max(arenaWidth * 1.32f, 52f);
            float drawH = drawW * (artSpr.bounds.size.y / Mathf.Max(0.01f, artSpr.bounds.size.x));
            drawH = Mathf.Max(drawH, 24f);
            Vector3 basePos = new Vector3(0f, groundY + drawH * 0.44f - 1.2f, 8f);
            obj.transform.localPosition = basePos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = artSpr;
            sr.color = new Color(0.86f, 0.88f, 0.92f, 1f); // Slightly softened so foreground fighters stay crisp
            sr.sortingOrder = -15;

            Vector2 sb = artSpr.bounds.size;
            obj.transform.localScale = new Vector3(drawW / Mathf.Max(0.01f, sb.x), drawH / Mathf.Max(0.01f, sb.y), 1f);

            ArenaParallaxLayer para = obj.AddComponent<ArenaParallaxLayer>();
            para.parallaxX = 0.22f;
            para.parallaxY = 0.06f;
            para.baseLocalPos = basePos;

            // Atmospheric depth separation wash right in front of the backdrop so fighters & slashes pop 100%
            BuildDepthSeparationFog(parent, arenaWidth, groundY, depthFogColor);
            return true;
        }

        /// <summary>
        /// Builds a rich multi-layer volumetric mist & HDR lighting enhancement layer using installed
        /// 512x512 CC0 Kenney VFX PNGs + Unity ParticleSystem atmosphere for ANY new Story/Raid/ChaosThrone map.
        /// </summary>
        public static void EnhanceArenaAtmosphereAndVFX(Transform parent, int themeId, float arenaWidth, float groundY, Color primaryCol, Color accentCol, Color fogCol)
        {
            if (parent == null) return;

            Material hdrAdd = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            BuildDepthSeparationFog(parent, arenaWidth, groundY, fogCol);

            // 1. Diagonal Volumetric Light Shafts (Kenney 512x512 light_02) for cinematic arena lighting
            Sprite lightShaft = ArtAssetLoader.LoadKenneyVfxSprite("light_02");
            if (lightShaft != null)
            {
                int shaftCount = arenaWidth >= 45f ? 5 : 3;
                float span = arenaWidth * 0.72f;
                for (int i = 0; i < shaftCount; i++)
                {
                    float frac = shaftCount == 1 ? 0.5f : (float)i / (shaftCount - 1);
                    float sx = Mathf.Lerp(-span * 0.5f, span * 0.5f, frac);
                    GameObject shaft = new GameObject($"ArenaLightShaft_{i}");
                    shaft.transform.SetParent(parent, false);
                    Vector3 basePos = new Vector3(sx, groundY + 9.2f, 2f);
                    shaft.transform.localPosition = basePos;
                    shaft.transform.localRotation = Quaternion.Euler(0f, 0f, -14f + frac * 28f);
                    shaft.transform.localScale = new Vector3(5.6f, 16.5f, 1f);

                    SpriteRenderer sr = shaft.AddComponent<SpriteRenderer>();
                    sr.sprite = lightShaft;
                    sr.sharedMaterial = hdrAdd;
                    Color lc = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, accentCol, frac), 1.15f);
                    lc.a = themeId == 6 ? 0.24f : (themeId == 7 ? 0.28f : 0.16f);
                    sr.color = lc;
                    sr.sortingOrder = -12;

                    ArenaParallaxLayer para = shaft.AddComponent<ArenaParallaxLayer>();
                    para.parallaxX = 0.14f;
                    para.parallaxY = 0.04f;
                    para.baseLocalPos = basePos;
                }
            }

            // 2. Iconic Center Stage Focal Landmark VFX (Kenney 512x512 magic/twirl/star circles with parallax)
            string focalTex = themeId == 1 ? "magic_02"
                            : themeId == 2 ? "magic_04"
                            : themeId == 3 ? "scorch_02"
                            : themeId == 4 ? "magic_05"
                            : themeId == 5 ? "magic_03"
                            : themeId == 6 ? "magic_01"
                            : "twirl_03";
            Sprite focalSpr = ArtAssetLoader.LoadKenneyVfxSprite(focalTex);
            if (focalSpr != null)
            {
                GameObject focal = new GameObject($"ArenaFocalSigil_T{themeId}");
                focal.transform.SetParent(parent, false);
                float fScale = arenaWidth >= 45f ? 15.5f : 11.2f;
                Vector3 fPos = new Vector3(0f, groundY + 6.4f, 3f);
                focal.transform.localPosition = fPos;
                focal.transform.localScale = Vector3.one * fScale;

                SpriteRenderer sr = focal.AddComponent<SpriteRenderer>();
                sr.sprite = focalSpr;
                sr.sharedMaterial = hdrAdd;
                Color fc = GraphicsPipelineBootstrap.ToHDRColor(accentCol, 1.25f);
                fc.a = themeId == 7 ? 0.42f : (themeId == 6 ? 0.30f : 0.22f);
                sr.color = fc;
                sr.sortingOrder = -11;

                ArenaParallaxLayer para = focal.AddComponent<ArenaParallaxLayer>();
                para.parallaxX = 0.32f;
                para.parallaxY = 0.08f;
                para.baseLocalPos = fPos;
            }

            // 3. Soft Volumetric Horizon Smoke / Mist Clouds (Kenney 512x512 smoke_04)
            Sprite smokeSpr = ArtAssetLoader.LoadKenneyVfxSprite("smoke_04");
            if (smokeSpr != null)
            {
                int puffs = arenaWidth >= 45f ? 7 : 5;
                for (int i = 0; i < puffs; i++)
                {
                    float px = Mathf.Lerp(-arenaWidth * 0.48f, arenaWidth * 0.48f, (float)i / Mathf.Max(1, puffs - 1));
                    GameObject puff = new GameObject($"ArenaHorizonMist_{i}");
                    puff.transform.SetParent(parent, false);
                    Vector3 mPos = new Vector3(px, groundY + 1.5f + (i % 2) * 0.6f, 1f);
                    puff.transform.localPosition = mPos;
                    puff.transform.localScale = new Vector3(11.5f, 4.2f, 1f);

                    SpriteRenderer sr = puff.AddComponent<SpriteRenderer>();
                    sr.sprite = smokeSpr;
                    sr.color = new Color(fogCol.r, fogCol.g, fogCol.b, Mathf.Clamp(fogCol.a * 1.15f, 0.14f, 0.34f));
                    sr.sortingOrder = -7;

                    ArenaParallaxLayer para = puff.AddComponent<ArenaParallaxLayer>();
                    para.parallaxX = 0.10f;
                    para.parallaxY = 0.02f;
                    para.baseLocalPos = mPos;
                }
            }

            // 4. Real Unity ParticleSystem Map Atmosphere (bamboo leaves, embers, sparks, neon rain, stardust, void shards)
            ParticleVFXFactory.CreateArenaAtmosphereParticles(parent, themeId, arenaWidth, groundY);
        }

        private static void BuildDepthSeparationFog(Transform parent, float arenaWidth, float groundY, Color fogCol)
        {
            GameObject fogBand = new GameObject("ArenaDepthSeparationFog");
            fogBand.transform.SetParent(parent, false);
            fogBand.transform.localPosition = new Vector3(0f, groundY + 3.2f, 0.5f);
            Sprite grad = ProceduralSprites.GetUpwardFadeGradient(32, 128);
            SpriteRenderer sr = fogBand.AddComponent<SpriteRenderer>();
            sr.sprite = grad;
            sr.color = new Color(fogCol.r, fogCol.g, fogCol.b, Mathf.Clamp(fogCol.a * 0.95f, 0.14f, 0.28f));
            sr.sortingOrder = -6;
            Vector2 sb = grad.bounds.size;
            fogBand.transform.localScale = new Vector3((arenaWidth * 1.25f) / Mathf.Max(0.01f, sb.x), 7.2f / Mathf.Max(0.01f, sb.y), 1f);
        }

        /// <summary>
        /// Replaces flat rectangle floors with segmented sculpted architectural masonry/metal/marble tiles
        /// + HDR URP-bloomed rim trim + grounded under-shadow, strictly on child GameObjects (BoxCollider2D untouched!).
        /// </summary>
        public static void BuildArchitecturalFloorVisuals(Transform floorRoot, Transform trimParent, float width, float groundY, int themeId, Color baseCol, Color trimCol, Color accentCol)
        {
            Sprite tileSpr = GetSculptedFloorTileSprite(themeId, baseCol, trimCol, accentCol);
            float tileWorldW = 4.0f;
            int segCount = Mathf.Max(1, Mathf.CeilToInt(width / tileWorldW));
            float actualSegW = width / segCount;
            float tileWorldH = 1.48f;

            Vector2 sb = tileSpr.bounds.size;
            for (int i = 0; i < segCount; i++)
            {
                float sx = -width * 0.5f + actualSegW * (i + 0.5f);
                GameObject seg = new GameObject($"FloorArchTile_{i}");
                seg.transform.SetParent(floorRoot, false);
                seg.transform.localPosition = new Vector3(sx, -0.02f, 0f);
                seg.transform.localScale = new Vector3(actualSegW / Mathf.Max(0.01f, sb.x), tileWorldH / Mathf.Max(0.01f, sb.y), 1f);

                SpriteRenderer sr = seg.AddComponent<SpriteRenderer>();
                sr.sprite = tileSpr;
                sr.color = Color.white;
                sr.sortingOrder = -2;
            }

            // HDR Additive URP-Bloomed Top Floor Rim Line (makes walking surface crystal clear!)
            GameObject rimObj = new GameObject("FloorHDRRimTrim");
            rimObj.transform.SetParent(trimParent, false);
            rimObj.transform.localPosition = new Vector3(0f, groundY + 0.67f, -0.02f);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            SpriteRenderer rimSr = rimObj.AddComponent<SpriteRenderer>();
            rimSr.sprite = sq;
            rimSr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Color hdrTrim = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(trimCol, Color.white, 0.25f), 1.35f);
            hdrTrim.a = 0.92f;
            rimSr.color = hdrTrim;
            rimSr.sortingOrder = -1;
            Vector2 sqb = sq.bounds.size;
            rimObj.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sqb.x), 0.11f / Mathf.Max(0.01f, sqb.y), 1f);
        }

        /// <summary>
        /// Replaces flat rectangle platforms with sculpted carved stone/metal/marble platform decks
        /// + HDR rim edge + soft under-glow strictly on child GameObjects (BoxCollider2D untouched!).
        /// </summary>
        public static void BuildArchitecturalPlatformVisuals(Transform platRoot, float width, float height, int themeId, Color bodyCol, Color trimCol)
        {
            Sprite platSpr = GetSculptedPlatformSprite(themeId, bodyCol, trimCol);
            Vector2 sb = platSpr.bounds.size;

            GameObject body = new GameObject("PlatformVisual");
            body.transform.SetParent(platRoot, false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sb.x), height / Mathf.Max(0.01f, sb.y), 1f);
            SpriteRenderer sr = body.AddComponent<SpriteRenderer>();
            sr.sprite = platSpr;
            sr.color = Color.white;
            sr.sortingOrder = 0;

            // HDR glowing top landing strip
            GameObject topRim = new GameObject("PlatformHDRTopRim");
            topRim.transform.SetParent(platRoot, false);
            topRim.transform.localPosition = new Vector3(0f, height * 0.44f, -0.01f);
            Sprite sq = ProceduralSprites.GetSolidSquare(32);
            SpriteRenderer tsr = topRim.AddComponent<SpriteRenderer>();
            tsr.sprite = sq;
            tsr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            Color hdrCol = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(trimCol, Color.white, 0.22f), 1.32f);
            hdrCol.a = 0.90f;
            tsr.color = hdrCol;
            tsr.sortingOrder = 1;
            Vector2 sqb = sq.bounds.size;
            topRim.transform.localScale = new Vector3((width * 0.97f) / Mathf.Max(0.01f, sqb.x), 0.08f / Mathf.Max(0.01f, sqb.y), 1f);

            // Subtle under-platform soft glow
            Sprite glow = ArtAssetLoader.LoadKenneyVfxSprite("light_01") ?? ProceduralSprites.GetGlowHalo(64);
            GameObject underGlow = new GameObject("PlatformUnderGlow");
            underGlow.transform.SetParent(platRoot, false);
            underGlow.transform.localPosition = new Vector3(0f, -height * 0.45f, 0.02f);
            SpriteRenderer usr = underGlow.AddComponent<SpriteRenderer>();
            usr.sprite = glow;
            usr.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            usr.color = new Color(trimCol.r, trimCol.g, trimCol.b, 0.22f);
            usr.sortingOrder = -1;
            Vector2 gb = glow.bounds.size;
            underGlow.transform.localScale = new Vector3((width * 1.05f) / Mathf.Max(0.01f, gb.x), 0.72f / Mathf.Max(0.01f, gb.y), 1f);
        }

        private static Sprite GetSculptedFloorTileSprite(int themeId, Color baseCol, Color trimCol, Color accentCol)
        {
            string key = $"floor_t{themeId}_{ColorUtility.ToHtmlStringRGB(baseCol)}_{ColorUtility.ToHtmlStringRGB(trimCol)}";
            if (_tileCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            // Optional custom tile PNG override in Assets/Resources/Art/Arenas/Tiles/
            Sprite custom = ArtAssetLoader.LoadFloorTileSprite($"floor_theme_{themeId}");
            if (custom != null)
            {
                _tileCache[key] = custom;
                return custom;
            }

            int w = 256;
            int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[w * h];

            Color darkMortar = Color.Lerp(baseCol, Color.black, 0.62f);
            Color midStone = Color.Lerp(baseCol, Color.white, 0.08f);
            Color topHighlight = Color.Lerp(trimCol, Color.white, 0.35f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    // Seamless horizontal noise + subtle vertical strata
                    float grain = Mathf.PerlinNoise(nx * 14f + themeId * 3.1f, ny * 8f) * 0.22f
                                + Mathf.PerlinNoise(nx * 36f, ny * 22f) * 0.10f;

                    // Vertical depth shading (brighter top cap, deep dark underside)
                    Color c = Color.Lerp(darkMortar, midStone, Mathf.Clamp01(0.28f + ny * 0.72f));
                    c = new Color(c.r + grain * 0.12f, c.g + grain * 0.12f, c.b + grain * 0.14f, 1f);

                    // Sculpted architectural masonry brick courses (2 staggered rows)
                    int row = y > 58 ? 2 : (y > 28 ? 1 : 0);
                    int blockWidth = themeId == 4 ? 64 : (themeId == 6 ? 85 : 64);
                    int offset = (row % 2 == 1) ? blockWidth / 2 : 0;
                    int bx = (x + offset) % blockWidth;

                    bool isMortarH = (y == 58 || y == 59 || y == 28 || y == 29);
                    bool isMortarV = (bx <= 1 || bx >= blockWidth - 1);
                    if (isMortarH || isMortarV)
                    {
                        c = Color.Lerp(c, darkMortar, 0.72f);
                    }
                    else if (y == 60 || y == 30 || bx == 2)
                    {
                        // Crisp stone bevel highlight edge
                        c = Color.Lerp(c, Color.white, 0.14f);
                    }

                    // Theme-specific glowing architectural inlay (runes, magma veins, cyber circuits, gold filigree)
                    if (themeId == 4) // Cyber neon circuit trace
                    {
                        if ((y >= 42 && y <= 45) || ((x % 64) >= 30 && (x % 64) <= 33 && y >= 32 && y <= 76))
                            c = Color.Lerp(c, trimCol, 0.70f);
                    }
                    else if (themeId == 3 || themeId == 7) // Glowing magma / void fracture veins
                    {
                        float crack = Mathf.Abs(Mathf.Sin(nx * Mathf.PI * 4f + ny * 3.5f + themeId));
                        if (crack < 0.055f && ny > 0.18f && ny < 0.85f)
                            c = Color.Lerp(c, accentCol, 0.82f);
                    }
                    else if (themeId == 6) // Opulent Golden Palace marble veining & inlaid gold border
                    {
                        if (y >= 72 && y <= 77)
                            c = Color.Lerp(c, trimCol, 0.85f);
                        float marbleVein = Mathf.Abs(Mathf.Sin(nx * 12f + ny * 9f + grain * 5f));
                        if (marbleVein < 0.06f)
                            c = Color.Lerp(c, topHighlight, 0.35f);
                    }
                    else if (themeId == 1 || themeId == 2 || themeId == 5) // Carved rune diamond accents
                    {
                        int cx = (x % 64) - 32;
                        int cy = y - 44;
                        int manhattan = Mathf.Abs(cx) + Mathf.Abs(cy);
                        if (manhattan >= 7 && manhattan <= 9)
                            c = Color.Lerp(c, accentCol, 0.58f);
                    }

                    // Crisp top bevel cap (top 9 pixels)
                    if (y >= h - 9)
                    {
                        float capT = (y - (h - 9)) / 8f;
                        c = Color.Lerp(c, topHighlight, 0.32f + capT * 0.55f);
                    }

                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            Sprite spr = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            spr.name = key;
            _tileCache[key] = spr;
            return spr;
        }

        private static Sprite GetSculptedPlatformSprite(int themeId, Color bodyCol, Color trimCol)
        {
            string key = $"plat_t{themeId}_{ColorUtility.ToHtmlStringRGB(bodyCol)}_{ColorUtility.ToHtmlStringRGB(trimCol)}";
            if (_tileCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            int w = 256;
            int h = 48;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[w * h];

            Color darkEdge = Color.Lerp(bodyCol, Color.black, 0.65f);
            Color lightCap = Color.Lerp(trimCol, Color.white, 0.30f);

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    // Tapered carved stone/metal deck shape (chamfered corners at bottom)
                    float cornerInset = (1f - ny) * 0.055f;
                    if (nx < cornerInset || nx > 1f - cornerInset)
                    {
                        px[y * w + x] = Color.clear;
                        continue;
                    }

                    float grain = Mathf.PerlinNoise(nx * 18f + themeId, ny * 6f) * 0.16f;
                    Color c = Color.Lerp(darkEdge, bodyCol, 0.35f + ny * 0.65f);
                    c = new Color(c.r + grain * 0.10f, c.g + grain * 0.10f, c.b + grain * 0.12f, 1f);

                    // Segmented architectural brackets & center crest
                    if (x % 42 <= 1) c = Color.Lerp(c, darkEdge, 0.6f);
                    if (Mathf.Abs(x - w / 2) <= 10 && y >= 14 && y <= 32)
                        c = Color.Lerp(c, trimCol, 0.55f);

                    // Glowing carved underside accent band
                    if (y >= 4 && y <= 7)
                        c = Color.Lerp(c, trimCol, 0.35f);

                    // Bright top chamfer cap
                    if (y >= h - 7)
                        c = Color.Lerp(c, lightCap, 0.45f + ((y - (h - 7)) / 6f) * 0.48f);

                    px[y * w + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply(false, false);
            Sprite spr = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f, 0, SpriteMeshType.FullRect);
            spr.name = key;
            _tileCache[key] = spr;
            return spr;
        }
    }
}
