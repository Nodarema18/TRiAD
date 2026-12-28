using System.Collections.Generic;
using Triad.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Triad.Game
{
    /// <summary>
    /// Turns BlacksiteLayout into geometry, lights, doors, stations and a NavMesh, has
    /// FacilityDresser furnish it, and
    /// answers questions about places (spawns, flee points, patrol points).
    /// </summary>
    public sealed class LevelBuilder : MonoBehaviour
    {
        private const float SlabThickness = 0.8f;
        private const float DoorHeight = 2.4f;

        private static readonly MapArea[] StationAreas =
        {
            MapArea.ResearchLaboratory, MapArea.SecurityControlRoom, MapArea.MainLobby,
            MapArea.UndergroundStorage, MapArea.EmergencyExit, MapArea.MaintenanceTunnels,
            MapArea.MedicalWing, MapArea.GeneratorRoom, MapArea.ContainmentChamber
        };

        private readonly List<FacilityDoor> doors = new List<FacilityDoor>();
        private readonly List<ObjectiveStation> stations = new List<ObjectiveStation>();
        private readonly List<Vector3> walkPoints = new List<Vector3>();
        private readonly HashSet<int> reservedTiles = new HashSet<int>();
        private LightingDirector lighting;
        private GeometryBatch batch;
        private NavMeshDataInstance navMeshInstance;

        public IReadOnlyList<ObjectiveStation> Stations
        {
            get { return stations; }
        }

        public void Build(GameConfig config, SoundBank sounds)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.165f, 0.185f);

            lighting = gameObject.AddComponent<LightingDirector>();
            batch = new GeometryBatch();
            BuildWalls();
            BuildFloorsAndCeilings();
            BuildRamps();
            BuildStations();
            new FacilityDresser(transform, batch, lighting, reservedTiles).Dress();
            CollectWalkPoints();
            BuildNavMesh();

            // Doors come after the NavMesh so bots can plan routes through them.
            BuildDoors(sounds);
            BuildLights();
            batch.Flush(transform);
        }

        public void AttachMatch(MatchRuntime match)
        {
            foreach (FacilityDoor door in doors)
            {
                door.Attach(match);
            }

            foreach (ObjectiveStation station in stations)
            {
                station.Attach(match);
            }
        }

        public void SetDoorsLocked(bool locked)
        {
            foreach (FacilityDoor door in doors)
            {
                door.Locked = locked;
            }
        }

        public void RevealObjectives(ObjectiveTracker objectives, int start, int count)
        {
            for (int i = start; i < start + count && i < stations.Count; i++)
            {
                objectives.Reveal(stations[i].StationId);
            }
        }

        public void BeginEmergency()
        {
            lighting.BeginEmergency();
        }

        // ---------- Places ----------

        public static string AreaNameAt(Vector3 position)
        {
            return NameOf(AreaAt(position));
        }

        public static bool IsVentAt(Vector3 position)
        {
            return AreaAt(position) == MapArea.VentilationNetwork;
        }

        /// <summary>
        /// Prefers the home room, but never drops anyone next to a predator: if the room
        /// is being camped, the whole facility is considered instead.
        /// </summary>
        public Vector3 PickSpawn(Faction faction, IReadOnlyList<TriadCharacter> characters, System.Random random)
        {
            List<MapTile> home = BlacksiteLayout.FreeTilesIn(BlacksiteLayout.SpawnAreaOf(faction));
            Vector3 best = Vector3.zero;
            float bestSafety = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                Vector3 point = WorldOf(home[random.Next(home.Count)]);
                float safety = SafetyOf(point, faction, characters);
                if (safety > bestSafety)
                {
                    bestSafety = safety;
                    best = point;
                }
            }

            if (bestSafety >= 12f)
            {
                return best;
            }

            for (int i = 0; i < 40; i++)
            {
                Vector3 point = walkPoints[random.Next(walkPoints.Count)];
                float safety = SafetyOf(point, faction, characters);
                if (safety > bestSafety)
                {
                    bestSafety = safety;
                    best = point;
                }
            }

            return best;
        }

        public Vector3 RandomPoint()
        {
            return walkPoints[Random.Range(0, walkPoints.Count)];
        }

        public ObjectiveStation RandomOpenStation(TriadCharacter user)
        {
            int start = Random.Range(0, stations.Count);
            for (int i = 0; i < stations.Count; i++)
            {
                ObjectiveStation station = stations[(start + i) % stations.Count];
                if (station.IsOpenTo(user))
                {
                    return station;
                }
            }

            return null;
        }

        /// <summary>A point away from the threat that does not lead back past it.</summary>
        public Vector3 FleePoint(Vector3 from, Vector3 threat)
        {
            Vector3 away = (from - threat).normalized;
            Vector3 best = from;
            float bestScore = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                Vector3 point = RandomPoint();
                float travel = Vector3.Distance(from, point);
                if (travel < 8f || travel > 35f)
                {
                    continue;
                }

                float direction = Vector3.Dot((point - from).normalized, away);
                float score = Vector3.Distance(threat, point) - travel * 0.4f + direction * 12f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = point;
                }
            }

            return best;
        }

        /// <summary>A nearby point the target cannot see right now.</summary>
        public Vector3 HidingPointNear(Vector3 from, Vector3 target)
        {
            Vector3 best = from;
            float bestScore = float.MaxValue;
            for (int i = 0; i < 40; i++)
            {
                Vector3 point = RandomPoint();
                float toTarget = Vector3.Distance(point, target);
                if (toTarget < 3f || toTarget > 14f)
                {
                    continue;
                }

                bool hidden = !HitDetection.HasLineOfSight(target + Vector3.up * 1.5f, point + Vector3.up * 0.6f);
                float score = Vector3.Distance(point, from) + (hidden ? 0f : 15f);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = point;
                }
            }

            return best;
        }

        private static float SafetyOf(Vector3 point, Faction faction, IReadOnlyList<TriadCharacter> characters)
        {
            Faction predator = FactionRelations.PredatorOf(faction);
            float safety = 40f;
            foreach (TriadCharacter other in characters)
            {
                if (!other.IsAlive)
                {
                    continue;
                }

                float distance = Vector3.Distance(point, other.Position);
                if (other.State.Faction == predator)
                {
                    safety = Mathf.Min(safety, distance);
                }

                // Avoid stacking bodies on one tile.
                if (distance < 1.5f)
                {
                    safety -= 20f;
                }
            }

            return safety;
        }

        private static MapArea AreaAt(Vector3 position)
        {
            MapTile tile = BlacksiteLayout.TileFromWorld(position.x, position.y, position.z);
            return BlacksiteLayout.AreaOf(BlacksiteLayout.TileAt(tile.Level, tile.Column, tile.Row));
        }

        private static string NameOf(MapArea area)
        {
            switch (area)
            {
                case MapArea.MainLobby: return "MAIN LOBBY";
                case MapArea.ResearchLaboratory: return "RESEARCH LABORATORY";
                case MapArea.SecurityControlRoom: return "SECURITY CONTROL ROOM";
                case MapArea.MedicalWing: return "MEDICAL WING";
                case MapArea.UndergroundStorage: return "UNDERGROUND STORAGE";
                case MapArea.VentilationNetwork: return "VENTILATION NETWORK";
                case MapArea.GeneratorRoom: return "GENERATOR ROOM";
                case MapArea.ContainmentChamber: return "CONTAINMENT CHAMBER";
                case MapArea.MaintenanceTunnels: return "MAINTENANCE TUNNELS";
                case MapArea.EmergencyExit: return "EMERGENCY EXIT";
                default: return "CORRIDOR";
            }
        }

        private static Vector3 WorldOf(MapTile tile)
        {
            char symbol = BlacksiteLayout.TileAt(tile.Level, tile.Column, tile.Row);
            return new Vector3(
                BlacksiteLayout.CenterX(tile.Column),
                BlacksiteLayout.FloorY(tile.Level, symbol) + 0.05f,
                BlacksiteLayout.CenterZ(tile.Row));
        }

        // ---------- Geometry ----------

        private void BuildWalls()
        {
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                // The two floors overlap by a little so there is no gap beside the ramps.
                float bottom = level == 0 ? -0.4f : -BlacksiteLayout.LevelDrop - 0.4f;
                float top = level == 0 ? BlacksiteLayout.WallHeight : -0.4f;
                for (int row = 0; row < BlacksiteLayout.Rows; row++)
                {
                    int start = -1;
                    for (int column = 0; column <= BlacksiteLayout.Columns; column++)
                    {
                        bool wall = column < BlacksiteLayout.Columns && IsVisibleWall(level, column, row);
                        if (wall)
                        {
                            BuildWallFaces(level, column, row, bottom, top);
                            if (start < 0)
                            {
                                start = column;
                            }
                        }
                        else if (start >= 0)
                        {
                            Solid("Wall", start, column - 1, row, bottom, top);
                            start = -1;
                        }
                    }
                }
            }
        }

        /// <summary>One thin slab per visible side, in the style of the room it faces.</summary>
        private void BuildWallFaces(int level, int column, int row, float bottom, float top)
        {
            const float Thickness = 0.1f;
            for (int side = 0; side < 4; side++)
            {
                int dx = side == 0 ? 1 : side == 1 ? -1 : 0;
                int dy = side == 2 ? 1 : side == 3 ? -1 : 0;
                char facing = BlacksiteLayout.TileAt(level, column + dx, row + dy);
                if (facing == '#')
                {
                    continue;
                }

                MapArea area = BlacksiteLayout.AreaOf(facing);
                if (level == 1 && area == MapArea.Corridor)
                {
                    area = MapArea.MaintenanceTunnels;
                }

                float reach = BlacksiteLayout.TileSize * 0.5f - Thickness * 0.5f;
                Vector3 center = new Vector3(BlacksiteLayout.CenterX(column) + dx * reach, (bottom + top) * 0.5f, BlacksiteLayout.CenterZ(row) - dy * reach);
                Vector3 size = dx != 0
                    ? new Vector3(Thickness, top - bottom, BlacksiteLayout.TileSize)
                    : new Vector3(BlacksiteLayout.TileSize, top - bottom, Thickness);
                batch.Box(center, size, FacilityPalette.Wall(area));
            }
        }

        private static bool IsVisibleWall(int level, int column, int row)
        {
            if (BlacksiteLayout.IsOpen(level, column, row))
            {
                return false;
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (BlacksiteLayout.IsOpen(level, column + dx, row + dy))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void BuildFloorsAndCeilings()
        {
            Material ceiling = MaterialLibrary.Textured(SurfaceKind.CeilingPanel, new Color(0.34f, 0.36f, 0.38f), 0.2f, 0f);
            Material duct = MaterialLibrary.Textured(SurfaceKind.BrushedMetal, new Color(0.5f, 0.52f, 0.54f), 0.45f, 0.3f);
            for (int row = 0; row < BlacksiteLayout.Rows; row++)
            {
                for (int column = 0; column < BlacksiteLayout.Columns; column++)
                {
                    char main = BlacksiteLayout.TileAt(0, column, row);
                    char basement = BlacksiteLayout.TileAt(1, column, row);
                    bool mainFloor = main != '#' && !BlacksiteLayout.IsRamp(main);
                    bool basementCeiling = basement != '#' && !BlacksiteLayout.IsRamp(basement);

                    if (mainFloor || basementCeiling)
                    {
                        Block("Floor", column, row, -SlabThickness, 0f, FacilityPalette.Floor(BlacksiteLayout.AreaOf(main)));
                    }

                    if (basementCeiling)
                    {
                        float floor = -BlacksiteLayout.LevelDrop;
                        Block("Basement Floor", column, row, floor - 0.4f, floor, FacilityPalette.Floor(BlacksiteLayout.AreaOf(basement)));
                        batch.Box(new Vector3(BlacksiteLayout.CenterX(column), -SlabThickness - 0.01f, BlacksiteLayout.CenterZ(row)),
                            new Vector3(BlacksiteLayout.TileSize, 0.02f, BlacksiteLayout.TileSize), ceiling);
                    }

                    if (main != '#')
                    {
                        Block("Ceiling", column, row, BlacksiteLayout.WallHeight, BlacksiteLayout.WallHeight + 0.2f, ceiling);
                    }

                    if (main == 'V')
                    {
                        Block("Duct", column, row, BlacksiteLayout.VentHeight, BlacksiteLayout.WallHeight, duct);
                    }

                    if (main == 'D')
                    {
                        Block("Lintel", column, row, DoorHeight, BlacksiteLayout.WallHeight, FacilityPalette.Wall(MapArea.Corridor));
                    }
                }
            }
        }

        private void BuildRamps()
        {
            Material material = MaterialLibrary.Textured(SurfaceKind.Grating, new Color(0.5f, 0.46f, 0.36f), 0.35f, 0.3f);
            for (int row = 0; row < BlacksiteLayout.Rows; row++)
            {
                for (int column = 0; column < BlacksiteLayout.Columns; column++)
                {
                    if (BlacksiteLayout.TileAt(0, column, row) != '1')
                    {
                        continue;
                    }

                    for (int step = -1; step <= 1; step += 2)
                    {
                        if (BlacksiteLayout.TileAt(0, column, row + step) == '2')
                        {
                            BuildRamp(column, row, 0, step, material);
                        }

                        if (BlacksiteLayout.TileAt(0, column + step, row) == '2')
                        {
                            BuildRamp(column, row, step, 0, material);
                        }
                    }
                }
            }
        }

        private void BuildRamp(int column, int row, int stepX, int stepRow, Material material)
        {
            float run = 4f * BlacksiteLayout.TileSize;
            Vector3 along = new Vector3(stepX, 0f, -stepRow);
            Vector3 topEdge = new Vector3(BlacksiteLayout.CenterX(column), 0f, BlacksiteLayout.CenterZ(row)) - along * (BlacksiteLayout.TileSize * 0.5f);
            Vector3 slope = along * run + Vector3.down * BlacksiteLayout.LevelDrop;
            Quaternion rotation = Quaternion.LookRotation(slope.normalized, Vector3.up);
            Vector3 center = topEdge + slope * 0.5f - rotation * Vector3.up * 0.15f;

            Vector3 size = new Vector3(BlacksiteLayout.TileSize, 0.3f, slope.magnitude);
            batch.Box(center, size, rotation, material);
            GameObject ramp = new GameObject("Ramp");
            ramp.transform.SetParent(transform, false);
            ramp.transform.localPosition = center;
            ramp.transform.localRotation = rotation;
            ramp.AddComponent<BoxCollider>().size = size;
        }

        private void BuildStations()
        {
            for (int i = 0; i < StationAreas.Length; i++)
            {
                List<MapTile> alongWall = new List<MapTile>();
                foreach (MapTile tile in BlacksiteLayout.FreeTilesIn(StationAreas[i]))
                {
                    bool wallBehind = !BlacksiteLayout.IsOpen(tile.Level, tile.Column, tile.Row - 1);
                    bool openInFront = BlacksiteLayout.IsOpen(tile.Level, tile.Column, tile.Row + 1);
                    if (wallBehind && openInFront)
                    {
                        alongWall.Add(tile);
                    }
                }

                MapTile spot = alongWall[alongWall.Count / 2];
                reservedTiles.Add(FacilityDresser.KeyOf(spot.Level, spot.Column, spot.Row));
                Vector3 floor = WorldOf(spot);
                GameObject instance = new GameObject("Data Station " + (i + 1));
                instance.transform.SetParent(transform, false);
                instance.transform.localPosition = new Vector3(floor.x, floor.y - 0.05f, floor.z + 0.72f);
                instance.transform.localRotation = Quaternion.LookRotation(Vector3.back);
                ObjectiveStation station = instance.AddComponent<ObjectiveStation>();
                station.Configure(i + 1, floor + new Vector3(0f, 0f, -0.35f), NameOf(StationAreas[i]));
                stations.Add(station);
            }
        }

        private void BuildDoors(SoundBank sounds)
        {
            for (int row = 0; row < BlacksiteLayout.Rows; row++)
            {
                for (int column = 0; column < BlacksiteLayout.Columns; column++)
                {
                    if (BlacksiteLayout.TileAt(0, column, row) != 'D')
                    {
                        continue;
                    }

                    bool passageAlongX = BlacksiteLayout.IsOpen(0, column - 1, row) && BlacksiteLayout.IsOpen(0, column + 1, row);
                    Vector3 position = new Vector3(BlacksiteLayout.CenterX(column), DoorHeight * 0.5f, BlacksiteLayout.CenterZ(row));
                    GameObject instance = new GameObject("Door");
                    instance.transform.SetParent(transform, false);
                    instance.transform.localPosition = position;
                    instance.transform.localRotation = passageAlongX ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;
                    FacilityDoor door = instance.AddComponent<FacilityDoor>();
                    door.Configure(sounds, new Vector3(BlacksiteLayout.TileSize, DoorHeight, 0.2f), IsBesideSecurity(column, row));
                    doors.Add(door);
                }
            }
        }

        private static bool IsBesideSecurity(int column, int row)
        {
            return BlacksiteLayout.TileAt(0, column + 1, row) == 'S'
                || BlacksiteLayout.TileAt(0, column - 1, row) == 'S'
                || BlacksiteLayout.TileAt(0, column, row - 1) == 'S';
        }

        private void BuildLights()
        {
            const float Spacing = 7f;
            List<Vector3> placed = new List<Vector3>();
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                for (int row = 1; row < BlacksiteLayout.Rows; row++)
                {
                    for (int column = 1; column < BlacksiteLayout.Columns; column++)
                    {
                        char tile = BlacksiteLayout.TileAt(level, column, row);
                        if (tile == '#' || tile == 'D' || tile == 'V' || BlacksiteLayout.IsRamp(tile))
                        {
                            continue;
                        }

                        Vector3 position = WorldOf(new MapTile(level, column, row)) + Vector3.up * 2.75f;
                        if (!IsClearOf(placed, position, Spacing))
                        {
                            continue;
                        }

                        placed.Add(position);

                        // Every sixth fixture is dead, which leaves dark corners to use.
                        if (placed.Count % 6 != 0)
                        {
                            AddLight(position, BlacksiteLayout.AreaOf(tile), placed.Count % 4 == 0);
                        }
                    }
                }
            }
        }

        private static bool IsClearOf(List<Vector3> placed, Vector3 position, float spacing)
        {
            foreach (Vector3 other in placed)
            {
                if (Vector3.Distance(other, position) < spacing)
                {
                    return false;
                }
            }

            return true;
        }

        private void AddLight(Vector3 position, MapArea area, bool flickering)
        {
            Color color = FacilityPalette.Lamp(area);
            GameObject instance = new GameObject("Ceiling Light");
            instance.transform.SetParent(transform, false);
            instance.transform.localPosition = position - Vector3.up * 0.25f;
            Light source = instance.AddComponent<Light>();
            source.type = LightType.Point;
            source.range = 9.5f;
            source.intensity = FacilityPalette.LampStrength(area);
            source.color = color;
            lighting.Add(source, flickering);

            Material housing = MaterialLibrary.Surface(new Color(0.12f, 0.125f, 0.13f), 0.4f);
            batch.Box(position + Vector3.up * 0.35f, new Vector3(1.36f, 0.1f, 0.4f), housing);
            batch.Box(position + Vector3.up * 0.29f, new Vector3(1.2f, 0.03f, 0.26f), MaterialLibrary.Glow(color));
        }

        private void Block(string blockName, int column, int row, float bottom, float top, Material material)
        {
            Vector3 center = new Vector3(BlacksiteLayout.CenterX(column), (bottom + top) * 0.5f, BlacksiteLayout.CenterZ(row));
            batch.Box(center, new Vector3(BlacksiteLayout.TileSize, top - bottom, BlacksiteLayout.TileSize), material);
            Solid(blockName, column, column, row, bottom, top);
        }

        /// <summary>An invisible collider over a run of tiles in one row.</summary>
        private void Solid(string solidName, int fromColumn, int toColumn, int row, float bottom, float top)
        {
            float width = (toColumn - fromColumn + 1) * BlacksiteLayout.TileSize;
            float x = (BlacksiteLayout.CenterX(fromColumn) + BlacksiteLayout.CenterX(toColumn)) * 0.5f;
            GameObject instance = new GameObject(solidName);
            instance.transform.SetParent(transform, false);
            instance.transform.localPosition = new Vector3(x, (bottom + top) * 0.5f, BlacksiteLayout.CenterZ(row));
            instance.AddComponent<BoxCollider>().size = new Vector3(width, top - bottom, BlacksiteLayout.TileSize);
        }

        // ---------- Navigation ----------

        private void CollectWalkPoints()
        {
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                for (int row = 0; row < BlacksiteLayout.Rows; row++)
                {
                    for (int column = 0; column < BlacksiteLayout.Columns; column++)
                    {
                        char tile = BlacksiteLayout.TileAt(level, column, row);
                        bool usable = tile != '#' && tile != 'V' && tile != 'D' && !BlacksiteLayout.IsRamp(tile);
                        if (usable && !BlacksiteLayout.HasCover(level, column, row))
                        {
                            walkPoints.Add(WorldOf(new MapTile(level, column, row)));
                        }
                    }
                }
            }
        }

        private void BuildNavMesh()
        {
            Physics.SyncTransforms();
            List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.4f;
            settings.agentHeight = 1.2f; // Low enough for the vents; bots crouch inside them.
            settings.agentSlope = 40f;
            settings.agentClimb = 0.3f;

            float width = BlacksiteLayout.Columns * BlacksiteLayout.TileSize;
            float depth = BlacksiteLayout.Rows * BlacksiteLayout.TileSize;
            // The top of the bounds stays below the roof so nobody can be placed on it.
            Bounds bounds = new Bounds(new Vector3(width * 0.5f, -1.2f, depth * 0.5f), new Vector3(width, 8.6f, depth));
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            navMeshInstance = NavMesh.AddNavMeshData(data);
        }

        private void OnDestroy()
        {
            navMeshInstance.Remove();
        }
    }
}
