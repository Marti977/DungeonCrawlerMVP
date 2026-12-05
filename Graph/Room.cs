using DungeonCrawlerMVP.Entities;
using DungeonCrawlerMVP.Items;

namespace DungeonCrawlerMVP.Graph;

public class Room
{
    public int GridX { get; }
    public int GridY { get; }
    public RoomType Type { get; set; }
    public bool IsCleared { get; set; }
    public ItemModifier? TreasureItem { get; set; }

    // Dynamic arrays managing active entities inside this room each frame
    public List<Enemy> Enemies { get; } = new();
    public List<Projectile> Projectiles { get; } = new();
    public List<StatOrb> Orbs { get; } = new();

    public Room(int gridX, int gridY, RoomType type = RoomType.Normal)
    {
        GridX = gridX;
        GridY = gridY;
        Type = type;
        IsCleared = type is RoomType.Start or RoomType.Treasure;
    }

    public override string ToString() => $"Room({GridX}, {GridY}) [{Type}]";
}