using System;

namespace LeftBehind.Player
{
    [Serializable]
    public struct PlayerTransformState
    {
        public Vec3 position;
        public float yawDegrees;
        public float pitchDegrees;

        public PlayerTransformState(Vec3 position, float yawDegrees, float pitchDegrees = 0f)
        {
            this.position = position;
            this.yawDegrees = yawDegrees;
            this.pitchDegrees = pitchDegrees;
        }
    }

    public sealed class PlayerStateService
    {
        public float WalkSpeed { get; set; } = 2.5f;   // Shift walk (was 4.5)
        public float SprintMultiplier { get; set; } = 2.0f; // default run = 5.0 m/s (was 6.75); the early-quest bicycle covers distance
        public float MinPitch { get; set; } = -60f;
        public float MaxPitch { get; set; } = 60f;
        public float Gravity { get; set; } = -18.0f;
        public float JumpVelocity { get; set; } = 6.8f;
        public float GroundY { get; set; } = 0f;

        public Vec3 Position { get; private set; }
        public float YawDegrees { get; private set; }
        public float PitchDegrees { get; private set; }
        public bool IsMoving { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsJumping { get; private set; }

        public void Look(float deltaYaw, float deltaPitch)
        {
            YawDegrees = WrapAngle(YawDegrees + deltaYaw);
            float nextPitch = PitchDegrees + deltaPitch;
            if (nextPitch < MinPitch) nextPitch = MinPitch;
            if (nextPitch > MaxPitch) nextPitch = MaxPitch;
            PitchDegrees = nextPitch;
        }

        public void MoveLocal(float forwardInput, float rightInput, float deltaSeconds, bool sprint = false)
        {
            if (deltaSeconds <= 0f)
            {
                IsMoving = false;
                return;
            }

            float len = (float)Math.Sqrt(forwardInput * forwardInput + rightInput * rightInput);
            if (len < 0.001f)
            {
                IsMoving = false;
                return;
            }

            if (len > 1f)
            {
                forwardInput /= len;
                rightInput /= len;
            }

            float rad = YawDegrees * (float)(Math.PI / 180.0);
            float fwdX = (float)Math.Sin(rad);
            float fwdZ = (float)Math.Cos(rad);
            float rightX = fwdZ;
            float rightZ = -fwdX;

            float speed = WalkSpeed * (sprint ? SprintMultiplier : 1f);
            float moveX = (fwdX * forwardInput + rightX * rightInput) * speed * deltaSeconds;
            float moveZ = (fwdZ * forwardInput + rightZ * rightInput) * speed * deltaSeconds;

            Position = new Vec3(Position.x + moveX, Position.y, Position.z + moveZ);
            IsMoving = true;
        }

        public void ResolveHorizontal(float x,float z) { Position = new Vec3(x,Position.y,z); }

        public bool TryJump()
        {
            if (!IsGrounded)
                return false;

            VerticalVelocity = JumpVelocity;
            IsGrounded = false;
            IsJumping = true;
            return true;
        }

        public void StepVertical(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
                return;

            if (IsGrounded && VerticalVelocity <= 0f)
            {
                if (Math.Abs(Position.y - GroundY) > 0.0001f)
                    Position = new Vec3(Position.x, GroundY, Position.z);
                return;
            }

            VerticalVelocity += Gravity * deltaSeconds;
            float nextY = Position.y + VerticalVelocity * deltaSeconds;
            if (nextY <= GroundY)
            {
                nextY = GroundY;
                VerticalVelocity = 0f;
                IsGrounded = true;
                IsJumping = false;
            }
            Position = new Vec3(Position.x, nextY, Position.z);
        }

        public void SetHeightImmediate(float y)
        {
            Position = new Vec3(Position.x, y, Position.z);
        }

        public void Teleport(Vec3 position, float yawDegrees)
        {
            Position = position;
            YawDegrees = WrapAngle(yawDegrees);
            IsMoving = false;
            VerticalVelocity = 0f;
            IsGrounded = true;
            IsJumping = false;
        }

        public PlayerTransformState Capture()
        {
            return new PlayerTransformState(Position, YawDegrees, PitchDegrees);
        }

        public void Restore(PlayerTransformState state)
        {
            Position = state.position;
            YawDegrees = WrapAngle(state.yawDegrees);
            float p = state.pitchDegrees;
            if (p < MinPitch) p = MinPitch;
            if (p > MaxPitch) p = MaxPitch;
            PitchDegrees = p;
            IsMoving = false;
            VerticalVelocity = 0f;
            IsGrounded = true;
            IsJumping = false;
        }

        private static float WrapAngle(float degrees)
        {
            float d = degrees % 360f;
            if (d < 0f) d += 360f;
            return d;
        }
    }
}

