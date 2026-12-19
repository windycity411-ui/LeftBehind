using UnityEngine;
using LeftBehind.Player;

namespace LeftBehind.Runtime
{
    public sealed class PlayerAdapter : MonoBehaviour
    {
        public GameSession session;
        public float mouseSensitivity = 2.0f;
        public Animator characterAnimator;

        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");
        private static readonly int AnimGrounded = Animator.StringToHash("Grounded");

        private void Start()
        {
            if (session != null)
            {
                session.EnsureInitialized();
                Vector3 p = transform.position;
                session.Player.Teleport(new Vec3(p.x, p.y, p.z), transform.eulerAngles.y);
            }
        }

        private void Update()
        {
            if (session == null)
                return;

            session.EnsureInitialized();

            if (!session.ShowInventoryPanel && !session.ShowCraftPanel && !session.MapModel.IsFullMapOpen)
            {
                float lookX = Input.GetAxis("Mouse X") * mouseSensitivity;
                float lookY = -Input.GetAxis("Mouse Y") * mouseSensitivity;
                if (Mathf.Abs(lookX) > 0.0001f || Mathf.Abs(lookY) > 0.0001f)
                    session.Player.Look(lookX, lookY);

                float forward = Input.GetAxisRaw("Vertical");
                float right = Input.GetAxisRaw("Horizontal");
                bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                session.Player.MoveLocal(forward, right, Time.deltaTime, sprint);

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (session.Interaction.TryInteractNearest("player", session.Player.Position, out var target))
                        session.LastMessage = target.InteractionPrompt;
                }
            }

            Vec3 pos = session.Player.Position;
            transform.position = new Vector3(pos.x, pos.y, pos.z);
            transform.rotation = Quaternion.Euler(0f, session.Player.YawDegrees, 0f);

            if (characterAnimator != null)
            {
                bool sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                float targetSpeed = session.Player.IsMoving ? (sprinting ? 6.0f : 2.0f) : 0f;
                characterAnimator.SetFloat(AnimSpeed, targetSpeed);
                characterAnimator.SetFloat(AnimMotionSpeed, session.Player.IsMoving ? 1f : 0f);
                characterAnimator.SetBool(AnimGrounded, true);
            }
        }
    }
}
