using UnityEngine;
using LeftBehind.Player;

namespace LeftBehind.Runtime
{
    public sealed class PlayerAdapter : MonoBehaviour
    {
        public GameSession session;
        public float mouseSensitivity = 2.0f;
        public Animator characterAnimator;
        public float cameraDistance = 4.2f;
        public float cameraPivotHeight = 1.6f;
        public float defaultPitchDegrees = 14f;
        [Tooltip("Right-mouse drag orbits the camera around the player without turning the character. The view eases back behind the player once they move.")]
        public bool rightMouseFreeLook = true;
        public float freeLookReturnSpeed = 6f;

        [Tooltip("Ground speed of the fastest locomotion clip; set from SurvivorModelSet. 0 = legacy fixed 0/2/6 Speed values.")]
        public float animTopSpeed;
        private Vector3 _lastAnimPos;
        private float _groundSpeed;

        private float _freeLookYaw;
        private float _freeLookPitch;
        public float FreeLookYaw => _freeLookYaw;

        private Transform _camTransform;
        private float _footOffset;
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");
        private static readonly int AnimGrounded = Animator.StringToHash("Grounded");
        private static readonly int AnimJump = Animator.StringToHash("Jump");
        private static readonly int AnimFreeFall = Animator.StringToHash("FreeFall");

        private HomeMotion202 homeMotion;
        public void MoveWithCollision(float forward,float right,float dt,bool run)
        {
            var from=session.Player.Position;
            session.Player.MoveLocal(forward,right,dt,run);
            if(homeMotion)homeMotion.Sweep(session.Player,from,_footOffset);
        }

        private void Start()
        {
            homeMotion=GetComponent<HomeMotion202>();
            EnsureVisualFallback();
            var cam = GetComponentInChildren<Camera>();
            if (cam != null)
                _camTransform = cam.transform;

            if (session != null)
            {
                session.EnsureInitialized();
                Vector3 p = transform.position;
                session.Player.GroundY = p.y;
                session.Player.Teleport(new Vec3(p.x, p.y, p.z), transform.eulerAngles.y);
            }
        }

        public void EnsureVisualFallback()
        {
            var capsuleRenderer = GetComponent<MeshRenderer>();
            bool hasExternalModel = false;

            if (characterAnimator != null)
            {
                var modelRenderers = characterAnimator.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < modelRenderers.Length; ++i)
                {
                    if (modelRenderers[i] != null && modelRenderers[i] != capsuleRenderer)
                    {
                        hasExternalModel = true;
                        break;
                    }
                }
            }

            if (capsuleRenderer != null)
                capsuleRenderer.enabled = !hasExternalModel;

            _footOffset = hasExternalModel ? 0f : 1.0f;

            // If falling back to the centered capsule primitive, keep it standing on ground (y=1).
            if (!hasExternalModel && transform.position.y < 0.5f)
            {
                var p = transform.position;
                transform.position = new Vector3(p.x, 1f, p.z);
            }
        }

        private void Update()
        {
            if (session == null)
                return;

            session.EnsureInitialized();

            bool uiOpen = session.ShowInventoryPanel || session.ShowCraftPanel || session.ShowCookPanel || session.ShowFeaturePanel || session.MapModel.IsFullMapOpen;
            bool run = true;
            if (!uiOpen)
            {
                bool freeLook = rightMouseFreeLook && Input.GetMouseButton(1);
                bool dragging = Input.GetMouseButton(0) || Input.GetMouseButton(1);
                // Hide and lock pointer while dragging; show unlocked pointer when released.
                if (dragging)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    float lookX = Input.GetAxis("Mouse X") * mouseSensitivity;
                    float lookY = -Input.GetAxis("Mouse Y") * mouseSensitivity;
                    if (freeLook)
                    {
                        // Orbit only the camera (e.g. to see the character's face); the character keeps its facing.
                        _freeLookYaw = Mathf.Repeat(_freeLookYaw + lookX + 180f, 360f) - 180f;
                        _freeLookPitch = Mathf.Clamp(_freeLookPitch + lookY, -60f, 60f);
                    }
                    else if (Mathf.Abs(lookX) > 0.0001f || Mathf.Abs(lookY) > 0.0001f)
                        session.Player.Look(lookX, lookY);
                }
                else
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }

                float forward = Input.GetAxisRaw("Vertical");
                float right = Input.GetAxisRaw("Horizontal");
                // Default to run; hold Shift to walk.
                bool walk = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                run = !walk;
                MoveWithCollision(forward,right,Time.deltaTime,run);

                if (Input.GetKeyDown(KeyCode.Space))
                    session.Player.TryJump();

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (session.Interaction.TryInteractNearest("player", session.Player.Position, out var target) && !(target is CropPlotAdapter))
                        session.LastMessage = target.InteractionPrompt;
                }
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                // Allow pressing E again to close open workbench/cooktop panels.
                if ((session.ShowCraftPanel || session.ShowCookPanel) && Input.GetKeyDown(KeyCode.E))
                {
                    session.ShowCraftPanel = false;
                    session.ShowCookPanel = false;
                }
            }

            UpdateGroundHeight();
            session.Player.StepVertical(Time.deltaTime);

            Vec3 pos = session.Player.Position;
            transform.position = new Vector3(pos.x, pos.y, pos.z);
            transform.rotation = Quaternion.Euler(0f, session.Player.YawDegrees, 0f);

            // Apply vertical pitch to third-person camera orbiting around player shoulder pivot.
            if (_camTransform != null)
            {
                // Free-look offset eases back behind the player once they start moving (and is kept while standing).
                if (session.Player.IsMoving && !(rightMouseFreeLook && Input.GetMouseButton(1)))
                {
                    float k = 1f - Mathf.Exp(-freeLookReturnSpeed * Time.deltaTime);
                    _freeLookYaw = Mathf.LerpAngle(_freeLookYaw, 0f, k);
                    _freeLookPitch = Mathf.Lerp(_freeLookPitch, 0f, k);
                }
                float pitch = Mathf.Clamp(defaultPitchDegrees + session.Player.PitchDegrees + _freeLookPitch, -45f, 70f);
                Quaternion orbit = Quaternion.Euler(pitch, _freeLookYaw, 0f);
                Vector3 pivot = new Vector3(0f, cameraPivotHeight, 0f);
                Vector3 offset = orbit * new Vector3(0f, 0f, -cameraDistance);
                _camTransform.localPosition = pivot + offset;
                _camTransform.localRotation = orbit;
            }

            if (characterAnimator != null)
            {
                float targetSpeed = session.Player.IsMoving ? (run ? 6.0f : 2.0f) : 0f;
                if (animTopSpeed > 0f)
                {
                    // Feed the real ground speed (in the avatar's human scale) so the blend tree picks the clip whose
                    // stride matches, then speed playback up beyond the fastest clip: no foot sliding.
                    Vector3 d = transform.position - _lastAnimPos; d.y = 0f;
                    float v = Time.deltaTime > 0f ? Mathf.Min(d.magnitude / Time.deltaTime, 20f) : 0f;
                    _groundSpeed = Mathf.Lerp(_groundSpeed, session.Player.IsMoving ? v : 0f, 1f - Mathf.Exp(-12f * Time.deltaTime));
                    float scale = characterAnimator.isHuman ? Mathf.Max(0.3f, characterAnimator.humanScale) : 1f;
                    targetSpeed = _groundSpeed / scale;
                    characterAnimator.speed = targetSpeed > animTopSpeed ? Mathf.Min(targetSpeed / animTopSpeed, 2.6f) : 1f;
                }
                _lastAnimPos = transform.position;
                bool grounded = session.Player.IsGrounded;
                bool jumpingUp = session.Player.IsJumping && session.Player.VerticalVelocity > 0f;
                bool freeFall = !grounded && session.Player.VerticalVelocity <= 0f;
                characterAnimator.SetFloat(AnimSpeed, targetSpeed);
                characterAnimator.SetFloat(AnimMotionSpeed, session.Player.IsMoving ? 1f : 0f);
                characterAnimator.SetBool(AnimGrounded, grounded);
                characterAnimator.SetBool(AnimJump, jumpingUp);
                characterAnimator.SetBool(AnimFreeFall, freeFall);
            }
        }

        // Tracks floor slabs and stair ramps beneath the player so multi-floor apartments work smoothly both up and down.
        private void UpdateGroundHeight()
        {
            Vec3 pos = session.Player.Position;
            float footY = pos.y - _footOffset;
            const float stepUpAllowance = 0.85f;
            Vector3 origin = new Vector3(pos.x, footY + stepUpAllowance, pos.z);

            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            for (int i = 0; i < hits.Length; ++i)
            {
                var h = hits[i];
                if (h.collider == null || h.collider.transform == transform || h.collider.transform.IsChildOf(transform))
                    continue;
                string hitName = h.collider.gameObject.name;
                if(homeMotion && homeMotion.Near(pos) && (h.collider.TryGetComponent<HomeSolid202>(out _) || h.collider.GetComponentInParent<InteractableAdapterBase>() != null)) continue;
                // Never snap onto walls, door panels, parapets, roofs, or stair dividers.
                if (hitName.StartsWith("Wall_") || hitName.StartsWith("Parapet_") ||
                    hitName.StartsWith("StairDivider_") || hitName.StartsWith("RoomDoor_") ||
                    hitName.StartsWith("FrontDoor_") || hitName == "Roof")
                    continue;
                if (h.normal.y < 0.4f)
                    continue;
                if (h.point.y <= footY + stepUpAllowance && h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }

            float targetGroundY = found ? (bestY + _footOffset) : _footOffset;
            session.Player.GroundY = targetGroundY;

            if (session.Player.IsGrounded && found && Mathf.Abs(targetGroundY - pos.y) <= stepUpAllowance)
            {
                session.Player.SetHeightImmediate(targetGroundY);
            }
        }
    }
}


