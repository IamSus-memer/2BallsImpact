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
        private Transform _royalCapeOuter;
        private Transform _royalCapeInner;
        private Transform _demonWingLeft;
        private Transform _demonWingRight;
        private SpriteRenderer _rimOutlineSr;
        private Rigidbody2D _ownerRb;
        private readonly System.Collections.Generic.List<SpriteRenderer> _craftTintRenderers = new System.Collections.Generic.List<SpriteRenderer>();
        private readonly System.Collections.Generic.List<Color> _craftBaseColors = new System.Collections.Generic.List<Color>();

        private float _outerSpinSpeed = -20f;
        private float _innerSpinSpeed = 34f;
        private float _baseWingAngle = 16f;
        private float _wingPulseAmp = 5f;
        private float _flareBaseScale = 1.10f;
        private float _animTime = 0f;
        private Color _rimBaseColor = Color.white;

        public bool HasHighResBossArt { get; private set; } = false;
        public bool HasHighResAccessory { get; private set; } = false;
        public bool HasProceduralCraftRig { get; private set; } = false;
        public bool HasBossEmperorCape => _royalCapeOuter != null;
        public bool HasBossDemonWings => _demonWingLeft != null && _demonWingRight != null;
        public bool HasTintableArt => HasHighResBossArt || HasHighResAccessory || _craftTintRenderers.Count > 0;
        public float AuraScaleMultiplier { get; private set; } = 1.25f;

        /// <summary>
        /// Registers a procedural geometric boss craft renderer (headgear, cape, demon wings, armor plates)
        /// so hit-flash, death fade, and round reset tint sync seamlessly with the 2D Shadow Sphere body.
        /// </summary>
        public void RegisterCraftTintRenderer(SpriteRenderer sr)
        {
            if (sr == null) return;
            _craftTintRenderers.Add(sr);
            _craftBaseColors.Add(sr.color);
        }

        /// <summary>
        /// Applies hit-flash, death fade, or reset tint cleanly to Boss craft sprites
        /// in sync with the 2D Shadow Sphere body renderer.
        /// </summary>
        public void SetArtTint(Color tint)
        {
            bool isRestore = tint.r >= 0.99f && tint.g >= 0.99f && tint.b >= 0.99f && tint.a >= 0.99f;
            for (int i = 0; i < _craftTintRenderers.Count; i++)
            {
                SpriteRenderer sr = _craftTintRenderers[i];
                if (sr == null) continue;
                Color baseCol = _craftBaseColors[i];
                if (isRestore)
                {
                    sr.color = baseCol;
                }
                else
                {
                    // Preserve base hue on alpha fade, brighten cleanly on white hit-flash
                    float flashMix = (tint.r > 0.9f && tint.g > 0.9f && tint.b > 0.9f && tint.a > 0.9f) ? 0.65f : 0f;
                    Color c = flashMix > 0f
                        ? Color.Lerp(baseCol, Color.white, flashMix)
                        : new Color(baseCol.r * tint.r, baseCol.g * tint.g, baseCol.b * tint.b, baseCol.a * tint.a);
                    sr.color = c;
                }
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
            Color primaryCol;
            Color secondaryCol;
            string outerVfxName;
            string innerVfxName;
            string wingVfxName = null;
            float outerScale;
            float innerScale;
            float outerAlpha = 0.34f;
            float innerAlpha = 0.42f;
            float wingScale = 1.18f;
            float wingAlpha = 0.44f;
            float auraRate = 12f;
            bool chaoticVoid = false;
            bool isFinalBoss = false;

            switch (skin)
            {
                case SkinType.BossBrother: // Elite 1 — Đại Sư Huynh
                    primaryCol = new Color(0.24f, 0.94f, 0.96f);
                    secondaryCol = new Color(0.75f, 1.00f, 0.92f);
                    outerVfxName = "twirl_02";
                    innerVfxName = "magic_02";
                    outerScale = 1.48f;
                    innerScale = 1.12f;
                    _outerSpinSpeed = -30f;
                    _innerSpinSpeed = 44f;
                    auraRate = 12f;
                    break;

                case SkinType.BossBloodLeader: // Elite 2 — Thủ Lĩnh Huyết Nguyệt
                    primaryCol = new Color(0.98f, 0.14f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.44f, 0.28f);
                    outerVfxName = "magic_04";
                    innerVfxName = "flame_04";
                    outerScale = 1.56f;
                    innerScale = 1.18f;
                    _outerSpinSpeed = -22f;
                    _innerSpinSpeed = 34f;
                    auraRate = 13f;
                    break;

                case SkinType.BossForgeMaster: // Elite 3 — Tổng Quản Lò Rèn
                    primaryCol = new Color(1.00f, 0.48f, 0.10f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.28f);
                    outerVfxName = "scorch_02";
                    innerVfxName = "fire_02";
                    outerScale = 1.62f;
                    innerScale = 1.22f;
                    _outerSpinSpeed = -18f;
                    _innerSpinSpeed = 28f;
                    auraRate = 14f;
                    break;

                case SkinType.BossCyberCommander: // Elite 4 — Thống Lĩnh Cyber
                    primaryCol = new Color(0.05f, 0.94f, 1.00f);
                    secondaryCol = new Color(0.90f, 0.22f, 0.98f);
                    outerVfxName = "magic_05";
                    innerVfxName = "circle_03";
                    wingVfxName = "spark_05";
                    outerScale = 1.58f;
                    innerScale = 1.18f;
                    wingScale = 1.22f;
                    wingAlpha = 0.44f;
                    _outerSpinSpeed = -28f;
                    _innerSpinSpeed = 48f;
                    auraRate = 13f;
                    break;

                case SkinType.BossAstralGuardian: // Elite 5 — Hộ Vệ Tinh Tú
                    primaryCol = new Color(0.54f, 0.86f, 1.00f);
                    secondaryCol = new Color(1.00f, 0.86f, 0.36f);
                    outerVfxName = "magic_03";
                    innerVfxName = "star_08";
                    wingVfxName = "light_03";
                    outerScale = 1.66f;
                    innerScale = 1.26f;
                    wingScale = 1.20f;
                    wingAlpha = 0.42f;
                    _outerSpinSpeed = -18f;
                    _innerSpinSpeed = 34f;
                    auraRate = 14f;
                    break;

                case SkinType.BossEmperor: // Final Boss Phase 1 — Hoàng Đế Phán Quyết (Supreme Crown + Flowing Imperial Cape)
                    primaryCol = new Color(1.00f, 0.84f, 0.24f);
                    secondaryCol = new Color(1.00f, 0.42f, 0.18f);
                    outerVfxName = "magic_01";
                    innerVfxName = "star_07";
                    wingVfxName = null; // V4 Flowing Multi-Layer Imperial Cape takes center stage cleanly!
                    outerScale = 1.92f;
                    innerScale = 1.44f;
                    outerAlpha = 0.40f;
                    innerAlpha = 0.46f;
                    _outerSpinSpeed = -16f;
                    _innerSpinSpeed = 28f;
                    auraRate = 18f;
                    isFinalBoss = true;
                    break;

                case SkinType.BossVoidSovereign: // Final Boss Phase 2 — Chúa Tể Hỗn Mang (Void Horns + Articulated Twin Demon Wings)
                    primaryCol = new Color(0.98f, 0.14f, 0.50f);
                    secondaryCol = new Color(0.60f, 0.18f, 1.00f);
                    outerVfxName = "twirl_03";
                    innerVfxName = "magic_04";
                    wingVfxName = null; // V4 Articulated Twin Demonic Void Wings stand out razor-sharp without fire-blob smudge!
                    outerScale = 2.32f;
                    innerScale = 1.72f;
                    outerAlpha = 0.46f;
                    innerAlpha = 0.52f;
                    _outerSpinSpeed = -34f;
                    _innerSpinSpeed = 52f;
                    _wingPulseAmp = 6.5f;
                    auraRate = 24f;
                    chaoticVoid = true;
                    isFinalBoss = true;
                    break;

                default:
                    return;
            }

            // V3 Overwhelming Sphere-Boss Aura Scaling: +25% for Elites, +50% for Final Boss (P1 & P2)!
            float auraMult = isFinalBoss ? 1.50f : 1.25f;
            AuraScaleMultiplier = auraMult;
            outerScale *= auraMult;
            innerScale *= auraMult;
            wingScale *= auraMult;
            auraRate *= auraMult;

            Material hdrAddMat = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();
            _rimBaseColor = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.30f), 1.40f);

            // Preserve 100% iconic 2D Shadow Sphere identity with crisp procedural geometric craft (zero static PNG stickers!)
            HasHighResBossArt = false;
            HasHighResAccessory = false;
            HasProceduralCraftRig = true;
            if (bodySr != null) bodySr.enabled = true;
            if (eyeSr != null) eyeSr.enabled = true;

            // V4 Signature Dynamic Attachments:
            // - Final Boss Phase 1 (BossEmperor): Flowing multi-layer crimson-gold Royal Imperial Cape!
            // - Final Boss Phase 2 (BossVoidSovereign): Articulated Twin Demonic Void Wings!
            if (skin == SkinType.BossEmperor)
            {
                BuildEmperorFlowingCape(hdrAddMat, primaryCol);
            }
            else if (skin == SkinType.BossVoidSovereign)
            {
                BuildVoidSovereignDemonWings(hdrAddMat, primaryCol, secondaryCol);
            }

            // 2. Crisp Glowing Rim-Light Outline hugging the 2D Shadow Sphere
            GameObject rimObj = new GameObject("BossRimOutline");
            rimObj.transform.SetParent(transform, false);
            rimObj.transform.localScale = Vector3.one * (chaoticVoid ? 1.28f : 1.22f);
            _rimOutlineSr = rimObj.AddComponent<SpriteRenderer>();
            Sprite rimSpr = ArtAssetLoader.LoadKenneyVfxSprite("circle_05") ?? ProceduralSprites.GetRing(128, 0.14f);
            _rimOutlineSr.sprite = rimSpr;
            _rimOutlineSr.sharedMaterial = hdrAddMat;
            _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, 0.72f);
            _rimOutlineSr.sortingOrder = 10;

            // Boost base sphere glow aura cleanly per Elite (+25%) / Boss (+50%)
            if (glowSr != null)
            {
                glowSr.sharedMaterial = hdrAddMat;
                glowSr.transform.localScale = Vector3.one * (1.85f * auraMult);
                Color gCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, isFinalBoss ? 1.35f : 1.20f);
                gCol.a = chaoticVoid ? 0.48f : (isFinalBoss ? 0.40f : 0.34f);
                glowSr.color = gCol;
            }

            // 3. Overwhelming Counter-Rotating Kenney HDR Magic Halos centered behind the 2D Shadow Sphere
            Vector3 haloCenter = new Vector3(0f, 0.06f, 0.02f);
            Sprite outerSpr = ArtAssetLoader.LoadKenneyVfxSprite(outerVfxName) ?? ProceduralSprites.GetBaguaRing(128);
            GameObject outerObj = new GameObject("BossOuterVfxHalo");
            outerObj.transform.SetParent(transform, false);
            outerObj.transform.localPosition = haloCenter;
            outerObj.transform.localScale = Vector3.one * outerScale;
            SpriteRenderer outerSr = outerObj.AddComponent<SpriteRenderer>();
            outerSr.sprite = outerSpr;
            outerSr.sharedMaterial = hdrAddMat;
            Color oc = GraphicsPipelineBootstrap.ToHDRColor(secondaryCol, 1.25f);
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
            Color ic = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.30f);
            ic.a = innerAlpha;
            innerSr.color = ic;
            innerSr.sortingOrder = 6;
            _innerHalo = innerObj.transform;

            // Core Accent Flare behind Sphere
            _flareBaseScale = (chaoticVoid ? 1.45f : 1.08f) * auraMult;
            Sprite flareSpr = ArtAssetLoader.LoadKenneyVfxSprite("flare_01") ?? ProceduralSprites.GetGlowHalo(128);
            GameObject flareObj = new GameObject("BossCoreFlare");
            flareObj.transform.SetParent(transform, false);
            flareObj.transform.localPosition = haloCenter + new Vector3(0f, 0.04f, -0.01f);
            flareObj.transform.localScale = Vector3.one * _flareBaseScale;
            SpriteRenderer flareSr = flareObj.AddComponent<SpriteRenderer>();
            flareSr.sprite = flareSpr;
            flareSr.sharedMaterial = hdrAddMat;
            Color fc = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(primaryCol, Color.white, 0.4f), 1.22f);
            fc.a = chaoticVoid ? 0.42f : (isFinalBoss ? 0.34f : 0.26f);
            flareSr.color = fc;
            flareSr.sortingOrder = 7;
            _coreFlare = flareObj.transform;

            // 4. Grand Energy Wing Accents (Cyber, Astral, Final Boss P1 & P2 — scaled by +25% / +50%)
            if (!string.IsNullOrEmpty(wingVfxName))
            {
                Sprite wingSpr = ArtAssetLoader.LoadKenneyVfxSprite(wingVfxName);
                if (wingSpr != null)
                {
                    _wingLeft = CreateWingLayer("BossEnergyWing_L", wingSpr, hdrAddMat, primaryCol, secondaryCol, -1, wingScale, wingAlpha, chaoticVoid);
                    _wingRight = CreateWingLayer("BossEnergyWing_R", wingSpr, hdrAddMat, primaryCol, secondaryCol, 1, wingScale, wingAlpha, chaoticVoid);
                }
            }

            // 5. Grand Ground Power Sigil beneath the Shadow Sphere (scaled by +25% / +50%)
            GameObject footSigil = new GameObject("BossFootPowerSigil");
            footSigil.transform.SetParent(transform, false);
            footSigil.transform.localPosition = new Vector3(0f, -0.58f, 0.03f);
            footSigil.transform.localScale = new Vector3((chaoticVoid ? 1.85f : 1.48f) * auraMult, (chaoticVoid ? 0.42f : 0.34f) * auraMult, 1f);
            SpriteRenderer footSr = footSigil.AddComponent<SpriteRenderer>();
            footSr.sprite = ArtAssetLoader.LoadKenneyVfxSprite("magic_02") ?? ProceduralSprites.GetRing(128, 0.14f);
            footSr.sharedMaterial = hdrAddMat;
            Color fCol = GraphicsPipelineBootstrap.ToHDRColor(primaryCol, 1.25f);
            fCol.a = 0.46f;
            footSr.color = fCol;
            footSr.sortingOrder = 4;

            // 6. Overwhelming Unity ParticleSystem Boss Aura (scaled by +25% Elite / +50% Boss)
            ParticleVFXFactory.AttachBossAuraParticles(
                transform,
                primaryCol,
                secondaryCol,
                radius: (chaoticVoid ? 0.95f : 0.74f) * auraMult,
                emissionRate: auraRate,
                chaoticVoid: chaoticVoid
            );
        }

        private void BuildEmperorFlowingCape(Material addMat, Color goldCol)
        {
            Sprite capeSpr = ProceduralSprites.GetImperialCape(256, 192);

            // Outer billowing crimson-gold imperial mantle streaming behind Boss Phase 1
            GameObject outerCape = new GameObject("EmperorFlowingCape_Outer");
            outerCape.transform.SetParent(transform, false);
            outerCape.transform.localPosition = new Vector3(-0.18f, 0.28f, 0.02f);
            outerCape.transform.localScale = new Vector3(0.92f, 0.86f, 1f);
            SpriteRenderer osr = outerCape.AddComponent<SpriteRenderer>();
            osr.sprite = capeSpr;
            osr.color = Color.white;
            osr.sortingOrder = 8;
            RegisterCraftTintRenderer(osr);
            _royalCapeOuter = outerCape.transform;

            // Secondary darker inner under-drape trailing slightly out of phase for rich cloth motion
            GameObject innerCape = new GameObject("EmperorFlowingCape_Inner");
            innerCape.transform.SetParent(transform, false);
            innerCape.transform.localPosition = new Vector3(-0.22f, 0.16f, 0.03f);
            innerCape.transform.localScale = new Vector3(0.80f, 0.72f, 1f);
            SpriteRenderer isr = innerCape.AddComponent<SpriteRenderer>();
            isr.sprite = capeSpr;
            isr.color = new Color(0.55f, 0.20f, 0.28f, 0.92f);
            isr.sortingOrder = 7;
            RegisterCraftTintRenderer(isr);
            _royalCapeInner = innerCape.transform;

            // Golden Shoulder Clasp pinning the cape cleanly to the royal sphere
            GameObject clasp = new GameObject("EmperorCapeGoldClasp");
            clasp.transform.SetParent(transform, false);
            clasp.transform.localPosition = new Vector3(-0.22f, 0.28f, -0.01f);
            clasp.transform.localScale = Vector3.one * 0.28f;
            SpriteRenderer csr = clasp.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetDiamondStar(64);
            csr.color = goldCol;
            csr.sortingOrder = 13;
            RegisterCraftTintRenderer(csr);
        }

        private void BuildVoidSovereignDemonWings(Material addMat, Color voidCrimson, Color voidPurple)
        {
            Sprite wingSpr = ProceduralSprites.GetDemonWing(256, 192);

            for (int side = -1; side <= 1; side += 2)
            {
                GameObject pivot = new GameObject(side < 0 ? "VoidDemonWing_Left" : "VoidDemonWing_Right");
                pivot.transform.SetParent(transform, false);
                pivot.transform.localPosition = new Vector3(side * 0.24f, 0.14f, 0.02f);

                // Solid obsidian-crimson multi-ribbed demon wing silhouette
                GameObject wingBody = new GameObject("DemonWingMembrane");
                wingBody.transform.SetParent(pivot.transform, false);
                wingBody.transform.localScale = new Vector3(side * 1.18f, 1.14f, 1f);
                SpriteRenderer wsr = wingBody.AddComponent<SpriteRenderer>();
                wsr.sprite = wingSpr;
                wsr.color = Color.white;
                wsr.sortingOrder = 8;
                RegisterCraftTintRenderer(wsr);

                // Secondary additive void-crimson vein glow layer hugging the wing
                GameObject wingGlow = new GameObject("DemonWingEnergyRim");
                wingGlow.transform.SetParent(pivot.transform, false);
                wingGlow.transform.localPosition = new Vector3(0f, 0f, 0.01f);
                wingGlow.transform.localScale = new Vector3(side * 1.24f, 1.18f, 1f);
                SpriteRenderer gsr = wingGlow.AddComponent<SpriteRenderer>();
                gsr.sprite = wingSpr;
                gsr.sharedMaterial = addMat;
                Color gc = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(voidCrimson, voidPurple, 0.35f), 1.35f);
                gc.a = 0.42f;
                gsr.color = gc;
                gsr.sortingOrder = 7;

                if (side < 0) _demonWingLeft = pivot.transform;
                else _demonWingRight = pivot.transform;
            }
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

            float velTilt = 0f;
            float speedRatio = 0f;
            if (_ownerRb != null)
            {
                // Compensate for horizontal flip (lossyScale.x < 0) so wings always sweep backward with movement!
                float facingSign = transform.lossyScale.x < 0f ? -1f : 1f;
                velTilt = Mathf.Clamp(_ownerRb.linearVelocity.x * -1.2f * facingSign, -12f, 12f);
                speedRatio = Mathf.Clamp01(Mathf.Abs(_ownerRb.linearVelocity.x) / 14f);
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

            // Animate Final Boss Phase 1 Flowing Imperial Cape (billows smoothly in wind + streams backward on dashes!)
            if (_royalCapeOuter != null)
            {
                float windWave = Mathf.Sin(_animTime * 4.8f) * 9.5f + Mathf.Sin(_animTime * 9.2f) * 3.0f;
                float stretchX = 0.92f + speedRatio * 0.24f + 0.05f * Mathf.Sin(_animTime * 5.2f);
                float waveY = 0.86f - speedRatio * 0.08f + 0.04f * Mathf.Cos(_animTime * 4.4f);
                _royalCapeOuter.localRotation = Quaternion.Euler(0f, 0f, -6f + windWave - speedRatio * 14f);
                _royalCapeOuter.localScale = new Vector3(stretchX, waveY, 1f);
            }
            if (_royalCapeInner != null)
            {
                float lagWave = Mathf.Sin(_animTime * 4.8f - 0.85f) * 11.5f;
                float stretchX = 0.80f + speedRatio * 0.22f;
                _royalCapeInner.localRotation = Quaternion.Euler(0f, 0f, -14f + lagWave - speedRatio * 12f);
                _royalCapeInner.localScale = new Vector3(stretchX, 0.72f, 1f);
            }

            // Animate Final Boss Phase 2 Articulated Demonic Void Wings (powerful wingbeat + dash spread!)
            if (_demonWingLeft != null && _demonWingRight != null)
            {
                float demonBeat = Mathf.Sin(_animTime * 3.8f) * 12f + Mathf.Sin(_animTime * 7.6f) * 2.5f;
                float spread = 1.0f + speedRatio * 0.14f + 0.04f * Mathf.Sin(_animTime * 3.8f);
                _demonWingLeft.localRotation = Quaternion.Euler(0f, 0f, 8f + demonBeat + velTilt * 0.55f);
                _demonWingRight.localRotation = Quaternion.Euler(0f, 0f, -(8f + demonBeat) + velTilt * 0.55f);
                _demonWingLeft.localScale = Vector3.one * spread;
                _demonWingRight.localScale = Vector3.one * spread;
            }

            if (_rimOutlineSr != null && !HasHighResBossArt)
            {
                float a = 0.52f + 0.18f * Mathf.Sin(_animTime * 4.5f);
                _rimOutlineSr.color = new Color(_rimBaseColor.r, _rimBaseColor.g, _rimBaseColor.b, a);
            }
        }
    }
}
