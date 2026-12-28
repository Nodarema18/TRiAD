using System.Collections.Generic;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Failing facility lights and the red alert of the final minute. Also the light
    /// budget: distant lights are switched off and only the nearest few cast shadows.
    /// </summary>
    public sealed class LightingDirector : MonoBehaviour
    {
        private const int ShadowLights = 3;
        private const float VisibleDistance = 38f;
        private const float BudgetInterval = 0.25f;

        private readonly List<Light> lights = new List<Light>();
        private readonly List<float> baseIntensity = new List<float>();
        private readonly List<bool> flickers = new List<bool>();
        private readonly List<float> distances = new List<float>();
        private bool emergency;
        private float nextBudget;

        public int Count
        {
            get { return lights.Count; }
        }

        public void Add(Light source, bool flickering)
        {
            lights.Add(source);
            baseIntensity.Add(source.intensity);
            flickers.Add(flickering);
            distances.Add(0f);
        }

        public void BeginEmergency()
        {
            emergency = true;
            foreach (Light source in lights)
            {
                source.color = FacilityPalette.EmergencyRed;
            }
        }

        private void Update()
        {
            if (Time.time >= nextBudget)
            {
                nextBudget = Time.time + BudgetInterval;
                SpendBudget();
            }

            float pulse = emergency ? 0.75f + 0.45f * Mathf.Sin(Time.time * 4f) : 1f;
            for (int i = 0; i < lights.Count; i++)
            {
                if (!lights[i].enabled)
                {
                    continue;
                }

                float level = pulse;
                if (flickers[i])
                {
                    float noise = Mathf.PerlinNoise(Time.time * 7f, i * 13.7f);
                    level *= noise < 0.35f ? 0.3f : 1f;
                }

                lights[i].intensity = baseIntensity[i] * level;
            }
        }

        private void SpendBudget()
        {
            Transform eyes = PerceptionView.Main;
            if (eyes == null)
            {
                return;
            }

            for (int i = 0; i < lights.Count; i++)
            {
                distances[i] = Vector3.Distance(lights[i].transform.position, eyes.position);
                lights[i].enabled = distances[i] < VisibleDistance;
            }

            for (int i = 0; i < lights.Count; i++)
            {
                int closer = 0;
                for (int j = 0; j < lights.Count; j++)
                {
                    if (distances[j] < distances[i])
                    {
                        closer++;
                    }
                }

                lights[i].shadows = closer < ShadowLights ? LightShadows.Hard : LightShadows.None;
            }
        }
    }
}
