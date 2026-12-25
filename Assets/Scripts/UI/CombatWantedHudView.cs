using UnityEngine;
using UnityEngine.UI;
using Guliston.AI;
using Guliston.Combat;

namespace Guliston.UI
{
    /// <summary>
    /// GTA uslubidagi qidiruv yulduzlari (0..5) va faol qurol/o'q hisoblagichini ko'rsatuvchi sodda HUD komponenti.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Combat Wanted HUD")]
    public sealed class CombatWantedHudView : MonoBehaviour
    {
        [SerializeField] private Text wantedText;
        [SerializeField] private Text weaponText;
        [SerializeField] private WantedSystem wantedSystem;
        [SerializeField] private WeaponController weaponController;

        private void Start()
        {
            if (wantedSystem == null)
            {
                wantedSystem = FindObjectOfType<WantedSystem>();
            }

            if (weaponController == null)
            {
                weaponController = FindObjectOfType<WeaponController>();
            }

            if (wantedSystem != null)
            {
                wantedSystem.WantedLevelChanged += OnWantedChanged;
                OnWantedChanged(wantedSystem.Stars);
            }

            if (weaponController != null)
            {
                weaponController.AmmoChanged += OnAmmoChanged;
                WeaponSlotState slot = weaponController.ActiveSlot;
                if (slot != null && slot.definition != null)
                {
                    OnAmmoChanged(slot.definition.displayName, slot.ammoInMagazine, slot.reserveAmmo);
                }
            }
        }

        private void OnDestroy()
        {
            if (wantedSystem != null)
            {
                wantedSystem.WantedLevelChanged -= OnWantedChanged;
            }

            if (weaponController != null)
            {
                weaponController.AmmoChanged -= OnAmmoChanged;
            }
        }

        private void OnWantedChanged(int stars)
        {
            if (wantedText == null)
            {
                return;
            }

            if (stars <= 0)
            {
                wantedText.text = string.Empty;
                return;
            }

            string text = string.Empty;
            for (int i = 0; i < stars; i++)
            {
                text += "★";
            }

            wantedText.text = text;
        }

        private void OnAmmoChanged(string weaponName, int mag, int reserve)
        {
            if (weaponText == null)
            {
                return;
            }

            weaponText.text = weaponName + "  " + mag + "/" + reserve;
        }
    }
}
