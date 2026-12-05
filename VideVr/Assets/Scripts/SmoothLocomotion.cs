using UnityEngine;

namespace Valve.VR.InteractionSystem
{
    /// <summary>
    /// Smooth joystick locomotion for SteamVR Interaction System.
    /// Attach to a GameObject in the scene (e.g. Player rig). Moves the player's tracking origin
    /// based on a Vector2 SteamVR action (thumbstick/touchpad). Movement is relative to HMD yaw.
    /// </summary>
    public class SmoothLocomotion : MonoBehaviour
    {
        [Header("Input")]
        [Tooltip("Vector2 action used for movement (e.g. left thumbstick).")]
        public SteamVR_Action_Vector2 moveAction = SteamVR_Input.GetVector2Action("Move");

        [Tooltip("Which hand drives movement. Set to Any to accept either controller.")]
        public SteamVR_Input_Sources inputSource = SteamVR_Input_Sources.LeftHand;

        [Header("Movement")]
        [Tooltip("Movement speed in meters per second.")]
        public float moveSpeed = 2.0f;

        [Tooltip("Ignore small stick deflections below this magnitude.")]
        [Range(0f, 1f)]
        public float deadzone = 0.1f;

        [Tooltip("When true, movement is relative to HMD facing direction. When false, relative to play area forward.")]
        public bool orientToHead = true;

        [Header("Optional")]
        [Tooltip("Optional CharacterController for collision-aware movement. If null, tracking origin is moved directly.")]
        public CharacterController characterController;

        [Tooltip("Apply gravity when using a CharacterController.")]
        public float gravity = -9.81f;

        private Player player;
        private float verticalVelocity;

        private void Start()
        {
            player = Player.instance;
            if (player == null)
            {
                Debug.LogError("<b>[SteamVR Interaction]</b> SmoothLocomotion: No Player instance found.", this);
                enabled = false;
                return;
            }

            if (moveAction == null)
            {
                Debug.LogError("<b>[SteamVR Interaction]</b> SmoothLocomotion: Move action is not set.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (player == null || moveAction == null)
                return;

            Vector2 input = moveAction.GetAxis(inputSource);
            if (input.magnitude < deadzone)
                input = Vector2.zero;

            if (input == Vector2.zero && characterController == null)
                return;

            Transform origin = player.trackingOriginTransform;
            Transform reference = orientToHead ? player.hmdTransform : origin;
            if (reference == null || origin == null)
                return;

            Vector3 forward = Vector3.ProjectOnPlane(reference.forward, origin.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(reference.right, origin.up).normalized;
            Vector3 move = (forward * input.y + right * input.x) * moveSpeed;

            if (characterController != null)
            {
                if (characterController.isGrounded && verticalVelocity < 0f)
                    verticalVelocity = -1f;
                verticalVelocity += gravity * Time.deltaTime;
                move.y = verticalVelocity;

                // CharacterController moves in world space; move its transform's origin alignment
                Vector3 before = characterController.transform.position;
                characterController.Move(move * Time.deltaTime);
                Vector3 delta = characterController.transform.position - before;
                // Keep tracking origin in sync if CC is not on the same transform
                if (characterController.transform != origin)
                    origin.position += new Vector3(delta.x, 0f, delta.z);
            }
            else
            {
                origin.position += move * Time.deltaTime;
            }
        }

        /// <summary>Enable or disable smooth locomotion at runtime.</summary>
        public void SetEnabled(bool enabledState)
        {
            enabled = enabledState;
            if (!enabledState)
                verticalVelocity = 0f;
        }
    }
}
