using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Finds who a swing touches. Whether it counts is CombatSystem's decision.</summary>
    public static class HitDetection
    {
        public static TriadCharacter FindTarget(TriadCharacter attacker, Vector3 aim, IReadOnlyList<TriadCharacter> characters, CombatConfig config)
        {
            Vector3 flatAim = new Vector3(aim.x, 0f, aim.z).normalized;
            TriadCharacter best = null;
            float bestAngle = config.attackAngle * 0.5f;

            for (int i = 0; i < characters.Count; i++)
            {
                TriadCharacter candidate = characters[i];
                if (candidate == attacker || !candidate.IsAlive)
                {
                    continue;
                }

                Vector3 offset = candidate.Position - attacker.Position;
                if (offset.magnitude > config.attackRange)
                {
                    continue;
                }

                Vector3 flatOffset = new Vector3(offset.x, 0f, offset.z);
                float angle = Vector3.Angle(flatAim, flatOffset);
                if (angle <= bestAngle && HasClearStrike(attacker.EyePosition, candidate.ChestPosition))
                {
                    best = candidate;
                    bestAngle = angle;
                }
            }

            return best;
        }

        /// <summary>True when the attacker stands in the rear arc of the target.</summary>
        public static bool IsBehind(TriadCharacter attacker, TriadCharacter target)
        {
            Vector3 toAttacker = attacker.Position - target.Position;
            toAttacker.y = 0f;
            return Vector3.Dot(target.transform.forward, toAttacker.normalized) < -0.35f;
        }

        /// <summary>Glass does not block sight.</summary>
        public static bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            int mask = Physics.DefaultRaycastLayers & ~(1 << FacilityDresser.GlassLayer);
            return !Physics.Linecast(from, to, mask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Glass does block a blow.</summary>
        private static bool HasClearStrike(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from, to, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
