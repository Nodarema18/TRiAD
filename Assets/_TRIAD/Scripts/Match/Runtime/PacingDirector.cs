using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Anti-camping and anti-stalemate: quiet matches get louder.</summary>
    public sealed class PacingDirector
    {
        private readonly MatchRuntime runtime;
        private readonly CampingMonitor camping;
        private float nextCheck;
        private float lastStir;

        public PacingDirector(MatchRuntime runtime)
        {
            this.runtime = runtime;
            camping = new CampingMonitor(runtime.Config.pacing);
        }

        public void Forget(int id)
        {
            camping.Forget(id);
        }

        public void Tick()
        {
            float now = runtime.Simulation.Now;
            if (now < nextCheck)
            {
                return;
            }

            nextCheck = now + 1f;
            CheckCamping(now);
            CheckStalemate(now);
        }

        private void CheckCamping(float now)
        {
            foreach (TriadCharacter character in runtime.Characters)
            {
                if (!character.IsAlive)
                {
                    camping.Forget(character.Id);
                    continue;
                }

                Vector3 position = character.Position;
                if (!camping.Observe(character.Id, position.x, position.y, position.z, now))
                {
                    continue;
                }

                runtime.MakeNoise(position, runtime.Config.pacing.campNoiseRadius, character.Id);
                character.PlaySound(runtime.Sounds.Pulse, 0.8f, 0.8f);
                if (character.IsLocal)
                {
                    runtime.Announce("YOU STAYED TOO LONG - THEY HEARD YOU");
                }
            }
        }

        private void CheckStalemate(float now)
        {
            float quietSince = Mathf.Max(lastStir, runtime.Simulation.LastEliminationAt);
            if (now - quietSince < runtime.Config.pacing.stalemateSeconds)
            {
                return;
            }

            lastStir = now;
            int count = runtime.Characters.Count;
            int start = runtime.Simulation.Random.Next(count);
            for (int i = 0; i < count; i++)
            {
                TriadCharacter character = runtime.Characters[(start + i) % count];
                if (!character.IsAlive)
                {
                    continue;
                }

                // Names a place, never a person or a faction.
                runtime.MakeNoise(character.Position, 60f, -1);
                runtime.Announce("MOTION DETECTED - " + LevelBuilder.AreaNameAt(character.Position));
                return;
            }
        }
    }
}
