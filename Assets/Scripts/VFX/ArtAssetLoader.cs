using System.Collections.Generic;
using UnityEngine;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Centralized, null-safe runtime loader & cache for V2 high-resolution PNG artwork stored under
    /// Assets/Resources/Art/ (Cutscenes, Portraits, Bosses, Arenas, Floor Tiles).
    /// Zero GC stutter during gameplay; safely returns null if an optional asset is absent so fallbacks remain rock-solid.
    /// </summary>
    public static class ArtAssetLoader
    {
        private static readonly Dictionary<string, Texture2D> _textureCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();

        public static Texture2D LoadCutsceneTexture(string key)
        {
            return LoadTextureCached("Art/Cutscenes/" + key);
        }

        public static Texture2D LoadPortraitTexture(string key)
        {
            return LoadTextureCached("Art/Portraits/" + key);
        }

        public static Sprite LoadBossSprite(string key, float pixelsPerUnit = 100f)
        {
            return LoadSpriteCached("Art/Bosses/" + key, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        public static Sprite LoadAccessorySprite(string key, float pixelsPerUnit = 100f)
        {
            return LoadSpriteCached("Art/Accessories/" + key, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        public static Sprite LoadWeaponSprite(Core.WeaponType weaponType, float pixelsPerUnit = 100f)
        {
            string key = null;
            switch (weaponType)
            {
                case Core.WeaponType.WindTome: key = "weapon_wind_tome"; break;
                case Core.WeaponType.BloodmoonKatana: key = "weapon_bloodmoon_katana"; break;
                case Core.WeaponType.ForgeHammer: key = "weapon_forge_hammer"; break;
                case Core.WeaponType.CyberLightblade: key = "weapon_cyber_lightblade"; break;
                case Core.WeaponType.CelestialRing: key = "weapon_celestial_ring"; break;
                case Core.WeaponType.BossScepterBlade: key = "weapon_boss_scepter"; break;
                case Core.WeaponType.BossVoidScythe: key = "weapon_boss_void_scythe"; break;
            }
            if (string.IsNullOrEmpty(key)) return null;
            return LoadSpriteCached("Art/Weapons/" + key, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        public static Sprite LoadArenaSprite(string key, float pixelsPerUnit = 100f)
        {
            return LoadSpriteCached("Art/Arenas/" + key, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        public static Sprite LoadFloorTileSprite(string key, float pixelsPerUnit = 100f)
        {
            return LoadSpriteCached("Art/Arenas/Tiles/" + key, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Loads one of the installed 512x512 CC0 Kenney Particle Pack VFX sprites from Assets/Resources/VFX/Kenney/.
        /// Examples: "magic_01", "magic_04", "twirl_03", "flame_05", "slash_03", "spark_05", "star_07", "flare_01", "light_02", "smoke_04".
        /// </summary>
        public static Sprite LoadKenneyVfxSprite(string name, float pixelsPerUnit = 256f)
        {
            return LoadSpriteCached("VFX/Kenney/" + name, pixelsPerUnit, new Vector2(0.5f, 0.5f));
        }

        public static Texture2D LoadKenneyVfxTexture(string name)
        {
            return LoadTextureCached("VFX/Kenney/" + name);
        }

        public static Texture2D LoadTextureCached(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_textureCache.TryGetValue(resourcePath, out Texture2D cached))
                return cached;

            Texture2D tex = Resources.Load<Texture2D>(resourcePath);
            if (tex == null)
            {
                Sprite sp = Resources.Load<Sprite>(resourcePath);
                if (sp != null) tex = sp.texture;
            }
            _textureCache[resourcePath] = tex;
            return tex;
        }

        public static Sprite LoadSpriteCached(string resourcePath, float pixelsPerUnit = 100f, Vector2? pivot = null)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            string cacheKey = $"{resourcePath}@{pixelsPerUnit:F0}";
            if (_spriteCache.TryGetValue(cacheKey, out Sprite cached))
                return cached;

            // First try direct Sprite import (created automatically by ArtTexturePostprocessor)
            Sprite spr = Resources.Load<Sprite>(resourcePath);
            if (spr == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    Vector2 p = pivot ?? new Vector2(0.5f, 0.5f);
                    spr = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), p, pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    spr.name = tex.name + "_RuntimeSprite";
                }
            }

            _spriteCache[cacheKey] = spr;
            return spr;
        }

        public static void ClearCache()
        {
            _textureCache.Clear();
            _spriteCache.Clear();
        }
    }
}
