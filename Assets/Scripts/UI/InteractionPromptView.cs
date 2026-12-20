using UnityEngine;
using UnityEngine.UI;
using Guliston.Interaction;
using Guliston.Player;

namespace Guliston.UI
{
    /// <summary>
    /// Interaksiya tugmasi va dunyo markerini boshqaradi.
    ///
    ///  - Piyoda rejimda yaqin atrofda interaktiv obyekt bo'lsa: PromptRoot ko'rinadi, matn "Kirish"/"Gaplashish" bo'ladi,
    ///    dunyo markeri obyekt ustida qalqib turadi.
    ///  - Mashinada o'tirganda: PromptRoot ko'rinadi, matn "Chiqish" bo'ladi, marker yashiriladi.
    ///  - Nishon bo'lmasa: hidePromptWhenNoTarget = true bo'lsa, PromptRoot (interaksiya tugmasi) yashiriladi.
    ///
    /// PromptRoot sifatida odatda interaksiya TouchButton joylashgan obyekt ishlatiladi.
    /// Shu sababli "Kirish" tugmasi faqat kerak bo'lganda paydo bo'ladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Interaction Prompt View")]
    public sealed class InteractionPromptView : MonoBehaviour
    {
        [Header("Havolalar")]
        [Tooltip("PlayerController. Bo'sh bo'lsa, sahnadan topiladi.")]
        [SerializeField] private PlayerController player;

        [Tooltip("PlayerInteractor. Bo'sh bo'lsa, PlayerController dan olinadi.")]
        [SerializeField] private PlayerInteractor interactor;

        [Header("Prompt")]
        [Tooltip("Ko'rsatiladigan/yashiriladigan UI obyekti (odatda interaksiya tugmasi).")]
        [SerializeField] private GameObject promptRoot;

        [Tooltip("Prompt matni uchun UI Text (eski uGUI Text).")]
        [SerializeField] private Text promptLabel;

        [Tooltip("Mashinada o'tirganda tugma matni.")]
        [SerializeField] private string exitPrompt = "Chiqish";

        [Tooltip("Nishon bo'lmasa, prompt root ni yashirish.")]
        [SerializeField] private bool hidePromptWhenNoTarget = true;

        [Tooltip("hidePromptWhenNoTarget = false bo'lganda nishonsiz ko'rinadigan matn.")]
        [SerializeField] private string defaultPrompt = "Kirish / Gaplashish";

        [Header("Dunyo markeri")]
        [Tooltip("Ixtiyoriy 3D marker (masalan, sariq romb/quad). Nishon ustida qalqib turadi.")]
        [SerializeField] private Transform marker;

        [Tooltip("Marker anchoridan yuqoriga siljish (metr).")]
        [SerializeField] private Vector3 markerOffset = new Vector3(0f, 2.2f, 0f);

        [SerializeField, Min(0f)] private float markerFloatAmplitude = 0.08f;
        [SerializeField, Min(0f)] private float markerFloatSpeed = 2.5f;

        [Tooltip("Markerni kameraga qaratish (billboard).")]
        [SerializeField] private bool billboardMarker = true;

        [Tooltip("Marker qaratiladigan kamera. Bo'sh bo'lsa, Camera.main.")]
        [SerializeField] private Camera markerCamera;

        private bool _resolved;

        private void Start()
        {
            ResolveReferences();
            if (marker != null)
            {
                marker.gameObject.SetActive(false);
            }

            if (promptRoot != null && hidePromptWhenNoTarget)
            {
                promptRoot.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (marker != null)
            {
                marker.gameObject.SetActive(false);
            }

            if (promptRoot != null && hidePromptWhenNoTarget)
            {
                promptRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_resolved)
            {
                ResolveReferences();
            }

            bool inVehicle = player != null && player.IsInVehicle;
            IInteractable current = interactor != null ? interactor.Current : null;
            bool hasTarget = !inVehicle && IsUsable(current);

            bool showPrompt = inVehicle || hasTarget || !hidePromptWhenNoTarget;
            SetPromptVisible(showPrompt);

            if (showPrompt && promptLabel != null)
            {
                string text;
                if (inVehicle)
                {
                    text = exitPrompt;
                }
                else if (hasTarget)
                {
                    text = current.GetPrompt(player != null ? player.gameObject : gameObject);
                }
                else
                {
                    text = defaultPrompt;
                }

                promptLabel.text = text;
            }

            UpdateMarker(hasTarget ? current : null);
        }

        private void ResolveReferences()
        {
            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
            }

            if (interactor == null && player != null)
            {
                interactor = player.Interactor;
            }

            if (interactor == null)
            {
                interactor = FindObjectOfType<PlayerInteractor>();
            }

            if (markerCamera == null)
            {
                markerCamera = Camera.main;
            }

            _resolved = player != null || interactor != null;
        }

        private void SetPromptVisible(bool visible)
        {
            if (promptRoot == null)
            {
                return;
            }

            if (promptRoot.activeSelf != visible)
            {
                promptRoot.SetActive(visible);
            }
        }

        private void UpdateMarker(IInteractable target)
        {
            if (marker == null)
            {
                return;
            }

            bool visible = target != null;

            if (marker.gameObject.activeSelf != visible)
            {
                marker.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            Transform anchor = target.MarkerAnchor != null ? target.MarkerAnchor : target.InteractionAnchor;
            Vector3 basePosition = anchor != null ? anchor.position : transform.position;
            Vector3 position = basePosition + markerOffset;

            if (markerFloatAmplitude > 0f && markerFloatSpeed > 0f)
            {
                position += Vector3.up * (Mathf.Sin(Time.time * markerFloatSpeed) * markerFloatAmplitude);
            }

            marker.position = position;

            if (billboardMarker && markerCamera != null)
            {
                Vector3 toCamera = markerCamera.transform.position - marker.position;
                if (toCamera.sqrMagnitude > 0.0001f)
                {
                    marker.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
                }
            }
        }

        private static bool IsUsable(IInteractable interactable)
        {
            if (interactable == null)
            {
                return false;
            }

            UnityEngine.Object unityObject = interactable as UnityEngine.Object;
            if (unityObject == null)
            {
                return false;
            }

            MonoBehaviour behaviour = interactable as MonoBehaviour;
            return behaviour == null || behaviour.isActiveAndEnabled;
        }
    }
}
