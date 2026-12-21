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
        public float collisionRadius = 0.35f;
        public float collisionHeight = 1.75f;

        private Transform _camTransform;
        private float _footOffset;
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");
        private static readonly int AnimGrounded = Animator.StringToHash("Grounded");
        private static readonly int AnimJump = Animator.StringToHash("Jump");
        private static readonly int AnimFreeFall = Animator.StringToHash("FreeFall");

        private void Start()
        {
            EnsureVisualFallback();
            var cam = GetComponentInChildren<Camera>();
            if (cam != null)
                _camTransform = cam.transform;

            if (session != null)
            {
                session.EnsureInitialized();
                EnsureInteractionFilter();
                Vector3 p = transform.position;
                session.Player.GroundY = p.y;
                session.Player.Teleport(new Vec3(p.x, p.y, p.z), transform.eulerAngles.y);
            }
        }

        public void EnsureInteractionFilter()
        {
            if (session == null || session.Interaction == null)
                return;
            session.Interaction.CanReachTarget = CanReachTarget;
        }

        public bool CanReachTarget(Vec3 actorPosition, IInteractableTarget target)
        {
            if (target == null)
                return false;

            float actorFootY = actorPosition.y - _footOffset;
            float targetY = target.Position.y;
            // Reject targets on a different floor (floor height is 3.2m; same-floor props lie within ~1.4m).
            if (Mathf.Abs(targetY - actorFootY) > 1.85f)
                return false;

            Vector3 origin = new Vector3(actorPosition.x, actorFootY + 1.1f, actorPosition.z);
            Vector3 targetPoint = new Vector3(target.Position.x, targetY + 0.55f, target.Position.z);
            if (target is RoomDoorAdapter door && door.pivot != null)
            {
                var panelCol = door.pivot.GetComponentInChildren<Collider>(true);
                if (panelCol != null)
                    targetPoint = panelCol.bounds.center;
            }
            Vector3 delta = targetPoint - origin;
            float dist = delta.magnitude;
            if (dist <= 0.1f)
                return true;

            Transform targetTransform = (target as Component)?.transform;
            RaycastHit[] hits = Physics.RaycastAll(origin, delta / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; ++i)
            {
                var h = hits[i];
                if (h.collider == null)
                    continue;
                Transform ht = h.collider.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (targetTransform != null && (ht == targetTransform || ht.IsChildOf(targetTransform)))
                    continue;
                if (IsHorizontalBlockerName(h.collider.gameObject.name))
                    return false;
            }
            return true;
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

            // 클로즈업 조사·대화 중에는 이동·점프·드래그·E 입력을 잠근다 (InspectView).
            bool isInspecting = InspectView.Instance != null && InspectView.Instance.IsInspecting;
            bool uiOpen = FirstDayQuest.InputLocked || isInspecting || session.ShowInventoryPanel || session.ShowCraftPanel || session.ShowCookPanel || session.ShowFeaturePanel || session.MapModel.IsFullMapOpen;
            bool run = true;
            if (!uiOpen)
            {
                bool dragging = Input.GetMouseButton(0) || Input.GetMouseButton(1);
                // Hide and lock pointer while dragging; show unlocked pointer when released.
                if (dragging)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    float lookX = Input.GetAxis("Mouse X") * mouseSensitivity;
                    float lookY = -Input.GetAxis("Mouse Y") * mouseSensitivity;
                    if (Mathf.Abs(lookX) > 0.0001f || Mathf.Abs(lookY) > 0.0001f)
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
                Vec3 prevPos = session.Player.Position;
                session.Player.MoveLocal(forward, right, Time.deltaTime, run);
                Vec3 desiredPos = session.Player.Position;
                Vector3 resolved = ResolveHorizontalMove(
                    new Vector3(prevPos.x, prevPos.y, prevPos.z),
                    new Vector3(desiredPos.x, desiredPos.y, desiredPos.z));
                session.Player.SetHorizontalImmediate(resolved.x, resolved.z);

                if (Input.GetKeyDown(KeyCode.Space))
                    session.Player.TryJump();

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (session.Interaction.TryInteractNearest("player", session.Player.Position, out var target))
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
            if (_camTransform != null && !isInspecting)
            {
                float pitch = Mathf.Clamp(defaultPitchDegrees + session.Player.PitchDegrees, -45f, 70f);
                Quaternion orbit = Quaternion.Euler(pitch, 0f, 0f);
                Vector3 pivot = new Vector3(0f, cameraPivotHeight, 0f);
                Vector3 offset = orbit * new Vector3(0f, 0f, -cameraDistance);
                _camTransform.localPosition = pivot + offset;
                _camTransform.localRotation = orbit;
            }

            if (characterAnimator != null)
            {
                float targetSpeed = session.Player.IsMoving ? (run ? 6.0f : 2.0f) : 0f;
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

        // Sub-stepped capsule cast with wall-sliding so walk/run/jump/diagonal movement never tunnels through walls or closed doors.
        public Vector3 ResolveHorizontalMove(Vector3 fromPos, Vector3 desiredPos)
        {
            Vector3 delta = new Vector3(desiredPos.x - fromPos.x, 0f, desiredPos.z - fromPos.z);
            float totalDist = delta.magnitude;
            if (totalDist < 0.0001f)
                return fromPos;

            Vector3 current = fromPos;
            const float maxStep = 0.22f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(totalDist / maxStep));
            Vector3 stepDelta = delta / steps;

            for (int s = 0; s < steps; ++s)
            {
                Vector3 next = SlideSingleStep(current, stepDelta);
                current = next;
            }
            return current;
        }

        private Vector3 SlideSingleStep(Vector3 pos, Vector3 move)
        {
            if (move.sqrMagnitude < 1e-8f)
                return pos;

            if (!IsBlockedAlong(pos, move, out Vector3 hitNormal, out float hitDist))
                return pos + move;

            // Advance just shy of contact, then slide remaining delta along the wall tangent.
            Vector3 dir = move.normalized;
            float safeAdvance = Mathf.Max(0f, hitDist - 0.02f);
            Vector3 afterAdvance = pos + dir * safeAdvance;
            Vector3 remaining = move - dir * safeAdvance;

            hitNormal.y = 0f;
            if (hitNormal.sqrMagnitude > 0.0001f)
            {
                hitNormal.Normalize();
                Vector3 slid = remaining - hitNormal * Vector3.Dot(remaining, hitNormal);
                if (slid.sqrMagnitude > 1e-8f && !IsBlockedAlong(afterAdvance, slid, out _, out _))
                    return afterAdvance + slid;
            }

            // Axis-separated fallback for tight corners.
            Vector3 moveX = new Vector3(move.x, 0f, 0f);
            if (moveX.sqrMagnitude > 1e-8f && !IsBlockedAlong(pos, moveX, out _, out _))
                return pos + moveX;
            Vector3 moveZ = new Vector3(0f, 0f, move.z);
            if (moveZ.sqrMagnitude > 1e-8f && !IsBlockedAlong(pos, moveZ, out _, out _))
                return pos + moveZ;

            return afterAdvance;
        }

        private bool IsBlockedAlong(Vector3 pos, Vector3 move, out Vector3 nearestNormal, out float nearestDist)
        {
            nearestNormal = Vector3.zero;
            nearestDist = float.PositiveInfinity;

            float dist = move.magnitude;
            if (dist < 1e-5f)
                return false;

            float footY = pos.y - _footOffset;
            // Lift bottom sphere above floor slab / stair slope so stairs remain smoothly walkable.
            Vector3 p1 = new Vector3(pos.x, footY + collisionRadius + 0.30f, pos.z);
            Vector3 p2 = new Vector3(pos.x, footY + Mathf.Max(collisionRadius + 0.45f, collisionHeight - collisionRadius), pos.z);

            RaycastHit[] hits = Physics.CapsuleCastAll(p1, p2, collisionRadius, move / dist, dist + 0.02f, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < hits.Length; ++i)
            {
                var h = hits[i];
                if (h.collider == null || !h.collider.enabled)
                    continue;
                Transform ht = h.collider.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (!IsHorizontalBlockerName(h.collider.gameObject.name))
                    continue;
                // Ignore near-horizontal floor/ramp faces even if somehow misnamed.
                if (Mathf.Abs(h.normal.y) > 0.7f)
                    continue;
                if (h.distance < nearestDist)
                {
                    nearestDist = h.distance;
                    nearestNormal = h.normal;
                    blocked = true;
                }
            }
            return blocked;
        }

        public static bool IsHorizontalBlockerName(string objName)
        {
            if (string.IsNullOrEmpty(objName))
                return false;
            if (objName.StartsWith("Wall_") || objName.StartsWith("Parapet_"))
                return true;
            if (objName.StartsWith("RoomDoor_") || objName.StartsWith("FrontDoor_"))
                return true;
            if (objName.StartsWith("Building_") && objName != "Building_202_Prototype")
                return true;
            return false;
        }

        // Moves the player to the nearest safe spot on the same floor if a loaded save overlaps a wall, parapet, or closed door.
        public bool EnsureSafePositionAfterLoad()
        {
            if (session == null)
                return false;

            Physics.SyncTransforms();
            Vec3 p = session.Player.Position;
            Vector3 pos = new Vector3(p.x, p.y, p.z);
            float origFootY = pos.y - _footOffset;

            if (!IsOverlappingBlocker(pos))
            {
                transform.position = pos;
                return false;
            }

            // Search expanding rings on the same floor for the closest overlap-free spot with solid ground underneath.
            float[] radii = { 0.55f, 0.9f, 1.3f, 1.8f, 2.4f, 3.0f };
            const int directions = 12;
            for (int r = 0; r < radii.Length; ++r)
            {
                float radius = radii[r];
                for (int d = 0; d < directions; ++d)
                {
                    float ang = (d * 360f / directions) * Mathf.Deg2Rad;
                    float cx = pos.x + Mathf.Cos(ang) * radius;
                    float cz = pos.z + Mathf.Sin(ang) * radius;
                    if (!TryFindSameFloorY(cx, cz, origFootY, out float floorY))
                        continue;

                    Vector3 candidate = new Vector3(cx, floorY + _footOffset, cz);
                    if (!IsOverlappingBlocker(candidate))
                    {
                        session.Player.Teleport(new Vec3(candidate.x, candidate.y, candidate.z), session.Player.YawDegrees);
                        session.Player.GroundY = candidate.y;
                        transform.position = candidate;
                        session.LastMessage = "저장 위치가 벽/문과 겹쳐 안전한 위치로 이동했습니다.";
                        return true;
                    }
                }
            }

            transform.position = pos;
            return false;
        }

        private bool IsOverlappingBlocker(Vector3 pos)
        {
            float footY = pos.y - _footOffset;
            Vector3 p1 = new Vector3(pos.x, footY + collisionRadius + 0.30f, pos.z);
            Vector3 p2 = new Vector3(pos.x, footY + Mathf.Max(collisionRadius + 0.45f, collisionHeight - collisionRadius), pos.z);

            Collider[] cols = Physics.OverlapCapsule(p1, p2, collisionRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < cols.Length; ++i)
            {
                var c = cols[i];
                if (c == null || !c.enabled)
                    continue;
                Transform ht = c.transform;
                if (ht == transform || ht.IsChildOf(transform))
                    continue;
                if (IsHorizontalBlockerName(c.gameObject.name))
                    return true;
            }
            return false;
        }

        private bool TryFindSameFloorY(float x, float z, float origFootY, out float floorY)
        {
            floorY = origFootY;
            Vector3 origin = new Vector3(x, origFootY + 0.8f, z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 1.8f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            for (int i = 0; i < hits.Length; ++i)
            {
                var h = hits[i];
                if (h.collider == null || h.collider.transform == transform || h.collider.transform.IsChildOf(transform))
                    continue;
                string hitName = h.collider.gameObject.name;
                if (hitName.StartsWith("Wall_") || hitName.StartsWith("Parapet_") ||
                    hitName.StartsWith("StairDivider_") || hitName.StartsWith("RoomDoor_") ||
                    hitName.StartsWith("FrontDoor_") || hitName == "Roof")
                    continue;
                if (h.normal.y < 0.45f)
                    continue;
                if (Mathf.Abs(h.point.y - origFootY) <= 0.65f && h.point.y > bestY)
                {
                    bestY = h.point.y;
                    found = true;
                }
            }
            if (found)
                floorY = bestY;
            return found;
        }
    }
}
