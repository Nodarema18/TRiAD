using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>The first-person arm and weapon, different for each faction.</summary>
    public static class HandTool
    {
        public static Transform Build(Transform view, Faction faction)
        {
            Transform root = new GameObject("Hand Tool").transform;
            root.SetParent(view, false);
            root.localPosition = new Vector3(0.3f, -0.3f, 0.42f);
            CharacterLook look = CharacterLook.For(1, faction);
            Material sleeve = MaterialLibrary.Surface(look.Suit, 0.18f);
            Material glove = MaterialLibrary.Surface(look.Gear, 0.42f);
            Material metal = MaterialLibrary.Surface(new Color(0.24f, 0.25f, 0.27f), 0.6f);
            Material glow = MaterialLibrary.Glow(look.Accent * 0.7f);

            Mesh arm = MeshFactory.Loft("View Arm", 2.4f, new LoftRing(-0.34f, 0.055f, 0.055f, 0f), new LoftRing(-0.1f, 0.045f, 0.045f, 0f), new LoftRing(0f, 0.036f, 0.036f, 0f));
            Mesh fist = MeshFactory.Loft("View Fist", 3f, new LoftRing(-0.02f, 0.034f, 0.034f, 0f), new LoftRing(0.03f, 0.046f, 0.042f, 0f), new LoftRing(0.09f, 0.044f, 0.04f, 0f), new LoftRing(0.115f, 0.03f, 0.028f, 0f));
            Shape("Arm", root, arm, sleeve);
            Shape("Fist", root, fist, glove);

            if (faction == Faction.Mimics)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform claw = Box("Claw", root, new Vector3(-0.036f + i * 0.024f, 0.012f, 0.2f), new Vector3(0.012f, 0.014f, 0.22f), glove);
                    claw.localRotation = Quaternion.Euler(10f, -6f + i * 4f, 0f);
                    Box("Tip", claw, new Vector3(0f, 0f, 0.5f), new Vector3(1.1f, 1.1f, 0.06f), glow);
                }

                return root;
            }

            // A baton held upright: shock prod for Hiders, security baton for Seekers.
            bool hider = faction == Faction.Hiders;
            Box("Grip", root, new Vector3(0f, 0.02f, 0.07f), new Vector3(0.036f, 0.18f, 0.036f), glove);
            Box("Shaft", root, new Vector3(0f, 0.25f, 0.07f), new Vector3(0.026f, 0.3f, 0.026f), metal);
            Box("Collar", root, new Vector3(0f, 0.12f, 0.07f), new Vector3(0.048f, 0.022f, 0.048f), metal);
            Box("Band", root, new Vector3(0f, 0.2f, 0.07f), new Vector3(0.031f, 0.02f, 0.031f), glow);
            if (hider)
            {
                Box("Prong", root, new Vector3(-0.014f, 0.43f, 0.07f), new Vector3(0.008f, 0.07f, 0.008f), glow);
                Box("Prong", root, new Vector3(0.014f, 0.43f, 0.07f), new Vector3(0.008f, 0.07f, 0.008f), glow);
            }
            else
            {
                Box("Cap", root, new Vector3(0f, 0.41f, 0.07f), new Vector3(0.036f, 0.04f, 0.036f), metal);
            }

            return root;
        }

        private static void Shape(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Transform Box(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            return PrimitiveFactory.Create(PrimitiveType.Cube, name, parent, position, size, material, false).transform;
        }
    }
}
