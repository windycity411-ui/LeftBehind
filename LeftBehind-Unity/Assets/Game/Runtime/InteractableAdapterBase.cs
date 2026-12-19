using UnityEngine;
using LeftBehind.Player;

namespace LeftBehind.Runtime
{
    public abstract class InteractableAdapterBase : MonoBehaviour, IInteractableTarget
    {
        public GameSession session;
        public string targetId;

        public virtual string TargetId => string.IsNullOrEmpty(targetId) ? gameObject.name : targetId;
        public abstract string InteractionPrompt { get; }
        public Vec3 Position
        {
            get
            {
                Vector3 p = transform.position;
                return new Vec3(p.x, p.y, p.z);
            }
        }

        protected virtual void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                session.Interaction.Register(this);
            }
        }

        protected virtual void OnDestroy()
        {
            if (session != null && session.Interaction != null)
                session.Interaction.Unregister(this);
        }

        public virtual bool CanInteract(string actorId) => session != null;
        public abstract bool TryInteract(string actorId);
    }
}
