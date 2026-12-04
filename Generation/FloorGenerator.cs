using DungeonCrawlerMVP.Graph;
using DungeonCrawlerMVP.Items;

namespace DungeonCrawlerMVP.Generation;

public class FloorGenerator
{
    private readonly Random _rng = new();

    // Available item pool (passive modifiers + Yoshi active ability)
    public static readonly List<ItemModifier> ItemPool = new()
    {
        new ItemModifier("triple_shot", "Triple Shot", ProjectileCount: 3),
        new ItemModifier("swift_boots", "Swift Boots", SpeedMultiplier: 1.3f),
        new ItemModifier("heavy_tears", "Heavy Tears", DamageMultiplier: 2.0f, RadiusMultiplier: 2.0f),
        new ItemModifier("yoshi", "Yoshi", IsActiveItem: true, MaxKillCharge: 4)
    };

    public DungeonGraph GenerateFloor(int minRooms = 8, int maxRooms = 10)
    {
        var graph = new DungeonGraph();

        // Placeholder Start room so the game compiles and runs immediately
        var startRoom = new Room(0, 0, RoomType.Start);
        graph.AddRoom(startRoom);
        graph.StartRoom = startRoom;

        // TODO:
        // 1. Randomly expand on a virtual 2D grid from (0, 0) until 8-10 rooms exist
        // 2. Add 2-3 extra edges between adjacent grid rooms to create cycles (loops)
        // 3. Call graph.GetShortestDistancesBfs(startRoom) to place the Boss room at the
        //    furthest shortest-path distance and assign a Treasure room with a random item
        // 4. Populate Normal rooms with enemies and the Boss room with a stage boss

        return graph;
    }
}