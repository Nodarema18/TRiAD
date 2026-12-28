namespace Triad.Core
{
    /// <summary>A timer measured against the authoritative match clock.</summary>
    public sealed class Cooldown
    {
        private float readyAt;

        public bool IsReady(float now)
        {
            return now >= readyAt;
        }

        public float Remaining(float now)
        {
            return now >= readyAt ? 0f : readyAt - now;
        }

        public void Start(float now, float seconds)
        {
            readyAt = now + seconds;
        }

        public void Reset()
        {
            readyAt = 0f;
        }
    }
}
