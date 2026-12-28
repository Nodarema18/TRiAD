using UnityEngine;

namespace Triad.Game
{
    /// <summary>Plays footsteps that bots and people can both hear, then disappears.</summary>
    public sealed class DecoyEmitter : MonoBehaviour
    {
        private MatchRuntime runtime;
        private AudioSource source;
        private float remaining;
        private float nextStep;

        public void Configure(MatchRuntime owner, float seconds)
        {
            runtime = owner;
            remaining = seconds;
            source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = 20f;
        }

        private void Update()
        {
            remaining -= Time.deltaTime;
            nextStep -= Time.deltaTime;
            if (remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (nextStep <= 0f)
            {
                nextStep = 0.42f;
                source.pitch = Random.Range(0.9f, 1.1f);
                source.PlayOneShot(runtime.Sounds.Footstep, 0.6f);
                runtime.MakeNoise(transform.position, 14f, -1);
            }
        }
    }
}
