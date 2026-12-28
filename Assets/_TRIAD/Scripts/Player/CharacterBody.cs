using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Builds the three temporary character models: jointed humanoids with their own
    /// clothing and silhouette. Meshes are shared by everyone of the same kind.
    /// </summary>
    public sealed class CharacterBody
    {
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        private readonly List<Renderer> renderers = new List<Renderer>();
        private readonly List<Renderer> lamps = new List<Renderer>();
        private readonly List<Light> lights = new List<Light>();
        private readonly Material suit;
        private readonly Material gear;
        private readonly Material accent;

        public CharacterBody(Transform parent, CharacterLook look)
        {
            Look = look;
            suit = MaterialLibrary.Surface(look.Suit, 0.18f);
            gear = MaterialLibrary.Surface(look.Gear, 0.42f);
            accent = MaterialLibrary.Glow(look.Accent);

            Root = Joint("Body - " + look.Body.ToString(), parent, Vector3.zero);
            Root.localScale = Vector3.one * look.Height;
            Hips = Joint("Hips", Root, new Vector3(0f, 0.96f, 0f));
            Chest = Joint("Chest", Hips, new Vector3(0f, 0.08f, 0f));
            Head = Joint("Head", Chest, new Vector3(0f, 0.56f, 0f));
            float reach = look.Body == Faction.Mimics ? 1.18f : 1f;
            LeftThigh = Joint("Left Thigh", Hips, new Vector3(-0.1f, -0.02f, 0f));
            RightThigh = Joint("Right Thigh", Hips, new Vector3(0.1f, -0.02f, 0f));
            LeftShin = Joint("Left Shin", LeftThigh, new Vector3(0f, -0.45f, 0f));
            RightShin = Joint("Right Shin", RightThigh, new Vector3(0f, -0.45f, 0f));
            LeftArm = Joint("Left Arm", Chest, new Vector3(-0.23f, 0.45f, 0f));
            RightArm = Joint("Right Arm", Chest, new Vector3(0.23f, 0.45f, 0f));
            LeftForearm = Joint("Left Forearm", LeftArm, new Vector3(0f, -0.29f * reach, 0f));
            RightForearm = Joint("Right Forearm", RightArm, new Vector3(0f, -0.29f * reach, 0f));

            BuildLimbs(reach);
            switch (look.Body)
            {
                case Faction.Hiders:
                    DressHider();
                    break;
                case Faction.Mimics:
                    DressMimic();
                    break;
                default:
                    DressSeeker();
                    break;
            }
        }

        public CharacterLook Look { get; }
        public Transform Root { get; }
        public Transform Hips { get; }
        public Transform Chest { get; }
        public Transform Head { get; }
        public Transform LeftThigh { get; }
        public Transform RightThigh { get; }
        public Transform LeftShin { get; }
        public Transform RightShin { get; }
        public Transform LeftArm { get; }
        public Transform RightArm { get; }
        public Transform LeftForearm { get; }
        public Transform RightForearm { get; }

        /// <summary>Whether this body is currently being drawn.</summary>
        public bool IsRendered
        {
            get { return renderers.Count > 0 && renderers[0].enabled; }
        }

        public void SetRendered(bool value)
        {
            if (IsRendered == value)
            {
                return;
            }

            foreach (Renderer part in renderers)
            {
                part.enabled = value;
            }

            foreach (Light lamp in lights)
            {
                lamp.enabled = value;
            }
        }

        /// <summary>Lamps and visors go dark for a moment: a tell without any purple in it.</summary>
        public void SetLampsPowered(bool powered)
        {
            Material material = powered ? accent : gear;
            foreach (Renderer lamp in lamps)
            {
                lamp.sharedMaterial = material;
            }
        }

        // ---------- Shared anatomy ----------

        private void BuildLimbs(float reach)
        {
            Mesh thigh = Cached("Thigh", 2.2f, new LoftRing(-0.47f, 0.062f, 0.068f, 0f), new LoftRing(-0.22f, 0.078f, 0.085f, 0f), new LoftRing(0.04f, 0.09f, 0.1f, 0f), new LoftRing(0.1f, 0.045f, 0.05f, 0f));
            Mesh shin = Cached("Shin", 2.2f, new LoftRing(-0.4f, 0.045f, 0.052f, 0f), new LoftRing(-0.16f, 0.064f, 0.072f, -0.012f), new LoftRing(0.02f, 0.062f, 0.068f, 0f), new LoftRing(0.06f, 0.03f, 0.034f, 0f));
            Mesh boot = Cached("Boot", 3f, new LoftRing(-0.49f, 0.062f, 0.135f, 0.045f), new LoftRing(-0.44f, 0.06f, 0.125f, 0.04f), new LoftRing(-0.39f, 0.055f, 0.075f, 0f), new LoftRing(-0.28f, 0.06f, 0.066f, 0f));
            Mesh upper = Cached("Upper Arm" + reach.ToString("0.00"), 2.2f, new LoftRing(-0.31f * reach, 0.046f, 0.05f, 0f), new LoftRing(-0.12f, 0.058f, 0.062f, 0f), new LoftRing(0.01f, 0.07f, 0.076f, 0f), new LoftRing(0.055f, 0.055f, 0.06f, 0f), new LoftRing(0.08f, 0.022f, 0.025f, 0f));
            Mesh fore = Cached("Forearm" + reach.ToString("0.00"), 2.2f, new LoftRing(-0.26f * reach, 0.034f, 0.038f, 0f), new LoftRing(-0.08f, 0.05f, 0.052f, 0f), new LoftRing(0.02f, 0.046f, 0.05f, 0f));
            Mesh hand = Cached("Hand", 2.6f, new LoftRing(-0.13f, 0.024f, 0.036f, 0.012f), new LoftRing(-0.06f, 0.03f, 0.05f, 0.004f), new LoftRing(0f, 0.028f, 0.034f, 0f));

            Shape("Thigh", LeftThigh, thigh, Vector3.zero, suit);
            Shape("Thigh", RightThigh, thigh, Vector3.zero, suit);
            Shape("Shin", LeftShin, shin, Vector3.zero, suit);
            Shape("Shin", RightShin, shin, Vector3.zero, suit);
            Shape("Boot", LeftShin, boot, Vector3.zero, gear);
            Shape("Boot", RightShin, boot, Vector3.zero, gear);
            Shape("Sleeve", LeftArm, upper, Vector3.zero, suit);
            Shape("Sleeve", RightArm, upper, Vector3.zero, suit);
            Shape("Sleeve", LeftForearm, fore, Vector3.zero, suit);
            Shape("Sleeve", RightForearm, fore, Vector3.zero, suit);
            Shape("Glove", LeftForearm, hand, new Vector3(0f, -0.25f * reach, 0f), gear);
            Shape("Glove", RightForearm, hand, new Vector3(0f, -0.25f * reach, 0f), gear);
        }

        // ---------- Hiders: hooded survivor, light kit ----------

        private void DressHider()
        {
            Mesh jacket = Cached("Hider Jacket", 2.3f,
                new LoftRing(-0.2f, 0.19f, 0.145f, 0f), new LoftRing(-0.04f, 0.175f, 0.13f, 0f), new LoftRing(0.16f, 0.19f, 0.135f, 0f),
                new LoftRing(0.36f, 0.215f, 0.14f, 0f), new LoftRing(0.48f, 0.17f, 0.12f, 0f), new LoftRing(0.55f, 0.075f, 0.08f, 0f));
            Mesh face = Cached("Face", 2f,
                new LoftRing(-0.03f, 0.055f, 0.065f, 0.01f), new LoftRing(0.06f, 0.078f, 0.092f, 0.015f), new LoftRing(0.15f, 0.085f, 0.1f, 0.008f), new LoftRing(0.23f, 0.05f, 0.06f, 0f));
            Mesh hood = Cached("Hood", 2f,
                new LoftRing(-0.09f, 0.17f, 0.15f, -0.03f), new LoftRing(0.02f, 0.125f, 0.13f, -0.035f), new LoftRing(0.14f, 0.12f, 0.128f, -0.04f),
                new LoftRing(0.24f, 0.092f, 0.11f, -0.045f), new LoftRing(0.3f, 0.03f, 0.05f, -0.07f));
            Mesh scarf = Cached("Scarf", 2f, new LoftRing(-0.06f, 0.125f, 0.12f, 0.015f), new LoftRing(0f, 0.13f, 0.13f, 0.02f), new LoftRing(0.06f, 0.1f, 0.1f, 0.015f));

            Shape("Jacket", Chest, jacket, Vector3.zero, suit);
            Shape("Face", Head, face, Vector3.zero, MaterialLibrary.Surface(new Color(0.42f, 0.3f, 0.24f), 0.3f));
            Shape("Hood", Head, hood, Vector3.zero, suit);
            Shape("Scarf", Head, scarf, new Vector3(0f, -0.01f, 0f), gear);
            Lamp(Box("Goggles", Head, new Vector3(0f, 0.125f, 0.105f), new Vector3(0.13f, 0.035f, 0.03f), accent));
            Box("Strap", Chest, new Vector3(0.05f, 0.2f, 0.128f), new Vector3(0.045f, 0.52f, 0.02f), gear).localRotation = Quaternion.Euler(0f, 0f, 28f);
            Lamp(Box("Armband", LeftArm, new Vector3(0f, -0.14f, 0f), new Vector3(0.128f, 0.035f, 0.135f), accent));
            Lamp(Box("Pack Tag", Chest, new Vector3(0f, 0.33f, -0.262f), new Vector3(0.1f, 0.03f, 0.01f), accent));
            Box("Pack", Chest, new Vector3(0f, 0.22f, -0.19f), new Vector3(0.26f, 0.34f, 0.14f), gear);
            Box("Bedroll", Chest, new Vector3(0f, 0.43f, -0.18f), new Vector3(0.32f, 0.09f, 0.1f), suit);
            Box("Pouch", Hips, new Vector3(0.17f, -0.04f, 0.04f), new Vector3(0.07f, 0.12f, 0.11f), gear);
            Box("Knee Pad", LeftShin, new Vector3(0f, -0.01f, 0.06f), new Vector3(0.09f, 0.11f, 0.04f), gear);
            Box("Knee Pad", RightShin, new Vector3(0f, -0.01f, 0.06f), new Vector3(0.09f, 0.11f, 0.04f), gear);
        }

        // ---------- Seekers: armoured facility security ----------

        private void DressSeeker()
        {
            Mesh torso = Cached("Seeker Torso", 2.8f,
                new LoftRing(-0.12f, 0.165f, 0.125f, 0f), new LoftRing(0.04f, 0.16f, 0.12f, 0f), new LoftRing(0.34f, 0.215f, 0.14f, 0f),
                new LoftRing(0.48f, 0.18f, 0.12f, 0f), new LoftRing(0.56f, 0.075f, 0.08f, 0f));
            Mesh vest = Cached("Seeker Vest", 4f,
                new LoftRing(0f, 0.18f, 0.15f, 0f), new LoftRing(0.1f, 0.19f, 0.165f, 0f), new LoftRing(0.36f, 0.205f, 0.172f, 0f), new LoftRing(0.45f, 0.15f, 0.14f, 0f));
            Mesh helmet = Cached("Seeker Helmet", 2.3f,
                new LoftRing(-0.02f, 0.105f, 0.115f, -0.005f), new LoftRing(0.06f, 0.128f, 0.14f, -0.005f), new LoftRing(0.16f, 0.134f, 0.15f, -0.008f),
                new LoftRing(0.25f, 0.108f, 0.125f, -0.01f), new LoftRing(0.3f, 0.045f, 0.055f, -0.012f));
            Mesh pad = Cached("Seeker Pad", 2.6f, new LoftRing(-0.1f, 0.085f, 0.09f, 0f), new LoftRing(0f, 0.09f, 0.095f, 0f), new LoftRing(0.07f, 0.05f, 0.06f, 0f));

            Shape("Uniform", Chest, torso, Vector3.zero, suit);
            Shape("Vest", Chest, vest, Vector3.zero, gear);
            Shape("Helmet", Head, helmet, Vector3.zero, suit);
            Box("Collar", Chest, new Vector3(0f, 0.51f, 0f), new Vector3(0.2f, 0.08f, 0.19f), gear);
            Lamp(Box("Visor", Head, new Vector3(0f, 0.115f, 0.13f), new Vector3(0.17f, 0.034f, 0.045f), accent));
            Box("Jaw Guard", Head, new Vector3(0f, 0.025f, 0.1f), new Vector3(0.13f, 0.08f, 0.07f), gear);
            Lamp(Box("Chest Stripe", Chest, new Vector3(-0.09f, 0.33f, 0.172f), new Vector3(0.1f, 0.025f, 0.01f), accent));
            Lamp(Box("Back Stripe", Chest, new Vector3(0f, 0.36f, -0.174f), new Vector3(0.2f, 0.03f, 0.01f), accent));
            for (int i = 0; i < 3; i++)
            {
                Box("Magazine Pouch", Chest, new Vector3(-0.1f + i * 0.1f, 0.12f, 0.18f), new Vector3(0.08f, 0.13f, 0.05f), suit);
            }

            Box("Belt", Hips, new Vector3(0f, 0.02f, 0f), new Vector3(0.35f, 0.06f, 0.28f), gear);
            Box("Holster", RightThigh, new Vector3(0.095f, -0.13f, 0f), new Vector3(0.05f, 0.2f, 0.11f), gear);
            Box("Shin Guard", LeftShin, new Vector3(0f, -0.15f, 0.062f), new Vector3(0.1f, 0.28f, 0.04f), gear);
            Box("Shin Guard", RightShin, new Vector3(0f, -0.15f, 0.062f), new Vector3(0.1f, 0.28f, 0.04f), gear);
            if (Look.ShoulderPads)
            {
                Shape("Shoulder Pad", LeftArm, pad, new Vector3(-0.015f, 0.01f, 0f), gear);
                Shape("Shoulder Pad", RightArm, pad, new Vector3(0.015f, 0.01f, 0f), gear);
            }

            if (Look.Backpack)
            {
                Box("Radio Pack", Chest, new Vector3(0f, 0.2f, -0.21f), new Vector3(0.24f, 0.28f, 0.1f), suit);
                Box("Antenna", Chest, new Vector3(0.09f, 0.5f, -0.22f), new Vector3(0.012f, 0.36f, 0.012f), gear);
            }

            // Shoulder flashlight.
            Box("Flashlight", Chest, new Vector3(0.14f, 0.44f, 0.15f), new Vector3(0.045f, 0.045f, 0.12f), gear);
            Box("Lens", Chest, new Vector3(0.14f, 0.44f, 0.213f), new Vector3(0.036f, 0.036f, 0.008f), MaterialLibrary.Glow(new Color(1f, 0.95f, 0.8f)));
            Transform beam = Joint("Beam", Chest, new Vector3(0.14f, 0.44f, 0.25f));
            Light lamp = beam.gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 48f;
            lamp.range = 9f;
            lamp.intensity = 1.1f;
            lamp.color = new Color(1f, 0.94f, 0.82f);
            lights.Add(lamp);
        }

        // ---------- Mimics: tall, long-limbed, masked ----------

        private void DressMimic()
        {
            Mesh coat = Cached("Mimic Coat", 2.1f,
                new LoftRing(-0.72f, 0.3f, 0.25f, -0.03f), new LoftRing(-0.45f, 0.24f, 0.2f, -0.02f), new LoftRing(-0.12f, 0.165f, 0.13f, 0f),
                new LoftRing(0.08f, 0.14f, 0.11f, 0f), new LoftRing(0.36f, 0.2f, 0.13f, -0.01f), new LoftRing(0.5f, 0.16f, 0.12f, -0.01f), new LoftRing(0.6f, 0.07f, 0.075f, 0f));
            Mesh hood = Cached("Mimic Hood", 2f,
                new LoftRing(-0.12f, 0.19f, 0.16f, -0.03f), new LoftRing(0f, 0.115f, 0.125f, -0.03f), new LoftRing(0.15f, 0.118f, 0.135f, -0.035f),
                new LoftRing(0.27f, 0.085f, 0.11f, -0.055f), new LoftRing(0.38f, 0.02f, 0.03f, -0.12f));
            Mesh mask = Cached("Mimic Mask", 2.2f,
                new LoftRing(-0.075f, 0.022f, 0.02f, 0.09f), new LoftRing(0.01f, 0.06f, 0.045f, 0.09f), new LoftRing(0.12f, 0.082f, 0.05f, 0.085f), new LoftRing(0.22f, 0.055f, 0.035f, 0.075f));
            Material bone = MaterialLibrary.Surface(new Color(0.62f, 0.59f, 0.56f), 0.5f);
            Material crack = MaterialLibrary.Surface(new Color(0.03f, 0.02f, 0.04f), 0.1f);

            Shape("Coat", Chest, coat, Vector3.zero, suit);
            Shape("Hood", Head, hood, Vector3.zero, suit);
            Shape("Mask", Head, mask, Vector3.zero, bone);
            Lamp(Box("Eye", Head, new Vector3(-0.036f, 0.115f, 0.134f), new Vector3(0.036f, 0.012f, 0.012f), accent)).localRotation = Quaternion.Euler(0f, 0f, -18f);
            Lamp(Box("Eye", Head, new Vector3(0.036f, 0.115f, 0.134f), new Vector3(0.036f, 0.012f, 0.012f), accent)).localRotation = Quaternion.Euler(0f, 0f, 18f);
            Box("Mouth", Head, new Vector3(0f, 0.02f, 0.134f), new Vector3(0.062f, 0.006f, 0.012f), crack).localRotation = Quaternion.Euler(0f, 0f, 7f);
            Box("Crack", Head, new Vector3(0.024f, 0.175f, 0.126f), new Vector3(0.006f, 0.075f, 0.012f), crack).localRotation = Quaternion.Euler(0f, 0f, -24f);
            Lamp(Box("Heart", Chest, new Vector3(0f, 0.3f, 0.124f), new Vector3(0.012f, 0.16f, 0.01f), accent));
            Lamp(Box("Spine", Chest, new Vector3(0f, 0.22f, -0.142f), new Vector3(0.012f, 0.32f, 0.01f), accent));

            for (int side = -1; side <= 1; side += 2)
            {
                Transform arm = side < 0 ? LeftArm : RightArm;
                Transform forearm = side < 0 ? LeftForearm : RightForearm;
                for (int i = 0; i < 3; i++)
                {
                    Transform shard = Box("Shard", arm, new Vector3(side * 0.02f, 0.06f + i * 0.02f, -0.05f + i * 0.05f), new Vector3(0.022f, 0.16f - i * 0.025f, 0.03f), gear);
                    shard.localRotation = Quaternion.Euler(-10f + i * 10f, 0f, side * -28f);
                }

                for (int i = 0; i < 4; i++)
                {
                    Transform claw = Box("Finger", forearm, new Vector3(0f, -0.48f, -0.03f + i * 0.024f), new Vector3(0.011f, 0.17f, 0.011f), gear);
                    claw.localRotation = Quaternion.Euler(-9f + i * 7f, 0f, 0f);
                }
            }
        }

        // ---------- Helpers ----------

        private static Transform Joint(string name, Transform parent, Vector3 position)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private static Mesh Cached(string name, float squareness, params LoftRing[] rings)
        {
            if (Meshes.TryGetValue(name, out Mesh cached) && cached != null)
            {
                return cached;
            }

            Mesh mesh = MeshFactory.Loft(name, squareness, rings);
            Meshes[name] = mesh;
            return mesh;
        }

        private void Shape(string name, Transform parent, Mesh mesh, Vector3 position, Material material)
        {
            Transform part = Joint(name, parent, position);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderers.Add(renderer);
        }

        private Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject part = PrimitiveFactory.Create(PrimitiveType.Cube, name, parent, position, size, material, false);
            renderers.Add(part.GetComponent<Renderer>());
            return part.transform;
        }

        private Transform Lamp(Transform part)
        {
            lamps.Add(part.GetComponent<Renderer>());
            return part;
        }
    }
}
