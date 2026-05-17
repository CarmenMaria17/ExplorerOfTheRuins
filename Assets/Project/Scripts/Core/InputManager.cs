using UnityEngine;
using UnityEngine.InputSystem;

namespace ExplorersOfTheRuins.Core
{
   
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        // --- Valori citite de alte scripturi ---
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool SprintPressed { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool CrouchPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool FirePressed { get; private set; }
        public bool AimPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public bool InventoryPressed { get; private set; }

        private PlayerInput playerInput;
        private InputActionMap onFootMap;
        private InputActionMap drivingMap;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            playerInput = GetComponent<PlayerInput>();
            if (playerInput == null)
            {
                Debug.LogError("[InputManager] PlayerInput component lipsă! Adaugă-l pe acest GameObject.");
                return;
            }

            onFootMap = playerInput.actions.FindActionMap("OnFoot");
            drivingMap = playerInput.actions.FindActionMap("Driving");
        }

        private void Update()
        {
            if (playerInput == null) return;

            var actions = playerInput.actions;

            MoveInput = actions["Move"].ReadValue<Vector2>();
            LookInput = actions["Look"].ReadValue<Vector2>();
            SprintPressed = actions["Sprint"].IsPressed();
            JumpPressed = actions["Jump"].WasPressedThisFrame();
            CrouchPressed = actions["Crouch"].WasPressedThisFrame();
            InteractPressed = actions["Interact"].WasPressedThisFrame();
            PausePressed = actions["Pause"].WasPressedThisFrame();

            var fireAction = actions.FindAction("Fire");
            FirePressed = fireAction != null && fireAction.IsPressed();

            var aimAction = actions.FindAction("Aim");
            AimPressed = aimAction != null && aimAction.IsPressed();

            var inventoryAction = actions.FindAction("Inventory");
            InventoryPressed = inventoryAction != null && inventoryAction.WasPressedThisFrame();

            if (PausePressed)
            {
                GameManager.Instance?.TogglePause();
            }
        }

        public void SwitchToActionMap(string mapName)
        {
            playerInput.SwitchCurrentActionMap(mapName);
            Debug.Log($"[InputManager] Switched to action map: {mapName}");
        }

        public void DisableAllInput()
        {
            playerInput.DeactivateInput();
        }

        public void EnableInput()
        {
            playerInput.ActivateInput();
        }
    }
}
