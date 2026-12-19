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
            if (session != null)
                session.LastMessage = isOpen ? $"{doorLabel} 열림" : $"{doorLabel} 닫힘";
            return true;
        }

        private void ApplyImmediate()
        {
            if (pivot != null)
                pivot.localRotation = isOpen ? _openRot : _closedRot;
            SetCollidersEnabled(!isOpen);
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
