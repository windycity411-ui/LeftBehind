using UnityEngine;

namespace LeftBehind.Runtime
{
    public sealed class RoomDoorAdapter : InteractableAdapterBase
    {
        public string doorLabel = "방문";
        public bool isOpen;
        public float openAngle = -90f;
        public Transform pivot;

        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Collider[] _colliders;

        public override string InteractionPrompt => isOpen ? $"E {doorLabel} 닫기" : $"E {doorLabel} 열기";

        protected override void Start()
        {
            base.Start();
            if (pivot == null)
                pivot = transform;
            _closedRot = pivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);
            _colliders = pivot.GetComponentsInChildren<Collider>(true);
            ApplyImmediate();
        }

        private void Update()
        {
            if (pivot == null)
                return;
            Quaternion target = isOpen ? _openRot : _closedRot;
            pivot.localRotation = Quaternion.Slerp(pivot.localRotation, target, Time.deltaTime * 10f);
        }

        public override bool TryInteract(string actorId)
        {
            isOpen = !isOpen;
            SetCollidersEnabled(!isOpen);
            if (!isOpen)
                PushPlayerOutUsingClosedPose();
            if (session != null)
                session.LastMessage = isOpen ? $"{doorLabel} 열림" : $"{doorLabel} 닫힘";
            return true;
        }

        // Evaluate overlap against the FINAL closed pose (not the open/mid-swing pose),
        // then restore the visual rotation so the door still animates shut smoothly.
        private void PushPlayerOutUsingClosedPose()
        {
            if (pivot == null)
                return;

            Quaternion prevRot = pivot.localRotation;
            pivot.localRotation = _closedRot;
            Physics.SyncTransforms();
            try
            {
                PushPlayerOutIfOverlapping();
            }
            finally
            {
                pivot.localRotation = prevRot;
                Physics.SyncTransforms();
            }
        }

        // Prevents trapping the player inside the door panel when closing while standing on the threshold.
        private void PushPlayerOutIfOverlapping()
        {
            if (session == null || _colliders == null)
                return;
            var player = FindFirstObjectByType<PlayerAdapter>();
            if (player == null)
                return;

            Vector3 playerPos = new Vector3(session.Player.Position.x, session.Player.Position.y, session.Player.Position.z);
            float clearance = Mathf.Max(0.45f, player.collisionRadius + 0.15f);

            for (int i = 0; i < _colliders.Length; ++i)
            {
                var col = _colliders[i];
                if (col == null || !col.enabled)
                    continue;

                // Ignore players on a different floor.
                if (Mathf.Abs(playerPos.y - col.bounds.center.y) > 2.2f)
                    continue;

                Bounds expanded = col.bounds;
                expanded.Expand(new Vector3(clearance * 2f, 0.4f, clearance * 2f));
                if (!expanded.Contains(new Vector3(playerPos.x, col.bounds.center.y, playerPos.z)))
                    continue;

                // Push perpendicular to the thin face of the closed door panel onto whichever side the player is closer to.
                Transform pt = col.transform;
                Vector3 localScale = pt.lossyScale;
                Vector3 pushNormal = (localScale.x <= localScale.z) ? pt.right : pt.forward;
                pushNormal.y = 0f;
                if (pushNormal.sqrMagnitude < 0.001f)
                    pushNormal = Vector3.right;
                pushNormal.Normalize();

                Vector3 delta = playerPos - col.bounds.center;
                delta.y = 0f;
                float side = Vector3.Dot(delta, pushNormal) >= 0f ? 1f : -1f;
                float halfThin = Mathf.Min(localScale.x, localScale.z) * 0.5f;
                float pushDist = halfThin + clearance + 0.08f;
                Vector3 tangent = Vector3.Cross(Vector3.up, pushNormal);
                float along = Vector3.Dot(delta, tangent);
                Vector3 resolved = new Vector3(col.bounds.center.x, playerPos.y, col.bounds.center.z)
                    + pushNormal * (side * pushDist) + tangent * along;

                session.Player.SetHorizontalImmediate(resolved.x, resolved.z);
                player.transform.position = new Vector3(resolved.x, playerPos.y, resolved.z);
                Physics.SyncTransforms();
                break;
            }
        }

        public void ApplyImmediate()
        {
            if (pivot != null)
                pivot.localRotation = isOpen ? _openRot : _closedRot;
            SetCollidersEnabled(!isOpen);
            Physics.SyncTransforms();
        }

        private void SetCollidersEnabled(bool enabled)
        {
            if (_colliders == null)
                return;
            for (int i = 0; i < _colliders.Length; ++i)
            {
                if (_colliders[i] != null)
                    _colliders[i].enabled = enabled;
            }
        }
    }
}
