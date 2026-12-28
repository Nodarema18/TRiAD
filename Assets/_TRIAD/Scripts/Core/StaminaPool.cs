using System;

namespace Triad.Core
{
    /// <summary>Sprint fuel, shared by human players and bots so both obey the same limits.</summary>
    public sealed class StaminaPool
    {
        private readonly MovementConfig config;
        private float recoverDelay;
        private bool exhausted;

        public StaminaPool(MovementConfig config)
        {
            this.config = config;
            Fraction = 1f;
        }

        public float Fraction { get; private set; }

        /// <summary>After running dry, sprinting stays locked until a quarter is back.</summary>
        public bool CanSprint
        {
            get { return !exhausted && Fraction > 0f; }
        }

        public void Tick(float deltaTime, bool sprinting)
        {
            if (sprinting && CanSprint)
            {
                Fraction = Math.Max(0f, Fraction - deltaTime / config.sprintSeconds);
                recoverDelay = config.staminaRecoverDelay;
                if (Fraction <= 0f)
                {
                    exhausted = true;
                }

                return;
            }

            if (recoverDelay > 0f)
            {
                recoverDelay -= deltaTime;
                return;
            }

            Fraction = Math.Min(1f, Fraction + deltaTime / config.staminaRecoverSeconds);
            if (Fraction >= 0.25f)
            {
                exhausted = false;
            }
        }

        public void Refill()
        {
            Fraction = 1f;
            exhausted = false;
            recoverDelay = 0f;
        }
    }
}
