using System.Numerics;
using Raylib_cs;

namespace DungeonCrawlerMVP.Entities;

public enum OrbType
{
    MoveSpeed,
    FireRate,
    Health,
    Luck,
    ProjectileSpeed
}

public class StatOrb
{
    public Vector2 Position { get; }
    public OrbType Type { get; }
    public float Radius { get; } = 9f;

    public StatOrb(Vector2 position, OrbType type)
    {
        Position = position;
        Type = type;
    }

    public Color GetColor() => Type switch
    {
        OrbType.MoveSpeed => Color.SkyBlue,
        OrbType.FireRate => Color.Red,
        OrbType.Health => Color.Green,
        OrbType.Luck => Color.Gold,
        OrbType.ProjectileSpeed => Color.White,
        _ => Color.Black
    };

    public string GetPickupLabel() => Type switch
    {
        OrbType.MoveSpeed => "+Move Speed",
        OrbType.FireRate => "+Fire Rate",
        OrbType.Health => "+20 Max HP",
        OrbType.Luck => "+10% Luck",
        OrbType.ProjectileSpeed => "+Shot Speed",
        _ => "+Stat"
    };
}