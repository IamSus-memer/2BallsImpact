using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Weapons
{
    /// <summary>
    /// Partial WeaponVisualRenderer extension for the 5 Elite unlockable weapons
    /// and 2 Final Boss exclusive weapons (detailed bespoke geometry added in Steps 7..12).
    /// </summary>
    public partial class WeaponVisualRenderer
    {
        private Transform _tomeLeftPage;
        private Transform _tomeRightPage;

        // Elite 2: 4 floating Bloodmoon swords hovering behind the back
        private GameObject _floatingBloodSwordsRoot;
        private Transform[] _floatingBloodSwords;
        private Vector3[] _floatingBloodSwordOffsets;
        private bool _floatingBloodSwordsDetached = false;

        public void SetFloatingBloodSwordsVisible(bool visible)
        {
            _floatingBloodSwordsDetached = !visible;
            if (_floatingBloodSwordsRoot != null)
            {
                _floatingBloodSwordsRoot.SetActive(visible);
            }
        }

        private void CleanupStoryWeaponVisuals()
        {
            if (_floatingBloodSwordsRoot != null)
            {
                if (Application.isPlaying) Destroy(_floatingBloodSwordsRoot);
                else DestroyImmediate(_floatingBloodSwordsRoot);
                _floatingBloodSwordsRoot = null;
            }
            _floatingBloodSwords = null;
            _floatingBloodSwordOffsets = null;
            _floatingBloodSwordsDetached = false;
            _tomeLeftPage = null;
            _tomeRightPage = null;
            _forgeCoreRenderer = null;
            _forgeRuneRenderer = null;
            _forgeRuneTransform = null;
            _isArtWeaponForgeGlow = false;
            _cyberBladeMainSr = null;
            _cyberBladeTwinSr = null;
            _celestialMidRing = null;
        }

        private void ResetStoryWeaponPosture(bool forceRestoreFloating)
        {
            if (weaponType == WeaponType.BloodmoonKatana && _floatingBloodSwordsRoot != null)
            {
                if (forceRestoreFloating)
                {
                    _floatingBloodSwordsDetached = false;
                    _floatingBloodSwordsRoot.SetActive(true);
                }
                if (_floatingBloodSwords != null && _floatingBloodSwordOffsets != null)
                {
                    float[] fanAngles = { -28f, -10f, 10f, 28f };
                    for (int i = 0; i < _floatingBloodSwords.Length && i < fanAngles.Length; i++)
                    {
                        if (_floatingBloodSwords[i] != null)
                        {
                            _floatingBloodSwords[i].localPosition = _floatingBloodSwordOffsets[i];
                            _floatingBloodSwords[i].localRotation = Quaternion.Euler(0f, 0f, fanAngles[i]);
                        }
                    }
                }
            }
        }

        public Vector3[] GetFloatingBloodSwordWorldPositions()
        {
            Vector3[] pts = new Vector3[4];
            if (_floatingBloodSwords != null && _floatingBloodSwords.Length == 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    pts[i] = _floatingBloodSwords[i] != null ? _floatingBloodSwords[i].position : transform.position;
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    pts[i] = transform.position + new Vector3(-0.6f, 0.6f - i * 0.35f, 0f);
                }
            }
            return pts;
        }

        // Elite 3: Molten ForgeHammer thermal core & rune ring
        private SpriteRenderer _forgeCoreRenderer;
        private SpriteRenderer _forgeRuneRenderer;
        private Transform _forgeRuneTransform;
        private bool _isArtWeaponForgeGlow = false;

        public void SetForgeHeatVisual(int stacks)
        {
            if (_forgeCoreRenderer == null) return;
            if (_isArtWeaponForgeGlow)
            {
                if (stacks <= 0)
                {
                    _forgeCoreRenderer.color = new Color(1f, 0.45f, 0.12f, 0f);
                }
                else if (stacks == 1)
                {
                    _forgeCoreRenderer.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(0.95f, 0.34f, 0.10f, 0.42f), 1.25f);
                }
                else if (stacks == 2)
                {
                    _forgeCoreRenderer.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.52f, 0.14f, 0.68f), 1.45f);
                }
                else
                {
                    _forgeCoreRenderer.color = GraphicsPipelineBootstrap.ToHDRColor(new Color(1.00f, 0.86f, 0.28f, 0.92f), 1.70f);
                }
                return;
            }
            if (stacks <= 0)
            {
                _forgeCoreRenderer.color = new Color(0.26f, 0.14f, 0.12f, 0.9f);
                if (_forgeRuneRenderer != null) _forgeRuneRenderer.color = new Color(0.98f, 0.75f, 0.14f, 0.18f);
            }
            else if (stacks == 1)
            {
                _forgeCoreRenderer.color = new Color(0.65f, 0.14f, 0.10f, 1f);
                if (_forgeRuneRenderer != null) _forgeRuneRenderer.color = new Color(0.98f, 0.55f, 0.14f, 0.45f);
            }
            else if (stacks == 2)
            {
                _forgeCoreRenderer.color = new Color(1.00f, 0.37f, 0.10f, 1f);
                if (_forgeRuneRenderer != null) _forgeRuneRenderer.color = new Color(1.00f, 0.68f, 0.16f, 0.78f);
            }
            else
            {
                _forgeCoreRenderer.color = new Color(1.00f, 0.85f, 0.24f, 1f);
                if (_forgeRuneRenderer != null) _forgeRuneRenderer.color = new Color(1.00f, 0.92f, 0.42f, 1.0f);
            }
        }

        // Elite 4: CyberLightblade modular 4-form energy emitter
        private Transform _cyberBladeMain;
        private Transform _cyberBladeTwin;
        private SpriteRenderer _cyberBladeMainSr;
        private SpriteRenderer _cyberBladeTwinSr;

        public void SetCyberBladeForm(int hitIndex)
        {
            if (_cyberBladeMain == null) return;
            Color cyan = new Color(0.00f, 0.90f, 1.00f);
            Color whiteCore = new Color(0.90f, 0.98f, 1.00f);
            Color purpleOverload = new Color(0.48f, 0.42f, 1.00f);

            int form = Mathf.Clamp(hitIndex, 0, 3);
            if (form == 0)
            {
                // Hit 1: Crisp single short photon saber
                _cyberBladeMain.localPosition = new Vector3(0.98f, 0f, 0f);
                _cyberBladeMain.localScale = new Vector3(1.15f, 0.14f, 1f);
                _cyberBladeMain.localRotation = Quaternion.identity;
                if (_cyberBladeMainSr != null) _cyberBladeMainSr.color = cyan;
                if (_cyberBladeTwin != null) _cyberBladeTwin.gameObject.SetActive(false);
            }
            else if (form == 1)
            {
                // Hit 2: Splits into dual photon daggers (X-cut)
                _cyberBladeMain.localPosition = new Vector3(0.90f, 0.14f, 0f);
                _cyberBladeMain.localScale = new Vector3(0.95f, 0.12f, 1f);
                _cyberBladeMain.localRotation = Quaternion.Euler(0f, 0f, 16f);
                if (_cyberBladeMainSr != null) _cyberBladeMainSr.color = whiteCore;
                if (_cyberBladeTwin != null)
                {
                    _cyberBladeTwin.gameObject.SetActive(true);
                    _cyberBladeTwin.localPosition = new Vector3(0.90f, -0.14f, 0f);
                    _cyberBladeTwin.localScale = new Vector3(0.95f, 0.12f, 1f);
                    _cyberBladeTwin.localRotation = Quaternion.Euler(0f, 0f, -16f);
                }
            }
            else if (form == 2)
            {
                // Hit 3: Extended plasma piercing lance
                _cyberBladeMain.localPosition = new Vector3(1.42f, 0f, 0f);
                _cyberBladeMain.localScale = new Vector3(2.05f, 0.13f, 1f);
                _cyberBladeMain.localRotation = Quaternion.identity;
                if (_cyberBladeMainSr != null) _cyberBladeMainSr.color = cyan;
                if (_cyberBladeTwin != null) _cyberBladeTwin.gameObject.SetActive(false);
            }
            else
            {
                // Hit 4: Overloaded greatsword arc
                _cyberBladeMain.localPosition = new Vector3(1.56f, 0f, 0f);
                _cyberBladeMain.localScale = new Vector3(2.35f, 0.28f, 1f);
                _cyberBladeMain.localRotation = Quaternion.identity;
                if (_cyberBladeMainSr != null) _cyberBladeMainSr.color = purpleOverload;
                if (_cyberBladeTwin != null) _cyberBladeTwin.gameObject.SetActive(false);
            }
        }

        // Elite 5: CelestialRing counter-rotating concentric rings
        private Transform _celestialMidRing;

        private void LateUpdate()
        {
            if (Time.timeScale == 0f) return;
            if (_celestialMidRing != null)
            {
                _celestialMidRing.Rotate(0f, 0f, 240f * Time.deltaTime);
            }
            if (_forgeRuneTransform != null)
            {
                _forgeRuneTransform.Rotate(0f, 0f, 120f * Time.deltaTime);
            }
            if (_floatingBloodSwords != null && !_floatingBloodSwordsDetached && _floatingBloodSwordsRoot != null && _floatingBloodSwordsRoot.activeSelf)
            {
                float t = Time.time * 2.6f;
                for (int i = 0; i < _floatingBloodSwords.Length; i++)
                {
                    if (_floatingBloodSwords[i] == null) continue;
                    Vector3 baseOff = _floatingBloodSwordOffsets[i];
                    float bob = Mathf.Sin(t + i * 1.15f) * 0.18f;
                    _floatingBloodSwords[i].localPosition = new Vector3(baseOff.x, baseOff.y + bob, 0f);
                }
            }
        }

        private void BuildStoryWeaponVisuals()
        {
            if (_weaponRoot == null) return;
            _tomeLeftPage = null;
            _tomeRightPage = null;
            _floatingBloodSwordsRoot = null;
            _floatingBloodSwords = null;
            _floatingBloodSwordsDetached = false;
            _forgeCoreRenderer = null;
            _forgeRuneRenderer = null;
            _forgeRuneTransform = null;
            _isArtWeaponForgeGlow = false;
            _cyberBladeMain = null;
            _cyberBladeTwin = null;
            _cyberBladeMainSr = null;
            _cyberBladeTwinSr = null;
            _celestialMidRing = null;

            // V3: Prefer single cohesive high-res 512px transparent Weapon PNG sprite over crude multi-box shapes!
            Sprite weaponArtSpr = ArtAssetLoader.LoadWeaponSprite(weaponType);
            if (weaponArtSpr != null)
            {
                BuildCohesiveArtWeaponVisual(weaponArtSpr);
                return;
            }

            // Clean distinct visual silhouettes as fallback if an art weapon PNG is missing
            Color accent = Color.Lerp(glowColor, Color.white, 0.35f);
            switch (weaponType)
            {
                case WeaponType.WindTome:
                {
                    BuildWindTomeVisual();
                    break;
                }
                case WeaponType.BloodmoonKatana:
                {
                    BuildBloodmoonKatanaVisual();
                    break;
                }
                case WeaponType.ForgeHammer:
                {
                    BuildForgeHammerVisual();
                    break;
                }
                case WeaponType.CyberLightblade:
                {
                    BuildCyberLightbladeVisual();
                    break;
                }
                case WeaponType.CelestialRing:
                {
                    BuildCelestialRingVisual();
                    break;
                }
                case WeaponType.BossScepterBlade:
                {
                    BuildBossScepterBladeVisual();
                    break;
                }
                case WeaponType.BossVoidScythe:
                {
                    BuildBossVoidScytheVisual();
                    break;
                }
                default:
                {
                    BuildKatana();
                    if (_primaryRenderer != null) _primaryRenderer.color = accent;
                    break;
                }
            }
        }

        /// <summary>
        /// V3 Cohesive Single-Piece Weapon Renderer:
        /// Replaces crude multi-rectangle Story/Boss weapons with crisp 512px transparent Weapon PNG sprites
        /// while preserving every gameplay visual hook (Bloodmoon floating swords, Forge heat core, Cyber blade forms, Celestial spin).
        /// </summary>
        private void BuildCohesiveArtWeaponVisual(Sprite weaponArtSpr)
        {
            float worldLen = 2.20f;
            Vector3 localOffset = new Vector3(0.95f, 0.03f, 0f);
            bool spinWeapon = false;

            switch (weaponType)
            {
                case WeaponType.WindTome:
                    worldLen = 1.45f;
                    localOffset = new Vector3(0.62f, 0.18f, 0f);
                    break;
                case WeaponType.BloodmoonKatana:
                    worldLen = 2.30f;
                    localOffset = new Vector3(0.98f, 0.04f, 0f);
                    break;
                case WeaponType.ForgeHammer:
                    worldLen = 2.28f;
                    localOffset = new Vector3(1.02f, 0.02f, 0f);
                    break;
                case WeaponType.CyberLightblade:
                    worldLen = 2.32f;
                    localOffset = new Vector3(1.04f, 0f, 0f);
                    break;
                case WeaponType.CelestialRing:
                    worldLen = 1.52f;
                    localOffset = new Vector3(0.76f, 0.05f, 0f);
                    spinWeapon = true;
                    break;
                case WeaponType.BossScepterBlade:
                    worldLen = 2.65f;
                    localOffset = new Vector3(1.18f, 0.04f, 0f);
                    break;
                case WeaponType.BossVoidScythe:
                    worldLen = 2.90f;
                    localOffset = new Vector3(1.24f, 0.06f, 0f);
                    break;
            }

            GameObject wObj = new GameObject($"ArtWeapon_{weaponType}");
            wObj.transform.SetParent(_weaponRoot.transform, false);
            wObj.transform.localPosition = localOffset;

            SpriteRenderer sr = wObj.AddComponent<SpriteRenderer>();
            sr.sprite = weaponArtSpr;
            sr.color = Color.white;
            sr.sortingOrder = 14;
            _primaryRenderer = sr;

            Vector2 sb = weaponArtSpr.bounds.size;
            float scale = worldLen / Mathf.Max(0.01f, sb.x);
            wObj.transform.localScale = new Vector3(scale, scale, 1f);

            if (spinWeapon)
            {
                // Single smooth spin via _spinningSubPart (-360 deg/s); avoid double-rotating via _celestialMidRing
                _spinningSubPart = wObj.transform;
            }

            // Preserve signature gameplay-coupled weapon visual hooks on top of the cohesive PNG weapon
            if (weaponType == WeaponType.BloodmoonKatana)
            {
                _floatingBloodSwordsRoot = new GameObject("FloatingBloodSwordsRoot");
                _floatingBloodSwordsRoot.transform.SetParent(transform, false);
                _floatingBloodSwords = new Transform[4];
                _floatingBloodSwordOffsets = new Vector3[]
                {
                    new Vector3(-0.78f, 0.78f, 0f),
                    new Vector3(-0.94f, 0.30f, 0f),
                    new Vector3(-0.94f, -0.22f, 0f),
                    new Vector3(-0.78f, -0.68f, 0f)
                };
                float[] fanAngles = { -28f, -10f, 10f, 28f };
                float miniScale = 0.92f / Mathf.Max(0.01f, sb.x);
                for (int i = 0; i < 4; i++)
                {
                    GameObject sw = new GameObject($"FloatingBloodSword_{i}");
                    sw.transform.SetParent(_floatingBloodSwordsRoot.transform, false);
                    sw.transform.localPosition = _floatingBloodSwordOffsets[i];
                    sw.transform.localRotation = Quaternion.Euler(0f, 0f, fanAngles[i]);
                    sw.transform.localScale = new Vector3(miniScale, miniScale, 1f);
                    var ssr = sw.AddComponent<SpriteRenderer>();
                    ssr.sprite = weaponArtSpr;
                    ssr.color = new Color(1f, 0.78f, 0.82f, 0.90f);
                    ssr.sortingOrder = 8;
                    _floatingBloodSwords[i] = sw.transform;
                }
            }
            else if (weaponType == WeaponType.ForgeHammer)
            {
                GameObject core = new GameObject("ForgeArtThermalGlow");
                core.transform.SetParent(wObj.transform, false);
                core.transform.localPosition = new Vector3(sb.x * 0.28f, 0f, -0.01f);
                core.transform.localScale = Vector3.one * 0.65f;
                _forgeCoreRenderer = core.AddComponent<SpriteRenderer>();
                _forgeCoreRenderer.sprite = ArtAssetLoader.LoadKenneyVfxSprite("light_01") ?? ProceduralSprites.GetGlowHalo(64);
                _forgeCoreRenderer.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
                _forgeCoreRenderer.color = new Color(1f, 0.45f, 0.12f, 0f);
                _forgeCoreRenderer.sortingOrder = 15;
                _isArtWeaponForgeGlow = true;
            }
            else if (weaponType == WeaponType.CyberLightblade)
            {
                // Keep cohesive PNG scale intact during combo forms (leave procedural _cyberBladeMain null so it isn't squashed)
                _cyberBladeMainSr = sr;
            }
        }

        private void BuildWindTomeVisual()
        {
            Color jadeCover = new Color(0.16f, 0.78f, 0.84f);
            Color paleCyan = new Color(0.66f, 0.96f, 1f);
            Color goldTrim = new Color(1f, 0.91f, 0.62f);
            Color ivoryPage = new Color(0.96f, 0.99f, 1f);

            GameObject tomePivot = new GameObject("WindTomeFloatingRoot");
            tomePivot.transform.SetParent(_weaponRoot.transform, false);
            tomePivot.transform.localPosition = new Vector3(0.76f, 0.22f, 0f);

            // Rotating jade wind halo behind the floating tome
            GameObject sealRing = new GameObject("WindTomeSeal");
            sealRing.transform.SetParent(tomePivot.transform, false);
            sealRing.transform.localScale = Vector3.one * 0.88f;
            var srs = sealRing.AddComponent<SpriteRenderer>();
            srs.sprite = ProceduralSprites.GetRing(128, 0.12f);
            srs.color = new Color(0.31f, 0.89f, 0.93f, 0.72f);
            srs.sortingOrder = 11;
            _spinningSubPart = sealRing.transform;

            // Subtle floating wind aura
            GameObject aura = new GameObject("WindTomeAura");
            aura.transform.SetParent(tomePivot.transform, false);
            aura.transform.localScale = Vector3.one * 1.15f;
            var asr = aura.AddComponent<SpriteRenderer>();
            asr.sprite = ProceduralSprites.GetGlowHalo(64);
            asr.color = new Color(0.31f, 0.89f, 0.93f, 0.34f);
            asr.sortingOrder = 10;

            // Golden book spine
            GameObject spine = new GameObject("TomeSpine");
            spine.transform.SetParent(tomePivot.transform, false);
            spine.transform.localScale = new Vector3(0.11f, 0.56f, 1f);
            var spSr = spine.AddComponent<SpriteRenderer>();
            spSr.sprite = ProceduralSprites.GetRoundedRect(32, 64, 4);
            spSr.color = goldTrim;
            spSr.sortingOrder = 15;

            // Left Wing / Cover + Page
            GameObject leftWing = new GameObject("TomeLeftWing");
            leftWing.transform.SetParent(tomePivot.transform, false);
            leftWing.transform.localPosition = new Vector3(-0.14f, 0f, 0f);
            leftWing.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
            _tomeLeftPage = leftWing.transform;

            GameObject lCover = new GameObject("LeftCover");
            lCover.transform.SetParent(leftWing.transform, false);
            lCover.transform.localScale = new Vector3(0.32f, 0.52f, 1f);
            _primaryRenderer = lCover.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 64, 6);
            _primaryRenderer.color = jadeCover;
            _primaryRenderer.sortingOrder = 12;

            GameObject lPage = new GameObject("LeftPage");
            lPage.transform.SetParent(leftWing.transform, false);
            lPage.transform.localPosition = new Vector3(0.02f, 0.02f, 0f);
            lPage.transform.localScale = new Vector3(0.25f, 0.44f, 1f);
            var lpsr = lPage.AddComponent<SpriteRenderer>();
            lpsr.sprite = ProceduralSprites.GetRoundedRect(64, 64, 4);
            lpsr.color = ivoryPage;
            lpsr.sortingOrder = 13;

            // Right Wing / Cover + Page
            GameObject rightWing = new GameObject("TomeRightWing");
            rightWing.transform.SetParent(tomePivot.transform, false);
            rightWing.transform.localPosition = new Vector3(0.14f, 0f, 0f);
            rightWing.transform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            _tomeRightPage = rightWing.transform;

            GameObject rCover = new GameObject("RightCover");
            rCover.transform.SetParent(rightWing.transform, false);
            rCover.transform.localScale = new Vector3(0.32f, 0.52f, 1f);
            _secondaryRenderer = rCover.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 64, 6);
            _secondaryRenderer.color = jadeCover;
            _secondaryRenderer.sortingOrder = 12;

            GameObject rPage = new GameObject("RightPage");
            rPage.transform.SetParent(rightWing.transform, false);
            rPage.transform.localPosition = new Vector3(-0.02f, 0.02f, 0f);
            rPage.transform.localScale = new Vector3(0.25f, 0.44f, 1f);
            var rpsr = rPage.AddComponent<SpriteRenderer>();
            rpsr.sprite = ProceduralSprites.GetRoundedRect(64, 64, 4);
            rpsr.color = paleCyan;
            rpsr.sortingOrder = 13;

            // Glowing jade rune crest in center
            GameObject rune = new GameObject("TomeWindCrest");
            rune.transform.SetParent(tomePivot.transform, false);
            rune.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            rune.transform.localScale = Vector3.one * 0.22f;
            var rcr = rune.AddComponent<SpriteRenderer>();
            rcr.sprite = ProceduralSprites.GetDiamondStar(64);
            rcr.color = goldTrim;
            rcr.sortingOrder = 16;
        }

        private void BuildBloodmoonKatanaVisual()
        {
            Color bloodRed = new Color(0.54f, 0.012f, 0.012f);
            Color brightBlood = new Color(0.92f, 0.14f, 0.18f);
            Color obsidian = new Color(0.08f, 0.03f, 0.05f);

            // Held Bloodmoon Katana (crimson glow edge + obsidian hilt)
            BuildKatana();
            if (_primaryRenderer != null)
            {
                _primaryRenderer.color = brightBlood;
            }
            if (_secondaryRenderer != null)
            {
                _secondaryRenderer.color = obsidian;
            }

            // 4 Floating Bloodmoon Swords in a fan behind the back (parented to WeaponMount so they bob independently of blade swings)
            _floatingBloodSwordsRoot = new GameObject("BloodmoonFloatingSwordsRoot");
            _floatingBloodSwordsRoot.transform.SetParent(transform, false);
            _floatingBloodSwordsRoot.transform.localPosition = Vector3.zero;

            _floatingBloodSwords = new Transform[4];
            _floatingBloodSwordOffsets = new Vector3[]
            {
                new Vector3(-0.78f,  0.88f, 0f),
                new Vector3(-1.05f,  0.34f, 0f),
                new Vector3(-1.05f, -0.22f, 0f),
                new Vector3(-0.78f, -0.74f, 0f)
            };
            float[] fanAngles = { -28f, -10f, 10f, 28f };

            for (int i = 0; i < 4; i++)
            {
                GameObject sword = new GameObject($"FloatingBloodSword_{i}");
                sword.transform.SetParent(_floatingBloodSwordsRoot.transform, false);
                sword.transform.localPosition = _floatingBloodSwordOffsets[i];
                sword.transform.localRotation = Quaternion.Euler(0f, 0f, fanAngles[i]);

                // Blade
                GameObject blade = new GameObject("Blade");
                blade.transform.SetParent(sword.transform, false);
                blade.transform.localPosition = new Vector3(0.24f, 0f, 0f);
                blade.transform.localScale = new Vector3(0.92f, 0.12f, 1f);
                var bsr = blade.AddComponent<SpriteRenderer>();
                bsr.sprite = ProceduralSprites.GetSpearHead(64, 16);
                bsr.color = brightBlood;
                bsr.sortingOrder = 9;

                // Crimson aura
                GameObject glow = new GameObject("Glow");
                glow.transform.SetParent(blade.transform, false);
                glow.transform.localScale = new Vector3(1.18f, 1.85f, 1f);
                var gsr = glow.AddComponent<SpriteRenderer>();
                gsr.sprite = ProceduralSprites.GetGlowHalo(64);
                gsr.color = new Color(bloodRed.r, bloodRed.g, bloodRed.b, 0.65f);
                gsr.sortingOrder = 8;

                // Hilt & Guard
                GameObject hilt = new GameObject("Hilt");
                hilt.transform.SetParent(sword.transform, false);
                hilt.transform.localPosition = new Vector3(-0.24f, 0f, 0f);
                hilt.transform.localScale = new Vector3(0.24f, 0.08f, 1f);
                var hsr = hilt.AddComponent<SpriteRenderer>();
                hsr.sprite = ProceduralSprites.GetSolidSquare(16);
                hsr.color = obsidian;
                hsr.sortingOrder = 10;

                _floatingBloodSwords[i] = sword.transform;
            }
        }

        private void BuildForgeHammerVisual()
        {
            Color basalt = new Color(0.14f, 0.12f, 0.11f);      // #1C1917
            Color crimsonTrim = new Color(0.54f, 0.12f, 0.12f); // #8B1E1E
            Color moltenOrange = new Color(1.00f, 0.37f, 0.10f);// #FF5E1A
            Color ancientGold = new Color(0.98f, 0.75f, 0.14f); // #FBBF24

            // Heavy reinforced iron shaft
            GameObject shaft = new GameObject("ForgeShaft");
            shaft.transform.SetParent(_weaponRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0.76f, 0f, 0f);
            shaft.transform.localScale = new Vector3(1.52f, 0.15f, 1f);
            _secondaryRenderer = shaft.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
            _secondaryRenderer.color = basalt;
            _secondaryRenderer.sortingOrder = 12;

            // Golden ancient grip bands
            GameObject band = new GameObject("ForgeShaftGoldBand");
            band.transform.SetParent(shaft.transform, false);
            band.transform.localPosition = new Vector3(0.18f, 0f, 0f);
            band.transform.localScale = new Vector3(0.12f, 1.35f, 1f);
            var bsr = band.AddComponent<SpriteRenderer>();
            bsr.sprite = ProceduralSprites.GetSolidSquare(16);
            bsr.color = ancientGold;
            bsr.sortingOrder = 13;

            // Massive Basalt Warhammer Head
            GameObject head = new GameObject("ForgeHammerHead");
            head.transform.SetParent(_weaponRoot.transform, false);
            head.transform.localPosition = new Vector3(1.42f, 0f, 0f);
            head.transform.localScale = new Vector3(0.62f, 0.96f, 1f);
            _primaryRenderer = head.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 64, 10);
            _primaryRenderer.color = basalt;
            _primaryRenderer.sortingOrder = 13;

            // Molten crimson side strike faces
            GameObject topFace = new GameObject("StrikeFaceTop");
            topFace.transform.SetParent(head.transform, false);
            topFace.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            topFace.transform.localScale = new Vector3(1.06f, 0.18f, 1f);
            var tfsr = topFace.AddComponent<SpriteRenderer>();
            tfsr.sprite = ProceduralSprites.GetSolidSquare(16);
            tfsr.color = crimsonTrim;
            tfsr.sortingOrder = 14;

            GameObject botFace = new GameObject("StrikeFaceBot");
            botFace.transform.SetParent(head.transform, false);
            botFace.transform.localPosition = new Vector3(0f, -0.44f, 0f);
            botFace.transform.localScale = new Vector3(1.06f, 0.18f, 1f);
            var bfsr = botFace.AddComponent<SpriteRenderer>();
            bfsr.sprite = ProceduralSprites.GetSolidSquare(16);
            bfsr.color = crimsonTrim;
            bfsr.sortingOrder = 14;

            // Glowing Ancient Thermal Core in center of hammer head (brightens per heat stack 0..3)
            GameObject core = new GameObject("ThermalForgeCore");
            core.transform.SetParent(head.transform, false);
            core.transform.localScale = Vector3.one * 0.56f;
            _forgeCoreRenderer = core.AddComponent<SpriteRenderer>();
            _forgeCoreRenderer.sprite = ProceduralSprites.GetDiamondStar(64);
            _forgeCoreRenderer.color = moltenOrange;
            _forgeCoreRenderer.sortingOrder = 15;

            // Rotating ancient rune halo around hammer core
            GameObject rune = new GameObject("ThermalRuneHalo");
            rune.transform.SetParent(head.transform, false);
            rune.transform.localScale = Vector3.one * 0.92f;
            _forgeRuneRenderer = rune.AddComponent<SpriteRenderer>();
            _forgeRuneRenderer.sprite = ProceduralSprites.GetRing(64, 0.14f);
            _forgeRuneRenderer.color = new Color(ancientGold.r, ancientGold.g, ancientGold.b, 0.25f);
            _forgeRuneRenderer.sortingOrder = 14;
            _forgeRuneTransform = rune.transform;

            SetForgeHeatVisual(0);
        }

        private void BuildCyberLightbladeVisual()
        {
            Color titanSteel = new Color(0.12f, 0.16f, 0.22f);  // #1F2937
            Color alloySilver = new Color(0.56f, 0.64f, 0.72f); // #8FA3B8
            Color neonCyan = new Color(0.00f, 0.90f, 1.00f);    // #00E5FF
            Color elecWhite = new Color(0.90f, 0.98f, 1.00f);

            // Modular mechanical emitter hilt
            GameObject hilt = new GameObject("CyberEmitterHilt");
            hilt.transform.SetParent(_weaponRoot.transform, false);
            hilt.transform.localPosition = new Vector3(0.32f, 0f, 0f);
            hilt.transform.localScale = new Vector3(0.46f, 0.14f, 1f);
            _secondaryRenderer = hilt.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(48, 16, 4);
            _secondaryRenderer.color = titanSteel;
            _secondaryRenderer.sortingOrder = 13;

            GameObject emitter = new GameObject("CyberEmitterGuard");
            emitter.transform.SetParent(_weaponRoot.transform, false);
            emitter.transform.localPosition = new Vector3(0.54f, 0f, 0f);
            emitter.transform.localScale = new Vector3(0.12f, 0.34f, 1f);
            var emsr = emitter.AddComponent<SpriteRenderer>();
            emsr.sprite = ProceduralSprites.GetSolidSquare(16);
            emsr.color = alloySilver;
            emsr.sortingOrder = 14;

            // Primary Photon Blade
            GameObject bladeMain = new GameObject("CyberPhotonBladeMain");
            bladeMain.transform.SetParent(_weaponRoot.transform, false);
            _cyberBladeMain = bladeMain.transform;
            _cyberBladeMainSr = bladeMain.AddComponent<SpriteRenderer>();
            _cyberBladeMainSr.sprite = ProceduralSprites.GetSpearHead(96, 24);
            _cyberBladeMainSr.color = neonCyan;
            _cyberBladeMainSr.sortingOrder = 14;
            _primaryRenderer = _cyberBladeMainSr;

            GameObject bladeCore = new GameObject("PhotonBladeWhiteCore");
            bladeCore.transform.SetParent(bladeMain.transform, false);
            bladeCore.transform.localScale = new Vector3(0.92f, 0.42f, 1f);
            var bcsr = bladeCore.AddComponent<SpriteRenderer>();
            bcsr.sprite = ProceduralSprites.GetSolidSquare(16);
            bcsr.color = elecWhite;
            bcsr.sortingOrder = 15;

            // Secondary Split Photon Blade (activated on Combo Hit 2)
            GameObject bladeTwin = new GameObject("CyberPhotonBladeTwin");
            bladeTwin.transform.SetParent(_weaponRoot.transform, false);
            _cyberBladeTwin = bladeTwin.transform;
            _cyberBladeTwinSr = bladeTwin.AddComponent<SpriteRenderer>();
            _cyberBladeTwinSr.sprite = ProceduralSprites.GetSpearHead(96, 24);
            _cyberBladeTwinSr.color = neonCyan;
            _cyberBladeTwinSr.sortingOrder = 14;
            bladeTwin.SetActive(false);

            SetCyberBladeForm(0);
        }

        private void BuildCelestialRingVisual()
        {
            Color starWhite = new Color(0.86f, 0.94f, 1.00f);
            Color iceBlue = new Color(0.60f, 0.85f, 1.00f);
            Color eventGold = new Color(0.96f, 0.72f, 0.25f);

            GameObject ringRoot = new GameObject("AstralCelestialRingRoot");
            ringRoot.transform.SetParent(_weaponRoot.transform, false);
            ringRoot.transform.localPosition = new Vector3(0.82f, 0.08f, 0f);

            // Outer golden-rune ring (rotates clockwise via _spinningSubPart)
            GameObject outer = new GameObject("CelestialOuterRing");
            outer.transform.SetParent(ringRoot.transform, false);
            outer.transform.localScale = Vector3.one * 1.18f;
            _primaryRenderer = outer.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetBaguaRing(128);
            _primaryRenderer.color = eventGold;
            _primaryRenderer.sortingOrder = 14;
            _spinningSubPart = outer.transform;

            // Middle icy-star ring (rotates counter-clockwise via _celestialMidRing)
            GameObject mid = new GameObject("CelestialMidRing");
            mid.transform.SetParent(ringRoot.transform, false);
            mid.transform.localScale = Vector3.one * 0.84f;
            _secondaryRenderer = mid.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRing(128, 0.14f);
            _secondaryRenderer.color = iceBlue;
            _secondaryRenderer.sortingOrder = 13;
            _celestialMidRing = mid.transform;

            // Inner glowing starlight diamond core
            GameObject core = new GameObject("CelestialStarCore");
            core.transform.SetParent(ringRoot.transform, false);
            core.transform.localScale = Vector3.one * 0.34f;
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetDiamondStar(64);
            csr.color = starWhite;
            csr.sortingOrder = 15;
        }

        private void BuildBossScepterBladeVisual()
        {
            Color royalGold = new Color(1.00f, 0.78f, 0.18f);
            Color obsidian = new Color(0.10f, 0.08f, 0.14f);
            Color gemPurple = new Color(0.72f, 0.24f, 0.96f);

            // Long gilded royal scepter shaft
            GameObject shaft = new GameObject("ScepterShaft");
            shaft.transform.SetParent(_weaponRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0.95f, 0f, 0f);
            shaft.transform.localScale = new Vector3(2.05f, 0.12f, 1f);
            _secondaryRenderer = shaft.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
            _secondaryRenderer.color = royalGold;
            _secondaryRenderer.sortingOrder = 12;

            // Golden crescent-moon sovereign blade at tip
            GameObject blade = new GameObject("ScepterCrescentBlade");
            blade.transform.SetParent(_weaponRoot.transform, false);
            blade.transform.localPosition = new Vector3(1.92f, 0.16f, 0f);
            blade.transform.localScale = new Vector3(1.15f, 1.05f, 1f);
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, -22f);
            _primaryRenderer = blade.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSlashCrescent(128);
            _primaryRenderer.color = Color.Lerp(royalGold, Color.white, 0.25f);
            _primaryRenderer.sortingOrder = 14;

            // Royal purple-gold core gem near hilt
            GameObject core = new GameObject("ScepterCoreGem");
            core.transform.SetParent(_weaponRoot.transform, false);
            core.transform.localPosition = new Vector3(1.52f, 0f, 0f);
            core.transform.localScale = Vector3.one * 0.34f;
            var csr = core.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetDiamondStar(64);
            csr.color = gemPurple;
            csr.sortingOrder = 15;
            _spinningSubPart = core.transform;

            GameObject pommel = new GameObject("ScepterPommel");
            pommel.transform.SetParent(_weaponRoot.transform, false);
            pommel.transform.localPosition = new Vector3(-0.08f, 0f, 0f);
            pommel.transform.localScale = Vector3.one * 0.24f;
            var psr = pommel.AddComponent<SpriteRenderer>();
            psr.sprite = ProceduralSprites.GetCircle(32);
            psr.color = obsidian;
            psr.sortingOrder = 13;
        }

        private void BuildBossVoidScytheVisual()
        {
            Color abyssBlack = new Color(0.05f, 0.02f, 0.08f);
            Color voidPurple = new Color(0.62f, 0.14f, 0.96f);
            Color voidCrimson = new Color(0.95f, 0.12f, 0.45f);

            // Long obsidian-violet scythe shaft
            GameObject shaft = new GameObject("VoidScytheShaft");
            shaft.transform.SetParent(_weaponRoot.transform, false);
            shaft.transform.localPosition = new Vector3(1.05f, 0f, 0f);
            shaft.transform.localScale = new Vector3(2.35f, 0.13f, 1f);
            _secondaryRenderer = shaft.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 16, 4);
            _secondaryRenderer.color = abyssBlack;
            _secondaryRenderer.sortingOrder = 12;

            // Spinning Astral Ring at scythe joint
            GameObject jointRing = new GameObject("VoidScytheJointRing");
            jointRing.transform.SetParent(_weaponRoot.transform, false);
            jointRing.transform.localPosition = new Vector3(2.05f, 0f, 0f);
            jointRing.transform.localScale = Vector3.one * 0.62f;
            var jrsr = jointRing.AddComponent<SpriteRenderer>();
            jrsr.sprite = ProceduralSprites.GetBaguaRing(128);
            jrsr.color = voidPurple;
            jrsr.sortingOrder = 14;
            _spinningSubPart = jointRing.transform;

            // Colossal curved scythe blade (black-violet with blazing crimson edge)
            GameObject bladeOuter = new GameObject("VoidScytheBladeEdge");
            bladeOuter.transform.SetParent(_weaponRoot.transform, false);
            bladeOuter.transform.localPosition = new Vector3(2.12f, -0.58f, 0f);
            bladeOuter.transform.localScale = new Vector3(1.45f, 1.55f, 1f);
            bladeOuter.transform.localRotation = Quaternion.Euler(0f, 0f, -112f);
            _primaryRenderer = bladeOuter.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSlashCrescent(128);
            _primaryRenderer.color = voidCrimson;
            _primaryRenderer.sortingOrder = 15;

            GameObject bladeCore = new GameObject("VoidScytheBladeCore");
            bladeCore.transform.SetParent(bladeOuter.transform, false);
            bladeCore.transform.localScale = new Vector3(0.84f, 0.84f, 1f);
            var bcsr = bladeCore.AddComponent<SpriteRenderer>();
            bcsr.sprite = ProceduralSprites.GetSlashCrescent(128);
            bcsr.color = abyssBlack;
            bcsr.sortingOrder = 16;
        }

        private float GetStoryWeaponTrailTipX(WeaponType wt)
        {
            switch (wt)
            {
                case WeaponType.WindTome:         return 0.95f;
                case WeaponType.BloodmoonKatana:  return 1.55f;
                case WeaponType.ForgeHammer:      return 1.50f;
                case WeaponType.CyberLightblade:  return 1.65f;
                case WeaponType.CelestialRing:    return 1.05f;
                case WeaponType.BossScepterBlade: return 2.05f;
                case WeaponType.BossVoidScythe:   return 2.25f;
                default:                          return 1.35f;
            }
        }

        private void AnimateStoryWeaponAttack(float progress, int hitIndex, bool isHeavy)
        {
            if (_weaponRoot == null) return;

            if (weaponType == WeaponType.WindTome)
            {
                // Book hovers forward and snaps its pages wide open to unleash wind blades
                float openPulse = Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI);
                float tomeFwd = Mathf.Lerp(0f, isHeavy ? 0.65f : 0.42f, openPulse);
                float tomeLift = Mathf.Lerp(0f, isHeavy ? 0.32f : 0.16f, openPulse);
                _weaponRoot.transform.localPosition = new Vector3(tomeFwd, tomeLift, 0f);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0f, 0f, (hitIndex % 2 == 0 ? 12f : -12f) * openPulse);
                if (_tomeLeftPage != null)
                {
                    _tomeLeftPage.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(10f, isHeavy ? 42f : 28f, openPulse));
                    _tomeLeftPage.localPosition = new Vector3(Mathf.Lerp(-0.14f, -0.22f, openPulse), 0f, 0f);
                }
                if (_tomeRightPage != null)
                {
                    _tomeRightPage.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-10f, isHeavy ? -42f : -28f, openPulse));
                    _tomeRightPage.localPosition = new Vector3(Mathf.Lerp(0.14f, 0.22f, openPulse), 0f, 0f);
                }
                return;
            }

            float swingAngle;
            float fwd;
            if (progress < 0.22f)
            {
                float u = progress / 0.22f;
                swingAngle = Mathf.Lerp(0f, isHeavy ? 85f : 58f, u);
                fwd = Mathf.Lerp(0f, -0.25f, u);
            }
            else if (progress < 0.62f)
            {
                float u = (progress - 0.22f) / 0.40f;
                float snap = 1f - Mathf.Pow(1f - u, 3f);
                swingAngle = Mathf.Lerp(isHeavy ? 85f : 58f, isHeavy ? -95f : -68f, snap);
                fwd = Mathf.Lerp(-0.25f, isHeavy ? 1.15f : 0.78f, snap);
            }
            else
            {
                float u = (progress - 0.62f) / 0.38f;
                swingAngle = Mathf.Lerp(isHeavy ? -95f : -68f, 0f, u);
                fwd = Mathf.Lerp(isHeavy ? 1.15f : 0.78f, 0f, u);
            }

            if (hitIndex % 2 == 1) swingAngle = -swingAngle;
            _weaponRoot.transform.localPosition = new Vector3(fwd, 0f, 0f);
            _weaponRoot.transform.localRotation = Quaternion.Euler(0f, 0f, swingAngle);
        }

        private void AnimateStorySkillCast(SkillId skill, float progress)
        {
            if (_weaponRoot == null) return;
            if (skill == SkillId.BloodmoonSwords)
            {
                float vib = Mathf.Sin(progress * Mathf.PI * 16f) * 0.05f;
                _weaponRoot.transform.localPosition = new Vector3(-0.2f + vib, 0.12f, 0f);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-20f, 35f, progress));
                if (_floatingBloodSwords != null)
                {
                    for (int i = 0; i < _floatingBloodSwords.Length; i++)
                    {
                        if (_floatingBloodSwords[i] == null) continue;
                        _floatingBloodSwords[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(progress * 40f + i) * 12f);
                    }
                }
                return;
            }
            float vibrate = Mathf.Sin(progress * Mathf.PI * 10f) * 0.06f;
            _weaponRoot.transform.localPosition = new Vector3(0.35f + vibrate, 0.35f * progress, 0f);
            _weaponRoot.transform.localRotation = Quaternion.Euler(0f, 0f, progress * 360f);
        }
    }
}
