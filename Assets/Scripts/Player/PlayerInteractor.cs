using System;
using System.Collections.Generic;
using UnityEngine;
using Guliston.Interaction;

namespace Guliston.Player
{
    /// <summary>
    /// O'yinchi atrofidagi eng yaqin interaktiv obyektni topadi va uni "joriy nishon" qilib saqlaydi.
    /// InteractionRegistry ro'yxatidan foydalanadi, shuning uchun har kadrda Physics.Overlap qilmaydi.
    /// Mashinada o'tirganda nishon tozalanadi; interaksiya tugmasi bilan chiqish PlayerController tomonidan boshqariladi.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Player/Player Interactor")]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Interaksiya masofasi (metr). InteractionAnchor gacha bo'lgan 3D masofa.")]
        [SerializeField, Min(0.5f)] private float interactionRange = 3f;

        [Tooltip("Masofa o'lchanadigan nuqta. Bo'sh bo'lsa, o'yinchi transformi ishlatiladi.")]
        [SerializeField] private Transform rangeOrigin;

        [Tooltip("PlayerController havolasi. Bo'sh bo'lsa, shu obyektdan avtomatik olinadi.")]
        [SerializeField] private PlayerController player;

        private IInteractable _current;

        /// <summary>Hozir eng yaqin va interaksiyaga tayyor obyekt (bo'lmasa null).</summary>
        public IInteractable Current
        {
            get { return _current; }
        }

        /// <summary>Nishon o'zgarganda chaqiriladi (yangi nishon yoki null).</summary>
        public event Action<IInteractable> FocusChanged;

        public float InteractionRange
        {
            get { return interactionRange; }
        }

        private void Awake()
        {
            if (player == null)
            {
                player = GetComponent<PlayerController>();
            }
        }

        private void Update()
        {
            RefreshFocus();
        }

        /// <summary>Nishonni qayta hisoblaydi (teleport, mashinadan tushish yoki ro'yxat o'zgarishidan keyin foydali).</summary>
        public void RefreshFocus()
        {
            if (player != null && player.IsInVehicle)
            {
                SetFocus(null);
                return;
            }

            IReadOnlyList<IInteractable> items = InteractionRegistry.Items;
            if (items.Count == 0)
            {
                SetFocus(null);
                return;
            }

            Transform originTransform = rangeOrigin != null ? rangeOrigin : transform;
            Vector3 origin = originTransform.position;
            float bestSqr = interactionRange * interactionRange;
            IInteractable best = null;

            for (int i = 0; i < items.Count; i++)
            {
                IInteractable candidate = items[i];
                if (!IsUsable(candidate))
                {
                    continue;
                }

                if (!candidate.CanInteract(gameObject))
                {
                    continue;
                }

                Transform anchor = candidate.InteractionAnchor;
                Vector3 point = anchor != null ? anchor.position : ((MonoBehaviour)candidate).transform.position;
                float sqr = (point - origin).sqrMagnitude;

                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = candidate;
                }
            }

            SetFocus(best);
        }

        /// <summary>Joriy nishon bilan interaksiyani bajaradi. Muvaffaqiyatli bo'lsa true.</summary>
        public bool TryInteractWithCurrent()
        {
            IInteractable target = _current;
            if (!IsUsable(target))
            {
                return false;
            }

            if (!target.CanInteract(gameObject))
            {
                return false;
            }

            target.Interact(gameObject);
            return true;
        }

        /// <summary>Joriy nishonni tozalaydi (masalan, mashinaga kirishdan oldin).</summary>
        public void ClearFocus()
        {
            SetFocus(null);
        }

        private void OnDisable()
        {
            ClearFocus();
        }

        private static bool IsUsable(IInteractable interactable)
        {
            if (interactable == null)
            {
                return false;
            }

            // Yo'q qilingan Unity obyektini tekshirish (interfeysda == null to'g'ri ishlamaydi).
            UnityEngine.Object unityObject = interactable as UnityEngine.Object;
            if (unityObject == null)
            {
                return false;
            }

            MonoBehaviour behaviour = interactable as MonoBehaviour;
            return behaviour == null || behaviour.isActiveAndEnabled;
        }

        private void SetFocus(IInteractable next)
        {
            if (ReferenceEquals(_current, next))
            {
                return;
            }

            _current = next;
            if (FocusChanged != null)
            {
                FocusChanged(_current);
            }
        }
    }
}
