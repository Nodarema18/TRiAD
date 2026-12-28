using System;
using System.Collections.Generic;

namespace Triad.Core
{
    public enum MapArea
    {
        None = 0,
        MainLobby = 1,
        ResearchLaboratory = 2,
        SecurityControlRoom = 3,
        MedicalWing = 4,
        UndergroundStorage = 5,
        VentilationNetwork = 6,
        GeneratorRoom = 7,
        ContainmentChamber = 8,
        MaintenanceTunnels = 9,
        EmergencyExit = 10,
        Corridor = 11
    }

    /// <summary>One floor tile. Level 0 is the main floor, level 1 is the basement.</summary>
    public readonly struct MapTile
    {
        public MapTile(int level, int column, int row)
        {
            Level = level;
            Column = column;
            Row = row;
        }

        public int Level { get; }
        public int Column { get; }
        public int Row { get; }
    }

    /// <summary>
    /// BLACKSITE-13 as text. Edit the strings to change the map; the level builder and
    /// the reachability tests both read them.
    ///   #  solid        .  corridor     D  door          V  vent (crouch height)
    ///   L  lobby        R  research     S  security      M  medical
    ///   G  generator    C  containment  E  exit          U  storage   T  tunnels
    ///   1-4  ramp tiles from the main floor (1) down to the basement (4)
    /// </summary>
    public static class BlacksiteLayout
    {
        public const float TileSize = 2f;
        public const float LevelDrop = 4f;
        public const float WallHeight = 3.2f;
        public const float VentHeight = 1.4f;
        public const int LevelCount = 2;

        private static readonly string[] MainFloor =
        {
            "########################################",
            "########################################",
            "##RRRRRRRRRR###SSSSSSSS######MMMMMMMMM##",
            "##RRRRRRRRRR###SSSSSSSS######MMMMMMMMM##",
            "##RRRRRRRRRRD.DSSSSSSSSD....DMMMMMMMMM##",
            "##RRRRRRRRRR###SSSSSSSS######MMMMMMMMM##",
            "##RRRRRRRRRR###SSSSSSSS######MMMMMMMMM##",
            "##RRRRRRRRRR######D##########MMMMMMMMM##",
            "##RRRRRRRRRR######..######44#MMMMMMMMM##",
            "#####D####V#######..######33####D###D###",
            "#####..###VVVVVLLLLLLLLLL#22####..##V###",
            "#####..########LLLLLLLLLL#11####..##V###",
            "#####..........LLLLLLLLLL.........##V###",
            "#####..........LLLLLLLLLL.........##V###",
            "#####..#####11#LLLLLLLLLL#######..##V###",
            "#####..#####22#LLLLLLLLLLVVVVV##..##V###",
            "#####D######33#LLLLLLLLLL####D##D###D###",
            "##GGGGGGGGG#44#####..######CCCCCCCCCCC##",
            "##GGGGGGGGG########..######CCCCCCCCCCC##",
            "##GGGGGGGGG########..######CCCCCCCCCCC##",
            "##GGGGGGGGG########D#######CCCCCCCCCCC##",
            "##GGGGGGGGG#####EEEEEEEE###CCCCCCCCCCC##",
            "##GGGGGGGGGD...DEEEEEEEED.DCCCCCCCCCCC##",
            "##GGGGGGGGG#####EEEEEEEE###CCCCCCCCCCC##",
            "################EEEEEEEE################",
            "########################################"
        };

        private static readonly string[] Basement =
        {
            "########################################",
            "########################################",
            "########################################",
            "########################################",
            "########################################",
            "########################################",
            "########TTTTTTTTTTTTTTTTTTTTTTTT########",
            "########TTTTTTTTTTTTTTTTTTTTTTTT########",
            "########TT##########T#####44##TT########",
            "########TT##########T#####33##TT########",
            "########TT##########T#####22##TT########",
            "########TT########TTTTT###11##TT########",
            "########TT########TTTTT#######TT########",
            "########TTTTTTTTTTTTTTT#######TT########",
            "########TT##11####TTTTT#######TT########",
            "########TT##22####TTTTT#######TT########",
            "########TT##33################TT########",
            "########TT##44################TT########",
            "####UUUUUUUUUUUUUU############TT########",
            "####UUUUUUUUUUUUUU############TT########",
            "####UUUUUUUUUUUUUU############TT########",
            "####UUUUUUUUUUUUUUTTTTTTTTTTTTTT########",
            "####UUUUUUUUUUUUUUTTTTTTTTTTTTTT########",
            "####UUUUUUUUUUUUUU######################",
            "####UUUUUUUUUUUUUU######################",
            "########################################"
        };

        public static int Columns
        {
            get { return MainFloor[0].Length; }
        }

        public static int Rows
        {
            get { return MainFloor.Length; }
        }

        /// <summary>The map character, or '#' outside the grid.</summary>
        public static char TileAt(int level, int column, int row)
        {
            if (level < 0 || level >= LevelCount || row < 0 || row >= Rows || column < 0 || column >= Columns)
            {
                return '#';
            }

            return level == 0 ? MainFloor[row][column] : Basement[row][column];
        }

        public static bool IsOpen(int level, int column, int row)
        {
            return TileAt(level, column, row) != '#';
        }

        public static bool IsRamp(char tile)
        {
            return tile >= '1' && tile <= '4';
        }

        public static MapArea AreaOf(char tile)
        {
            switch (tile)
            {
                case 'L': return MapArea.MainLobby;
                case 'R': return MapArea.ResearchLaboratory;
                case 'S': return MapArea.SecurityControlRoom;
                case 'M': return MapArea.MedicalWing;
                case 'U': return MapArea.UndergroundStorage;
                case 'V': return MapArea.VentilationNetwork;
                case 'G': return MapArea.GeneratorRoom;
                case 'C': return MapArea.ContainmentChamber;
                case 'T': return MapArea.MaintenanceTunnels;
                case 'E': return MapArea.EmergencyExit;
                case '#': return MapArea.None;
                default: return MapArea.Corridor;
            }
        }

        /// <summary>Where each team starts. All three rooms are sealed by doors during preparation.</summary>
        public static MapArea SpawnAreaOf(Faction faction)
        {
            switch (faction)
            {
                case Faction.Hiders: return MapArea.MedicalWing;
                case Faction.Seekers: return MapArea.GeneratorRoom;
                case Faction.Mimics: return MapArea.ContainmentChamber;
                default: return MapArea.MainLobby;
            }
        }

        public static float CenterX(int column)
        {
            return (column + 0.5f) * TileSize;
        }

        public static float CenterZ(int row)
        {
            return (Rows - row - 0.5f) * TileSize;
        }

        /// <summary>Floor height at the centre of a tile.</summary>
        public static float FloorY(int level, char tile)
        {
            if (IsRamp(tile))
            {
                return -LevelDrop * ((tile - '1') + 0.5f) / 4f;
            }

            return level == 0 ? 0f : -LevelDrop;
        }

        public static MapTile TileFromWorld(float x, float y, float z)
        {
            int column = (int)Math.Floor(x / TileSize);
            int row = Rows - 1 - (int)Math.Floor(z / TileSize);
            return new MapTile(y < -LevelDrop * 0.5f ? 1 : 0, column, row);
        }

        /// <summary>
        /// Cover objects sit on a sparse pattern in the middle of rooms. Every one has
        /// open floor all around it, so cover can never block a route.
        /// </summary>
        public static bool HasCover(int level, int column, int row)
        {
            char tile = TileAt(level, column, row);
            bool room = tile != '#' && tile != '.' && tile != 'D' && tile != 'V' && !IsRamp(tile);
            if (!room || column % 3 != 0 || row % 3 != 1)
            {
                return false;
            }

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (TileAt(level, column + dx, row + dy) != tile)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Clear floor tiles inside one area.</summary>
        public static List<MapTile> FreeTilesIn(MapArea area)
        {
            List<MapTile> tiles = new List<MapTile>();
            for (int level = 0; level < LevelCount; level++)
            {
                for (int row = 0; row < Rows; row++)
                {
                    for (int column = 0; column < Columns; column++)
                    {
                        if (AreaOf(TileAt(level, column, row)) == area && !HasCover(level, column, row))
                        {
                            tiles.Add(new MapTile(level, column, row));
                        }
                    }
                }
            }

            return tiles;
        }
    }
}
