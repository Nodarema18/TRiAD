using UnityEngine;

namespace Triad.Game
{
    /// <summary>Endless simple motion for props: warning beacons spin, cameras sweep.</summary>
    public sealed class AmbientMotion : MonoBehaviour
    {
        private Quaternion rest;
        private float speed;
        private float sweepAngle;

        /// <param name="sweep">0 spins forever; otherwise the angle to sweep to each side.</param>
        public void Configure(float degreesPerSecond, float sweep)
        {
            rest = transform.localRotation;
            speed = degreesPerSecond;
            sweepAngle = sweep;
        }

        private void Update()
        {
            float angle = sweepAngle > 0f
                ? Mathf.Sin(Time.time * speed / Mathf.Max(1f, sweepAngle)) * sweepAngle
                : Mathf.Repeat(Time.time * speed, 360f);
            transform.localRotation = Quaternion.Euler(0f, angle, 0f) * rest;
        }
    }
}
