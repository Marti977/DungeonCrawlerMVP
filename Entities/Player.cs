using System.Numerics;
using DungeonCrawlerMVP.Items;

namespace DungeonCrawlerMVP.Entities;

public class Player
{
    public const string YoshiKey = "yoshi";

    public Vector2 Position { get; set; }
    public float Radius { get; } = 18f;
    public float BaseSpeed { get; } = 250f;
    public float BaseDamage { get; } = 10f;
    public float BaseProjectileRadius { get; } = 6f;
    public int Health { get; set; } = 100;

    // HashMap mapping acquired item keys to stat/weapon modifiers in O(1) average time
    public Dictionary<string, ItemModifier> AcquiredItems { get; } = new();

    public int YoshiCharge { get; private set; }
    public int YoshiMaxCharge => AcquiredItems.TryGetValue(YoshiKey, out var item) ? item.MaxKillCharge : 0;
    public bool CanUseYoshi => AcquiredItems.TryGetValue(YoshiKey, out var item) && YoshiCharge >= item.MaxKillCharge;

    public Player(Vector2 startPosition)
    {
        Position = startPosition;
    }

    public void CollectItem(ItemModifier item)
    {
        AcquiredItems[item.Key] = item;

        if (item.Key == YoshiKey)
            YoshiCharge = item.MaxKillCharge;
    }

    public bool HasItem(string key) => AcquiredItems.ContainsKey(key);

    public float GetMoveSpeed()
    {
        float speed = BaseSpeed;
        foreach (var item in AcquiredItems.Values)
            speed *= item.SpeedMultiplier;
        return speed;
    }

    public float GetProjectileDamage()
    {
        float damage = BaseDamage;
        foreach (var item in AcquiredItems.Values)
            damage *= item.DamageMultiplier;
        return damage;
    }

    public float GetProjectileRadius()
    {
        float radius = BaseProjectileRadius;
        foreach (var item in AcquiredItems.Values)
            radius *= item.RadiusMultiplier;
        return radius;
    }

    public int GetProjectileCount()
    {
        int count = 1;
        foreach (var item in AcquiredItems.Values)
            count = Math.Max(count, item.ProjectileCount);
        return count;
    }

    public void OnEnemyKilled()
    {
        if (AcquiredItems.TryGetValue(YoshiKey, out var yoshi) && YoshiCharge < yoshi.MaxKillCharge)
            YoshiCharge++;
    }

    public bool TryEatEnemy(List<Enemy> enemies, out Vector2 eatenPos)
    {
        eatenPos = Vector2.Zero;
        if (!CanUseYoshi) return false;

        const float eatRange = 120f;
        Enemy? closest = null;
        float closestDist = eatRange;

        foreach (var enemy in enemies)
        {
            if (enemy.IsBoss) continue;

            float dist = Vector2.Distance(Position, enemy.Position);
            if (dist <= closestDist)
            {
                closestDist = dist;
                closest = enemy;
            }
        }

        if (closest is null) return false;

        eatenPos = closest.Position;
        enemies.Remove(closest);
        YoshiCharge = 0;
        return true;
    }
}