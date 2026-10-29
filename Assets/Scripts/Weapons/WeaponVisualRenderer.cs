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

        public void Setup(WeaponType type, Color color)
        {
            this.weaponType = type;
            this.glowColor = color;
            BuildVisuals();
        }

        private void BuildVisuals()
        {
            if (_weaponRoot != null) Destroy(_weaponRoot);

            _weaponRoot = new GameObject("WeaponModel");
            _weaponRoot.transform.SetParent(transform, false);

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
            // Left Gauntlet
            GameObject leftG = new GameObject("LeftGauntlet");
            leftG.transform.SetParent(_weaponRoot.transform, false);
            leftG.transform.localPosition = new Vector3(0.5f, -0.2f, 0);
            leftG.transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            _primaryRenderer = leftG.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetCircle(64);
            _primaryRenderer.color = Color.Lerp(glowColor, Color.black, 0.2f);
            _primaryRenderer.sortingOrder = 12;

            // Right Gauntlet
            GameObject rightG = new GameObject("RightGauntlet");
            rightG.transform.SetParent(_weaponRoot.transform, false);
            rightG.transform.localPosition = new Vector3(0.4f, 0.25f, 0);
            rightG.transform.localScale = new Vector3(0.32f, 0.32f, 1f);

            _secondaryRenderer = rightG.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetCircle(64);
            _secondaryRenderer.color = Color.Lerp(glowColor, Color.black, 0.3f);
            _secondaryRenderer.sortingOrder = 9;
        }

        private void BuildKatana()
        {
            // Blade
            GameObject blade = new GameObject("KatanaBlade");
            blade.transform.SetParent(_weaponRoot.transform, false);
            blade.transform.localPosition = new Vector3(0.7f, 0f, 0);
            blade.transform.localScale = new Vector3(1.2f, 0.14f, 1f);

            _primaryRenderer = blade.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSolidSquare(32);
            _primaryRenderer.color = Color.Lerp(glowColor, Color.white, 0.4f);
            _primaryRenderer.sortingOrder = 12;

            // Hilt
            GameObject hilt = new GameObject("Hilt");
            hilt.transform.SetParent(blade.transform, false);
            hilt.transform.localPosition = new Vector3(-0.55f, 0, 0);
            hilt.transform.localScale = new Vector3(0.35f, 1.8f, 1f);
            var hsr = hilt.AddComponent<SpriteRenderer>();
            hsr.sprite = ProceduralSprites.GetSolidSquare(32);
            hsr.color = new Color(0.12f, 0.12f, 0.12f);
            hsr.sortingOrder = 13;
        }

        private void BuildSpear()
        {
            // Shaft
            GameObject shaft = new GameObject("SpearShaft");
            shaft.transform.SetParent(_weaponRoot.transform, false);
            shaft.transform.localPosition = new Vector3(0.9f, 0f, 0);
            shaft.transform.localScale = new Vector3(2.4f, 0.1f, 1f);

            _primaryRenderer = shaft.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSolidSquare(32);
            _primaryRenderer.color = new Color(0.2f, 0.2f, 0.22f);
            _primaryRenderer.sortingOrder = 12;

            // Spearhead
            GameObject tip = new GameObject("SpearTip");
            tip.transform.SetParent(shaft.transform, false);
            tip.transform.localPosition = new Vector3(0.55f, 0f, 0);
            tip.transform.localScale = new Vector3(0.35f, 2.8f, 1f);

            _secondaryRenderer = tip.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetSolidSquare(32);
            _secondaryRenderer.color = glowColor;
            _secondaryRenderer.sortingOrder = 13;
        }

        private void BuildRanged()
        {
            // Floating Bow Arc
            GameObject bow = new GameObject("ShadowBow");
            bow.transform.SetParent(_weaponRoot.transform, false);
            bow.transform.localPosition = new Vector3(0.6f, 0f, 0);
            bow.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            _primaryRenderer = bow.AddComponent<SpriteRenderer>();
            _primaryRenderer.sprite = ProceduralSprites.GetSlashCrescent(128);
            _primaryRenderer.color = glowColor;
            _primaryRenderer.sortingOrder = 12;

            // Kunai / Arrow notch
            GameObject arrow = new GameObject("Arrow");
            arrow.transform.SetParent(bow.transform, false);
            arrow.transform.localPosition = new Vector3(0.1f, 0f, 0);
            arrow.transform.localScale = new Vector3(0.7f, 0.1f, 1f);

            _secondaryRenderer = arrow.AddComponent<SpriteRenderer>();
            _secondaryRenderer.sprite = ProceduralSprites.GetSolidSquare(32);
            _secondaryRenderer.color = Color.white;
            _secondaryRenderer.sortingOrder = 13;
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
