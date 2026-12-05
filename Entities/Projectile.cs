using System.Numerics;

namespace DungeonCrawlerMVP.Entities;

public class Projectile
{
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Radius { get; set; }
    public float Damage { get; set; }
    public bool IsEnemyProjectile { get; set; }

    public Projectile(
        Vector2 position,
        Vector2 velocity,
        float radius = 6f,
        float damage = 10f,
        bool isEnemyProjectile = false)
    {
        Position = position;
        Velocity = velocity;
        Radius = radius;
        Damage = damage;
        IsEnemyProjectile = isEnemyProjectile;
    }
}