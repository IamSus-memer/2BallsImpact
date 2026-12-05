using System.Collections.Generic;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Partial CustomGameIcons extension providing distinct procedural icons
    /// for the 5 Elite unlockable weapons/skills and 2 Final Boss exclusive sets.
    /// Detailed custom icon pixel-art for each Elite & Final Boss is upgraded in Steps 7..12.
    /// </summary>
    public static partial class CustomGameIcons
    {
        private static readonly Dictionary<WeaponType, Texture2D> _storyWeaponIcons = new Dictionary<WeaponType, Texture2D>();
        private static readonly Dictionary<WeaponType, Texture2D> _storyWeaponBtnIcons = new Dictionary<WeaponType, Texture2D>();
        private static readonly Dictionary<SkillId, Texture2D> _storySkillIcons = new Dictionary<SkillId, Texture2D>();
        private static readonly Dictionary<SkillId, Texture2D> _storySkillBtnIcons = new Dictionary<SkillId, Texture2D>();

        private static Texture2D GetStoryWeaponBtnIcon(WeaponType type)
        {
            if (_storyWeaponBtnIcons.TryGetValue(type, out Texture2D tex) && tex != null)
                return tex;

            tex = type switch
            {
                WeaponType.WindTome        => CreateWindTomeIcon(20),
                WeaponType.BloodmoonKatana => CreateBloodmoonKatanaIcon(20),
                WeaponType.ForgeHammer     => CreateForgeHammerIcon(20),
                WeaponType.CyberLightblade => CreateCyberLightbladeIcon(20),
                WeaponType.CelestialRing   => CreateCelestialRingIcon(20),
                _                          => CreateStoryEmblemIcon(20, GetStoryWeaponPaletteColor(type), isSkill: false, variant: (int)type)
            };
            _storyWeaponBtnIcons[type] = tex;
            return tex;
        }

        private static Texture2D GetStoryWeaponIcon(WeaponType type)
        {
            if (_storyWeaponIcons.TryGetValue(type, out Texture2D tex) && tex != null)
                return tex;

            tex = type switch
            {
                WeaponType.WindTome        => CreateWindTomeIcon(40),
                WeaponType.BloodmoonKatana => CreateBloodmoonKatanaIcon(40),
                WeaponType.ForgeHammer     => CreateForgeHammerIcon(40),
                WeaponType.CyberLightblade => CreateCyberLightbladeIcon(40),
                WeaponType.CelestialRing   => CreateCelestialRingIcon(40),
                _                          => CreateStoryEmblemIcon(40, GetStoryWeaponPaletteColor(type), isSkill: false, variant: (int)type)
            };
            _storyWeaponIcons[type] = tex;
            return tex;
        }

        private static Texture2D GetStorySkillBtnIcon(SkillId id)
        {
            if (_storySkillBtnIcons.TryGetValue(id, out Texture2D tex) && tex != null)
                return tex;

            tex = id switch
            {
                SkillId.TempestWindCombo => CreateTempestWindSkillIcon(20),
                SkillId.BloodmoonSwords  => CreateBloodmoonSwordsIcon(20),
                SkillId.ForgeQuake       => CreateForgeQuakeIcon(20),
                SkillId.CyberVanguard    => CreateCyberVanguardIcon(20),
                SkillId.WormholeShift    => CreateWormholeShiftIcon(20),
                _                        => CreateStoryEmblemIcon(20, GetStorySkillPaletteColor(id), isSkill: true, variant: (int)id)
            };
            _storySkillBtnIcons[id] = tex;
            return tex;
        }

        private static Texture2D GetStorySkillIcon(SkillId id)
        {
            if (_storySkillIcons.TryGetValue(id, out Texture2D tex) && tex != null)
                return tex;

            tex = id switch
            {
                SkillId.TempestWindCombo => CreateTempestWindSkillIcon(40),
                SkillId.BloodmoonSwords  => CreateBloodmoonSwordsIcon(40),
                SkillId.ForgeQuake       => CreateForgeQuakeIcon(40),
                SkillId.CyberVanguard    => CreateCyberVanguardIcon(40),
                SkillId.WormholeShift    => CreateWormholeShiftIcon(40),
                _                        => CreateStoryEmblemIcon(40, GetStorySkillPaletteColor(id), isSkill: true, variant: (int)id)
            };
            _storySkillIcons[id] = tex;
            return tex;
        }

        private static Color GetStoryWeaponPaletteColor(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.WindTome:         return new Color(0.30f, 0.94f, 0.90f);
                case WeaponType.BloodmoonKatana:  return new Color(0.92f, 0.16f, 0.24f);
                case WeaponType.ForgeHammer:      return new Color(1.00f, 0.48f, 0.14f);
                case WeaponType.CyberLightblade:  return new Color(0.14f, 0.88f, 1.00f);
                case WeaponType.CelestialRing:    return new Color(0.76f, 0.46f, 1.00f);
                case WeaponType.BossScepterBlade: return new Color(1.00f, 0.84f, 0.24f);
                case WeaponType.BossVoidScythe:   return new Color(0.84f, 0.20f, 0.96f);
                default:                          return Color.white;
            }
        }

        private static Color GetStorySkillPaletteColor(SkillId id)
        {
            switch (id)
            {
                case SkillId.TempestWindCombo:   return new Color(0.32f, 0.96f, 0.88f);
                case SkillId.BloodmoonSwords:    return new Color(0.95f, 0.18f, 0.28f);
                case SkillId.ForgeQuake:         return new Color(1.00f, 0.50f, 0.14f);
                case SkillId.CyberVanguard:      return new Color(0.16f, 0.90f, 1.00f);
                case SkillId.WormholeShift:      return new Color(0.74f, 0.46f, 1.00f);
                case SkillId.ImperialSwordArray:    return new Color(1.00f, 0.86f, 0.26f);
                case SkillId.SovereignJudgmentBeam: return new Color(1.00f, 0.56f, 0.18f);
                case SkillId.VoidEclipseDomain:     return new Color(0.86f, 0.18f, 0.96f);
                case SkillId.ChaosRiftCataclysm:    return new Color(0.95f, 0.14f, 0.45f);
                default:                         return Color.white;
            }
        }

        private static Texture2D CreateStoryEmblemIcon(int size, Color accent, bool isSkill, int variant)
        {
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.44f;
            float innerR = size * 0.28f;
            Color bright = Color.Lerp(accent, Color.white, 0.55f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float d = p.magnitude;
                    float ax = Mathf.Abs(p.x);
                    float ay = Mathf.Abs(p.y);

                    if (isSkill)
                    {
                        // Glowing skill crest: ring + 4-point star core
                        if (Mathf.Abs(d - outerR * 0.84f) <= size * 0.08f)
                        {
                            tex.SetPixel(x, y, accent);
                        }
                        else if ((ax + ay) <= innerR * 1.15f && (ax <= size * 0.09f || ay <= size * 0.09f || d <= innerR * 0.55f))
                        {
                            tex.SetPixel(x, y, bright);
                        }
                    }
                    else
                    {
                        // Distinct diagonal weapon slash / emblem
                        float diag = Mathf.Abs(p.x - p.y);
                        float antiDiag = Mathf.Abs(p.x + p.y);
                        if (d <= outerR && diag <= size * 0.10f)
                        {
                            tex.SetPixel(x, y, bright);
                        }
                        else if (d <= innerR * 0.85f && antiDiag <= size * 0.08f)
                        {
                            tex.SetPixel(x, y, accent);
                        }
                        else if (Mathf.Abs(d - outerR * 0.90f) <= size * 0.06f && (variant % 2 == 0))
                        {
                            tex.SetPixel(x, y, new Color(accent.r, accent.g, accent.b, 0.72f));
                        }
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        // Elite 1 Weapon Icon: Open Jade-Gold Wind Tome + Cyan Swirl
        private static Texture2D CreateWindTomeIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color jade = new Color(0.22f, 0.86f, 0.90f, 1f);
            Color ivory = new Color(0.95f, 0.99f, 1f, 1f);
            Color gold = new Color(1f, 0.90f, 0.56f, 1f);
            Color wind = new Color(0.62f, 0.97f, 1f, 0.95f);

            float cx = size * 0.5f;
            float cy = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Open book wings (tilted slightly upward outward)
                    float wingY = ny - Mathf.Abs(nx) * 0.16f;
                    bool inCover = Mathf.Abs(nx) <= 0.78f && wingY >= -0.44f && wingY <= 0.40f;
                    bool inPages = Mathf.Abs(nx) <= 0.66f && Mathf.Abs(nx) >= 0.08f && wingY >= -0.32f && wingY <= 0.32f;
                    bool inSpine = Mathf.Abs(nx) < 0.10f && wingY >= -0.44f && wingY <= 0.40f;

                    if (inSpine)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                    else if (inPages)
                    {
                        tex.SetPixel(x, y, ivory);
                    }
                    else if (inCover)
                    {
                        tex.SetPixel(x, y, jade);
                    }

                    // Swirling wind arc above the open tome
                    float distTop = Vector2.Distance(new Vector2(nx, ny - 0.52f), Vector2.zero);
                    if (Mathf.Abs(distTop - 0.34f) <= 0.09f && ny > 0.32f)
                    {
                        tex.SetPixel(x, y, wind);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 1 Skill Icon (Bích Thủy Cuồng Phong): Emerald Cyclone Funnel + White Wind Slash
        private static Texture2D CreateTempestWindSkillIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color jade = new Color(0.26f, 0.92f, 0.94f, 1f);
            Color bright = new Color(0.86f, 1f, 1f, 1f);
            Color gold = new Color(1f, 0.91f, 0.60f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Tornado cone bands (wider at top, narrow at bottom)
                    float coneHalfW = Mathf.Lerp(0.14f, 0.78f, (ny + 0.85f) / 1.7f);
                    float sway = Mathf.Sin(ny * 7.5f) * 0.12f;
                    bool inCone = ny >= -0.82f && ny <= 0.82f && Mathf.Abs(nx - sway) <= coneHalfW;
                    float band = Mathf.Sin(ny * 16f + nx * 3f);

                    if (inCone && band > -0.15f)
                    {
                        tex.SetPixel(x, y, band > 0.55f ? bright : jade);
                    }

                    // Diagonal golden-white slash cutting through cyclone
                    if (Mathf.Abs(nx - ny * 0.85f) <= 0.11f && Mathf.Abs(nx) <= 0.78f && Mathf.Abs(ny) <= 0.78f)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 2 Weapon Icon: Crimson Bloodmoon Crescent + Katana Blade
        private static Texture2D CreateBloodmoonKatanaIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color blood = new Color(0.68f, 0.04f, 0.08f, 1f);
            Color brightRed = new Color(1f, 0.28f, 0.30f, 1f);
            Color dark = new Color(0.14f, 0.04f, 0.06f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Bloodmoon crescent background
                    float dMoon = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.1f, 0.08f));
                    float dCut = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.16f, 0.22f));
                    if (dMoon <= 0.72f && dCut >= 0.56f)
                    {
                        tex.SetPixel(x, y, blood);
                    }

                    // Diagonal Katana cutting across
                    float diag = Mathf.Abs(nx - ny);
                    if (diag <= 0.12f && nx >= -0.78f && nx <= 0.82f)
                    {
                        tex.SetPixel(x, y, nx < -0.35f ? dark : brightRed);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 2 Skill Icon (Huyết Nguyệt Tứ Kiếm): 4 Crimson Floating Blades Converging
        private static Texture2D CreateBloodmoonSwordsIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color blood = new Color(0.65f, 0.04f, 0.08f, 1f);
            Color bright = new Color(1f, 0.36f, 0.34f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float[] bladeY = { -0.56f, -0.18f, 0.18f, 0.56f };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (Mathf.Abs(d - 0.80f) <= 0.08f)
                    {
                        tex.SetPixel(x, y, blood);
                    }

                    for (int i = 0; i < 4; i++)
                    {
                        float slope = -bladeY[i] * 0.25f;
                        float targetY = bladeY[i] + nx * slope;
                        if (Mathf.Abs(ny - targetY) <= 0.09f && nx >= -0.68f && nx <= 0.74f)
                        {
                            tex.SetPixel(x, y, nx > 0.25f ? bright : blood);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 3 Weapon Icon: Heavy Basalt Forge Hammer with Molten Orange-Gold Thermal Core
        private static Texture2D CreateForgeHammerIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color basalt = new Color(0.22f, 0.19f, 0.18f, 1f);
            Color molten = new Color(1.00f, 0.37f, 0.10f, 1f);
            Color gold = new Color(0.98f, 0.78f, 0.18f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Vertical handle
                    if (Mathf.Abs(nx) <= 0.12f && ny >= -0.84f && ny <= 0.25f)
                    {
                        tex.SetPixel(x, y, ny < -0.52f ? gold : basalt);
                    }
                    // Massive hammerhead at top
                    if (Mathf.Abs(nx) <= 0.72f && ny >= 0.14f && ny <= 0.76f)
                    {
                        float dCore = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.45f));
                        if (dCore <= 0.22f)
                            tex.SetPixel(x, y, gold);
                        else if (dCore <= 0.38f || Mathf.Abs(nx) > 0.56f)
                            tex.SetPixel(x, y, molten);
                        else
                            tex.SetPixel(x, y, basalt);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 3 Skill Icon (Cổ Nham Liệt Địa): Volcanic Ground Rupture & Molten Shockwave
        private static Texture2D CreateForgeQuakeIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color lava = new Color(1.00f, 0.38f, 0.10f, 1f);
            Color gold = new Color(1.00f, 0.82f, 0.22f, 1f);
            Color dark = new Color(0.32f, 0.10f, 0.08f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Ground molten pool ellipse at bottom
                    float ell = (nx * nx) / (0.82f * 0.82f) + ((ny + 0.42f) * (ny + 0.42f)) / (0.34f * 0.34f);
                    if (ell <= 1f)
                    {
                        tex.SetPixel(x, y, ell <= 0.45f ? gold : lava);
                    }
                    // Erupting central fissure & lava spikes upward
                    if (ny >= -0.35f && ny <= 0.78f)
                    {
                        float halfW = Mathf.Lerp(0.34f, 0.06f, (ny + 0.35f) / 1.13f);
                        float jag = Mathf.Sin(ny * 18f) * 0.08f;
                        if (Mathf.Abs(nx - jag) <= halfW)
                        {
                            tex.SetPixel(x, y, Mathf.Abs(nx - jag) <= halfW * 0.45f ? gold : lava);
                        }
                        else if (Mathf.Abs(Mathf.Abs(nx) - 0.52f) <= 0.09f && ny <= 0.42f)
                        {
                            tex.SetPixel(x, y, dark);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 4 Weapon Icon: Neon Cyan Modular Cyber Lightblade + Titanium Hilt
        private static Texture2D CreateCyberLightbladeIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color cyan = new Color(0.00f, 0.90f, 1.00f, 1f);
            Color elecWhite = new Color(0.92f, 0.99f, 1.00f, 1f);
            Color steel = new Color(0.18f, 0.24f, 0.32f, 1f);
            Color purple = new Color(0.45f, 0.38f, 0.96f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    float diag = Mathf.Abs(nx - ny);
                    float along = (nx + ny) * 0.5f;
                    if (along >= -0.82f && along <= 0.84f)
                    {
                        if (along < -0.32f && diag <= 0.14f)
                        {
                            tex.SetPixel(x, y, steel);
                        }
                        else if (Mathf.Abs(along + 0.30f) <= 0.08f && diag <= 0.32f)
                        {
                            tex.SetPixel(x, y, purple);
                        }
                        else if (along >= -0.25f && diag <= 0.16f)
                        {
                            tex.SetPixel(x, y, diag <= 0.06f ? elecWhite : cyan);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 4 Skill Icon (Cận Vệ Quang Tử): Twin Flanking Drones + Radar Reticle
        private static Texture2D CreateCyberVanguardIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color cyan = new Color(0.00f, 0.90f, 1.00f, 1f);
            Color purple = new Color(0.48f, 0.40f, 0.96f, 1f);
            Color white = new Color(0.92f, 0.99f, 1.00f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    // Central target reticle
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (Mathf.Abs(d - 0.36f) <= 0.08f)
                    {
                        tex.SetPixel(x, y, purple);
                    }
                    else if (d <= 0.14f)
                    {
                        tex.SetPixel(x, y, white);
                    }

                    // Left & Right flanking drone chevrons
                    float dLeft = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.62f, 0.32f));
                    float dRight = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.62f, 0.32f));
                    if (dLeft <= 0.24f || dRight <= 0.24f)
                    {
                        tex.SetPixel(x, y, (dLeft <= 0.10f || dRight <= 0.10f) ? white : cyan);
                    }

                    // Diagonal converging pincer laser beams
                    if (ny >= -0.08f && ny <= 0.34f && Mathf.Abs(Mathf.Abs(nx) - (ny * 1.8f + 0.05f)) <= 0.08f)
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 5 Weapon Icon: Concentric Golden-Ice Celestial Ring + Star Core
        private static Texture2D CreateCelestialRingIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color gold = new Color(0.96f, 0.74f, 0.26f, 1f);
            Color ice = new Color(0.62f, 0.86f, 1.00f, 1f);
            Color white = new Color(0.95f, 0.98f, 1.00f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);

                    if (Mathf.Abs(d - 0.78f) <= 0.10f)
                        tex.SetPixel(x, y, gold);
                    else if (Mathf.Abs(d - 0.48f) <= 0.08f)
                        tex.SetPixel(x, y, ice);
                    else if (Mathf.Abs(nx) + Mathf.Abs(ny) <= 0.24f)
                        tex.SetPixel(x, y, white);
                }
            }
            tex.Apply();
            return tex;
        }

        // Elite 5 Skill Icon (Tinh Không Lỗ Sâu): Dual Cosmic Wormhole Portals + Warp Arc
        private static Texture2D CreateWormholeShiftIcon(int size)
        {
            Texture2D tex = NewTex(size, size);
            Color voidBlack = new Color(0.05f, 0.06f, 0.14f, 1f);
            Color starBlue = new Color(0.62f, 0.88f, 1.00f, 1f);
            Color violet = new Color(0.68f, 0.44f, 1.00f, 1f);
            Color gold = new Color(0.98f, 0.78f, 0.30f, 1f);

            float cx = size * 0.5f;
            float cy = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - cx) / (size * 0.5f);
                    float ny = (y - cy) / (size * 0.5f);

                    float d1 = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.46f, -0.20f));
                    float d2 = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.46f, 0.22f));

                    if (d1 <= 0.34f || d2 <= 0.34f)
                    {
                        float dMin = Mathf.Min(d1, d2);
                        if (dMin >= 0.22f) tex.SetPixel(x, y, starBlue);
                        else if (dMin >= 0.14f) tex.SetPixel(x, y, violet);
                        else tex.SetPixel(x, y, voidBlack);
                    }
                    else if (Mathf.Abs(ny - (nx * 0.46f)) <= 0.09f && Mathf.Abs(nx) <= 0.40f)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
