using UnityEngine;

namespace ExplorersOfTheRuins.Core
{

    public interface IInteractable
    {
        string InteractionPrompt { get; }

        bool CanInteract { get; }

        void Interact();
    }

    public class InteractionSystem : MonoBehaviour
    {
        [Header("Raycast Settings")]
        [SerializeField] private float interactionRange = 3f;
        [SerializeField] private LayerMask interactableLayer = ~0;
        [SerializeField] private Transform raycastOrigin;

        [Header("Debug")]
        [SerializeField] private bool showDebugRay = true;

        // Ce obiect e în fața jucătorului acum
        public IInteractable CurrentTarget { get; private set; }
        public bool HasTarget => CurrentTarget != null;

        private Camera mainCamera;

        private void Start()
        {
            mainCamera = Camera.main;
        }

        private void Update()
        {
            CheckForInteractable();
            HandleInteractionInput();
        }

        private void CheckForInteractable()
        {
            Transform origin = raycastOrigin != null ? raycastOrigin : mainCamera.transform;
            Ray ray = new Ray(origin.position, origin.forward);

            if (showDebugRay)
            {
                Debug.DrawRay(ray.origin, ray.direction * interactionRange, Color.cyan);
            }

            if (Physics.Raycast(ray, out RaycastHit hit, interactionRange, interactableLayer))
            {
                var interactable = hit.collider.GetComponentInParent<IInteractable>();

                if (interactable != null && interactable.CanInteract)
                {
                    CurrentTarget = interactable;
                    return;
                }
            }

            CurrentTarget = null;
        }

        private void HandleInteractionInput()
        {
            if (CurrentTarget != null && InputManager.Instance != null && InputManager.Instance.InteractPressed)
            {
                CurrentTarget.Interact();
                Debug.Log($"[InteractionSystem] Interacted with: {CurrentTarget.InteractionPrompt}");
            }
        }
    }
}
