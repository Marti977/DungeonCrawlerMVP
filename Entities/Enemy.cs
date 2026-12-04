using System.Numerics;

namespace DungeonCrawlerMVP.Entities;

public class Enemy
{
    public Vector2 Position { get; set; }
    public float Radius { get; set; }
    public float Speed { get; set; }
    public float Health { get; set; }
    public float Damage { get; set; }
    public bool IsBoss { get; set; }

    public Enemy(
        Vector2 position,
        float radius = 16f,
        float speed = 110f,
        float health = 30f,
        float damage = 10f,
        bool isBoss = false)
    {
        Position = position;
        Radius = radius;
        Speed = speed;
        Health = health;
        Damage = damage;
        IsBoss = isBoss;
    }
}