using UnityEngine;
using UnityEngine.InputSystem;

namespace SpecialtiesRush.Player
{
    /// <summary>Controlador en primera persona: caminar, correr con stamina, saltar y agacharse.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] Transform cameraPivot;

        [Header("Movimiento")]
        [SerializeField] float walkSpeed = 4f;
        [SerializeField] float runSpeed = 7f;
        [SerializeField] float crouchSpeed = 2f;
        [SerializeField] float jumpHeight = 1.1f;
        [SerializeField] float gravity = -20f;

        [Header("Cámara")]
        [SerializeField] float lookSensitivity = 0.12f;
        [SerializeField] float maxPitch = 85f;

        [Header("Altura")]
        [SerializeField] float standHeight = 1.8f;
        [SerializeField] float crouchHeight = 1.1f;
        [SerializeField] float eyeOffset = 0.15f;

        [Header("Stamina (segundos de carrera)")]
        [SerializeField] float maxStamina = 5f;
        [SerializeField] float staminaRegen = 1.25f;

        CharacterController controller;
        float pitch;
        float verticalVelocity;
        float stamina;
        bool inputLocked;

        public float Stamina01 => stamina / maxStamina;

        /// <summary>Mientras es true, otra pieza (p. ej. la vista de un puzle) controla la cámara.</summary>
        public bool CameraOverride { get; set; }
        public Transform CameraPivot => cameraPivot;

        /// <summary>Bloquea movimiento y cámara (p. ej. con la mochila abierta) y libera el cursor.</summary>
        public bool InputLocked
        {
            get => inputLocked;
            set
            {
                inputLocked = value;
                Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = value;
            }
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null && Camera.main != null) cameraPivot = Camera.main.transform;
            stamina = maxStamina;
        }

        void Start() => InputLocked = false;

        /// <summary>Mueve al jugador al instante (p. ej. al reaparecer) y anula la velocidad de caída.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalVelocity = 0f;
            pitch = 0f;
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.identity;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            bool canAct = !inputLocked && kb != null;

            if (canAct && mouse != null) Look(mouse.delta.ReadValue());

            Vector2 moveInput = Vector2.zero;
            bool runHeld = false, crouchHeld = false, jumpPressed = false;
            if (canAct)
            {
                if (kb.wKey.isPressed) moveInput.y += 1;
                if (kb.sKey.isPressed) moveInput.y -= 1;
                if (kb.dKey.isPressed) moveInput.x += 1;
                if (kb.aKey.isPressed) moveInput.x -= 1;
                runHeld = kb.leftShiftKey.isPressed;
                crouchHeld = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);

            UpdateCrouch(crouchHeld);

            bool running = runHeld && !crouchHeld && moveInput.y > 0.1f && stamina > 0f;
            stamina = running
                ? Mathf.Max(0f, stamina - Time.deltaTime)
                : Mathf.Min(maxStamina, stamina + staminaRegen * Time.deltaTime);

            float speed = crouchHeld ? crouchSpeed : running ? runSpeed : walkSpeed;
            Vector3 move = (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;

            if (controller.isGrounded)
            {
                verticalVelocity = -2f;
                if (jumpPressed && !crouchHeld) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;

            controller.Move(move * Time.deltaTime);
        }

        void Look(Vector2 delta)
        {
            transform.Rotate(Vector3.up, delta.x * lookSensitivity);
            pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -maxPitch, maxPitch);
            if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void UpdateCrouch(bool crouch)
        {
            float target = crouch ? crouchHeight : standHeight;
            // No levantarse si hay techo encima.
            if (!crouch && controller.height < standHeight - 0.01f)
            {
                Vector3 top = transform.position + Vector3.up * controller.height;
                if (Physics.SphereCast(top - Vector3.up * controller.radius, controller.radius * 0.9f, Vector3.up,
                        out _, standHeight - controller.height + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                    target = controller.height;
            }

            float h = Mathf.MoveTowards(controller.height, target, Time.deltaTime * 6f);
            controller.height = h;
            controller.center = new Vector3(0f, h * 0.5f, 0f);
            if (cameraPivot != null && !CameraOverride)
                cameraPivot.localPosition = new Vector3(0f, h - eyeOffset, 0f);
        }
    }
}
