using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Surfaces, light colours and sign colours for each area, in one place.</summary>
    public static class FacilityPalette
    {
        public static readonly Color ColdWhite = new Color(0.8f, 0.92f, 1f);
        public static readonly Color SecurityBlue = new Color(0.3f, 0.55f, 1f);
        public static readonly Color EmergencyRed = new Color(1f, 0.16f, 0.1f);
        public static readonly Color Sodium = new Color(1f, 0.66f, 0.34f);

        public static Material Wall(MapArea area)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory: return MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.62f, 0.68f, 0.7f), 0.38f, 0.1f);
                case MapArea.MedicalWing: return MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.56f, 0.66f, 0.61f), 0.38f, 0.1f);
                case MapArea.SecurityControlRoom: return MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.3f, 0.35f, 0.45f), 0.4f, 0.2f);
                case MapArea.UndergroundStorage:
                case MapArea.MaintenanceTunnels: return MaterialLibrary.Textured(SurfaceKind.Concrete, new Color(0.42f, 0.38f, 0.34f), 0.16f, 0f);
                case MapArea.GeneratorRoom: return MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.42f, 0.37f, 0.29f), 0.3f, 0.2f);
                case MapArea.VentilationNetwork: return MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.5f, 0.52f, 0.54f), 0.45f, 0.3f);
                default: return MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.43f, 0.46f, 0.48f), 0.34f, 0.1f);
            }
        }

        public static Material Floor(MapArea area)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory: return MaterialLibrary.Textured(SurfaceKind.FloorTile, new Color(0.55f, 0.6f, 0.62f), 0.52f, 0f);
                case MapArea.MedicalWing: return MaterialLibrary.Textured(SurfaceKind.FloorTile, new Color(0.5f, 0.57f, 0.53f), 0.52f, 0f);
                case MapArea.SecurityControlRoom: return MaterialLibrary.Textured(SurfaceKind.FloorTile, new Color(0.24f, 0.28f, 0.36f), 0.5f, 0f);
                case MapArea.GeneratorRoom:
                case MapArea.MaintenanceTunnels: return MaterialLibrary.Textured(SurfaceKind.Grating, new Color(0.42f, 0.4f, 0.37f), 0.38f, 0.3f);
                case MapArea.UndergroundStorage: return MaterialLibrary.Textured(SurfaceKind.Concrete, new Color(0.38f, 0.35f, 0.32f), 0.2f, 0f);
                case MapArea.VentilationNetwork: return MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.44f, 0.46f, 0.48f), 0.45f, 0.3f);
                default: return MaterialLibrary.Textured(SurfaceKind.FloorTile, new Color(0.36f, 0.38f, 0.4f), 0.45f, 0f);
            }
        }

        /// <summary>Painted stripe along the walls, so players can tell areas apart.</summary>
        public static Color Stripe(MapArea area)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory: return new Color(0.16f, 0.52f, 0.6f);
                case MapArea.SecurityControlRoom: return new Color(0.15f, 0.3f, 0.75f);
                case MapArea.MedicalWing: return new Color(0.2f, 0.52f, 0.36f);
                case MapArea.GeneratorRoom:
                case MapArea.MaintenanceTunnels:
                case MapArea.UndergroundStorage: return new Color(0.66f, 0.44f, 0.1f);
                case MapArea.EmergencyExit: return new Color(0.62f, 0.12f, 0.1f);
                case MapArea.ContainmentChamber: return new Color(0.6f, 0.6f, 0.55f);
                default: return new Color(0.34f, 0.38f, 0.42f);
            }
        }

        public static Color Lamp(MapArea area)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory: return ColdWhite;
                case MapArea.SecurityControlRoom: return new Color(0.55f, 0.72f, 1f);
                case MapArea.MedicalWing: return new Color(0.76f, 1f, 0.88f);
                case MapArea.GeneratorRoom:
                case MapArea.UndergroundStorage:
                case MapArea.MaintenanceTunnels: return Sodium;
                case MapArea.EmergencyExit: return new Color(1f, 0.42f, 0.32f);
                case MapArea.ContainmentChamber: return new Color(0.7f, 0.85f, 0.8f);
                default: return new Color(0.88f, 0.92f, 0.95f);
            }
        }

        public static float LampStrength(MapArea area)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory: return 2.3f;
                case MapArea.SecurityControlRoom: return 2.3f;
                case MapArea.MedicalWing: return 2.1f;
                case MapArea.MaintenanceTunnels: return 2.6f;
                case MapArea.Corridor: return 1.8f;
                default: return 2f;
            }
        }
    }
}
