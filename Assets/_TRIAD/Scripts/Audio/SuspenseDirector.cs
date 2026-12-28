using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Ambience, and a heartbeat when a predator is close. It listens to appearances,
    /// not true factions: a heartbeat near a Mimic would warn Seekers it is not one of them.
    /// </summary>
    public sealed class SuspenseDirector : MonoBehaviour
    {
        private const float FearRadius = 14f;

        private MatchRuntime runtime;
        private AudioSource heart;
        private float nextBeat;

        public void Configure(MatchRuntime owner)
        {
            runtime = owner;
            AudioSource ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = owner.Sounds.Ambience;
            ambience.loop = true;
            ambience.volume = 0.35f;
            ambience.spatialBlend = 0f;
            ambience.Play();

            heart = gameObject.AddComponent<AudioSource>();
            heart.spatialBlend = 0f;
        }

        private void Update()
        {
            if (runtime == null || !runtime.Simulation.Match.CombatEnabled || runtime.LocalCharacter == null || !runtime.LocalCharacter.IsAlive)
            {
                return;
            }

            nextBeat -= Time.deltaTime;
            if (nextBeat > 0f)
            {
                return;
            }

            float fear = MeasureFear();
            nextBeat = Mathf.Lerp(1.2f, 0.48f, fear);
            if (fear > 0f)
            {
                heart.PlayOneShot(runtime.Sounds.Heartbeat, 0.25f + 0.6f * fear);
            }
        }

        private float MeasureFear()
        {
            TriadCharacter local = runtime.LocalCharacter;
            Faction self = local.State.Faction;
            float fear = 0f;
            foreach (TriadCharacter other in runtime.Characters)
            {
                if (other == local || !other.IsAlive)
                {
                    continue;
                }

                Faction seen = other.State.FactionSeenBy(self);
                if (FactionRelations.RelationTo(self, seen) == FactionRelation.Predator)
                {
                    float distance = Vector3.Distance(local.Position, other.Position);
                    fear = Mathf.Max(fear, 1f - distance / FearRadius);
                }
            }

            return Mathf.Clamp01(fear);
        }
    }
}
