using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Disciplined V3 Boss & Elite Visual Rig:
    /// - Keeps Elite auras sleek, compact & refined (never swallowing weapons or skills!).
    /// - Gives High-Res Transparent Boss Character PNGs (Assets/Resources/Art/Bosses/) full center-stage presence
    ///   aligned cleanly to the ground floor, with crisp subtle aura framing behind shoulders.
    /// - Preserves 100% original CircleCollider2D physics hitbox.
    /// </summary>
    public class BossVisualOverhaulRig : MonoBehaviour
    {
        private Transform _outerHalo;
        private Transform _innerHalo;
        private Transform _coreFlare;
        private Transform _wingLeft;
        private Transform _wingRight;
        private Transform _artBodyTransform;
        private SpriteRenderer _artBodySr;
        private SpriteRenderer _rimOutlineSr;
        private Rigidbody2D _ownerRb;

        private float _outerSpinSpeed = -20f;
        private float _innerSpinSpeed = 34f;
        private float _baseWingAngle = 16f;
        private float _wingPulseAmp = 5f;
        private float _flareBaseScale = 1.10f;
        private float _animTime = 0f;
        private Color _rimBaseColor = Color.white;
        private Vector3 _artBaseScale = Vector3.one;

        public bool HasHighResBossArt { get; private set; } = false;

        /// <summary>
        /// Applies hit-flash, death fade, or reset tint cleanly to High-Res Boss PNG sprites
        /// when the procedural orb _bodyRenderer is disabled.
        /// </summary>
        public void SetArtTint(Color tint)
        {
            if (_artBodySr != null)
            {
                _artBodySr.color = tint;
            }
        }

        public static BossVisualOverhaulRig AttachToBoss(
            Transform decorRoot,
            SkinType skinType,
            SpriteRenderer bodyRenderer,
            SpriteRenderer glowRenderer,
            SpriteRenderer eyeRenderer,
            Rigidbody2D ownerRb)
        {
            if (decorRoot == null) return null;

            GameObject rigObj = new GameObject("BossV2_OverhaulVisualRig");
            rigObj.transform.SetParent(decorRoot, false);
            BossVisualOverhaulRig rig = rigObj.AddComponent<BossVisualOverhaulRig>();
            rig._ownerRb = ownerRb;
            rig.BuildForSkin(skinType, bodyRenderer, glowRenderer, eyeRenderer);
            return rig;
        }

        private void BuildForSkin(SkinType skin, SpriteRenderer bodySr, SpriteRenderer glowSr, SpriteRenderer eyeSr)
        {
            string artKey;
            Color primaryCol;
            Color secondaryCol;
            string outerVfxName;
            string innerVfxName;
            string wingVfxName = null;
            float outerScale;
            float innerScale;
            float outerAlpha = 0.24f;
            float innerAlpha = 0.30f;
            float wingScale = 1.15f;
            float wingAlpha = 0.36f;
            float auraRate = 10f;
            bool chaoticVoid = false;
            float artWorldSize = 2.45f;

            switch (skin)
            {
                case SkinType.BossBrother: // Elite 1 — Đại Sư Huynh (Wind Swordmaster)
                    artKey = "boss_elite1_wind";
                    primaryCol = new Color(0.24f, 0.94f, 0.96f);
                    secondaryCol = new Color(0.75f, 1.00f, 0.92f);
                    outerVfxName = "twirl_02";
                    innerVfxName = "magic_02";
                    outerScale = 1.48f;
                    innerScale = 1.12f;
                    _outerSpinSpeed = -30f;
                    _innerSpinSpeed = 44f;
                    auraRate = 10f;
                    break;

                case SkinType.BossBloodLeader: // Elite 2 — Thủ Lĩnh Huyết Nguyệt
                    artKey = "boss_elite2_bloodmoon";
                    primaryCol = new Color(0.98f, 0.14f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.44f, 0.28f);
                    outerVfxName = "magic_04";
                    innerVfxName = "flame_04";
                    outerScale = 1.56f;
                    innerScale = 1.18f;
                    _outerSpinSpeed = -22f;
                    _innerSpinSpeed = 34f;
                    auraRate = 11f;
                    break;

                case SkinType.BossForgeMaster: // Elite 3 — Tổng Quản Lò Rèn
                    artKey = "boss_elite3_forge";
                    primaryCol = new Color(1.00f, 0.48f, 0.10f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.28f);
                    outerVfxName = "scorch_02";
                    innerVfxName = "fire_02";
                    outerScale = 1.62f;
                    innerScale = 1.22f;
                    _outerSpinSpeed = -18f;
                    _innerSpinSpeed = 28f;
                    auraRate = 12f;
                    break;

                case SkinType.BossCyberCommander: // Elite 4 — Thống Lĩnh Cyber
                    artKey = "boss_elite4_cyber";
                    primaryCol = new Color(0.05f, 0.94f, 1.00f);
                    secondaryCol = new Color(0.90f, 0.22f, 0.98f);
                    outerVfxName = "magic_05";
                    innerVfxName = "circle_03";
                    wingVfxName = "spark_05";
                    outerScale = 1.58f;
                    innerScale = 1.18f;
                    wingScale = 1.18f;
                    wingAlpha = 0.36f;
                    _outerSpinSpeed = -28f;
                    _innerSpinSpeed = 48f;
                    auraRate = 11f;
                    break;

                case SkinType.BossAstralGuardian: // Elite 5 — Hộ Vệ Tinh Tú
                    artKey = "boss_elite5_astral";
                    primaryCol = new Color(0.54f, 0.86f, 1.00f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.36f);
                    outerVfxName = "magic_03";
                    innerVfxName = "star_08";
                    wingVfxName = "light_03";
                    outerScale = 1.66f;
                    innerScale = 1.26f;
                    wingScale = 1.16f;
                    wingAlpha = 0.34f;
                    _outerSpinSpeed = -18f;
                    _innerSpinSpeed = 34f;
                    auraRate = 12f;
                    break;

                case SkinType.BossEmperor: // Final Boss Phase 1 — Hoàng Đế Phán Quyết
                    artKey = "boss_final_p1_emperor";
                    primaryCol = new Color(1.00f, 0.84f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.42f, 0.18f);
                    outerVfxName = "magic_01";
                    innerVfxName = "star_07";
                    outerScale = 1.92f;
                    innerScale = 1.44f;
                    outerAlpha = 0.32f;
                    innerAlpha = 0.38f;
                    _outerSpinSpeed = -16f;
                    _innerSpinSpeed = 28f;
                    auraRate = 14f;
                    artWorldSize = 2.65f;
                    break;

                case SkinType.BossVoidSovereign: // Final Boss Phase 2 — Chúa Tể Hỗn Mang
                    artKey = "boss_final_p2_void";
                    primaryCol = new Color(0.98f, 0.14f, 0.50f);
                    secondaryCol = new Color(0.60f, 0.18f, 1.00f);
                    outerVfxName = "twirl_03";
                    innerVfxName = "magic_04";
                    wingVfxName = "flame_05";
                    outerScale = 2.32f;
                    innerScale = 1.72f;
                    outerAlpha = 0.40f;
                    innerAlpha = 0.46f;
                    wingScale = 1.58f;
                    wingAlpha = 0.48f;
                    _outerSpinSpeed = -34f;
                    _innerSpinSpeed = 52f;
                    _wingPulseAmp = 6.5f;
                    auraRate = 18f;
                    chaoticVoid = true;
                    artWorldSize = 2.75f;
                    break;

                default:
                    return;
            }

            Material hdrAddMat = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            _rimBaseColor = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.32f), 1.30f);

            // 1. High-Res Transparent Boss Character Sprite (center-stage, grounded feet aligned cleanly to collider floor!)
            float groundedArtY = artWorldSize * 0.45f - 0.52f;
            Sprite bossArtSpr = ArtAssetLoader.LoadBossSprite(artKey);
            if (bossArtSpr != null)
            {
                HasHighResBossArt = true;
                if (bodySr != null) bodySr.enabled = false;
                if (eyeSr != null) eyeSr.enabled = false;

                GameObject artObj = new GameObject("BossHighResArtBody");
                artObj.transform.SetParent(transform, false);
                artObj.transform.localPosition = new Vector3(0f, groundedArtY, 0f);
                SpriteRenderer artSr = artObj.AddComponent<SpriteRenderer>();
                artSr.sprite = bossArtSpr;
                artSr.color = Color.white;
                artSr.sortingOrder = 11;
                float spriteMaxDim = Mathf.Max(bossArtSpr.bounds.size.x, bossArtSpr.bounds.size.y, 0.01f);
                _artBaseScale = Vector3.one * (artWorldSize / spriteMaxDim);
                artObj.transform.localScale = _artBaseScale;
                _artBodyTransform = artObj.transform;
                _artBodySr = artSr;
            }

            // 2. Crisp Rim-Light Outline (kept subtle when procedural body is shown; suppressed under full PNG art which already has neon rim)
            GameObject rimObj = new GameObject("BossRimOutline");
            rimObj.transform.SetParent(transform, false);
            rimObj.transform.localScale = Vector3.one * (chaoticVoid ? 1.24f : 1.18f);
            _rimOutlineSr = rimObj.AddComponent<SpriteRenderer>();
            Sprite rimSpr = ArtAssetLoader.LoadKenneyVfxSprite("circle_05") ?? ProceduralSprites.GetRing(128, 0.14f);
            _rimOutlineSr.sprite = rimSpr;
            _rimOutlineSr.sharedMaterial = hdrAddMat;
            _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, HasHighResBossArt ? 0.14f : 0.65f);
            _rimOutlineSr.sortingOrder = 9;

            // Keep base glow refined so weapon & skill effects always stay the brightest visual elements
            if (glowSr != null)
            {
                glowSr.sharedMaterial = hdrAddMat;
                Color gCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.15f);
                gCol.a = chaoticVoid ? 0.36f : 0.24f;
                glowSr.color = gCol;
            }

            // 3. Compact, Disciplined Counter-Rotating Kenney Magic Halo behind Boss shoulders
            Vector3 haloCenter = HasHighResBossArt ? new Vector3(0f, groundedArtY + 0.08f, 0.02f) : new Vector3(0f, 0.05f, 0.02f);
            Sprite outerSpr = ArtAssetLoader.LoadKenneyVfxSprite(outerVfxName) ?? ProceduralSprites.GetBaguaRing(128);
            GameObject outerObj = new GameObject("BossOuterVfxHalo");
            outerObj.transform.SetParent(transform, false);
            outerObj.transform.localPosition = haloCenter;
            outerObj.transform.localScale = Vector3.one * outerScale;
            SpriteRenderer outerSr = outerObj.AddComponent<SpriteRenderer>();
            outerSr.sprite = outerSpr;
            outerSr.sharedMaterial = hdrAddMat;
            Color oc = GraphicsPipelineBootstrap.ToHDRColor(secondaryCol, 1.18f);
            oc.a = outerAlpha;
            outerSr.color = oc;
            outerSr.sortingOrder = 5;
            _outerHalo = outerObj.transform;

            Sprite innerSpr = ArtAssetLoader.LoadKenneyVfxSprite(innerVfxName) ?? ProceduralSprites.GetRing(128, 0.10f);
            GameObject innerObj = new GameObject("BossInnerVfxHalo");
            innerObj.transform.SetParent(transform, false);
            innerObj.transform.localPosition = haloCenter + new Vector3(0f, 0f, -0.01f);
            innerObj.transform.localScale = Vector3.one * innerScale;
            SpriteRenderer innerSr = innerObj.AddComponent<SpriteRenderer>();
            innerSr.sprite = innerSpr;
            innerSr.sharedMaterial = hdrAddMat;
            Color ic = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.22f);
            ic.a = innerAlpha;
            innerSr.color = ic;
            innerSr.sortingOrder = 6;
            _innerHalo = innerObj.transform;

            // Subtle Core Accent Flare behind shoulders
            _flareBaseScale = chaoticVoid ? 1.45f : 1.05f;
            Sprite flareSpr = ArtAssetLoader.LoadKenneyVfxSprite("flare_01") ?? ProceduralSprites.GetGlowHalo(128);
            GameObject flareObj = new GameObject("BossCoreFlare");
            flareObj.transform.SetParent(transform, false);
            flareObj.transform.localPosition = haloCenter + new Vector3(0f, 0.05f, -0.01f);
            flareObj.transform.localScale = Vector3.one * _flareBaseScale;
            SpriteRenderer flareSr = flareObj.AddComponent<SpriteRenderer>();
            flareSr.sprite = flareSpr;
            flareSr.sharedMaterial = hdrAddMat;
            Color fc = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.4f), 1.15f);
            fc.a = chaoticVoid ? 0.34f : 0.18f;
            flareSr.color = fc;
            flareSr.sortingOrder = 7;
            _coreFlare = flareObj.transform;

            // 4. Disciplined Energy Wing Accents (ONLY on winged archetypes: Cyber, Astral & Final Boss P2)
            if (!string.IsNullOrEmpty(wingVfxName))
            {
                Sprite wingSpr = ArtAssetLoader.LoadKenneyVfxSprite(wingVfxName);
                if (wingSpr != null)
                {
                    _wingLeft = CreateWingLayer("BossEnergyWing_L", wingSpr, hdrAddMat, primaryCol, secondaryCol, -1, wingScale, wingAlpha, chaoticVoid);
                    _wingRight = CreateWingLayer("BossEnergyWing_R", wingSpr, hdrAddMat, primaryCol, secondaryCol, 1, wingScale, wingAlpha, chaoticVoid);
                }
            }

            // 5. Sleek Ground Power Sigil right beneath Boss feet
            GameObject footSigil = new GameObject("BossFootPowerSigil");
            footSigil.transform.SetParent(transform, false);
            footSigil.transform.localPosition = new Vector3(0f, -0.58f, 0.03f);
            footSigil.transform.localScale = new Vector3(chaoticVoid ? 1.85f : 1.45f, chaoticVoid ? 0.42f : 0.32f, 1f);
            SpriteRenderer footSr = footSigil.AddComponent<SpriteRenderer>();
            footSr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_02") ?? ProceduralSprites.GetRing(128, 0.14f);
            footSr.sharedMaterial = hdrAddMat;
            Color fCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.18f);
            fCol.a = 0.38f;
            footSr.color = fCol;
            footSr.sortingOrder = 4;

            // 6. Refined Unity ParticleSystem Boss Aura (focused radius so it frames without cluttering)
            ParticleVFXFactory.AttachBossAuraParticles(
                transform,
                primaryCol,
                secondaryCol,
                radius: chaoticVoid ? 0.95f : 0.72f,
                emissionRate: auraRate,
                chaoticVoid: chaoticVoid
            );
        }

        private Transform CreateWingLayer(string name, Sprite spr, Material addMat, Color primary, Color secondary, int side, float scale, float alpha, bool doubleTier)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(side * 0.26f, 0.22f, 0.02f);

            GameObject mainBlade = new GameObject("WingMain");
            mainBlade.transform.SetParent(pivot.transform, false);
            mainBlade.transform.localPosition = new Vector3(side * (scale * 0.40f), scale * 0.14f, 0f);
            mainBlade.transform.localScale = new Vector3(side * scale, scale * 0.62f, 1f);
            mainBlade.transform.localRotation = Quaternion.Euler(0f, 0f, side * -18f);
            SpriteRenderer sr = mainBlade.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sharedMaterial = addMat;
            Color wc = GraphicsPipelineBootstrap.ToHDRColor(primary, 1.25f);
            wc.a = alpha;
            sr.color = wc;
            sr.sortingOrder = 6;

            if (doubleTier)
            {
                Sprite secSpr = ArtAssetLoader.LoadKenneyVfxSprite("slash_04") ?? spr;
                GameObject upperBlade = new GameObject("WingUpperChaos");
                upperBlade.transform.SetParent(pivot.transform, false);
                upperBlade.transform.localPosition = new Vector3(side * (scale * 0.52f), scale * 0.36f, 0f);
                upperBlade.transform.localScale = new Vector3(side * scale * 1.05f, scale * 0.50f, 1f);
                upperBlade.transform.localRotation = Quaternion.Euler(0f, 0f, side * 22f);
                SpriteRenderer usr = upperBlade.AddComponent<SpriteRenderer>();
                usr.sprite = secSpr;
                usr.sharedMaterial = addMat;
                Color uc = GraphicsPipelineBootstrap.ToHDRColor(secondary, 1.30f);
                uc.a = alpha * 0.92f;
                usr.color = uc;
                usr.sortingOrder = 7;
            }

            return pivot.transform;
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            _animTime += dt;

            if (_outerHalo != null)
            {
                _outerHalo.Rotate(0f, 0f, _outerSpinSpeed * dt);
            }
            if (_innerHalo != null)
            {
                _innerHalo.Rotate(0f, 0f, _innerSpinSpeed * dt);
            }
            if (_coreFlare != null)
            {
                float pulse = 1.0f + 0.09f * Mathf.Sin(_animTime * 3.8f);
                _coreFlare.Rotate(0f, 0f, 14f * dt);
                _coreFlare.localScale = Vector3.one * (_flareBaseScale * pulse);
            }
            if (_artBodyTransform != null)
            {
                // Subtle alive combat breathing on high-res Boss PNG character
                float breatheY = 1.0f + 0.022f * Mathf.Sin(_animTime * 3.2f);
                float breatheX = 1.0f - 0.012f * Mathf.Sin(_animTime * 3.2f);
                _artBodyTransform.localScale = new Vector3(_artBaseScale.x * breatheX, _artBaseScale.y * breatheY, 1f);
            }

            float velTilt = 0f;
            if (_ownerRb != null)
            {
                velTilt = Mathf.Clamp(_ownerRb.linearVelocity.x * -1.2f, -12f, 12f);
            }
            float wingFlap = Mathf.Sin(_animTime * 3.4f) * _wingPulseAmp;
            if (_wingLeft != null)
            {
                _wingLeft.localRotation = Quaternion.Euler(0f, 0f, _baseWingAngle + wingFlap + velTilt);
            }
            if (_wingRight != null)
            {
                _wingRight.localRotation = Quaternion.Euler(0f, 0f, -(_baseWingAngle + wingFlap) + velTilt);
            }

            if (_rimOutlineSr != null && !HasHighResBossArt)
            {
                float a = 0.52f + 0.18f * Mathf.Sin(_animTime * 4.5f);
                _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, a);
            }
        }
    }
}
