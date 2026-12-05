using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Weapons
{
    public partial class WeaponVisualRenderer : MonoBehaviour
    {
        public WeaponType weaponType;
        public Color glowColor = Color.cyan;

        private GameObject _weaponRoot;
        private SpriteRenderer _primaryRenderer;
        private SpriteRenderer _secondaryRenderer; // for dual gauntlets or bow/sheath
        private Transform _spinningSubPart;

        private float _idleTimer = 0f;
        private bool _isAttacking = false;

        public void Setup(WeaponType type, Color color)
        {
            this.weaponType = type;
            this.glowColor = color;
            BuildVisuals();
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;

            if (_spinningSubPart != null)
            {
                _spinningSubPart.Rotate(0, 0, -360f * Time.deltaTime);
            }

            // Subtle idle breathing sway when weapon is at rest
            if (!_isAttacking && _weaponRoot != null)
            {
                _idleTimer += Time.deltaTime * 2.5f;
                float bobY = Mathf.Sin(_idleTimer) * 0.035f;
                float tiltZ = Mathf.Cos(_idleTimer * 0.75f) * 1.8f;
                _weaponRoot.transform.localPosition = new Vector3(0, bobY, 0);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, tiltZ);
            }
        }

        private TrailRenderer _bladeTrail;
        private Transform _trailMount;
        private Vector3 _baseScale = Vector3.one;

        private void BuildVisuals()
        {
            if (_weaponRoot != null)
            {
                if (Application.isPlaying) Destroy(_weaponRoot);
                else DestroyImmediate(_weaponRoot);
            }
            CleanupStoryWeaponVisuals();

            _weaponRoot = new GameObject("WeaponModel");
            _weaponRoot.transform.SetParent(transform, false);
            _spinningSubPart = null;
            _isAttacking = false;
            _baseScale = Vector3.one;

            switch (weaponType)
            {
                case WeaponType.Unarmed:
                    BuildGauntlets();
                    break;
                case WeaponType.Katana:
                    BuildKatana();
                    break;
                case WeaponType.Spear:
                    BuildSpear();
                    break;
                case WeaponType.Ranged:
                    BuildRanged();
                    break;
                default:
                    BuildStoryWeaponVisuals();
                    break;
            }

            SetupBladeTrail();
        }

        private void SetupBladeTrail()
        {
            GameObject trailObj = new GameObject("BladeTrailMount");
            trailObj.transform.SetParent(_weaponRoot.transform, false);
            _trailMount = trailObj.transform;

            float tipX = 1.35f;
            if (weaponType == WeaponType.Spear) tipX = 1.95f;
            else if (weaponType == WeaponType.Unarmed) tipX = 0.72f;
            else if (weaponType == WeaponType.Ranged) tipX = 0.88f;
            else if (weaponType != WeaponType.Katana) tipX = GetStoryWeaponTrailTipX(weaponType);
            _trailMount.localPosition = new Vector3(tipX, 0, 0);

            _bladeTrail = trailObj.AddComponent<TrailRenderer>();
            _bladeTrail.time = 0.16f;
            _bladeTrail.startWidth = (weaponType == WeaponType.Spear || weaponType == WeaponType.Katana || weaponType == WeaponType.BossVoidScythe || weaponType == WeaponType.BossScepterBlade) ? 0.44f : 0.30f;
            _bladeTrail.endWidth = 0.02f;
            _bladeTrail.numCornerVertices = 4;
            _bladeTrail.numCapVertices = 4;
            _bladeTrail.minVertexDistance = 0.06f;
            _bladeTrail.sharedMaterial = GraphicsPipelineBootstrap.GetSharedAdditiveGlowMaterial();

            Color hdrCore = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(glowColor, Color.white, 0.72f), 1.65f);
            Color hdrMid = GraphicsPipelineBootstrap.ToHDRColor(Color.Lerp(glowColor, Color.white, 0.25f), 1.45f);
            Color hdrTail = GraphicsPipelineBootstrap.ToHDRColor(glowColor, 1.25f);

            Gradient grad = new Gradient();
            grad.SetKeys(
                new GradientColorKey[] {
                    new GradientColorKey(hdrCore, 0f),
                    new GradientColorKey(hdrMid, 0.38f),
                    new GradientColorKey(hdrTail, 1f)
                },
                new GradientAlphaKey[] {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.55f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            _bladeTrail.colorGradient = grad;
            _bladeTrail.sortingOrder = 15;
            _bladeTrail.emitting = false;
        }

        private void BuildGauntlets()
        {
            // Left Gauntlet (Front Heavy Fist)
            GameObject leftG = new GameObject("LeftGauntlet");
            leftG.transform.SetParent(_weaponRoot.transform, false);
            leftG.transform.localPosition = new Vector3(0.54f, -0.16f, 0);
            leftG.transform.localScale = new Vector3(0.42f, 0.42f, 1f);

            _primaryRenderer = leftG.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 48, 12);
            _primaryRenderer.color = new Color(0.14f, 0.15f, 0.2f);
            _primaryRenderer.sortingOrder = 12;

            GameObject leftCore = new GameObject("LeftCore");
            leftCore.transform.SetParent(leftG.transform, false);
            leftCore.transform.localScale = Vector3.one * 0.72f;
            var lcsr = leftCore.AddComponent<SpriteRenderer>();
            lcsr.sprite = ProceduralSprites.GetDiamondStar(64);
            lcsr.color = Color.Lerp(glowColor, Color.white, 0.35f);
            lcsr.sortingOrder = 13;

            for (int i = -1; i <= 1; i++)
            {
                GameObject spike = new GameObject($"Claw_{i}");
                spike.transform.SetParent(leftG.transform, false);
                spike.transform.localPosition = new Vector3(0.32f, i * 0.14f, 0);
                spike.transform.localScale = new Vector3(0.35f, 0.45f, 1f);
                spike.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                var ssr = spike.AddComponent<SpriteRenderer>();
                ssr.sprite = ProceduralSprites.GetHorn(64);
                ssr.color = glowColor;
                ssr.sortingOrder = 13;
            }

            // Right Gauntlet (Back Guard Fist)
            GameObject rightG = new GameObject("RightGauntlet");
            rightG.transform.SetParent(_weaponRoot.transform, false);
            rightG.transform.localPosition = new Vector3(0.38f, 0.24f, 0);
            rightG.transform.localScale = new Vector3(0.36f, 0.36f, 1f);

            _secondaryRenderer = rightG.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetRoundedRect(64, 48, 12);
            _secondaryRenderer.color = new Color(0.1f, 0.11f, 0.15f);
            _secondaryRenderer.sortingOrder = 9;

            GameObject rightCore = new GameObject("RightCore");
            rightCore.transform.SetParent(rightG.transform, false);
            rightCore.transform.localScale = Vector3.one * 0.65f;
            var rcsr = rightCore.AddComponent<SpriteRenderer>();
            rcsr.sprite = ProceduralSprites.GetDiamondStar(64);
            rcsr.color = glowColor;
            rcsr.sortingOrder = 9;
        }

        private void BuildKatana()
        {
            // Sheath (Saya) at waist
            GameObject saya = new GameObject("KatanaSaya");
            saya.transform.SetParent(_weaponRoot.transform, false);
            saya.transform.localPosition = new Vector3(-0.15f, -0.25f, 0);
            saya.transform.localRotation = Quaternion.Euler(0, 0, -22f);
            saya.transform.localScale = new Vector3(0.95f, 0.25f, 1f);
            var ssr = saya.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            ssr.color = new Color(0.1f, 0.11f, 0.14f);
            ssr.sortingOrder = 9;

            // Curved Katana Blade
            GameObject blade = new GameObject("KatanaBlade");
            blade.transform.SetParent(_weaponRoot.transform, false);
            blade.transform.localPosition = new Vector3(0.35f, -0.05f, 0);
            blade.transform.localScale = new Vector3(1.38f, 0.85f, 1f);

            _primaryRenderer = blade.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetKatanaBlade(128, 32);
            _primaryRenderer.color = Color.Lerp(glowColor, Color.white, 0.45f);
            _primaryRenderer.sortingOrder = 12;

            // Neon Plasma Edge Glow
            GameObject edgeGlow = new GameObject("BladeAura");
            edgeGlow.transform.SetParent(blade.transform, false);
            edgeGlow.transform.localScale = new Vector3(1.04f, 1.35f, 1f);
            var egsr = edgeGlow.AddComponent<SpriteRenderer>();
            egsr.sprite = ProceduralSprites.GetKatanaBlade(128, 32);
            egsr.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.45f);
            egsr.sortingOrder = 11;

            // Tsuba (Golden Handguard)
            GameObject tsuba = new GameObject("Tsuba");
            tsuba.transform.SetParent(blade.transform, false);
            tsuba.transform.localPosition = new Vector3(0.02f, 0f, 0);
            tsuba.transform.localScale = new Vector3(0.1f, 0.48f, 1f);
            var tsr = tsuba.AddComponent<SpriteRenderer>();
            tsr.sprite = ProceduralSprites.GetRoundedRect(32, 32, 6);
            tsr.color = new Color(0.95f, 0.78f, 0.25f);
            tsr.sortingOrder = 14;

            // Tsuka (Wrapped Handle)
            GameObject hilt = new GameObject("Hilt");
            hilt.transform.SetParent(blade.transform, false);
            hilt.transform.localPosition = new Vector3(-0.18f, -0.02f, 0);
            hilt.transform.localScale = new Vector3(0.34f, 0.22f, 1f);
            var hsr = hilt.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetRoundedRect(64, 32, 4);
            hsr.color = new Color(0.15f, 0.15f, 0.18f);
            hsr.sortingOrder = 13;

            // Handle Diamond Wrap
            GameObject wrap = new GameObject("TsukaWrap");
            wrap.transform.SetParent(hilt.transform, false);
            wrap.transform.localScale = new Vector3(0.6f, 0.75f, 1f);
            var wsr = wrap.AddComponent<SpriteRenderer>();
            wsr.sprite = ProceduralSprites.GetDiamondStar(64);
            wsr.color = glowColor;
            wsr.sortingOrder = 14;
        }

        private void BuildSpear()
        {
            // Dragon Polearm Shaft
            GameObject shaft = new GameObject("SpearShaft");
            shaft.transform.SetParent(_weaponRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0.85f, 0f, 0);
            shaft.transform.localScale = new Vector3(1.85f, 0.34f, 1f);

            _primaryRenderer = shaft.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetRoundedRect(128, 32, 6);
            _primaryRenderer.color = new Color(0.18f, 0.19f, 0.24f);
            _primaryRenderer.sortingOrder = 12;

            // Golden Ring Collar
            GameObject collar = new GameObject("GoldenCollar");
            collar.transform.SetParent(shaft.transform, false);
            collar.transform.localPosition = new Vector3(0.55f, 0f, 0);
            collar.transform.localScale = new Vector3(0.08f, 1.35f, 1f);
            var csr = collar.AddComponent<SpriteRenderer>();
            csr.sprite = ProceduralSprites.GetSolidSquare(32);
            csr.color = new Color(0.95f, 0.78f, 0.25f);
            csr.sortingOrder = 13;

            // Crimson Spirit Tassel
            GameObject tassel = new GameObject("RedTassel");
            tassel.transform.SetParent(shaft.transform, false);
            tassel.transform.localPosition = new Vector3(0.5f, -0.35f, 0);
            tassel.transform.localRotation = Quaternion.Euler(0, 0, -35f);
            tassel.transform.localScale = new Vector3(0.32f, 1.6f, 1f);
            var tsr = tassel.AddComponent<SpriteRenderer>();
            tsr.sprite = ProceduralSprites.GetPetal(32);
            tsr.color = Color.Lerp(glowColor, new Color(1f, 0.2f, 0.3f), 0.5f);
            tsr.sortingOrder = 11;

            // Three-Pronged Dragon Spearhead
            GameObject tip = new GameObject("SpearTip");
            tip.transform.SetParent(shaft.transform, false);
            tip.transform.localPosition = new Vector3(0.6f, 0f, 0);
            tip.transform.localScale = new Vector3(0.52f, 2.2f, 1f);

            _secondaryRenderer = tip.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetSpearHead(96, 48);
            _secondaryRenderer.color = Color.Lerp(glowColor, Color.white, 0.35f);
            _secondaryRenderer.sortingOrder = 14;
        }

        private void BuildRanged()
        {
            // Floating Spirit Bow Arc
            GameObject bow = new GameObject("ShadowBow");
            bow.transform.SetParent(_weaponRoot.transform, false);
            bow.transform.localPosition = new Vector3(0.58f, 0f, 0);
            bow.transform.localRotation = Quaternion.Euler(0, 0, -40f);
            bow.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

            _primaryRenderer = bow.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSlashCrescent(128);
            _primaryRenderer.color = glowColor;
            _primaryRenderer.sortingOrder = 12;

            // Glowing Bowstring
            GameObject bowString = new GameObject("BowString");
            bowString.transform.SetParent(_weaponRoot.transform, false);
            bowString.transform.localPosition = new Vector3(0.45f, 0f, 0);
            bowString.transform.localScale = new Vector3(0.025f, 0.82f, 1f);
            var bssr = bowString.AddComponent<SpriteRenderer>();
            bssr.sprite = ProceduralSprites.GetSolidSquare(32);
            bssr.color = new Color(1f, 1f, 1f, 0.65f);
            bssr.sortingOrder = 11;

            // Nocked Spirit Arrow
            GameObject arrow = new GameObject("SpiritArrow");
            arrow.transform.SetParent(_weaponRoot.transform, false);
            arrow.transform.localPosition = new Vector3(0.72f, 0f, 0);
            arrow.transform.localScale = new Vector3(0.58f, 0.35f, 1f);

            _secondaryRenderer = arrow.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetSpearHead(96, 48);
            _secondaryRenderer.color = Color.Lerp(glowColor, Color.white, 0.5f);
            _secondaryRenderer.sortingOrder = 13;

            // Floating Spinning Shuriken Companion
            GameObject shuriken = new GameObject("OrbitShuriken");
            shuriken.transform.SetParent(_weaponRoot.transform, false);
            shuriken.transform.localPosition = new Vector3(-0.48f, 0.48f, 0);
            shuriken.transform.localScale = Vector3.one * 0.48f;
            var ssr = shuriken.AddComponent<SpriteRenderer>();
            ssr.sprite = ProceduralSprites.GetShuriken(64);
            ssr.color = Color.Lerp(glowColor, Color.white, 0.3f);
            ssr.sortingOrder = 13;
            _spinningSubPart = shuriken.transform;
        }

        public void AnimateAttack(float progress, int hitIndex, bool isHeavy)
        {
            if (_weaponRoot == null) return;
            _isAttacking = true;
            if (_bladeTrail != null) _bladeTrail.emitting = true;

            // 3-Phase Animation System:
            // Phase 1: Anticipation (0 -> 0.22) - Coils back smoothly
            // Phase 2: Snap & Smear (0.22 -> 0.65) - Fast cubic cut with length stretch
            // Phase 3: Settle & Rebound (0.65 -> 1.0) - Damped elastic settle
            float smearStretch = 1f;

            if (weaponType == WeaponType.Katana)
            {
                float angle;
                float thrustX;
                float thrustY;

                if (isHeavy)
                {
                    // Iaijutsu Lightning Flash Cut
                    if (progress < 0.25f)
                    {
                        float u = progress / 0.25f;
                        angle = Mathf.Lerp(0f, -35f, u);
                        thrustX = Mathf.Lerp(0f, -0.4f, u);
                        thrustY = -0.1f * u;
                        smearStretch = 0.95f;
                    }
                    else if (progress < 0.68f)
                    {
                        float u = (progress - 0.25f) / 0.43f;
                        float snap = 1f - Mathf.Pow(1f - u, 3f);
                        angle = Mathf.Lerp(130f, -85f, snap);
                        thrustX = Mathf.Lerp(-0.4f, 1.85f, snap);
                        thrustY = Mathf.Sin(u * Mathf.PI) * -0.3f;
                        smearStretch = 1f + 0.45f * Mathf.Sin(u * Mathf.PI);
                    }
                    else
                    {
                        float u = (progress - 0.68f) / 0.32f;
                        float rebound = Mathf.Sin(u * Mathf.PI) * 0.15f;
                        angle = Mathf.Lerp(-85f, 0f, u) + rebound * 15f;
                        thrustX = Mathf.Lerp(1.85f, 0f, u) - rebound * 0.2f;
                        thrustY = 0f;
                        smearStretch = 1f;
                    }
                }
                else
                {
                    // Combo Cuts with dynamic swing momentum
                    float startAngle = hitIndex == 0 ? 85f : (hitIndex == 1 ? -75f : 30f);
                    float targetAngle = hitIndex == 0 ? -70f : (hitIndex == 1 ? 90f : -20f);

                    if (progress < 0.2f)
                    {
                        float u = progress / 0.2f;
                        angle = Mathf.Lerp(0f, startAngle * 0.6f, u);
                        thrustX = -0.2f * u;
                        thrustY = 0f;
                    }
                    else if (progress < 0.65f)
                    {
                        float u = (progress - 0.2f) / 0.45f;
                        float snap = 1f - Mathf.Pow(1f - u, 3f);
                        angle = Mathf.Lerp(startAngle, targetAngle, snap);
                        thrustX = Mathf.Lerp(-0.2f, 1.15f, snap);
                        thrustY = (hitIndex % 2 == 0 ? -0.15f : 0.15f) * Mathf.Sin(u * Mathf.PI);
                        smearStretch = 1f + 0.35f * Mathf.Sin(u * Mathf.PI);
                    }
                    else
                    {
                        float u = (progress - 0.65f) / 0.35f;
                        float settle = Mathf.Sin(u * Mathf.PI) * 0.12f;
                        angle = Mathf.Lerp(targetAngle, 0f, u) + settle * 10f;
                        thrustX = Mathf.Lerp(1.15f, 0f, u);
                        thrustY = 0f;
                    }
                }

                _weaponRoot.transform.localPosition = new Vector3(thrustX, thrustY, 0);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, angle);
                _weaponRoot.transform.localScale = new Vector3(smearStretch, 1f / Mathf.Sqrt(smearStretch), 1f);
            }
            else if (weaponType == WeaponType.Spear)
            {
                if (isHeavy)
                {
                    // Multi-rotation helicopter whirlwind spin
                    float spinSpeed = progress < 0.7f ? progress * 1800f : (0.7f * 1800f + (progress - 0.7f) / 0.3f * 360f);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, spinSpeed);
                    float forwardReach = Mathf.Sin(progress * Mathf.PI) * 1.1f;
                    _weaponRoot.transform.localPosition = new Vector3(0.5f + forwardReach, 0, 0);
                    smearStretch = 1f + Mathf.Sin(progress * Mathf.PI) * 0.3f;
                    _weaponRoot.transform.localScale = new Vector3(smearStretch, smearStretch, 1f);
                }
                else
                {
                    // Fast piercing thrust & elastic return
                    float thrust;
                    float angle;
                    if (progress < 0.18f)
                    {
                        float u = progress / 0.18f;
                        thrust = Mathf.Lerp(0f, -0.45f, u);
                        angle = 12f * u;
                        smearStretch = 0.95f;
                    }
                    else if (progress < 0.58f)
                    {
                        float u = (progress - 0.18f) / 0.40f;
                        float snap = 1f - Mathf.Pow(1f - u, 3f);
                        thrust = Mathf.Lerp(-0.45f, 2.25f, snap);
                        angle = Mathf.Lerp(12f, -8f, snap);
                        smearStretch = 1f + 0.5f * Mathf.Sin(u * Mathf.PI);
                    }
                    else
                    {
                        float u = (progress - 0.58f) / 0.42f;
                        float rebound = Mathf.Sin(u * Mathf.PI) * 0.18f;
                        thrust = Mathf.Lerp(2.25f, 0f, u) - rebound * 0.3f;
                        angle = Mathf.Lerp(-8f, 0f, u);
                    }
                    _weaponRoot.transform.localPosition = new Vector3(0.8f + thrust, 0, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, angle);
                    _weaponRoot.transform.localScale = new Vector3(smearStretch, 1f, 1f);
                }
            }
            else if (weaponType == WeaponType.Unarmed)
            {
                // Piston punch with shoulder recoil & impact follow-through
                float fwd;
                float lift;
                float angle;

                if (progress < 0.2f)
                {
                    float u = progress / 0.2f;
                    fwd = -0.25f * u;
                    lift = 0.05f * u;
                    angle = isHeavy ? -25f * u : 5f * u;
                }
                else if (progress < 0.6f)
                {
                    float u = (progress - 0.2f) / 0.4f;
                    float snap = 1f - Mathf.Pow(1f - u, 3f);
                    fwd = Mathf.Lerp(-0.25f, isHeavy ? 1.75f : 1.25f, snap);
                    lift = isHeavy ? Mathf.Lerp(0.05f, 0.85f, snap) : (hitIndex % 2 == 0 ? 0.15f : -0.15f) * Mathf.Sin(u * Mathf.PI);
                    angle = isHeavy ? Mathf.Lerp(-25f, 75f, snap) : (hitIndex % 2 == 0 ? 15f : -15f);
                    smearStretch = 1f + 0.35f * Mathf.Sin(u * Mathf.PI);
                }
                else
                {
                    float u = (progress - 0.6f) / 0.4f;
                    float rebound = Mathf.Sin(u * Mathf.PI) * 0.12f;
                    fwd = Mathf.Lerp(isHeavy ? 1.75f : 1.25f, 0f, u) - rebound * 0.2f;
                    lift = Mathf.Lerp(isHeavy ? 0.85f : 0f, 0f, u);
                    angle = isHeavy ? Mathf.Lerp(75f, 0f, u) : 0f;
                }

                _weaponRoot.transform.localPosition = new Vector3(fwd, lift, 0);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, angle);
                _weaponRoot.transform.localScale = new Vector3(smearStretch, 1f / Mathf.Sqrt(smearStretch), 1f);
            }
            else if (weaponType == WeaponType.Ranged)
            {
                // Dynamic Bow draw tension, snap, and recoil shake
                float draw;
                float tilt;
                if (progress < 0.42f)
                {
                    float u = progress / 0.42f;
                    draw = Mathf.Lerp(0f, -0.45f, u * u);
                    tilt = Mathf.Lerp(0f, -15f, u);
                }
                else
                {
                    float u = (progress - 0.42f) / 0.58f;
                    float shake = Mathf.Sin(u * Mathf.PI * 6f) * Mathf.Exp(-u * 4f) * 0.12f;
                    draw = Mathf.Lerp(-0.45f, 0.25f, Mathf.Sqrt(u)) + shake;
                    tilt = Mathf.Lerp(-15f, 10f, u) + shake * 25f;
                }
                _weaponRoot.transform.localPosition = new Vector3(0.6f + draw, 0, 0);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, -40f + tilt);
            }
            else
            {
                AnimateStoryWeaponAttack(progress, hitIndex, isHeavy);
            }
        }

        public void AnimateSkillCast(SkillId skill, float progress)
        {
            if (_weaponRoot == null) return;
            _isAttacking = true;
            if (_bladeTrail != null) _bladeTrail.emitting = true;

            float vibrateX = Random.Range(-0.06f, 0.06f) * progress;
            float vibrateY = Random.Range(-0.06f, 0.06f) * progress;

            switch (skill)
            {
                case SkillId.ShadowStep:
                    // Katana pulled back in sheathed flash pose
                    _weaponRoot.transform.localPosition = new Vector3(-0.25f + vibrateX, -0.15f + vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-35f, -60f, progress));
                    break;

                case SkillId.DarkSurge:
                    // Gauntlets / weapon pushed back gathering orb
                    _weaponRoot.transform.localPosition = new Vector3(-0.45f + vibrateX, vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(progress * Mathf.PI * 4f) * 12f);
                    break;

                case SkillId.CycloneSpin:
                    // Spinning weapon overhead
                    _weaponRoot.transform.localPosition = new Vector3(vibrateX, 0.45f + vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, progress * 720f);
                    break;

                case SkillId.MeteorSlam:
                    // Pointing skyward in ascent
                    _weaponRoot.transform.localPosition = new Vector3(0.15f + vibrateX, 0.65f + vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, 85f);
                    break;

                case SkillId.ShadowCounter:
                    // Defensive guard cross
                    _weaponRoot.transform.localPosition = new Vector3(0.35f + vibrateX, vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, 45f + Mathf.Sin(progress * Mathf.PI * 6f) * 8f);
                    break;

                case SkillId.ExecutionLaser:
                    // Laser cannon focus pose
                    _weaponRoot.transform.localPosition = new Vector3(0.75f + vibrateX, vibrateY, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, 0f);
                    break;

                default:
                    AnimateStorySkillCast(skill, progress);
                    break;
            }
        }

        public void ResetPosition(bool forceRestoreFloating = false)
        {
            _isAttacking = false;
            if (_bladeTrail != null)
            {
                _bladeTrail.emitting = false;
                _bladeTrail.Clear();
            }
            if (_weaponRoot != null)
            {
                _weaponRoot.transform.localPosition = Vector3.zero;
                _weaponRoot.transform.localRotation = Quaternion.identity;
                _weaponRoot.transform.localScale = Vector3.one;
            }
            ResetStoryWeaponPosture(forceRestoreFloating);
        }
    }
}
