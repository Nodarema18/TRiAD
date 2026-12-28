using UnityEngine;

namespace Triad.Game
{
    /// <summary>Puffs of steam from a leaking pipe. Purely visual; sleeps when far away.</summary>
    public sealed class SteamVent : MonoBehaviour
    {
        private const int Puffs = 9;
        private const float Life = 2.6f;
        private const float WakeDistance = 24f;

        private Transform[] puffs;
        private Renderer[] renderers;
        private MaterialPropertyBlock block;
        private Vector3 direction;
        private bool awake = true;

        public void Configure(Vector3 blowDirection)
        {
            direction = blowDirection.normalized;
            block = new MaterialPropertyBlock();
            puffs = new Transform[Puffs];
            renderers = new Renderer[Puffs];
            Material material = MaterialLibrary.Transparent("steam", Color.white, TextureFactory.Radial("Steam Puff", 1f, 0f, 0.7f));
            for (int i = 0; i < Puffs; i++)
            {
                GameObject puff = PrimitiveFactory.Create(PrimitiveType.Quad, "Puff", transform, Vector3.zero, Vector3.one, material, false);
                puffs[i] = puff.transform;
                renderers[i] = puff.GetComponent<Renderer>();
            }
        }

        private void LateUpdate()
        {
            Transform eyes = PerceptionView.Main;
            bool near = eyes != null && Vector3.Distance(eyes.position, transform.position) < WakeDistance;
            if (near != awake)
            {
                awake = near;
                foreach (Renderer puff in renderers)
                {
                    puff.enabled = near;
                }
            }

            if (!near)
            {
                return;
            }

            // Leaks come in bursts rather than a constant stream.
            float pressure = 0.55f + 0.45f * Mathf.Sin(Time.time * 0.7f + transform.position.x);
            for (int i = 0; i < Puffs; i++)
            {
                float age = Mathf.Repeat(Time.time / Life + i / (float)Puffs, 1f);
                float drift = Mathf.Sin(i * 2.4f + Time.time) * 0.12f * age;
                puffs[i].localPosition = direction * (age * 1.1f) + new Vector3(drift, age * age * 0.9f, -drift);
                puffs[i].localScale = Vector3.one * Mathf.Lerp(0.15f, 1.1f, age);
                puffs[i].rotation = eyes.rotation;
                float alpha = Mathf.Sin(age * Mathf.PI) * 0.17f * pressure;
                block.SetColor("_Color", new Color(0.75f, 0.78f, 0.8f, alpha));
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
