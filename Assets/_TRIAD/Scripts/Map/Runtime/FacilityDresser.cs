using System.Collections.Generic;
using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>
    /// Furnishes the bare map: wall trim, beams, signs, and the full sets for the research
    /// laboratory, the security centre and the maintenance tunnels. Each piece is a small
    /// reusable method. Only solid furniture gets a collider, and it always leaves a clear
    /// path through its tile.
    /// </summary>
    public sealed class FacilityDresser
    {
        /// <summary>
        /// Unity's built-in "Water" layer, used for glass: it stops bodies and blows, but
        /// people and bots can see through it.
        /// </summary>
        public const int GlassLayer = 4;

        private const float Half = BlacksiteLayout.TileSize * 0.5f;

        private readonly Transform root;
        private readonly GeometryBatch batch;
        private readonly LightingDirector lighting;
        private readonly HashSet<int> reserved;

        private readonly Material dark = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.2f, 0.21f, 0.23f), 0.45f, 0.3f);
        private readonly Material steel = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.5f, 0.53f, 0.56f), 0.5f, 0.35f);
        private readonly Material white = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.72f, 0.76f, 0.78f), 0.5f, 0.05f);
        private readonly Material rust = MaterialLibrary.Textured(SurfaceKind.Concrete, new Color(0.46f, 0.24f, 0.13f), 0.25f, 0.2f);
        private readonly Material hazard = MaterialLibrary.Textured(SurfaceKind.Hazard, Color.white, 0.35f, 0f);
        private readonly Material crate = MaterialLibrary.Textured(SurfaceKind.WallPanel, new Color(0.36f, 0.33f, 0.22f), 0.25f, 0.1f);

        /// <param name="reservedTiles">Keys of tiles that must stay clear, such as data stations.</param>
        public FacilityDresser(Transform root, GeometryBatch batch, LightingDirector lighting, HashSet<int> reservedTiles)
        {
            this.root = root;
            this.batch = batch;
            this.lighting = lighting;
            reserved = reservedTiles;
        }

        public static int KeyOf(int level, int column, int row)
        {
            return level * 10000 + row * 100 + column;
        }

        public void Dress()
        {
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                for (int row = 0; row < BlacksiteLayout.Rows; row++)
                {
                    for (int column = 0; column < BlacksiteLayout.Columns; column++)
                    {
                        char tile = BlacksiteLayout.TileAt(level, column, row);
                        if (tile == '#' || BlacksiteLayout.IsRamp(tile))
                        {
                            continue;
                        }

                        if (tile == 'D')
                        {
                            DoorFrame(column, row);
                            continue;
                        }

                        if (tile == 'V')
                        {
                            continue;
                        }

                        DressTile(level, column, row, BlacksiteLayout.AreaOf(tile));
                    }
                }
            }

            GlassPartitions();
            SecurityWall();
            TunnelRun();
            PlaceSigns();
        }

        // ---------- Every room ----------

        private void DressTile(int level, int column, int row, MapArea area)
        {
            Vector3 floor = FloorOf(level, column, row);
            for (int side = 0; side < 4; side++)
            {
                Vector3 normal = NormalOf(side);
                if (BlacksiteLayout.IsOpen(level, column - (int)normal.x, row + (int)normal.z))
                {
                    continue;
                }

                WallTrim(floor, normal, area, (column + row) % 3 == 0);
                Furnish(level, column, row, side, floor, normal, area);
            }

            if (row % 2 == 0)
            {
                batch.Box(floor + new Vector3(0f, BlacksiteLayout.WallHeight - 0.09f, 0f), new Vector3(BlacksiteLayout.TileSize, 0.18f, 0.16f), dark);
            }

            if (BlacksiteLayout.HasCover(level, column, row))
            {
                Cover(floor, area, column, row);
            }
        }

        private void WallTrim(Vector3 floor, Vector3 normal, MapArea area, bool rib)
        {
            Vector3 wall = floor - normal * Half;
            Strip(wall, normal, 0.09f, 0.18f, 0.05f, dark);
            Strip(wall, normal, 1.28f, 0.12f, 0.018f, MaterialLibrary.Surface(FacilityPalette.Stripe(area), 0.35f));
            Strip(wall, normal, BlacksiteLayout.WallHeight - 0.28f, 0.08f, 0.05f, dark);
            if (rib)
            {
                Vector3 along = Along(normal);
                Vector3 size = Oriented(normal, 0.2f, BlacksiteLayout.WallHeight, 0.12f);
                batch.Box(wall + along * (Half - 0.1f) + normal * 0.06f + Vector3.up * (BlacksiteLayout.WallHeight * 0.5f), size, dark);
            }
        }

        private void Strip(Vector3 wall, Vector3 normal, float height, float tall, float deep, Material material)
        {
            batch.Box(wall + Vector3.up * height + normal * (deep * 0.5f), Oriented(normal, BlacksiteLayout.TileSize, tall, deep), material);
        }

        private void DoorFrame(int column, int row)
        {
            Vector3 floor = FloorOf(0, column, row);
            bool alongX = BlacksiteLayout.IsOpen(0, column - 1, row) && BlacksiteLayout.IsOpen(0, column + 1, row);
            Vector3 across = alongX ? Vector3.forward : Vector3.right;
            Vector3 through = alongX ? Vector3.right : Vector3.forward;
            for (int face = -1; face <= 1; face += 2)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 post = floor + across * (side * (Half - 0.08f)) + through * (face * 0.9f) + Vector3.up * 1.2f;
                    batch.Box(post, Oriented(through, 0.16f, 2.4f, 0.16f), hazard);
                }

                batch.Box(floor + through * (face * 0.9f) + Vector3.up * 2.34f, Oriented(through, BlacksiteLayout.TileSize, 0.12f, 0.16f), hazard);
            }
        }

        // ---------- Furniture along walls ----------

        private void Furnish(int level, int column, int row, int side, Vector3 floor, Vector3 normal, MapArea area)
        {
            if (reserved.Contains(KeyOf(level, column, row)) || IsNearDoor(level, column, row) || BlacksiteLayout.HasCover(level, column, row))
            {
                return;
            }

            // A fixed pattern, so the building is the same in every match.
            int roll = (column * 7 + row * 13 + side * 5 + level * 3) % 12;
            Vector3 wall = floor - normal * Half;
            switch (area)
            {
                case MapArea.ResearchLaboratory:
                    if (roll < 3)
                    {
                        StorageCabinet(wall, normal);
                    }
                    else if (roll < 6)
                    {
                        WallTerminal(wall, normal, roll);
                    }
                    else if (roll == 7)
                    {
                        WallLight(wall, normal, FacilityPalette.EmergencyRed, false);
                    }

                    break;
                case MapArea.SecurityControlRoom:
                    if (roll < 3)
                    {
                        ServerRack(wall, normal);
                    }
                    else if (roll == 5)
                    {
                        WallLight(wall, normal, FacilityPalette.SecurityBlue, false);
                    }
                    else if (roll == 8)
                    {
                        SecurityCamera(wall, normal);
                    }

                    break;
                case MapArea.MaintenanceTunnels:
                case MapArea.UndergroundStorage:
                    if (roll == 0 || roll == 6)
                    {
                        CrateStack(wall, normal, roll);
                    }
                    else if (roll == 3)
                    {
                        Drums(wall, normal);
                    }

                    break;
                case MapArea.MedicalWing:
                case MapArea.GeneratorRoom:
                    if (roll < 2)
                    {
                        StorageCabinet(wall, normal);
                    }
                    else if (roll == 4)
                    {
                        ServerRack(wall, normal);
                    }

                    break;
                case MapArea.Corridor:
                case MapArea.MainLobby:
                    if (roll == 2)
                    {
                        WallLight(wall, normal, FacilityPalette.EmergencyRed, false);
                    }
                    else if (roll == 9)
                    {
                        SecurityCamera(wall, normal);
                    }

                    break;
            }
        }

        private void StorageCabinet(Vector3 wall, Vector3 normal)
        {
            Vector3 center = wall + normal * 0.23f;
            Vector3 along = Along(normal);
            batch.Box(center + Vector3.up * 1f, Oriented(normal, 1.5f, 2f, 0.44f), white);
            for (int i = -1; i <= 1; i++)
            {
                batch.Box(center + along * (i * 0.5f) + normal * 0.226f + Vector3.up * 1.02f, Oriented(normal, 0.46f, 1.82f, 0.02f), steel);
                batch.Box(center + along * (i * 0.5f + 0.16f) + normal * 0.25f + Vector3.up * 1.1f, Oriented(normal, 0.03f, 0.22f, 0.03f), dark);
            }

            Solid("Cabinet", center + Vector3.up * 1f, Oriented(normal, 1.5f, 2f, 0.46f));
        }

        private void WallTerminal(Vector3 wall, Vector3 normal, int seed)
        {
            Vector3 center = wall + normal * 0.22f;
            batch.Box(center + Vector3.up * 0.86f, Oriented(normal, 1.4f, 0.06f, 0.44f), white);
            batch.Box(center - normal * 0.12f + Vector3.up * 0.42f, Oriented(normal, 1.2f, 0.82f, 0.18f), dark);
            Monitor(center + Vector3.up * 1.18f - normal * 0.08f, normal, 0.6f, 0.4f, SignFactory.Terminal("BIO-13", new Color(0.35f, 1f, 0.8f), seed), 1.1f);
            batch.Box(center + normal * 0.1f + Vector3.up * 0.9f, Oriented(normal, 0.46f, 0.02f, 0.15f), dark);
            Solid("Terminal", center + Vector3.up * 0.7f, Oriented(normal, 1.4f, 1.4f, 0.44f));
        }

        private void ServerRack(Vector3 wall, Vector3 normal)
        {
            Vector3 center = wall + normal * 0.24f;
            Vector3 along = Along(normal);
            batch.Box(center + Vector3.up * 1.05f, Oriented(normal, 0.9f, 2.1f, 0.46f), dark);
            for (int i = 0; i < 6; i++)
            {
                float height = 0.35f + i * 0.28f;
                batch.Box(center + normal * 0.235f + Vector3.up * height, Oriented(normal, 0.78f, 0.2f, 0.02f), steel);
                Color led = i % 3 == 0 ? new Color(1f, 0.5f, 0.1f) : new Color(0.2f, 0.6f, 1f);
                batch.Box(center + along * 0.3f + normal * 0.25f + Vector3.up * height, Oriented(normal, 0.05f, 0.025f, 0.012f), MaterialLibrary.Glow(led));
                batch.Box(center + along * 0.21f + normal * 0.25f + Vector3.up * height, Oriented(normal, 0.05f, 0.025f, 0.012f), MaterialLibrary.Glow(new Color(0.15f, 0.9f, 0.5f)));
            }

            Solid("Server Rack", center + Vector3.up * 1.05f, Oriented(normal, 0.9f, 2.1f, 0.48f));
        }

        /// <summary>Tall enough to crouch behind.</summary>
        private void CrateStack(Vector3 wall, Vector3 normal, int roll)
        {
            Vector3 center = wall + normal * 0.45f;
            Vector3 along = Along(normal);
            batch.Box(center + Vector3.up * 0.45f, Oriented(normal, 0.95f, 0.9f, 0.85f), crate);
            batch.Box(center + Vector3.up * 0.9f, Oriented(normal, 0.99f, 0.05f, 0.89f), dark);
            if (roll == 0)
            {
                batch.Box(center + along * 0.1f + Vector3.up * 1.24f, Oriented(normal, 0.7f, 0.62f, 0.66f), crate);
                batch.Box(center + along * 0.1f + normal * 0.336f + Vector3.up * 1.24f, Oriented(normal, 0.4f, 0.12f, 0.01f), hazard);
            }

            Solid("Crates", center + Vector3.up * (roll == 0 ? 0.78f : 0.45f), Oriented(normal, 0.95f, roll == 0 ? 1.56f : 0.9f, 0.85f));
        }

        private void Drums(Vector3 wall, Vector3 normal)
        {
            Vector3 along = Along(normal);
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 bottom = wall + normal * 0.36f + along * (i * 0.33f);
                batch.Pipe(bottom, bottom + Vector3.up * 0.92f, 0.29f, i < 0 ? rust : dark);
                batch.Box(bottom + Vector3.up * 0.92f, new Vector3(0.42f, 0.02f, 0.42f), dark);
            }

            Solid("Drums", wall + normal * 0.36f + Vector3.up * 0.46f, Oriented(normal, 1.24f, 0.92f, 0.6f));
        }

        private void WallLight(Vector3 wall, Vector3 normal, Color color, bool flickering)
        {
            Vector3 position = wall + normal * 0.07f + Vector3.up * 2.45f;
            batch.Box(position, Oriented(normal, 0.34f, 0.16f, 0.12f), dark);
            batch.Box(position + normal * 0.065f, Oriented(normal, 0.26f, 0.09f, 0.02f), MaterialLibrary.Glow(color));
            AddLight("Wall Light", position + normal * 0.35f, color, 5.5f, 0.9f, flickering);
        }

        private void SecurityCamera(Vector3 wall, Vector3 normal)
        {
            GameObject mount = new GameObject("Security Camera");
            mount.transform.SetParent(root, false);
            mount.transform.localPosition = wall + normal * 0.26f + Vector3.up * 2.68f;
            mount.transform.localRotation = Quaternion.LookRotation(normal + Vector3.down * 0.45f);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Housing", mount.transform, Vector3.zero, new Vector3(0.12f, 0.11f, 0.3f), white, false);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Lens", mount.transform, new Vector3(0f, 0f, 0.155f), new Vector3(0.07f, 0.07f, 0.02f), dark, false);
            PrimitiveFactory.Create(PrimitiveType.Cube, "Status", mount.transform, new Vector3(0.042f, 0.042f, 0.155f), new Vector3(0.014f, 0.014f, 0.02f), MaterialLibrary.Glow(FacilityPalette.EmergencyRed), false);
            batch.Box(wall + normal * 0.1f + Vector3.up * 2.68f, Oriented(normal, 0.05f, 0.05f, 0.2f), dark);
            mount.AddComponent<AmbientMotion>().Configure(18f, 40f);
        }

        // ---------- Furniture in the middle of rooms ----------

        private void Cover(Vector3 floor, MapArea area, int column, int row)
        {
            switch (area)
            {
                case MapArea.ResearchLaboratory:
                case MapArea.MedicalWing:
                    LabTable(floor, column * 5 + row);
                    break;
                case MapArea.SecurityControlRoom:
                    ControlDesk(floor, column);
                    break;
                default:
                    if ((column / 3 + row / 3) % 2 == 0)
                    {
                        LockerBank(floor);
                    }
                    else
                    {
                        LargeCrate(floor);
                    }

                    break;
            }
        }

        private void LabTable(Vector3 floor, int seed)
        {
            batch.Box(floor + Vector3.up * 0.92f, new Vector3(1.5f, 0.07f, 0.95f), white);
            batch.Box(floor + Vector3.up * 0.45f, new Vector3(1.3f, 0.86f, 0.7f), dark);
            Monitor(floor + new Vector3(-0.4f, 1.24f, 0.05f), Vector3.back, 0.5f, 0.34f, SignFactory.Terminal("SAMPLE", new Color(0.45f, 0.9f, 1f), seed), 1.1f);

            // Microscope.
            batch.Box(floor + new Vector3(0.12f, 0.98f, -0.15f), new Vector3(0.18f, 0.04f, 0.24f), dark);
            batch.Box(floor + new Vector3(0.12f, 1.12f, -0.06f), new Vector3(0.05f, 0.28f, 0.06f), white);
            batch.Pipe(floor + new Vector3(0.12f, 1.06f, -0.16f), floor + new Vector3(0.12f, 1.32f, -0.2f), 0.035f, dark);

            // Specimen jars.
            Color fluid = seed % 2 == 0 ? new Color(0.3f, 0.75f, 0.55f) : new Color(0.65f, 0.55f, 0.2f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 bottom = floor + new Vector3(0.42f + i * 0.12f, 0.955f, 0.2f - i * 0.14f);
                batch.Pipe(bottom, bottom + Vector3.up * 0.17f, 0.045f, MaterialLibrary.Glow(fluid * 0.4f));
                batch.Box(bottom + Vector3.up * 0.18f, new Vector3(0.09f, 0.025f, 0.09f), steel);
            }

            Solid("Lab Table", floor + Vector3.up * 0.48f, new Vector3(1.5f, 0.96f, 0.95f));
        }

        private void ControlDesk(Vector3 floor, int seed)
        {
            batch.Box(floor + Vector3.up * 0.78f, new Vector3(1.6f, 0.06f, 0.8f), dark);
            batch.Box(floor + new Vector3(0f, 0.38f, 0.2f), new Vector3(1.5f, 0.76f, 0.3f), dark);
            batch.Box(floor + new Vector3(0f, 0.83f, -0.2f), new Vector3(1.2f, 0.04f, 0.26f), steel);
            for (int i = 0; i < 7; i++)
            {
                Color key = i % 3 == 0 ? FacilityPalette.EmergencyRed : FacilityPalette.SecurityBlue;
                batch.Box(floor + new Vector3(-0.48f + i * 0.16f, 0.858f, -0.2f), new Vector3(0.05f, 0.015f, 0.05f), MaterialLibrary.Glow(key * 0.7f));
            }

            Monitor(floor + new Vector3(-0.4f, 1.12f, 0.12f), Vector3.back, 0.62f, 0.4f, SignFactory.CameraFeed(seed + 1), 1.2f);
            Monitor(floor + new Vector3(0.4f, 1.12f, 0.12f), Vector3.back, 0.62f, 0.4f, SignFactory.CameraFeed(seed + 2), 1.2f);
            Solid("Control Desk", floor + Vector3.up * 0.66f, new Vector3(1.6f, 1.32f, 0.8f));
        }

        private void LockerBank(Vector3 floor)
        {
            batch.Box(floor + Vector3.up * 1.05f, new Vector3(1.5f, 2.1f, 0.7f), dark);
            for (int i = -1; i <= 1; i++)
            {
                for (int face = -1; face <= 1; face += 2)
                {
                    batch.Box(floor + new Vector3(i * 0.49f, 1.05f, face * 0.355f), new Vector3(0.45f, 1.98f, 0.02f), steel);
                    batch.Box(floor + new Vector3(i * 0.49f, 1.78f, face * 0.368f), new Vector3(0.26f, 0.1f, 0.01f), dark);
                    batch.Box(floor + new Vector3(i * 0.49f + 0.16f, 1.05f, face * 0.375f), new Vector3(0.03f, 0.14f, 0.03f), dark);
                }
            }

            Solid("Locker Bank", floor + Vector3.up * 1.05f, new Vector3(1.5f, 2.1f, 0.76f));
        }

        private void LargeCrate(Vector3 floor)
        {
            batch.Box(floor + Vector3.up * 0.575f, new Vector3(1.24f, 1.15f, 1.24f), crate);
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    batch.Box(floor + new Vector3(x * 0.6f, 0.575f, z * 0.6f), new Vector3(0.1f, 1.17f, 0.1f), dark);
                }
            }

            batch.Box(floor + new Vector3(0f, 0.8f, -0.625f), new Vector3(0.7f, 0.16f, 0.01f), hazard);
            Solid("Crate", floor + Vector3.up * 0.585f, new Vector3(1.3f, 1.17f, 1.3f));
        }

        // ---------- Zone set pieces ----------

        /// <summary>Two glass walls split the laboratory, with a wide gap between them.</summary>
        private void GlassPartitions()
        {
            float x = BlacksiteLayout.CenterX(7) - Half;
            GlassWall(x, 2, 3);
            GlassWall(x, 7, 8);
        }

        private void GlassWall(float x, int firstRow, int lastRow)
        {
            float top = BlacksiteLayout.CenterZ(firstRow) + Half;
            float bottom = BlacksiteLayout.CenterZ(lastRow) - Half;
            float length = top - bottom;
            Vector3 center = new Vector3(x, 0f, (top + bottom) * 0.5f);
            batch.Box(center + Vector3.up * 0.4f, new Vector3(0.1f, 0.8f, length), white);
            batch.Box(center + Vector3.up * 2.5f, new Vector3(0.1f, 0.1f, length), steel);
            for (int i = 0; i <= 2; i++)
            {
                batch.Box(new Vector3(x, 1.25f, bottom + 0.05f + (length - 0.1f) * i * 0.5f), new Vector3(0.1f, 2.5f, 0.1f), steel);
            }

            Material glass = MaterialLibrary.Transparent("glass", new Color(0.55f, 0.8f, 0.85f, 0.13f), null);
            batch.Box(center + Vector3.up * 1.62f, new Vector3(0.03f, 1.66f, length - 0.1f), glass);
            Solid("Partition Base", center + Vector3.up * 0.4f, new Vector3(0.12f, 0.8f, length));
            GameObject pane = Solid("Glass", center + Vector3.up * 1.68f, new Vector3(0.12f, 1.76f, length));
            pane.layer = GlassLayer;
        }

        /// <summary>A bank of camera screens on the north wall of the security centre.</summary>
        private void SecurityWall()
        {
            Vector3 normal = Vector3.back;
            float z = BlacksiteLayout.CenterZ(2) + Half - 0.09f;
            float middle = (BlacksiteLayout.CenterX(16) + BlacksiteLayout.CenterX(17)) * 0.5f;
            batch.Box(new Vector3(middle, 1.95f, z + 0.03f), new Vector3(3.7f, 1.5f, 0.12f), dark);
            for (int row = 0; row < 2; row++)
            {
                for (int column = 0; column < 4; column++)
                {
                    Vector3 position = new Vector3(middle - 1.32f + column * 0.88f, 1.62f + row * 0.66f, z - 0.05f);
                    Monitor(position, normal, 0.8f, 0.54f, SignFactory.CameraFeed(row * 4 + column + 3), 1.25f);
                }
            }

            AddLight("Screen Glow", new Vector3(middle, 1.9f, z - 1f), FacilityPalette.SecurityBlue, 6f, 1.3f, false);
        }

        /// <summary>Pipes, ducts, beacons and steam along the maintenance tunnels.</summary>
        private void TunnelRun()
        {
            float floor = -BlacksiteLayout.LevelDrop;
            float north = BlacksiteLayout.CenterZ(6) + Half;
            float south = BlacksiteLayout.CenterZ(7) - Half;
            float west = BlacksiteLayout.CenterX(8) - Half;
            float east = BlacksiteLayout.CenterX(31) + Half;

            PipePair(new Vector3(west, floor, north - 0.2f), new Vector3(east, floor, north - 0.2f), 2.55f);
            batch.Pipe(new Vector3(west, floor + 2.75f, south + 0.18f), new Vector3(east, floor + 2.75f, south + 0.18f), 0.06f, steel);
            Duct(new Vector3((west + east) * 0.5f, floor + 2.78f, (north + south) * 0.5f), east - west, true);

            float lowRow = BlacksiteLayout.CenterZ(22) - Half;
            PipePair(new Vector3(east - 0.2f, floor, lowRow), new Vector3(east - 0.2f, floor, north), 2.5f);
            PipePair(new Vector3(west + 0.2f, floor, BlacksiteLayout.CenterZ(17) - Half), new Vector3(west + 0.2f, floor, north), 2.5f);
            PipePair(new Vector3(BlacksiteLayout.CenterX(18) - Half, floor, lowRow + 0.2f), new Vector3(east, floor, lowRow + 0.2f), 2.5f);

            Beacon(new Vector3(BlacksiteLayout.CenterX(14), floor + 2.6f, north - 0.45f));
            Beacon(new Vector3(east - 0.55f, floor + 2.6f, BlacksiteLayout.CenterZ(14)));
            Beacon(new Vector3(BlacksiteLayout.CenterX(24), floor + 2.6f, lowRow + 0.5f));

            Steam(new Vector3(BlacksiteLayout.CenterX(11), floor + 2.4f, north - 0.3f), new Vector3(0.2f, -0.9f, -0.5f));
            Steam(new Vector3(BlacksiteLayout.CenterX(22), floor + 0.12f, south + 0.25f), new Vector3(0f, 1f, 0.35f));
            Steam(new Vector3(east - 0.3f, floor + 2.3f, BlacksiteLayout.CenterZ(18)), new Vector3(-0.6f, -0.8f, 0f));
            Steam(new Vector3(BlacksiteLayout.CenterX(9), floor + 0.12f, BlacksiteLayout.CenterZ(11)), new Vector3(0.1f, 1f, 0f));
        }

        private void PipePair(Vector3 from, Vector3 to, float height)
        {
            Vector3 up = Vector3.up * height;
            batch.Pipe(from + up, to + up, 0.13f, rust);
            batch.Pipe(from + up + Vector3.up * 0.3f, to + up + Vector3.up * 0.3f, 0.08f, steel);
            Vector3 run = to - from;
            int brackets = Mathf.FloorToInt(run.magnitude / 4f);
            bool alongX = Mathf.Abs(run.x) > Mathf.Abs(run.z);
            for (int i = 1; i <= brackets; i++)
            {
                Vector3 position = from + run * (i / (brackets + 1f)) + up + Vector3.up * 0.12f;
                batch.Box(position, alongX ? new Vector3(0.08f, 0.62f, 0.34f) : new Vector3(0.34f, 0.62f, 0.08f), dark);
            }
        }

        private void Duct(Vector3 center, float length, bool alongX)
        {
            batch.Box(center, alongX ? new Vector3(length, 0.42f, 0.7f) : new Vector3(0.7f, 0.42f, length), steel);
            int joints = Mathf.FloorToInt(length / 3f);
            for (int i = 1; i < joints; i++)
            {
                float offset = -length * 0.5f + length * i / joints;
                Vector3 position = center + (alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset));
                batch.Box(position, alongX ? new Vector3(0.07f, 0.48f, 0.76f) : new Vector3(0.76f, 0.48f, 0.07f), dark);
            }
        }

        private void Beacon(Vector3 position)
        {
            batch.Box(position + Vector3.up * 0.1f, new Vector3(0.16f, 0.06f, 0.16f), dark);
            GameObject dome = PrimitiveFactory.Create(PrimitiveType.Cylinder, "Warning Beacon", root, position, new Vector3(0.12f, 0.07f, 0.12f), MaterialLibrary.Glow(FacilityPalette.EmergencyRed), false);
            GameObject beam = new GameObject("Beam");
            beam.transform.SetParent(root, false);
            beam.transform.localPosition = position;
            beam.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            Light source = beam.AddComponent<Light>();
            source.type = LightType.Spot;
            source.spotAngle = 75f;
            source.range = 9f;
            source.intensity = 2.2f;
            source.color = FacilityPalette.EmergencyRed;
            lighting.Add(source, false);
            beam.AddComponent<AmbientMotion>().Configure(170f, 0f);
            dome.name = "Warning Beacon Dome";
        }

        private void Steam(Vector3 position, Vector3 direction)
        {
            GameObject vent = new GameObject("Steam Vent");
            vent.transform.SetParent(root, false);
            vent.transform.localPosition = position;
            vent.AddComponent<SteamVent>().Configure(direction);
            batch.Box(position, new Vector3(0.14f, 0.1f, 0.14f), rust);
        }

        // ---------- Signs ----------

        private void PlaceSigns()
        {
            Sign(5, 10, 3, "RESEARCH LAB 02", new Color(0.3f, 0.85f, 0.95f));
            Sign(17, 9, 3, "SECURITY 03", FacilityPalette.SecurityBlue);
            Sign(33, 10, 3, "MEDICAL 04", new Color(0.3f, 0.9f, 0.6f));
            Sign(6, 15, 2, "GENERATOR 07", FacilityPalette.Sodium);
            Sign(33, 15, 2, "CONTAINMENT 08", new Color(0.9f, 0.9f, 0.8f));
            Sign(20, 19, 2, "EXIT", FacilityPalette.EmergencyRed);
            Sign(28, 12, 3, "TUNNELS - LEVEL B1", FacilityPalette.Sodium);
            Sign(10, 13, 2, "TUNNELS - LEVEL B1", FacilityPalette.Sodium);
            Sign(16, 10, 3, "BLACKSITE-13", new Color(0.85f, 0.9f, 0.92f));
            Sign(4, 2, 3, "BIOHAZARD", FacilityPalette.EmergencyRed);
            Sign(9, 8, 2, "EVACUATE VIA LOBBY", FacilityPalette.EmergencyRed);
            Sign(20, 6, 2, "AUTHORISED ONLY", FacilityPalette.SecurityBlue);
        }

        /// <summary>Hangs a sign above head height on the wall beside a main-floor tile.</summary>
        /// <param name="side">2 is the south wall of the tile, 3 is the north wall.</param>
        private void Sign(int column, int row, int side, string text, Color color)
        {
            int wallRow = side == 3 ? row - 1 : row + 1;
            char behind = BlacksiteLayout.TileAt(0, column, wallRow);
            if (behind != '#' && behind != 'D')
            {
                Debug.LogWarning("No wall for sign " + text);
                return;
            }

            Vector3 normal = side == 3 ? Vector3.back : Vector3.forward;
            const float Height = 0.3f;
            float width = Mathf.Min(1.9f, Height * SignFactory.SignAspect(text));
            Vector3 position = FloorOf(0, column, row) - normal * (Half - 0.075f) + Vector3.up * 2.72f;
            batch.Box(position, new Vector3(width + 0.06f, Height + 0.06f, 0.05f), dark);
            batch.Panel(position + normal * 0.03f, width, Height, normal, MaterialLibrary.Screen(SignFactory.Sign(text, color), 1.3f));
        }

        // ---------- Helpers ----------

        private void Monitor(Vector3 center, Vector3 normal, float width, float height, Texture2D picture, float brightness)
        {
            batch.Box(center, Oriented(normal, width + 0.05f, height + 0.05f, 0.05f), dark);
            batch.Panel(center + normal * 0.03f, width, height, normal, MaterialLibrary.Screen(picture, brightness));
            batch.Box(center - Vector3.up * (height * 0.5f + 0.06f), Oriented(normal, 0.08f, 0.1f, 0.04f), dark);
        }

        private void AddLight(string name, Vector3 position, Color color, float range, float intensity, bool flickering)
        {
            GameObject instance = new GameObject(name);
            instance.transform.SetParent(root, false);
            instance.transform.localPosition = position;
            Light source = instance.AddComponent<Light>();
            source.type = LightType.Point;
            source.range = range;
            source.intensity = intensity;
            source.color = color;
            lighting.Add(source, flickering);
        }

        private GameObject Solid(string name, Vector3 center, Vector3 size)
        {
            GameObject instance = new GameObject(name);
            instance.transform.SetParent(root, false);
            instance.transform.localPosition = center;
            instance.AddComponent<BoxCollider>().size = size;
            return instance;
        }

        private static bool IsNearDoor(int level, int column, int row)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    char tile = BlacksiteLayout.TileAt(level, column + dx, row + dy);
                    if (tile == 'D' || tile == 'V' || BlacksiteLayout.IsRamp(tile))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Vector3 FloorOf(int level, int column, int row)
        {
            return new Vector3(
                BlacksiteLayout.CenterX(column),
                BlacksiteLayout.FloorY(level, BlacksiteLayout.TileAt(level, column, row)),
                BlacksiteLayout.CenterZ(row));
        }

        /// <summary>Direction from a wall into the room: west, east, south, north wall.</summary>
        private static Vector3 NormalOf(int side)
        {
            switch (side)
            {
                case 0: return Vector3.right;
                case 1: return Vector3.left;
                case 2: return Vector3.forward;
                default: return Vector3.back;
            }
        }

        private static Vector3 Along(Vector3 normal)
        {
            return Mathf.Abs(normal.x) > 0.5f ? Vector3.forward : Vector3.right;
        }

        /// <summary>Turns width along a wall, height and depth into a world-axis size.</summary>
        private static Vector3 Oriented(Vector3 normal, float along, float tall, float deep)
        {
            return Mathf.Abs(normal.x) > 0.5f ? new Vector3(deep, tall, along) : new Vector3(along, tall, deep);
        }
    }
}
