using UnityEngine;

namespace Triad.Game
{
    /// <summary>What the game needs from anything that moves a character.</summary>
    public interface ICharacterMotor
    {
        Vector3 Velocity { get; }
        bool IsCrouching { get; }
        bool IsSprinting { get; }
        void Teleport(Vector3 position, float yaw);
        void SetMotorEnabled(bool value);
    }
}
