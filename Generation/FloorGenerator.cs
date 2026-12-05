using System.Numerics;
using DungeonCrawlerMVP.Entities;
using DungeonCrawlerMVP.Graph;
using DungeonCrawlerMVP.Items;

namespace DungeonCrawlerMVP.Generation;

public class FloorGenerator
{
    private readonly Random _rng = new();

    private static readonly (int dx, int dy)[] CardinalDirections =
    {
        (0, -1), (0, 1), (-1, 0), (1, 0)
    };

    public static readonly List<ItemModifier> ItemPool = new()
    {
        new ItemModifier("multishot", "Multishot", ItemType.Passive, ExtraProjectilesPerStack: 2),
        new ItemModifier("swift_boots", "Swift Boots", ItemType.Passive, SpeedBonusPerStack: 0.30f),
        new ItemModifier("heavy_tears", "Heavy Tears", ItemType.Passive, DamageBonusPerStack: 1.0f, RadiusBonusPerStack: 0.45f),
        new ItemModifier("yoshi", "Yoshi", ItemType.Active, BaseKillCharge: 4)
    };

    public DungeonGraph GenerateFloor(int floorNumber = 1, int minRooms = 8, int maxRooms = 10, int roomWidth = 960, int roomHeight = 640)
    {
        while (true)
        {
            var graph = new DungeonGraph();
            var grid = new Dictionary<(int x, int y), Room>();
            int targetRooms = _rng.Next(minRooms, maxRooms + 1);

            var startRoom = new Room(0, 0, RoomType.Start);
            grid[(0, 0)] = startRoom;
            graph.AddRoom(startRoom);
            graph.StartRoom = startRoom;

            while (grid.Count < targetRooms)
            {
                var existingRooms = grid.Values.ToList();
                Room anchor = existingRooms[_rng.Next(existingRooms.Count)];
                var (dx, dy) = CardinalDirections[_rng.Next(CardinalDirections.Length)];
                var nextCoord = (anchor.GridX + dx, anchor.GridY + dy);

                if (!grid.ContainsKey(nextCoord))
                {
                    var newRoom = new Room(nextCoord.Item1, nextCoord.Item2, RoomType.Normal);
                    grid[nextCoord] = newRoom;
                    graph.AddUndirectedEdge(anchor, newRoom);
                }
            }

            var loopCandidates = new List<(Room a, Room b)>();
            foreach (var room in grid.Values)
            {
                var east = (room.GridX + 1, room.GridY);
                if (grid.TryGetValue(east, out var eastRoom) && !graph.HasEdge(room, eastRoom))
                    loopCandidates.Add((room, eastRoom));

                var south = (room.GridX, room.GridY + 1);
                if (grid.TryGetValue(south, out var southRoom) && !graph.HasEdge(room, southRoom))
                    loopCandidates.Add((room, southRoom));
            }

            if (loopCandidates.Count < 2)
                continue;

            int loopsToAdd = Math.Min(loopCandidates.Count, _rng.Next(2, 4));
            foreach (var (a, b) in loopCandidates.OrderBy(_ => _rng.Next()).Take(loopsToAdd))
                graph.AddUndirectedEdge(a, b);

            var distances = graph.GetShortestDistancesBfs(startRoom);
            if (distances.Count != graph.RoomCount)
                continue;

            var orderedByDistance = distances
                .Where(kvp => kvp.Key != startRoom)
                .OrderByDescending(kvp => kvp.Value)
                .ToList();

            Room bossRoom = orderedByDistance[0].Key;
            bossRoom.Type = RoomType.Boss;
            bossRoom.IsCleared = false;
            graph.BossRoom = bossRoom;

            var treasureCandidates = orderedByDistance
                .Skip(1)
                .Where(kvp => kvp.Value >= 2)
                .Select(kvp => kvp.Key)
                .ToList();

            Room treasureRoom = treasureCandidates.Count > 0
                ? treasureCandidates[_rng.Next(treasureCandidates.Count)]
                : orderedByDistance[1].Key;

            treasureRoom.Type = RoomType.Treasure;
            treasureRoom.IsCleared = true;
            treasureRoom.TreasureItem = ItemPool[_rng.Next(ItemPool.Count)];

            foreach (var room in graph.Rooms)
                PopulateEnemies(room, floorNumber, roomWidth, roomHeight);

            return graph;
        }
    }

    public Enemy CreateNormalEnemy(Vector2 position, int floorNumber)
    {
        int depth = floorNumber - 1;
        float enemyHealth = 50f + depth * 12f;
        float enemyDamage = 20f + depth * 8f;
        float initialDelay = 0.8f + (float)_rng.NextDouble() * 1.4f;

        return new Enemy(
            position,
            radius: 16f,
            speed: 110f,
            health: enemyHealth,
            damage: enemyDamage,
            isBoss: false,
            fireInterval: 2.1f,
            initialFireDelay: initialDelay
        );
    }

    private void PopulateEnemies(Room room, int floorNumber, int roomWidth, int roomHeight)
    {
        int depth = floorNumber - 1;

        if (room.Type == RoomType.Normal)
        {
            int bonusEnemies = depth / 2;
            int enemyCount = _rng.Next(2 + bonusEnemies, 5 + bonusEnemies);

            for (int i = 0; i < enemyCount; i++)
            {
                float x = _rng.Next(180, roomWidth - 180);
                float y = _rng.Next(140, roomHeight - 140);
                room.Enemies.Add(CreateNormalEnemy(new Vector2(x, y), floorNumber));
            }
        }
        else if (room.Type == RoomType.Boss)
        {
            // Floor(1.0 + 0.1 * (floorNumber - 1)): 1 on Floors 1-10, 2 on Floors 11-20, etc.
            int bossCount = (10 + depth) / 10;
            float bossHealth = 550f + depth * 310f;
            float bossDamage = 58f + depth * 28f;

            for (int i = 0; i < bossCount; i++)
            {
                float offsetX = (i - (bossCount - 1) / 2f) * 110f;
                Vector2 spawnPos = new(
                    Math.Clamp(roomWidth / 2f + offsetX, 160f, roomWidth - 160f),
                    roomHeight / 2f
                );

                room.Enemies.Add(new Enemy(
                    spawnPos,
                    radius: 36f,
                    speed: 155f,
                    health: bossHealth,
                    damage: bossDamage,
                    isBoss: true,
                    fireInterval: 1.00f,
                    initialFireDelay: 1.0f
                ));
            }
        }
    }
}