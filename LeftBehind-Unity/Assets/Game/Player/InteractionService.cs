using System;
using System.Collections.Generic;

namespace LeftBehind.Player
{
    [Serializable]
    public struct Vec3
    {
        public float x;
        public float y;
        public float z;

        public Vec3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public float SqrDistanceTo(Vec3 other)
        {
            float dx = x - other.x;
            float dy = y - other.y;
            float dz = z - other.z;
            return dx * dx + dy * dy + dz * dz;
        }

        public float SqrDistance2DTo(Vec3 other)
        {
            float dx = x - other.x;
            float dz = z - other.z;
            return dx * dx + dz * dz;
        }
    }

    public interface IInteractableTarget
    {
        string TargetId { get; }
        string InteractionPrompt { get; }
        Vec3 Position { get; }
        bool CanInteract(string actorId);
        bool TryInteract(string actorId);
    }

    public sealed class InteractionService
    {
        public float MaxInteractRange { get; set; } = 3.0f; // 3m (UE 300cm equivalent)
        public Func<Vec3, IInteractableTarget, bool> CanReachTarget { get; set; }

        private readonly List<IInteractableTarget> _targets = new List<IInteractableTarget>();
        private readonly HashSet<string> _consumedIds = new HashSet<string>(StringComparer.Ordinal);

        public void Register(IInteractableTarget target)
        {
            if (target == null || string.IsNullOrEmpty(target.TargetId))
                return;
            if (!_targets.Contains(target))
                _targets.Add(target);
        }

        public void Unregister(IInteractableTarget target)
        {
            if (target != null)
                _targets.Remove(target);
        }

        public void MarkConsumed(string targetId)
        {
            if (!string.IsNullOrEmpty(targetId))
                _consumedIds.Add(targetId);
        }

        public bool IsConsumed(string targetId)
        {
            return !string.IsNullOrEmpty(targetId) && _consumedIds.Contains(targetId);
        }

        public IInteractableTarget FindBestTarget(string actorId, Vec3 actorPosition)
        {
            float maxSqr = MaxInteractRange * MaxInteractRange;
            IInteractableTarget best = null;
            float bestSqr = maxSqr;

            for (int i = 0; i < _targets.Count; ++i)
            {
                IInteractableTarget t = _targets[i];
                if (t == null || IsConsumed(t.TargetId) || !t.CanInteract(actorId))
                    continue;
                if (CanReachTarget != null && !CanReachTarget(actorPosition, t))
                    continue;

                float distSqr = actorPosition.SqrDistanceTo(t.Position);
                if (distSqr <= bestSqr)
                {
                    bestSqr = distSqr;
                    best = t;
                }
            }
            return best;
        }

        public bool TryInteractNearest(string actorId, Vec3 actorPosition, out IInteractableTarget interacted)
        {
            interacted = FindBestTarget(actorId, actorPosition);
            if (interacted == null)
                return false;
            return interacted.TryInteract(actorId);
        }

        public string[] CaptureConsumed()
        {
            var result = new string[_consumedIds.Count];
            _consumedIds.CopyTo(result);
            Array.Sort(result, StringComparer.Ordinal);
            return result;
        }

        public void RestoreConsumed(string[] consumed)
        {
            _consumedIds.Clear();
            if (consumed == null)
                return;
            for (int i = 0; i < consumed.Length; ++i)
            {
                if (!string.IsNullOrEmpty(consumed[i]))
                    _consumedIds.Add(consumed[i]);
            }
        }
    }
}
