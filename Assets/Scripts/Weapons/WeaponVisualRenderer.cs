using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Weapons
{
    public class WeaponVisualRenderer : MonoBehaviour
    {
        public WeaponType weaponType;
        public Color glowColor = Color.cyan;

        private GameObject _weaponRoot;
        private SpriteRenderer _primaryRenderer;
        private SpriteRenderer _secondaryRenderer; // for dual gauntlets or bow/sheath
        private TrailRenderer _trailRenderer;
        private Transform _spinningSubPart;

        public void Setup(WeaponType type, Color color)
        {
            this.weaponType = type;
            this.glowColor = color;
            BuildVisuals();
        }

        private void Update()
        {
            if (_spinningSubPart != null && Time.timeScale > 0f)
            {
                _spinningSubPart.Rotate(0, 0, -320f * Time.deltaTime);
            }
        }

        private void BuildVisuals()
        {
            if (_weaponRoot != null) Destroy(_weaponRoot);

            _weaponRoot = new GameObject("WeaponModel");
            _weaponRoot.transform.SetParent(transform, false);
            _spinningSubPart = null;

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
            }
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

            // Idle or swinging rotation & offsets
            if (weaponType == WeaponType.Katana)
            {
                float angle = isHeavy ? Mathf.Lerp(120f, -90f, progress) : (hitIndex % 2 == 0 ? Mathf.Lerp(70f, -60f, progress) : Mathf.Lerp(-60f, 80f, progress));
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, angle);
                _weaponRoot.transform.localPosition = new Vector3(Mathf.Sin(progress * Mathf.PI) * (isHeavy ? 1.4f : 0.8f), 0, 0);
            }
            else if (weaponType == WeaponType.Spear)
            {
                if (isHeavy)
                {
                    // Helicopter spin
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, progress * 1080f);
                    _weaponRoot.transform.localPosition = new Vector3(0.5f, 0, 0);
                }
                else
                {
                    // Thrust forward & back
                    float thrust = Mathf.Sin(progress * Mathf.PI) * 1.5f;
                    _weaponRoot.transform.localPosition = new Vector3(0.8f + thrust, 0, 0);
                    _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(15f, -10f, progress));
                }
            }
            else if (weaponType == WeaponType.Unarmed)
            {
                // Alternating punch thrusts
                float p = Mathf.Sin(progress * Mathf.PI);
                _weaponRoot.transform.localPosition = new Vector3(p * (isHeavy ? 1.2f : 0.7f), (isHeavy ? p * 0.5f : 0), 0);
                _weaponRoot.transform.localRotation = Quaternion.Euler(0, 0, isHeavy ? Mathf.Lerp(-40f, 60f, progress) : 0);
            }
            else if (weaponType == WeaponType.Ranged)
            {
                // Bow draw and release
                float recoil = Mathf.Sin(progress * Mathf.PI) * 0.4f;
                _weaponRoot.transform.localPosition = new Vector3(0.6f - recoil, 0, 0);
            }
        }

        public void ResetPosition()
        {
            if (_weaponRoot != null)
            {
                _weaponRoot.transform.localPosition = Vector3.zero;
                _weaponRoot.transform.localRotation = Quaternion.identity;
            }
        }
    }
}
