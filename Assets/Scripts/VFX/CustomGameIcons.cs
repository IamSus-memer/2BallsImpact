using System;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.VFX
{
    public static partial class CustomGameIcons
    {
        private static Texture2D _onlineLogo;
        private static Texture2D _offlineLogo;
        private static Texture2D _guideLogo;

        private static Texture2D _unarmedIcon;
        private static Texture2D _katanaIcon;
        private static Texture2D _spearIcon;
        private static Texture2D _rangedIcon;

        private static Texture2D _skillBlink;
        private static Texture2D _skillSurge;
        private static Texture2D _skillSpin;
        private static Texture2D _skillMeteor;
        private static Texture2D _skillCounter;
        private static Texture2D _skillLaser;

        private static Texture2D _crownIcon;
        private static Texture2D _joinIcon;
        private static Texture2D _serverIcon;
        private static Texture2D _titleBannerTex;

        // Button dedicated icons (20x20)
        private static Texture2D _backIcon;
        private static Texture2D _fightIcon;
        private static Texture2D _playIcon;
        private static Texture2D _pauseIcon;
        private static Texture2D _restartIcon;
        private static Texture2D _settingsIcon;
        private static Texture2D _homeIcon;
        private static Texture2D _closeIcon;
        private static Texture2D _copyIcon;
        private static Texture2D _pasteIcon;
        private static Texture2D _mapIcon;
        private static Texture2D _humanIcon;
        private static Texture2D _botIcon;
        private static Texture2D _skinIcon;
        private static Texture2D _skinClassicBtn;
        private static Texture2D _skinOniBtn;
        private static Texture2D _skinTaijiBtn;
        private static Texture2D _skinCyberBtn;
        private static Texture2D _skinCelestialBtn;
        private static Texture2D _arenaCyberBtn;
        private static Texture2D _arenaTempleBtn;
        private static Texture2D _arenaWaterfallBtn;
        private static Texture2D _arenaVolcanoBtn;
        private static Texture2D _arenaCosmicBtn;

        // Button versions of weapons & skills (20x20)
        private static Texture2D _unarmedBtnIcon;
        private static Texture2D _katanaBtnIcon;
        private static Texture2D _spearBtnIcon;
        private static Texture2D _rangedBtnIcon;

        private static Texture2D _skillBlinkBtn;
        private static Texture2D _skillSurgeBtn;
        private static Texture2D _skillSpinBtn;
        private static Texture2D _skillMeteorBtn;
        private static Texture2D _skillCounterBtn;
        private static Texture2D _skillLaserBtn;

        public static Texture2D OnlineLogo => _onlineLogo ??= CreateOnlineLogo();
        public static Texture2D OfflineLogo => _offlineLogo ??= CreateOfflineLogo();
        public static Texture2D GuideLogo => _guideLogo ??= CreateGuideLogo();

        public static Texture2D UnarmedIcon => _unarmedIcon ??= CreateUnarmedIcon();
        public static Texture2D KatanaIcon => _katanaIcon ??= CreateKatanaIcon();
        public static Texture2D SpearIcon => _spearIcon ??= CreateSpearIcon();
        public static Texture2D RangedIcon => _rangedIcon ??= CreateRangedIcon();

        public static Texture2D SkillBlink => _skillBlink ??= CreateSkillBlink();
        public static Texture2D SkillSurge => _skillSurge ??= CreateSkillSurge();
        public static Texture2D SkillSpin => _skillSpin ??= CreateSkillSpin();
        public static Texture2D SkillMeteor => _skillMeteor ??= CreateSkillMeteor();
        public static Texture2D SkillCounter => _skillCounter ??= CreateSkillCounter();
        public static Texture2D SkillLaser => _skillLaser ??= CreateSkillLaser();

        public static Texture2D CrownIcon => _crownIcon ??= CreateCrownIcon();
        public static Texture2D JoinIcon => _joinIcon ??= CreateJoinIcon();
        public static Texture2D ServerIcon => _serverIcon ??= CreateServerIcon();
        public static Texture2D TitleBannerTex => _titleBannerTex ??= CreateTitleBanner();

        public static Texture2D BackIcon => _backIcon ??= CreateBackIcon();
        public static Texture2D FightIcon => _fightIcon ??= CreateFightIcon();
        public static Texture2D PlayIcon => _playIcon ??= CreatePlayIcon();
        public static Texture2D PauseIcon => _pauseIcon ??= CreatePauseIcon();
        public static Texture2D RestartIcon => _restartIcon ??= CreateRestartIcon();
        public static Texture2D SettingsIcon => _settingsIcon ??= CreateSettingsIcon();
        public static Texture2D HomeIcon => _homeIcon ??= CreateHomeIcon();
        public static Texture2D CloseIcon => _closeIcon ??= CreateCloseIcon();
        public static Texture2D CopyIcon => _copyIcon ??= CreateCopyIcon();
        public static Texture2D PasteIcon => _pasteIcon ??= CreatePasteIcon();
        public static Texture2D MapIcon => _mapIcon ??= CreateMapIcon();
        public static Texture2D HumanIcon => _humanIcon ??= CreateHumanIcon();
        public static Texture2D BotIcon => _botIcon ??= CreateBotIcon();
        public static Texture2D SkinIcon => _skinIcon ??= CreateSkinIcon();

        public static Texture2D GetSkinBtnIcon(SkinType type)
        {
            switch (type)
            {
                case SkinType.Classic:   return _skinClassicBtn ??= CreateSkinClassicBtnIcon();
                case SkinType.Oni:       return _skinOniBtn ??= CreateSkinOniBtnIcon();
                case SkinType.Taiji:     return _skinTaijiBtn ??= CreateSkinTaijiBtnIcon();
                case SkinType.Cyber:     return _skinCyberBtn ??= CreateSkinCyberBtnIcon();
                case SkinType.Celestial: return _skinCelestialBtn ??= CreateSkinCelestialBtnIcon();
                default:                 return SkinIcon;
            }
        }

        public static Texture2D GetArenaBtnIcon(ArenaType type)
        {
            switch (type)
            {
                case ArenaType.CyberCity:       return _arenaCyberBtn ??= CreateArenaCyberBtnIcon();
                case ArenaType.AncientTemple:   return _arenaTempleBtn ??= CreateArenaTempleBtnIcon();
                case ArenaType.MysticWaterfall: return _arenaWaterfallBtn ??= CreateArenaWaterfallBtnIcon();
                case ArenaType.VolcanicCanyon:  return _arenaVolcanoBtn ??= CreateArenaVolcanoBtnIcon();
                case ArenaType.CosmicGalaxy:    return _arenaCosmicBtn ??= CreateArenaCosmicBtnIcon();
                default:                        return MapIcon;
            }
        }

        public static Texture2D GetWeaponBtnIcon(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Unarmed: return _unarmedBtnIcon ??= CreateUnarmedBtnIcon();
                case WeaponType.Katana:  return _katanaBtnIcon ??= CreateKatanaBtnIcon();
                case WeaponType.Spear:   return _spearBtnIcon ??= CreateSpearBtnIcon();
                case WeaponType.Ranged:  return _rangedBtnIcon ??= CreateRangedBtnIcon();
                default: return GetStoryWeaponBtnIcon(type);
            }
        }

        public static Texture2D GetSkillBtnIcon(SkillId id)
        {
            switch (id)
            {
                case SkillId.ShadowStep:     return _skillBlinkBtn ??= CreateSkillBlinkBtn();
                case SkillId.DarkSurge:      return _skillSurgeBtn ??= CreateSkillSurgeBtn();
                case SkillId.CycloneSpin:    return _skillSpinBtn ??= CreateSkillSpinBtn();
                case SkillId.MeteorSlam:     return _skillMeteorBtn ??= CreateSkillMeteorBtn();
                case SkillId.ShadowCounter:  return _skillCounterBtn ??= CreateSkillCounterBtn();
                case SkillId.ExecutionLaser: return _skillLaserBtn ??= CreateSkillLaserBtn();
                default: return GetStorySkillBtnIcon(id);
            }
        }

        public static Texture2D GetWeaponIcon(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Unarmed: return UnarmedIcon;
                case WeaponType.Katana:  return KatanaIcon;
                case WeaponType.Spear:   return SpearIcon;
                case WeaponType.Ranged:  return RangedIcon;
                default: return GetStoryWeaponIcon(type);
            }
        }

        public static Texture2D GetSkillIcon(SkillId id)
        {
            switch (id)
            {
                case SkillId.ShadowStep:     return SkillBlink;
                case SkillId.DarkSurge:      return SkillSurge;
                case SkillId.CycloneSpin:    return SkillSpin;
                case SkillId.MeteorSlam:     return SkillMeteor;
                case SkillId.ShadowCounter:  return SkillCounter;
                case SkillId.ExecutionLaser: return SkillLaser;
                default: return GetStorySkillIcon(id);
            }
        }

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] clear = new Color[w * h];
            for (int i = 0; i < clear.Length; i++) clear[i] = Color.clear;
            tex.SetPixels(clear);
            return tex;
        }

        // 1. ONLINE LOGO (64x64): Glowing Globe + Orbital Ring
        private static Texture2D CreateOnlineLogo()
        {
            int size = 64;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float r = size * 0.36f;

            Color cyanGlow = new Color(0.2f, 0.95f, 1f, 1f);
            Color cyanDim = new Color(0.1f, 0.6f, 0.9f, 0.75f);
            Color ringCol = new Color(1f, 0.9f, 0.3f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float d = p.magnitude;

                    // Globe surface fill & rim
                    if (d <= r)
                    {
                        float rim = Mathf.Pow(d / r, 3.5f);
                        Color fill = Color.Lerp(new Color(0.05f, 0.15f, 0.28f, 0.85f), cyanGlow, rim * 0.9f);

                        // Latitude lines (equator + tropics)
                        float ny = p.y / r;
                        if (Mathf.Abs(ny) < 0.12f || Mathf.Abs(Mathf.Abs(ny) - 0.52f) < 0.10f)
                            fill = Color.Lerp(fill, cyanGlow, 0.8f);

                        // Meridian line (center + curve)
                        float nx = p.x / (Mathf.Sqrt(Mathf.Max(0.01f, r * r - p.y * p.y)));
                        if (Mathf.Abs(nx) < 0.15f || Mathf.Abs(Mathf.Abs(nx) - 0.55f) < 0.12f)
                            fill = Color.Lerp(fill, cyanDim, 0.75f);

                        tex.SetPixel(x, y, fill);
                    }
                    else if (d <= r + 1.8f)
                    {
                        float a = Mathf.Clamp01(1f - (d - r) / 1.8f);
                        tex.SetPixel(x, y, new Color(cyanGlow.r, cyanGlow.g, cyanGlow.b, a));
                    }

                    // Tilted orbital ring
                    float rotX = p.x * 0.92f - p.y * 0.38f;
                    float rotY = p.x * 0.38f + p.y * 0.92f;
                    float ellDist = Mathf.Sqrt((rotX * rotX) / (r * 1.55f * r * 1.55f) + (rotY * rotY) / (r * 0.45f * r * 0.45f));
                    if (Mathf.Abs(ellDist - 1.0f) < 0.09f && (rotY > 0 || d > r * 0.92f))
                    {
                        float ringAlpha = 1f - Mathf.Abs(ellDist - 1.0f) / 0.09f;
                        Color cur = tex.GetPixel(x, y);
                        tex.SetPixel(x, y, Color.Lerp(cur, ringCol, ringAlpha));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 2. OFFLINE LOGO (64x64): Dual Crossed Swords
        private static Texture2D CreateOfflineLogo()
        {
            int size = 64;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color bladeCol = new Color(1f, 0.95f, 0.85f, 1f);
            Color swordEdge = new Color(1f, 0.4f, 0.2f, 1f);
            Color goldGlow = new Color(1f, 0.82f, 0.2f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Sword 1: diagonal along y = x
                    float d1 = Mathf.Abs(p.y - p.x) / 1.414f;
                    float proj1 = (p.x + p.y) / 1.414f;

                    // Sword 2: diagonal along y = -x
                    float d2 = Mathf.Abs(p.y + p.x) / 1.414f;
                    float proj2 = (p.x - p.y) / 1.414f;

                    bool onBlade1 = (d1 <= 2.2f && proj1 > -18f && proj1 < 22f);
                    bool onGuard1 = (Mathf.Abs(proj1 + 10f) <= 1.8f && d1 <= 8.5f);
                    bool onHilt1 = (d1 <= 1.8f && proj1 <= -10f && proj1 > -24f);

                    bool onBlade2 = (d2 <= 2.2f && proj2 > -18f && proj2 < 22f);
                    bool onGuard2 = (Mathf.Abs(proj2 + 10f) <= 1.8f && d2 <= 8.5f);
                    bool onHilt2 = (d2 <= 1.8f && proj2 <= -10f && proj2 > -24f);

                    if (onGuard1 || onGuard2)
                    {
                        tex.SetPixel(x, y, goldGlow);
                    }
                    else if (onBlade1 || onBlade2)
                    {
                        float edgeDist = Mathf.Min(d1, d2);
                        Color b = (edgeDist < 1.0f) ? bladeCol : swordEdge;
                        tex.SetPixel(x, y, b);
                    }
                    else if (onHilt1 || onHilt2)
                    {
                        tex.SetPixel(x, y, new Color(0.35f, 0.15f, 0.1f, 1f));
                    }
                    else
                    {
                        // Center clash flare
                        float cd = p.magnitude;
                        if (cd <= 4.5f)
                        {
                            tex.SetPixel(x, y, Color.Lerp(Color.white, goldGlow, cd / 4.5f));
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 3. GUIDEBOOK LOGO (64x64): Ancient Tome / Scroll with Runes
        private static Texture2D CreateGuideLogo()
        {
            int size = 64;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color goldBorder = new Color(1f, 0.85f, 0.25f, 1f);
            Color pageCol = new Color(0.96f, 0.94f, 0.86f, 0.98f);
            Color spineCol = new Color(0.2f, 0.35f, 0.55f, 1f);
            Color runeCol = new Color(0.15f, 0.55f, 0.9f, 0.85f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Book shape: bounds [-22, 22] in X, [-18, 18] in Y
                    if (Mathf.Abs(p.x) <= 22f && Mathf.Abs(p.y) <= 17f)
                    {
                        // Spine in center
                        if (Mathf.Abs(p.x) <= 2.2f)
                        {
                            tex.SetPixel(x, y, spineCol);
                        }
                        // Outer gold trim
                        else if (Mathf.Abs(p.x) >= 20f || Mathf.Abs(p.y) >= 15f)
                        {
                            tex.SetPixel(x, y, goldBorder);
                        }
                        else
                        {
                            // Page lines (runes)
                            bool isLine = (Mathf.Abs(p.y) % 5.0f < 1.2f) && Mathf.Abs(p.x) > 5f && Mathf.Abs(p.x) < 18f;
                            tex.SetPixel(x, y, isLine ? runeCol : pageCol);
                        }
                    }
                    // Bookmark ribbon
                    else if (p.x > 8f && p.x < 13f && p.y > 17f && p.y < 25f)
                    {
                        tex.SetPixel(x, y, new Color(0.9f, 0.2f, 0.25f, 1f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 4. WEAPON: GAUNTLETS (48x48)
        private static Texture2D CreateUnarmedIcon()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color fistCol = new Color(0.92f, 0.92f, 0.96f, 1f);
            Color metalDark = new Color(0.25f, 0.28f, 0.36f, 1f);
            Color rubyCore = new Color(1f, 0.25f, 0.35f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Main fist block
                    bool inFist = (p.x >= -11f && p.x <= 11f && p.y >= -12f && p.y <= 9f);
                    // 3 Knuckle ridges
                    bool inKnuckle = (p.y > 9f && p.y <= 15f && Mathf.Abs(p.x) <= 10f && (Mathf.Abs(p.x - 6f) <= 2.2f || Mathf.Abs(p.x) <= 2.2f || Mathf.Abs(p.x + 6f) <= 2.2f));

                    if (inKnuckle)
                    {
                        tex.SetPixel(x, y, fistCol);
                    }
                    else if (inFist)
                    {
                        // Glowing energy core in center
                        if (p.magnitude <= 4.5f)
                        {
                            tex.SetPixel(x, y, rubyCore);
                        }
                        else
                        {
                            bool border = (Mathf.Abs(p.x) >= 9f || Mathf.Abs(p.y + 1.5f) >= 9f);
                            tex.SetPixel(x, y, border ? fistCol : metalDark);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 5. WEAPON: KATANA (48x48)
        private static Texture2D CreateKatanaIcon()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color steelLight = new Color(0.95f, 0.98f, 1f, 1f);
            Color steelCyan = new Color(0.25f, 0.9f, 1f, 1f);
            Color goldHilt = new Color(1f, 0.85f, 0.2f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Diagonal curved blade from (-16, -16) to (18, 18)
                    float diag = (p.x - p.y) / 1.414f;
                    float along = (p.x + p.y) / 1.414f;
                    float curve = Mathf.Sin(Mathf.Clamp(along / 20f, -1f, 1f) * 1.5f) * 1.8f;
                    float distFromBlade = Mathf.Abs(diag - curve);

                    if (along >= -6f && along <= 21f && distFromBlade <= 1.8f)
                    {
                        tex.SetPixel(x, y, distFromBlade < 0.8f ? steelLight : steelCyan);
                    }
                    // Tsuba (guard) at along = -7
                    else if (Mathf.Abs(along + 7f) <= 1.4f && Mathf.Abs(diag) <= 5.5f)
                    {
                        tex.SetPixel(x, y, goldHilt);
                    }
                    // Hilt (handle) at along < -7
                    else if (along < -7f && along >= -19f && distFromBlade <= 1.5f)
                    {
                        tex.SetPixel(x, y, new Color(0.85f, 0.25f, 0.2f, 1f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 6. WEAPON: SPEAR (48x48)
        private static Texture2D CreateSpearIcon()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color goldSpear = new Color(1f, 0.88f, 0.25f, 1f);
            Color shaftCol = new Color(0.7f, 0.35f, 0.15f, 1f);
            Color whiteEdge = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Shaft along vertical axis x = 0, y < 4
                    if (Mathf.Abs(p.x) <= 1.4f && p.y <= 4f && p.y >= -21f)
                    {
                        tex.SetPixel(x, y, shaftCol);
                    }
                    // Spearhead: triangle from y = 4 to y = 22
                    else if (p.y > 4f && p.y <= 21f)
                    {
                        float maxHalfW = (21f - p.y) * 0.55f;
                        if (Mathf.Abs(p.x) <= maxHalfW)
                        {
                            tex.SetPixel(x, y, Mathf.Abs(p.x) < 0.8f ? whiteEdge : goldSpear);
                        }
                    }
                    // Winged flukes
                    else if (p.y >= 3f && p.y <= 7f && Mathf.Abs(p.x) <= 7f)
                    {
                        tex.SetPixel(x, y, goldSpear);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 7. WEAPON: RANGED BOW (48x48)
        private static Texture2D CreateRangedIcon()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);

            Color bowWood = new Color(0.35f, 0.85f, 1f, 1f);
            Color stringCol = new Color(0.9f, 0.95f, 1f, 0.9f);
            Color arrowCol = new Color(1f, 0.88f, 0.25f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Bow limb arc: radius ~17, from -17 to +17 in Y, curving to left
                    if (Mathf.Abs(p.y) <= 17f)
                    {
                        float targetX = -12f + (p.y * p.y) * 0.055f;
                        if (Mathf.Abs(p.x - targetX) <= 1.5f)
                        {
                            tex.SetPixel(x, y, bowWood);
                        }
                    }

                    // Bowstring: vertical line from y = -17 to +17 at x = 3, bent to arrow nock
                    float bowstringX = 4f - Mathf.Max(0f, 10f - Mathf.Abs(p.y)) * 0.65f;
                    if (Mathf.Abs(p.y) <= 17f && Mathf.Abs(p.x - bowstringX) <= 0.8f)
                    {
                        tex.SetPixel(x, y, stringCol);
                    }

                    // Arrow horizontal at y = 0, from x = -18 to +17
                    if (Mathf.Abs(p.y) <= 1.1f && p.x >= -18f && p.x <= 16f)
                    {
                        tex.SetPixel(x, y, arrowCol);
                    }
                    // Arrowhead at x = 16
                    else if (p.x > 11f && p.x <= 17f && Mathf.Abs(p.y) <= (17f - p.x) * 0.75f)
                    {
                        tex.SetPixel(x, y, arrowCol);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 8. SKILL 1: BLINK (48x48) - Phantom Dash Trail
        private static Texture2D CreateSkillBlink()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color cyan = new Color(0.2f, 0.92f, 1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Main forward sphere
                    float dHead = (p - new Vector2(8f, 0)).magnitude;
                    if (dHead <= 7f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(Color.white, cyan, dHead / 7f));
                    }
                    // 3 speed trail ghosts
                    for (int g = 1; g <= 3; g++)
                    {
                        float gx = 8f - g * 7.5f;
                        float dg = (p - new Vector2(gx, 0)).magnitude;
                        if (dg <= (7f - g * 1.4f))
                        {
                            Color cur = tex.GetPixel(x, y);
                            tex.SetPixel(x, y, Color.Lerp(cur, cyan * (1f - g * 0.28f), 0.85f));
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 9. SKILL 2: SURGE (48x48) - Lightning Blast / Energy Ball
        private static Texture2D CreateSkillSurge()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color gold = new Color(1f, 0.85f, 0.2f, 1f);
            Color white = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float d = p.magnitude;

                    // Core energy ball
                    if (d <= 8.5f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(white, gold, d / 8.5f));
                    }
                    else if (d <= 14f)
                    {
                        float a = Mathf.Clamp01(1f - (d - 8.5f) / 5.5f);
                        tex.SetPixel(x, y, new Color(gold.r, gold.g, gold.b, a * 0.65f));
                    }

                    // 4 Lightning bolts
                    float angle = Mathf.Atan2(p.y, p.x);
                    for (int b = 0; b < 4; b++)
                    {
                        float targetAngle = b * (Mathf.PI * 0.5f) + 0.35f;
                        float diff = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, targetAngle * Mathf.Rad2Deg));
                        if (diff < 12f && d >= 7f && d <= 19f)
                        {
                            tex.SetPixel(x, y, white);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 10. SKILL 3: CYCLONE SPIN (48x48) - 4-blade Whirlwind Vortex
        private static Texture2D CreateSkillSpin()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color teal = new Color(0.2f, 1f, 0.75f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;
                    float d = p.magnitude;
                    float a = Mathf.Atan2(p.y, p.x);

                    // Spiral arms
                    if (d >= 2.5f && d <= 19f)
                    {
                        float spiral = (a + d * 0.28f) % (Mathf.PI * 0.5f);
                        if (spiral < 0) spiral += Mathf.PI * 0.5f;

                        if (spiral < 0.42f)
                        {
                            float fade = (1f - d / 19f) * 0.95f;
                            tex.SetPixel(x, y, new Color(teal.r, teal.g, teal.b, fade));
                        }
                    }
                    if (d <= 3.5f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 11. SKILL 4: METEOR SLAM (48x48) - Fiery Falling Comet
        private static Texture2D CreateSkillMeteor()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color orange = new Color(1f, 0.45f, 0.15f, 1f);
            Color yellow = new Color(1f, 0.92f, 0.25f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Comet head at (-5, -5)
                    float dHead = (p - new Vector2(-5f, -5f)).magnitude;
                    if (dHead <= 7f)
                    {
                        tex.SetPixel(x, y, Color.Lerp(Color.white, yellow, dHead / 7f));
                    }
                    // Flame tail towards (+15, +15)
                    float alongTail = (p.x + p.y) / 1.414f;
                    float offTail = Mathf.Abs(p.x - p.y) / 1.414f;
                    if (alongTail >= -5f && alongTail <= 22f && offTail <= (22f - alongTail) * 0.38f)
                    {
                        float a = Mathf.Clamp01(1f - alongTail / 22f);
                        Color cur = tex.GetPixel(x, y);
                        tex.SetPixel(x, y, Color.Lerp(cur, orange, a));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 12. SKILL 5: SHADOW COUNTER (48x48) - Hexagonal Shield
        private static Texture2D CreateSkillCounter()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color shieldBlue = new Color(0.25f, 0.75f, 1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Hexagon formula: |x| <= r * cos(30), |x|*sin(30) + |y|*cos(30) <= r * cos(30)
                    float q2x = Mathf.Abs(p.x);
                    float q2y = Mathf.Abs(p.y);
                    float hexD = Mathf.Max(q2x * 0.866025f + q2y * 0.5f, q2y);

                    if (hexD <= 16f)
                    {
                        if (hexD >= 13f)
                        {
                            tex.SetPixel(x, y, Color.white);
                        }
                        else
                        {
                            float inner = hexD / 13f;
                            tex.SetPixel(x, y, Color.Lerp(new Color(0.1f, 0.25f, 0.5f, 0.8f), shieldBlue, inner));
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 13. SKILL 6: EXECUTION LASER (48x48) - Focused Energy Beam
        private static Texture2D CreateSkillLaser()
        {
            int size = 48;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color ruby = new Color(1f, 0.2f, 0.35f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Central horizontal beam
                    float dBeam = Mathf.Abs(p.y);
                    if (dBeam <= 2.2f && Mathf.Abs(p.x) <= 22f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                    else if (dBeam <= 6.5f && Mathf.Abs(p.x) <= 22f)
                    {
                        float a = Mathf.Clamp01(1f - (dBeam - 2.2f) / 4.3f);
                        tex.SetPixel(x, y, new Color(ruby.r, ruby.g, ruby.b, a));
                    }

                    // Crosshair brackets
                    float crossD = p.magnitude;
                    if (Mathf.Abs(crossD - 12f) <= 1.4f && (Mathf.Abs(p.x) > 5f || Mathf.Abs(p.y) > 5f))
                    {
                        tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), Color.white, 0.9f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 14. UI: CROWN (32x32)
        private static Texture2D CreateCrownIcon()
        {
            int size = 32;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color gold = new Color(1f, 0.85f, 0.2f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Base band: y in [-8, -4], |x| <= 11
                    bool inBase = (p.y >= -8f && p.y <= -4f && Mathf.Abs(p.x) <= 11f);

                    // 3 spikes: center peak at (0, 8), left at (-10, 6), right at (10, 6)
                    bool inSpikes = (p.y > -4f && p.y <= 8f && Mathf.Abs(p.x) <= 11f);
                    if (inSpikes)
                    {
                        // Cutout valleys
                        if (p.y > 0f && (Mathf.Abs(p.x - 5f) < 2.5f || Mathf.Abs(p.x + 5f) < 2.5f))
                            inSpikes = false;
                    }

                    if (inBase || inSpikes)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 15. UI: JOIN LINK (32x32)
        private static Texture2D CreateJoinIcon()
        {
            int size = 32;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color cyan = new Color(0.2f, 0.9f, 1f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // Link 1: circle at (-4, -4)
                    float d1 = (p - new Vector2(-4f, -4f)).magnitude;
                    bool ring1 = (Mathf.Abs(d1 - 6f) <= 1.8f);

                    // Link 2: circle at (4, 4)
                    float d2 = (p - new Vector2(4f, 4f)).magnitude;
                    bool ring2 = (Mathf.Abs(d2 - 6f) <= 1.8f);

                    if (ring1 || ring2)
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 16. UI: SERVER (32x32)
        private static Texture2D CreateServerIcon()
        {
            int size = 32;
            Texture2D tex = NewTex(size, size);
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            Color metal = new Color(0.85f, 0.88f, 0.95f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - c;

                    // 3 horizontal rack tiers
                    bool inRack = (Mathf.Abs(p.x) <= 11f && Mathf.Abs(p.y) <= 11f);
                    bool tierGap = (Mathf.Abs(p.y + 4f) < 1.2f || Mathf.Abs(p.y - 4f) < 1.2f);

                    if (inRack)
                    {
                        if (tierGap)
                        {
                            tex.SetPixel(x, y, new Color(0.08f, 0.1f, 0.15f, 1f));
                        }
                        else
                        {
                            // Green LED indicator on left
                            if (p.x <= -7f && p.x >= -9f && (Mathf.Abs(p.y) < 2f || Mathf.Abs(p.y + 7.5f) < 2f || Mathf.Abs(p.y - 7.5f) < 2f))
                            {
                                tex.SetPixel(x, y, new Color(0.2f, 1f, 0.4f, 1f));
                            }
                            else
                            {
                                tex.SetPixel(x, y, metal);
                            }
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // 17. GRAND TITLE BANNER BACKDROP (512x128)
        private static Texture2D CreateTitleBanner()
        {
            int w = 512;
            int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            Color darkPlate = new Color(0.04f, 0.06f, 0.10f, 0.95f);
            Color goldRim = new Color(1f, 0.85f, 0.25f, 1f);
            Color cyanRim = new Color(0.2f, 0.9f, 1f, 0.85f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    float ny = (float)y / h;

                    // Chamfer corners
                    float cornerCut = 18f;
                    bool inCorner = (x < cornerCut && y < cornerCut && (cornerCut - x) + (cornerCut - y) > cornerCut) ||
                                    (x > w - cornerCut && y < cornerCut && (x - (w - cornerCut)) + (cornerCut - y) > cornerCut) ||
                                    (x < cornerCut && y > h - cornerCut && (cornerCut - x) + (y - (h - cornerCut)) > cornerCut) ||
                                    (x > w - cornerCut && y > h - cornerCut && (x - (w - cornerCut)) + (y - (h - cornerCut)) > cornerCut);

                    if (inCorner)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Double border line
                    bool isBorder = (x <= 3 || x >= w - 4 || y <= 3 || y >= h - 4);
                    bool isInnerBorder = (x == 6 || x == w - 7 || y == 6 || y == h - 7);

                    if (isBorder)
                    {
                        tex.SetPixel(x, y, Color.Lerp(goldRim, cyanRim, nx));
                    }
                    else if (isInnerBorder)
                    {
                        tex.SetPixel(x, y, new Color(goldRim.r, goldRim.g, goldRim.b, 0.45f));
                    }
                    else
                    {
                        // Radial glow in center
                        float dx = (nx - 0.5f) * 2f;
                        float dy = (ny - 0.5f) * 2f;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float glow = Mathf.Clamp01(1f - dist * 0.75f);
                        Color fill = Color.Lerp(darkPlate, new Color(0.08f, 0.14f, 0.24f, 0.98f), glow);
                        tex.SetPixel(x, y, fill);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // --- BUTTON DEDICATED ICONS (20x20) ---
        private static Texture2D CreateBackIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color col = new Color(0.35f, 0.95f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dy = Mathf.Abs(y - 10f);
                    float targetX = 6f + dy * 1.15f;
                    if (Mathf.Abs(x - targetX) <= 1.4f && y >= 3 && y <= 17)
                    {
                        tex.SetPixel(x, y, col);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateFightIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color orange = new Color(1f, 0.5f, 0.15f, 1f);
            Color yellow = new Color(1f, 0.92f, 0.3f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = Mathf.Abs((y - 10f) - (x - 10f)) / 1.414f;
                    float d2 = Mathf.Abs((y - 10f) + (x - 10f)) / 1.414f;
                    if ((d1 <= 1.25f || d2 <= 1.25f) && Mathf.Abs(x - 10f) <= 7f && Mathf.Abs(y - 10f) <= 7f)
                    {
                        tex.SetPixel(x, y, (d1 <= 0.6f || d2 <= 0.6f) ? yellow : orange);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePlayIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color green = new Color(0.2f, 0.95f, 0.45f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float halfH = (x - 4f) * 0.6f;
                    if (x >= 5 && x <= 16 && Mathf.Abs(y - 10f) <= halfH)
                    {
                        tex.SetPixel(x, y, green);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePauseIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color gold = new Color(1f, 0.85f, 0.25f, 1f);
            for (int y = 3; y <= 16; y++)
            {
                for (int x = 5; x <= 8; x++) tex.SetPixel(x, y, gold);
                for (int x = 12; x <= 15; x++) tex.SetPixel(x, y, gold);
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRestartIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color cyan = new Color(0.3f, 0.85f, 1f, 1f);
            Vector2 c = new Vector2(10f, 10f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude;
                    bool onRing = (d >= 4.5f && d <= 7.2f);
                    float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    if (onRing && (angle < 45f || angle > 115f))
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                    if (x >= 8 && x <= 14 && y >= 13 && y <= 17 && (x - 8) >= (y - 13))
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSettingsIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color orange = new Color(1f, 0.65f, 0.2f, 1f);
            Vector2 c = new Vector2(10f, 10f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude;
                    float angle = Mathf.Atan2(p.y, p.x);
                    float teeth = Mathf.Sin(angle * 6f);
                    float maxR = 6.8f + (teeth > 0.3f ? 1.5f : 0f);
                    if (d >= 2.5f && d <= maxR)
                    {
                        tex.SetPixel(x, y, orange);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHomeIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color red = new Color(1f, 0.45f, 0.35f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float roofH = 17f - Mathf.Abs(x - 10f);
                    bool onRoof = (y <= roofH && y >= 10 && Mathf.Abs(x - 10f) <= 7);
                    bool onBase = (x >= 5 && x <= 15 && y >= 3 && y <= 10);
                    bool inDoor = (x >= 8 && x <= 12 && y >= 3 && y <= 7);
                    if ((onRoof || onBase) && !inDoor)
                    {
                        tex.SetPixel(x, y, red);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCloseIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color red = new Color(1f, 0.35f, 0.35f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = Mathf.Abs((y - 10f) - (x - 10f)) / 1.414f;
                    float d2 = Mathf.Abs((y - 10f) + (x - 10f)) / 1.414f;
                    if ((d1 <= 1.35f || d2 <= 1.35f) && Mathf.Abs(x - 10f) <= 6f && Mathf.Abs(y - 10f) <= 6f)
                    {
                        tex.SetPixel(x, y, red);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateCopyIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color blue = new Color(0.4f, 0.8f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool b1 = ((x == 4 || x == 12) && y >= 7 && y <= 16) || ((y == 7 || y == 16) && x >= 4 && x <= 12);
                    bool f1 = (x >= 8 && x <= 16 && y >= 3 && y <= 12);
                    bool fInner = (x >= 9 && x <= 15 && y >= 4 && y <= 11);
                    if (b1 || (f1 && !fInner) || (f1 && (y == 8 || y == 6) && x >= 10 && x <= 14))
                    {
                        tex.SetPixel(x, y, blue);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreatePasteIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color cream = new Color(0.92f, 0.94f, 0.98f, 1f);
            Color gold = new Color(1f, 0.85f, 0.3f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x >= 8 && x <= 12 && y >= 15 && y <= 18)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                    else if (x >= 4 && x <= 16 && y >= 2 && y <= 15)
                    {
                        bool isBorder = (x <= 5 || x >= 15 || y <= 3 || y >= 14);
                        tex.SetPixel(x, y, isBorder ? gold : cream);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateMapIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color cyan = new Color(0.35f, 0.95f, 1f, 1f);
            Color purple = new Color(0.7f, 0.4f, 1f, 1f);
            Vector2 c = new Vector2(10f, 10f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude;
                    if (Mathf.Abs(d - 7.5f) <= 1.2f)
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                    else if ((Mathf.Abs(p.x) + Mathf.Abs(p.y)) <= 3.5f)
                    {
                        tex.SetPixel(x, y, purple);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHumanIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color green = new Color(0.25f, 0.95f, 0.5f, 1f);
            Vector2 cHead = new Vector2(10f, 13.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dHead = (new Vector2(x, y) - cHead).magnitude;
                    if (dHead <= 3.2f)
                    {
                        tex.SetPixel(x, y, green);
                    }
                    else if (y >= 3 && y <= 8 && Mathf.Abs(x - 10f) <= (8f - (y - 3) * 0.8f))
                    {
                        tex.SetPixel(x, y, green);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateBotIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color violet = new Color(0.85f, 0.5f, 1f, 1f);
            Color eyeGlow = new Color(0.2f, 1f, 0.9f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x == 10 && y >= 14 && y <= 17) tex.SetPixel(x, y, violet);
                    if (Mathf.Abs(x - 10) <= 1 && y == 17) tex.SetPixel(x, y, eyeGlow);
                    if (x >= 5 && x <= 15 && y >= 4 && y <= 13)
                    {
                        if (y >= 8 && y <= 9 && x >= 7 && x <= 13)
                        {
                            tex.SetPixel(x, y, eyeGlow);
                        }
                        else
                        {
                            tex.SetPixel(x, y, violet);
                        }
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkinIcon()
        {
            return CreateSkinClassicBtnIcon();
        }

        private static Texture2D CreateSkinClassicBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color hood = new Color(0.18f, 0.24f, 0.34f, 1f);
            Color rim = new Color(0.45f, 0.78f, 1f, 1f);
            Color band = new Color(0.95f, 0.96f, 1f, 1f);
            Color eye = new Color(0.25f, 0.96f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 8.5f;
                    float dy = y - 10f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 6.2f)
                    {
                        tex.SetPixel(x, y, d >= 5.2f ? rim : hood);
                    }
                    if (y >= 11 && y <= 13 && d <= 6.3f)
                    {
                        tex.SetPixel(x, y, band);
                    }
                    if ((x >= 14 && x <= 18 && y == 13) || (x >= 15 && x <= 18 && y == 10))
                    {
                        tex.SetPixel(x, y, band);
                    }
                    if (y == 9 && (x == 6 || x == 7 || x == 10 || x == 11))
                    {
                        tex.SetPixel(x, y, eye);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkinOniBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color mask = new Color(0.86f, 0.16f, 0.20f, 1f);
            Color darkMask = new Color(0.48f, 0.07f, 0.10f, 1f);
            Color horn = new Color(1f, 0.88f, 0.55f, 1f);
            Color eye = new Color(1f, 0.94f, 0.25f, 1f);
            Color fang = Color.white;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - 9.5f) / 6.2f;
                    float dy = (y - 8.2f) / 6.2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 1.0f)
                    {
                        tex.SetPixel(x, y, d > 0.82f ? darkMask : mask);
                    }
                    if (y >= 13 && y <= 18)
                    {
                        int offset = y - 13;
                        if (Mathf.Abs(x - (5 - offset * 0.35f)) <= 1.15f || Mathf.Abs(x - (14 + offset * 0.35f)) <= 1.15f)
                        {
                            tex.SetPixel(x, y, horn);
                        }
                    }
                    if ((y == 9 && (x == 6 || x == 7 || x == 12 || x == 13)) || (y == 10 && (x == 5 || x == 6 || x == 13 || x == 14)))
                    {
                        tex.SetPixel(x, y, eye);
                    }
                    if (y >= 4 && y <= 6 && (x == 7 || x == 12))
                    {
                        tex.SetPixel(x, y, fang);
                    }
                    if (y == 5 && x >= 8 && x <= 11)
                    {
                        tex.SetPixel(x, y, darkMask);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkinTaijiBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color yang = new Color(0.96f, 0.97f, 1f, 1f);
            Color yin = new Color(0.11f, 0.13f, 0.18f, 1f);
            Color rim = new Color(0.95f, 0.80f, 0.32f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 9.5f;
                    float dy = y - 9.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 8.2f) continue;
                    if (d >= 7.1f)
                    {
                        tex.SetPixel(x, y, rim);
                        continue;
                    }

                    bool isWhite = dx < 0f;
                    float dTop = Mathf.Sqrt(dx * dx + (dy - 3.5f) * (dy - 3.5f));
                    float dBot = Mathf.Sqrt(dx * dx + (dy + 3.5f) * (dy + 3.5f));
                    if (dTop <= 3.5f) isWhite = true;
                    if (dBot <= 3.5f) isWhite = false;
                    if (dTop <= 1.35f) isWhite = false;
                    if (dBot <= 1.35f) isWhite = true;
                    tex.SetPixel(x, y, isWhite ? yang : yin);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkinCyberBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color steel = new Color(0.24f, 0.30f, 0.42f, 1f);
            Color dark = new Color(0.12f, 0.16f, 0.24f, 1f);
            Color visor = new Color(0.12f, 0.96f, 1f, 1f);
            Color led = new Color(1f, 0.24f, 0.62f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x >= 3 && x <= 16 && y >= 4 && y <= 15)
                    {
                        if ((x == 3 || x == 16) && (y == 4 || y == 15)) continue;
                        tex.SetPixel(x, y, (x == 3 || x == 16 || y == 4 || y == 15) ? dark : steel);
                    }
                    if (x >= 4 && x <= 15 && y >= 9 && y <= 11)
                    {
                        tex.SetPixel(x, y, visor);
                    }
                    if (y >= 16 && y <= 18 && (x == 9 || x == 10))
                    {
                        tex.SetPixel(x, y, led);
                    }
                    if (y == 6 && x >= 7 && x <= 12)
                    {
                        tex.SetPixel(x, y, dark);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkinCelestialBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color gold = new Color(1f, 0.84f, 0.24f, 1f);
            Color bright = new Color(1f, 0.97f, 0.72f, 1f);
            Color gem = new Color(0.32f, 0.94f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hx = (x - 9.5f) / 6.5f;
                    float hy = (y - 16.0f) / 1.9f;
                    float hd = Mathf.Sqrt(hx * hx + hy * hy);
                    if (hd >= 0.65f && hd <= 1.05f)
                    {
                        tex.SetPixel(x, y, bright);
                    }

                    if (y >= 4 && y <= 8 && x >= 3 && x <= 16)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                    if (y >= 9 && y <= 13)
                    {
                        int h = y - 8;
                        if (Mathf.Abs(x - 9.5f) <= Mathf.Max(0.6f, 2.6f - h * 0.45f))
                        {
                            tex.SetPixel(x, y, y >= 12 ? bright : gold);
                        }
                        if (y <= 11 && (Mathf.Abs(x - 4.5f) <= Mathf.Max(0.6f, 2.0f - h * 0.45f) || Mathf.Abs(x - 14.5f) <= Mathf.Max(0.6f, 2.0f - h * 0.45f)))
                        {
                            tex.SetPixel(x, y, gold);
                        }
                    }
                    if (y >= 6 && y <= 8 && (x == 9 || x == 10))
                    {
                        tex.SetPixel(x, y, gem);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArenaCyberBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color towerDark = new Color(0.14f, 0.22f, 0.36f, 1f);
            Color towerMid = new Color(0.20f, 0.32f, 0.48f, 1f);
            Color neonCyan = new Color(0.10f, 0.96f, 1f, 1f);
            Color neonPink = new Color(1f, 0.26f, 0.64f, 1f);
            Color winGold = new Color(1f, 0.88f, 0.32f, 1f);
            for (int y = 2; y <= 17; y++)
            {
                for (int x = 2; x <= 17; x++)
                {
                    if (x >= 2 && x <= 6 && y <= 12)
                    {
                        tex.SetPixel(x, y, y == 12 ? neonCyan : towerDark);
                    }
                    if (x >= 7 && x <= 12 && y <= 16)
                    {
                        tex.SetPixel(x, y, y == 16 ? neonCyan : towerMid);
                    }
                    if (x >= 13 && x <= 17 && y <= 13)
                    {
                        tex.SetPixel(x, y, y == 13 ? neonPink : towerDark);
                    }
                }
            }
            for (int y = 4; y <= 14; y += 3)
            {
                tex.SetPixel(8, y, neonCyan);
                tex.SetPixel(11, y, winGold);
            }
            for (int y = 4; y <= 10; y += 3)
            {
                tex.SetPixel(4, y, neonPink);
                tex.SetPixel(15, y, neonCyan);
            }
            for (int x = 2; x <= 17; x++) tex.SetPixel(x, 2, neonCyan);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArenaTempleBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color moon = new Color(0.95f, 0.26f, 0.20f, 1f);
            Color roof = new Color(0.86f, 0.20f, 0.16f, 1f);
            Color wall = new Color(0.32f, 0.08f, 0.10f, 1f);
            Color gold = new Color(1f, 0.84f, 0.30f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 10f;
                    float dy = y - 12.5f;
                    if (Mathf.Sqrt(dx * dx + dy * dy) <= 5.4f)
                    {
                        tex.SetPixel(x, y, moon);
                    }
                }
            }
            for (int y = 2; y <= 7; y++)
            {
                for (int x = 5; x <= 14; x++)
                {
                    tex.SetPixel(x, y, (x >= 8 && x <= 11 && y >= 3 && y <= 6) ? gold : wall);
                }
            }
            for (int x = 2; x <= 17; x++)
            {
                int lift = (x <= 4 || x >= 15) ? 1 : 0;
                tex.SetPixel(x, 8 + lift, roof);
                if (x >= 4 && x <= 15) tex.SetPixel(x, 9, roof);
            }
            for (int y = 10; y <= 12; y++)
            {
                for (int x = 7; x <= 12; x++)
                {
                    tex.SetPixel(x, y, (x >= 9 && x <= 10 && y == 11) ? gold : wall);
                }
            }
            for (int x = 4; x <= 15; x++)
            {
                int lift = (x <= 5 || x >= 14) ? 1 : 0;
                tex.SetPixel(x, 13 + lift, roof);
                if (x >= 6 && x <= 13) tex.SetPixel(x, 14, roof);
            }
            tex.SetPixel(9, 15, gold);
            tex.SetPixel(10, 15, gold);
            tex.SetPixel(9, 16, gold);
            tex.SetPixel(10, 16, gold);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArenaWaterfallBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color deepWater = new Color(0.10f, 0.56f, 0.66f, 1f);
            Color brightWater = new Color(0.45f, 0.94f, 0.96f, 1f);
            Color foam = new Color(0.92f, 0.99f, 1f, 1f);
            Color bamboo = new Color(0.24f, 0.78f, 0.42f, 1f);
            for (int y = 2; y <= 5; y++)
            {
                for (int x = 2; x <= 17; x++)
                {
                    tex.SetPixel(x, y, y == 5 ? foam : deepWater);
                }
            }
            for (int y = 5; y <= 17; y++)
            {
                for (int x = 6; x <= 13; x++)
                {
                    bool streak = (x == 7 || x == 10 || x == 12) && ((y + x) % 3 != 0);
                    tex.SetPixel(x, y, streak ? foam : brightWater);
                }
            }
            for (int y = 5; y <= 16; y++)
            {
                tex.SetPixel(3, y, bamboo);
                tex.SetPixel(16, y, bamboo);
                if (y == 10 || y == 14)
                {
                    tex.SetPixel(4, y + 1, bamboo);
                    tex.SetPixel(15, y + 1, bamboo);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArenaVolcanoBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color rockDark = new Color(0.26f, 0.11f, 0.10f, 1f);
            Color rockLit = new Color(0.44f, 0.16f, 0.12f, 1f);
            Color lavaRed = new Color(1f, 0.32f, 0.06f, 1f);
            Color lavaGold = new Color(1f, 0.90f, 0.28f, 1f);
            for (int y = 2; y <= 14; y++)
            {
                float t = (y - 2f) / 12f;
                int halfW = Mathf.RoundToInt(Mathf.Lerp(8f, 2.5f, t));
                for (int x = 10 - halfW; x <= 9 + halfW; x++)
                {
                    if (x < 1 || x > 18) continue;
                    tex.SetPixel(x, y, x < 10 ? rockLit : rockDark);
                }
            }
            for (int x = 7; x <= 12; x++)
            {
                tex.SetPixel(x, 14, lavaRed);
                if (x >= 8 && x <= 11) tex.SetPixel(x, 15, lavaGold);
            }
            for (int y = 3; y <= 13; y++)
            {
                int lx = 9 + ((y % 4 < 2) ? 0 : 1);
                tex.SetPixel(lx, y, y > 10 ? lavaGold : lavaRed);
                if (y < 9) tex.SetPixel(lx - 2, y, lavaRed);
            }
            tex.SetPixel(7, 17, lavaGold);
            tex.SetPixel(10, 18, lavaRed);
            tex.SetPixel(13, 17, lavaGold);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArenaCosmicBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color planetA = new Color(0.24f, 0.56f, 0.98f, 1f);
            Color planetB = new Color(0.62f, 0.30f, 0.94f, 1f);
            Color ringCol = new Color(1f, 0.88f, 0.45f, 1f);
            Color starCol = new Color(0.85f, 0.96f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 9.5f;
                    float dy = y - 9.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 5.2f)
                    {
                        tex.SetPixel(x, y, ((x + y) % 4 < 2) ? planetA : planetB);
                    }

                    float rx = dx * 0.88f + dy * 0.47f;
                    float ry = -dx * 0.47f + dy * 0.88f;
                    float ringD = Mathf.Sqrt((rx * rx) / (8.4f * 8.4f) + (ry * ry) / (2.2f * 2.2f));
                    if (ringD >= 0.78f && ringD <= 1.08f && (ry < 0f || d > 5.2f))
                    {
                        tex.SetPixel(x, y, ringCol);
                    }
                }
            }
            tex.SetPixel(3, 16, starCol);
            tex.SetPixel(16, 15, starCol);
            tex.SetPixel(15, 3, starCol);
            tex.SetPixel(4, 4, starCol);
            tex.Apply();
            return tex;
        }

        // --- BUTTON WEAPON ICONS (20x20) ---
        private static Texture2D CreateUnarmedBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color gold = new Color(1f, 0.85f, 0.25f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (Mathf.Abs(x - 10f) <= 5.5f && Mathf.Abs(y - 9.5f) <= 4.5f)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                    if (y >= 14 && y <= 16 && (x == 7 || x == 10 || x == 13))
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateKatanaBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color blade = new Color(0.35f, 0.95f, 1f, 1f);
            Color gold = new Color(1f, 0.85f, 0.25f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dBlade = Mathf.Abs((y - 3f) - (x - 3f)) / 1.414f;
                    float proj = ((x - 3f) + (y - 3f)) / 1.414f;
                    if (dBlade <= 1.15f && proj >= 0f && proj <= 17f)
                    {
                        tex.SetPixel(x, y, (proj < 4f) ? new Color(0.3f, 0.15f, 0.1f) : blade);
                    }
                    if (Mathf.Abs(proj - 4f) <= 1.0f && dBlade <= 3.5f)
                    {
                        tex.SetPixel(x, y, gold);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSpearBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color shaft = new Color(0.85f, 0.9f, 0.95f, 1f);
            Color red = new Color(1f, 0.25f, 0.25f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dShaft = Mathf.Abs((y - 3f) - (x - 3f)) / 1.414f;
                    float proj = ((x - 3f) + (y - 3f)) / 1.414f;
                    if (dShaft <= 0.85f && proj >= 0f && proj <= 18f)
                    {
                        tex.SetPixel(x, y, shaft);
                    }
                    if (proj >= 13f && proj <= 15f && dShaft <= 2.2f)
                    {
                        tex.SetPixel(x, y, red);
                    }
                    if (proj > 15f && dShaft <= (18f - proj) * 0.8f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRangedBtnIcon()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color bow = new Color(0.4f, 0.85f, 1f, 1f);
            Color arrow = new Color(1f, 0.9f, 0.3f, 1f);
            Vector2 c = new Vector2(7f, 10f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dArc = (new Vector2(x, y) - c).magnitude;
                    if (Mathf.Abs(dArc - 6.5f) <= 1.1f && x <= 7 && y >= 4 && y <= 16)
                    {
                        tex.SetPixel(x, y, bow);
                    }
                    if (y == 10 && x >= 4 && x <= 16)
                    {
                        tex.SetPixel(x, y, arrow);
                    }
                    if (x >= 14 && Mathf.Abs(y - 10f) <= (16f - x))
                    {
                        tex.SetPixel(x, y, arrow);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        // --- BUTTON SKILL ICONS (20x20) ---
        private static Texture2D CreateSkillBlinkBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color cyan = new Color(0.25f, 0.95f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if ((x == 10 || x == 11) && y >= 3 && y <= 16) tex.SetPixel(x, y, cyan);
                    if (Mathf.Abs((y - 10) - (x - 10)) <= 1.2f && x >= 6 && x <= 14) tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkillSurgeBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color fire = new Color(1f, 0.45f, 0.15f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - 10f);
                    float h = 16f - dx * 2.2f;
                    if (y >= 4 && y <= h)
                    {
                        tex.SetPixel(x, y, (dx <= 1.5f && y <= 12) ? Color.yellow : fire);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkillSpinBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color teal = new Color(0.2f, 1f, 0.85f, 1f);
            Vector2 c = new Vector2(10f, 10f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float d = p.magnitude;
                    if (d <= 7f && (Mathf.Abs(p.x) <= 1.2f || Mathf.Abs(p.y) <= 1.2f))
                    {
                        tex.SetPixel(x, y, teal);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkillMeteorBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color orange = new Color(1f, 0.65f, 0.1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = (new Vector2(x, y) - new Vector2(8f, 7f)).magnitude;
                    if (d <= 3.8f) tex.SetPixel(x, y, orange);
                    if (y - x >= 0 && y - x <= 4 && x >= 8 && y >= 8 && x + y <= 30)
                    {
                        tex.SetPixel(x, y, Color.yellow);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkillCounterBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color gold = new Color(1f, 0.85f, 0.25f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - 10f);
                    if (y >= 4 && y <= 16 && dx <= 5.5f)
                    {
                        if (y <= 10 && dx > (y - 3) * 0.9f) continue;
                        bool isBorder = (dx >= 4.2f || y <= 5 || y >= 15);
                        tex.SetPixel(x, y, isBorder ? gold : new Color(0.2f, 0.35f, 0.5f, 1f));
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateSkillLaserBtn()
        {
            int size = 20;
            Texture2D tex = NewTex(size, size);
            Color magenta = new Color(0.85f, 0.35f, 1f, 1f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (Mathf.Abs(y - 10f) <= 1.5f && x >= 3 && x <= 17)
                    {
                        tex.SetPixel(x, y, Mathf.Abs(y - 10f) <= 0.6f ? Color.white : magenta);
                    }
                    if (Mathf.Abs(x - 10f) <= 1.5f && Mathf.Abs(y - 10f) <= 4.5f)
                    {
                        tex.SetPixel(x, y, magenta);
                    }
                }
            }
            tex.Apply();
            return tex;
        }
    }
}

