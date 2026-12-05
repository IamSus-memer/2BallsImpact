using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.VFX
{
    /// <summary>
    /// Overwhelming V2 Boss & Elite Visual Aura/Silhouette Rig powered by URP 2D HDR Bloom,
    /// installed 512x512 CC0 Kenney VFX PNGs (magic circles, twirl vortexes, flames, flares, sparks),
    /// Unity ParticleSystem continuous energy auras, and plug-and-play high-res Boss PNG support.
    /// Attached strictly inside _skinDecorRoot so physics hitboxes remain 100% untouched.
    /// </summary>
    public class BossVisualOverhaulRig : MonoBehaviour
    {
        private Transform _outerHalo;
        private Transform _innerHalo;
        private Transform _coreFlare;
        private Transform _wingLeft;
        private Transform _wingRight;
        private SpriteRenderer _rimOutlineSr;
        private Rigidbody2D _ownerRb;

        private float _outerSpinSpeed = -26f;
        private float _innerSpinSpeed = 48f;
        private float _baseWingAngle = 18f;
        private float _wingPulseAmp = 6f;
        private float _animTime = 0f;
        private Color _rimBaseColor = Color.white;

        public bool HasHighResBossArt { get; private set; } = false;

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
            float wingScale = 1.6f;
            float auraRate = 22f;
            bool chaoticVoid = false;
            float artWorldSize = 2.05f;

            switch (skin)
            {
                case SkinType.BossBrother: // Elite 1 — Đại Sư Huynh (Wind Swordmaster)
                    artKey = "boss_elite1_wind";
                    primaryCol = new Color(0.24f, 0.94f, 0.96f);
                    secondaryCol = new Color(0.75f, 1.00f, 0.92f);
                    outerVfxName = "twirl_02";
                    innerVfxName = "magic_02";
                    wingVfxName = "slash_02";
                    outerScale = 2.65f;
                    innerScale = 1.95f;
                    wingScale = 1.45f;
                    _outerSpinSpeed = -42f;
                    _innerSpinSpeed = 62f;
                    auraRate = 22f;
                    break;

                case SkinType.BossBloodLeader: // Elite 2 — Thủ Lĩnh Huyết Nguyệt
                    artKey = "boss_elite2_bloodmoon";
                    primaryCol = new Color(0.98f, 0.14f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.48f, 0.28f);
                    outerVfxName = "magic_04";
                    innerVfxName = "flame_04";
                    wingVfxName = "flame_05";
                    outerScale = 2.85f;
                    innerScale = 2.05f;
                    wingScale = 1.75f;
                    _outerSpinSpeed = -28f;
                    _innerSpinSpeed = 42f;
                    auraRate = 26f;
                    break;

                case SkinType.BossForgeMaster: // Elite 3 — Tổng Quản Lò Rèn
                    artKey = "boss_elite3_forge";
                    primaryCol = new Color(1.00f, 0.48f, 0.10f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.28f);
                    outerVfxName = "scorch_02";
                    innerVfxName = "fire_02";
                    wingVfxName = "flame_02";
                    outerScale = 2.95f;
                    innerScale = 2.15f;
                    wingScale = 1.85f;
                    _outerSpinSpeed = -22f;
                    _innerSpinSpeed = 35f;
                    auraRate = 28f;
                    break;

                case SkinType.BossCyberCommander: // Elite 4 — Thống Lĩnh Cyber
                    artKey = "boss_elite4_cyber";
                    primaryCol = new Color(0.05f, 0.94f, 1.00f);
                    secondaryCol = new Color(0.90f, 0.22f, 0.98f);
                    outerVfxName = "magic_05";
                    innerVfxName = "circle_03";
                    wingVfxName = "spark_05";
                    outerScale = 2.85f;
                    innerScale = 2.00f;
                    wingScale = 2.15f;
                    _outerSpinSpeed = -38f;
                    _innerSpinSpeed = 68f;
                    auraRate = 26f;
                    break;

                case SkinType.BossAstralGuardian: // Elite 5 — Hộ Vệ Tinh Tú
                    artKey = "boss_elite5_astral";
                    primaryCol = new Color(0.54f, 0.86f, 1.00f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.36f);
                    outerVfxName = "magic_03";
                    innerVfxName = "star_08";
                    wingVfxName = "light_03";
                    outerScale = 3.10f;
                    innerScale = 2.25f;
                    wingScale = 1.95f;
                    _outerSpinSpeed = -24f;
                    _innerSpinSpeed = 46f;
                    auraRate = 28f;
                    break;

                case SkinType.BossEmperor: // Final Boss Phase 1 — Hoàng Đế Phán Quyết
                    artKey = "boss_final_p1_emperor";
                    primaryCol = new Color(1.00f, 0.84f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.42f, 0.18f);
                    outerVfxName = "magic_01";
                    innerVfxName = "star_07";
                    wingVfxName = "light_02";
                    outerScale = 3.55f;
                    innerScale = 2.55f;
                    wingScale = 2.35f;
                    _outerSpinSpeed = -20f;
                    _innerSpinSpeed = 38f;
                    auraRate = 32f;
                    artWorldSize = 2.25f;
                    break;

                case SkinType.BossVoidSovereign: // Final Boss Phase 2 — Chúa Tể Hỗn Mang (OVERWHELMING GOD FORM!)
                    artKey = "boss_final_p2_void";
                    primaryCol = new Color(0.98f, 0.14f, 0.50f);
                    secondaryCol = new Color(0.60f, 0.18f, 1.00f);
                    outerVfxName = "twirl_03";
                    innerVfxName = "magic_04";
                    wingVfxName = "flame_05";
                    outerScale = 4.10f;
                    innerScale = 3.10f;
                    wingScale = 2.85f;
                    _outerSpinSpeed = -46f;
                    _innerSpinSpeed = 76f;
                    _wingPulseAmp = 9f;
                    auraRate = 40f;
                    chaoticVoid = true;
                    artWorldSize = 2.45f;
                    break;

                default:
                    return;
            }

            Material hdrAddMat = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            _rimBaseColor = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.35f), 1.45f);

            // 1. Optional Plug-and-Play High-Res Boss PNG Sprite (automatically activates when file is present)
            Sprite bossArtSpr = ArtAssetLoader.LoadBossSprite(artKey);
            if (bossArtSpr != null)
            {
                HasHighResBossArt = true;
                if (bodySr != null) bodySr.enabled = false;
                if (eyeSr != null) eyeSr.enabled = false;

                GameObject artObj = new GameObject("BossHighResArtBody");
                artObj.transform.SetParent(transform, false);
                artObj.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                SpriteRenderer artSr = artObj.AddComponent<SpriteRenderer>();
                artSr.sprite = bossArtSpr;
                artSr.color = Color.white;
                artSr.sortingOrder = 11;
                float spriteMaxDim = Mathf.Max(bossArtSpr.bounds.size.x, bossArtSpr.bounds.size.y, 0.01f);
                artObj.transform.localScale = Vector3.one * (artWorldSize / spriteMaxDim);
            }

            // 2. Crisp Bright High-Contrast Rim-Light Outline (prevents dark Boss armor from blending into dark arenas!)
            GameObject rimObj = new GameObject("BossRimOutline");
            rimObj.transform.SetParent(transform, false);
            rimObj.transform.localScale = Vector3.one * (chaoticVoid ? 1.38f : 1.28f);
            _rimOutlineSr = rimObj.AddComponent<SpriteRenderer>();
            Sprite rimSpr = ArtAssetLoader.LoadKenneyVfxSprite("circle_05") ?? ProceduralSprites.GetRing(128, 0.14f);
            _rimOutlineSr.sprite = rimSpr;
            _rimOutlineSr.sharedMaterial = hdrAddMat;
            _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, 0.85f);
            _rimOutlineSr.sortingOrder = 9;

            // Boost base glow halo with HDR Additive Bloom
            if (glowSr != null)
            {
                glowSr.sharedMaterial = hdrAddMat;
                Color gCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.35f);
                gCol.a = chaoticVoid ? 0.62f : 0.48f;
                glowSr.color = gCol;
            }

            // 3. Colossal Counter-Rotating 512x512 Kenney CC0 Magic Circle & Vortex Halo Behind Boss
            Sprite outerSpr = ArtAssetLoader.LoadKenneyVfxSprite(outerVfxName) ?? ProceduralSprites.GetBaguaRing(128);
            GameObject outerObj = new GameObject("BossOuterVfxHalo");
            outerObj.transform.SetParent(transform, false);
            outerObj.transform.localPosition = new Vector3(0f, 0.05f, 0.02f);
            outerObj.transform.localScale = Vector3.one * outerScale;
            SpriteRenderer outerSr = outerObj.AddComponent<SpriteRenderer>();
            outerSr.sprite = outerSpr;
            outerSr.sharedMaterial = hdrAddMat;
            Color oc = GraphicsPipelineBootstrap.ToHDRColor(secondaryCol, 1.35f);
            oc.a = chaoticVoid ? 0.72f : 0.52f;
            outerSr.color = oc;
            outerSr.sortingOrder = 5;
            _outerHalo = outerObj.transform;

            Sprite innerSpr = ArtAssetLoader.LoadKenneyVfxSprite(innerVfxName) ?? ProceduralSprites.GetRing(128, 0.10f);
            GameObject innerObj = new GameObject("BossInnerVfxHalo");
            innerObj.transform.SetParent(transform, false);
            innerObj.transform.localPosition = new Vector3(0f, 0.05f, 0.01f);
            innerObj.transform.localScale = Vector3.one * innerScale;
            SpriteRenderer innerSr = innerObj.AddComponent<SpriteRenderer>();
            innerSr.sprite = innerSpr;
            innerSr.sharedMaterial = hdrAddMat;
            Color ic = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.50f);
            ic.a = chaoticVoid ? 0.80f : 0.60f;
            innerSr.color = ic;
            innerSr.sortingOrder = 6;
            _innerHalo = innerObj.transform;

            // Core Divine / Chaos Star Flare behind shoulders
            Sprite flareSpr = ArtAssetLoader.LoadKenneyVfxSprite("flare_01") ?? ProceduralSprites.GetGlowHalo(128);
            GameObject flareObj = new GameObject("BossCoreFlare");
            flareObj.transform.SetParent(transform, false);
            flareObj.transform.localPosition = new Vector3(0f, 0.10f, 0.01f);
            flareObj.transform.localScale = Vector3.one * (chaoticVoid ? 2.4f : 1.75f);
            SpriteRenderer flareSr = flareObj.AddComponent<SpriteRenderer>();
            flareSr.sprite = flareSpr;
            flareSr.sharedMaterial = hdrAddMat;
            Color fc = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.45f), 1.45f);
            fc.a = chaoticVoid ? 0.65f : 0.42f;
            flareSr.color = fc;
            flareSr.sortingOrder = 7;
            _coreFlare = flareObj.transform;

            // 4. Sweeping Imposing Energy Wings / Shoulder Mantles (Flank Left & Right of Boss!)
            if (!string.IsNullOrEmpty(wingVfxName))
            {
                Sprite wingSpr = ArtAssetLoader.LoadKenneyVfxSprite(wingVfxName);
                if (wingSpr != null)
                {
                    _wingLeft = CreateWingLayer("BossEnergyWing_L", wingSpr, hdrAddMat, primaryCol, secondaryCol, -1, wingScale, chaoticVoid);
                    _wingRight = CreateWingLayer("BossEnergyWing_R", wingSpr, hdrAddMat, primaryCol, secondaryCol, 1, wingScale, chaoticVoid);
                }
            }

            // 5. Extra Ground Power Sigil Ring right below Boss feet (gives unmistakable "BOSS" presence)
            GameObject footSigil = new GameObject("BossFootPowerSigil");
            footSigil.transform.SetParent(transform, false);
            footSigil.transform.localPosition = new Vector3(0f, -0.58f, 0.03f);
            footSigil.transform.localScale = new Vector3(chaoticVoid ? 2.5f : 1.95f, chaoticVoid ? 0.58f : 0.44f, 1f);
            SpriteRenderer footSr = footSigil.AddComponent<SpriteRenderer>();
            footSr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_02") ?? ProceduralSprites.GetRing(128, 0.14f);
            footSr.sharedMaterial = hdrAddMat;
            Color fCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.35f);
            fCol.a = 0.62f;
            footSr.color = fCol;
            footSr.sortingOrder = 4;

            // 6. Continuous Real Unity ParticleSystem Boss Aura
            ParticleVFXFactory.AttachBossAuraParticles(
                transform,
                primaryCol,
                secondaryCol,
                radius: chaoticVoid ? 1.35f : 1.05f,
                emissionRate: auraRate,
                chaoticVoid: chaoticVoid
            );
        }

        private Transform CreateWingLayer(string name, Sprite spr, Material addMat, Color primary, Color secondary, int side, float scale, bool doubleTier)
        {
            GameObject pivot = new GameObject(name);
            pivot.transform.SetParent(transform, false);
            pivot.transform.localPosition = new Vector3(side * 0.28f, 0.18f, 0.02f);

            GameObject mainBlade = new GameObject("WingMain");
            mainBlade.transform.SetParent(pivot.transform, false);
            mainBlade.transform.localPosition = new Vector3(side * (scale * 0.42f), scale * 0.14f, 0f);
            mainBlade.transform.localScale = new Vector3(side * scale, scale * 0.72f, 1f);
            mainBlade.transform.localRotation = Quaternion.Euler(0f, 0f, side * -18f);
            SpriteRenderer sr = mainBlade.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sharedMaterial = addMat;
            Color wc = GraphicsPipelineBootstrap.ToHDRColor(primary, 1.48f);
            wc.a = doubleTier ? 0.88f : 0.66f;
            sr.color = wc;
            sr.sortingOrder = 6;

            if (doubleTier)
            {
                // Phase 2 Chaos Void Sovereign gets HUGE secondary crimson-violet upper/lower wing feathers!
                Sprite secSpr = ArtAssetLoader.LoadKenneyVfxSprite("slash_04") ?? spr;
                GameObject upperBlade = new GameObject("WingUpperChaos");
                upperBlade.transform.SetParent(pivot.transform, false);
                upperBlade.transform.localPosition = new Vector3(side * (scale * 0.56f), scale * 0.42f, 0f);
                upperBlade.transform.localScale = new Vector3(side * scale * 1.15f, scale * 0.58f, 1f);
                upperBlade.transform.localRotation = Quaternion.Euler(0f, 0f, side * 24f);
                SpriteRenderer usr = upperBlade.AddComponent<SpriteRenderer>();
                usr.sprite = secSpr;
                usr.sharedMaterial = addMat;
                Color uc = GraphicsPipelineBootstrap.ToHDRColor(secondary, 1.55f);
                uc.a = 0.84f;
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
                float pulse = 1.0f + 0.12f * Mathf.Sin(_animTime * 4.2f);
                _coreFlare.Rotate(0f, 0f, 18f * dt);
                _coreFlare.localScale = Vector3.one * (1.75f * pulse);
            }

            float velTilt = 0f;
            if (_ownerRb != null)
            {
                velTilt = Mathf.Clamp(_ownerRb.linearVelocity.x * -1.4f, -14f, 14f);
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

            if (_rimOutlineSr != null)
            {
                float a = 0.68f + 0.24f * Mathf.Sin(_animTime * 5.0f);
                _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, a);
            }
        }
    }
}
