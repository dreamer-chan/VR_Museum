using UnityEngine;

namespace Valve.VR.InteractionSystem
{
    /// <summary>
    /// Smooth joystick locomotion for SteamVR Interaction System.
    /// Attach to a GameObject in the scene (e.g. Player rig). Moves the player's tracking origin
    /// based on a Vector2 SteamVR action (thumbstick/touchpad).
    ///
    /// The movement direction is built from world-space (global) axes, so it does NOT depend
    /// on the rotation of the controller or on the local axes of the tracking origin.
    /// </summary>
    public class SmoothLocomotion : MonoBehaviour
    {
        /// <summary>Coordinate space used to interpret the stick input.</summary>
        public enum MovementSpace
        {
            /// <summary>Fixed global axes: stick up = world +Z, stick right = world +X.</summary>
            World = 0,

            /// <summary>Relative to the HMD yaw, flattened to the world horizontal plane.</summary>
            Head = 1,

            /// <summary>Relative to the play area (tracking origin) yaw.</summary>
            TrackingOrigin = 2
        }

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

        [Tooltip("Coordinate space for the movement vector. " +
                 "World = fixed global axes (independent of controller/head rotation). " +
                 "Head = relative to HMD yaw. " +
                 "TrackingOrigin = relative to play area yaw.")]
        public MovementSpace movementSpace = MovementSpace.World;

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
            if (origin == null)
                return;

            Vector3 forward;
            Vector3 right;
            GetWorldMovementBasis(origin, out forward, out right);

            // Movement vector in world space: input.x = strafe, input.y = forward/back.
            Vector3 move = (right * input.x + forward * input.y) * moveSpeed;

            if (characterController != null)
            {
                if (characterController.isGrounded && verticalVelocity < 0f)
                    verticalVelocity = -1f;

                verticalVelocity += gravity * Time.deltaTime;
                move.y = verticalVelocity;

                Transform controllerTransform = characterController.transform;
                bool controllerInsideRig = controllerTransform == origin || controllerTransform.IsChildOf(origin);

                Vector3 before = controllerTransform.position;
                characterController.Move(move * Time.deltaTime);
                Vector3 delta = controllerTransform.position - before;

                // Move the whole rig by the horizontal displacement the CharacterController
                // actually produced (collisions included).
                origin.position += new Vector3(delta.x, 0f, delta.z);

                // If the controller is inside the rig, shifting the rig moved it a second
                // time. Put it back to the position reached by CharacterController.Move.
                if (controllerInsideRig)
                    controllerTransform.position = before + delta;
            }
            else
            {
                origin.position += move * Time.deltaTime;
            }
        }

        /// <summary>
        /// Builds the movement basis in world space, always flattened to the global
        /// horizontal plane (Vector3.up). The result does not inherit controller rotation.
        /// </summary>
        private void GetWorldMovementBasis(Transform origin, out Vector3 forward, out Vector3 right)
        {
            switch (movementSpace)
            {
                case MovementSpace.Head:
                    {
                        Transform head = player.hmdTransform;
                        forward = head != null ? head.forward : origin.forward;
                        break;
                    }

                case MovementSpace.TrackingOrigin:
                    forward = origin.forward;
                    break;

                case MovementSpace.World:
                default:
                    forward = Vector3.forward;
                    break;
            }

            // Flatten to the global horizontal plane.
            forward = Vector3.ProjectOnPlane(forward, Vector3.up);

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.ProjectOnPlane(origin.forward, Vector3.up);
                if (forward.sqrMagnitude < 0.0001f)
                    forward = Vector3.forward;
            }

            forward.Normalize();
            right = Vector3.Cross(Vector3.up, forward).normalized;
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
