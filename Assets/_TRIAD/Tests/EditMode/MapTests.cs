using System.Collections.Generic;
using NUnit.Framework;
using Triad.Core;

namespace Triad.Tests
{
    public sealed class MapTests
    {
        [Test]
        public void EveryRowHasTheSameWidth()
        {
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                for (int row = 0; row < BlacksiteLayout.Rows; row++)
                {
                    Assert.AreEqual('#', BlacksiteLayout.TileAt(level, 0, row));
                    Assert.AreEqual('#', BlacksiteLayout.TileAt(level, BlacksiteLayout.Columns - 1, row));
                }
            }
        }

        [Test]
        public void AllTenAreasExistAndAreReachable()
        {
            HashSet<int> reached = Flood(true);
            HashSet<int> areas = new HashSet<int>();
            for (int level = 0; level < BlacksiteLayout.LevelCount; level++)
            {
                for (int row = 0; row < BlacksiteLayout.Rows; row++)
                {
                    for (int column = 0; column < BlacksiteLayout.Columns; column++)
                    {
                        if (!IsWalkable(level, column, row))
                        {
                            continue;
                        }

                        Assert.IsTrue(reached.Contains(KeyOf(level, column, row)));
                        areas.Add((int)BlacksiteLayout.AreaOf(BlacksiteLayout.TileAt(level, column, row)));
                    }
                }
            }

            for (int area = 1; area <= 10; area++)
            {
                Assert.IsTrue(areas.Contains(area));
            }
        }

        [Test]
        public void LockedDoorsSealEverySpawnRoom()
        {
            HashSet<int> reachedFromLobby = Flood(false);
            for (int faction = 1; faction <= 3; faction++)
            {
                List<MapTile> tiles = BlacksiteLayout.FreeTilesIn(BlacksiteLayout.SpawnAreaOf((Faction)faction));
                Assert.Greater(tiles.Count, 20);
                foreach (MapTile tile in tiles)
                {
                    Assert.IsFalse(reachedFromLobby.Contains(KeyOf(tile.Level, tile.Column, tile.Row)));
                }
            }
        }

        [Test]
        public void WorldAndTileCoordinatesAgree()
        {
            MapTile tile = BlacksiteLayout.TileFromWorld(BlacksiteLayout.CenterX(17), 0f, BlacksiteLayout.CenterZ(12));
            Assert.AreEqual(17, tile.Column);
            Assert.AreEqual(12, tile.Row);
            Assert.AreEqual(0, tile.Level);
            Assert.AreEqual(1, BlacksiteLayout.TileFromWorld(10f, -4f, 10f).Level);
        }

        private static HashSet<int> Flood(bool throughDoors)
        {
            HashSet<int> reached = new HashSet<int>();
            Queue<MapTile> open = new Queue<MapTile>();
            Visit(new MapTile(0, 17, 12), throughDoors, reached, open);
            while (open.Count > 0)
            {
                MapTile tile = open.Dequeue();
                Visit(new MapTile(tile.Level, tile.Column + 1, tile.Row), throughDoors, reached, open);
                Visit(new MapTile(tile.Level, tile.Column - 1, tile.Row), throughDoors, reached, open);
                Visit(new MapTile(tile.Level, tile.Column, tile.Row + 1), throughDoors, reached, open);
                Visit(new MapTile(tile.Level, tile.Column, tile.Row - 1), throughDoors, reached, open);
                if (BlacksiteLayout.IsRamp(BlacksiteLayout.TileAt(tile.Level, tile.Column, tile.Row)))
                {
                    // A ramp occupies the same tiles on both floors.
                    Visit(new MapTile(1 - tile.Level, tile.Column, tile.Row), throughDoors, reached, open);
                }
            }

            return reached;
        }

        private static void Visit(MapTile tile, bool throughDoors, HashSet<int> reached, Queue<MapTile> open)
        {
            bool blocked = !IsWalkable(tile.Level, tile.Column, tile.Row)
                || (!throughDoors && BlacksiteLayout.TileAt(tile.Level, tile.Column, tile.Row) == 'D');
            if (!blocked && reached.Add(KeyOf(tile.Level, tile.Column, tile.Row)))
            {
                open.Enqueue(tile);
            }
        }

        private static bool IsWalkable(int level, int column, int row)
        {
            return BlacksiteLayout.IsOpen(level, column, row) && !BlacksiteLayout.HasCover(level, column, row);
        }

        private static int KeyOf(int level, int column, int row)
        {
            return level * 100000 + row * 1000 + column;
        }
    }
}
