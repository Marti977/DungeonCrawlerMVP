using System.Numerics;
using DungeonCrawlerMVP.Items;

namespace DungeonCrawlerMVP.Entities;

public class Player
{
    public const string YoshiKey = "yoshi";

    public Vector2 Position { get; set; }
    public float Radius { get; } = 18f;

    // Base stats
    public float BaseSpeed { get; } = 250f;
    public float BaseFireCooldown { get; } = 0.25f;
    public float BaseProjectileSpeed { get; } = 500f;
    public float BaseDamage { get; } = 10f;
    public float BaseProjectileRadius { get; } = 6f;
    public float BaseDropChance { get; } = 0.05f;

    // Health & stackable orb modifiers
    public int MaxHealth { get; set; } = 100;
    public int Health { get; set; } = 100;
    public float BonusMoveSpeed { get; private set; }
    public float FireRateMultiplier { get; private set; } = 1.0f;
    public float BonusProjectileSpeed { get; private set; }
    public float BonusLuck { get; private set; }

    // HashMap mapping item keys to stacked AcquiredItem entries in O(1) average time
    public Dictionary<string, AcquiredItem> AcquiredItems { get; } = new();

    public int YoshiCharge { get; private set; }
    public int YoshiMaxCharge => AcquiredItems.TryGetValue(YoshiKey, out var item) ? item.EffectiveKillCharge : 0;
    public int YoshiMaxTargets => AcquiredItems.TryGetValue(YoshiKey, out var item) ? item.EffectiveYoshiTargets : 0;
    public bool CanUseYoshi => AcquiredItems.TryGetValue(YoshiKey, out var item) && YoshiCharge >= item.EffectiveKillCharge;

    public Player(Vector2 startPosition)
    {
        Position = startPosition;
    }

    public void CollectItem(ItemModifier item)
    {
        if (AcquiredItems.TryGetValue(item.Key, out var existing))
        {
            existing.Stacks++;
        }
        else
        {
            AcquiredItems[item.Key] = new AcquiredItem(item, stacks: 1);
        }

        if (item.Key == YoshiKey)
        {
            YoshiCharge = AcquiredItems[YoshiKey].EffectiveKillCharge;
        }
    }

    public bool HasItem(string key) => AcquiredItems.ContainsKey(key);

    public int GetItemStacks(string key) =>
        AcquiredItems.TryGetValue(key, out var item) ? item.Stacks : 0;

    public void ApplyOrb(OrbType type)
    {
        switch (type)
        {
            case OrbType.MoveSpeed:
                BonusMoveSpeed += 25f;
                break;
            case OrbType.FireRate:
                FireRateMultiplier += 0.15f;
                break;
            case OrbType.Health:
                MaxHealth += 20;
                Health = Math.Min(MaxHealth, Health + 20);
                break;
            case OrbType.Luck:
                BonusLuck += 0.10f;
                break;
            case OrbType.ProjectileSpeed:
                BonusProjectileSpeed += 65f;
                break;
        }
    }

    public float GetMoveSpeed()
    {
        float speed = BaseSpeed + BonusMoveSpeed;
        foreach (var item in AcquiredItems.Values)
            speed *= item.EffectiveSpeedMultiplier;
        return speed;
    }

    public float GetFireCooldown() =>
        Math.Max(0.07f, BaseFireCooldown / FireRateMultiplier);

    public float GetProjectileSpeed() =>
        BaseProjectileSpeed + BonusProjectileSpeed;

    public float GetDropChance() =>
        Math.Min(0.90f, BaseDropChance + BonusLuck);

    public float GetProjectileDamage()
    {
        float damage = BaseDamage;
        foreach (var item in AcquiredItems.Values)
            damage *= item.EffectiveDamageMultiplier;
        return damage;
    }

    public float GetProjectileRadius()
    {
        float radius = BaseProjectileRadius;
        foreach (var item in AcquiredItems.Values)
            radius *= item.EffectiveRadiusMultiplier;
        return radius;
    }

    public int GetProjectileCount()
    {
        int count = 1;
        foreach (var item in AcquiredItems.Values)
            count = Math.Max(count, item.EffectiveProjectileCount);
        return count;
    }

    public void OnEnemyKilled()
    {
        if (AcquiredItems.TryGetValue(YoshiKey, out var yoshi) && YoshiCharge < yoshi.EffectiveKillCharge)
            YoshiCharge++;
    }

    public bool TryEatEnemies(List<Enemy> enemies, out List<Vector2> eatenPositions)
    {
        eatenPositions = new List<Vector2>();
        if (!AcquiredItems.TryGetValue(YoshiKey, out var yoshi) || YoshiCharge < yoshi.EffectiveKillCharge)
            return false;

        const float eatRange = 120f;
        int maxTargets = yoshi.EffectiveYoshiTargets;

        var targets = enemies
            .Where(e => !e.IsBoss)
            .Select(e => (Enemy: e, Dist: Vector2.Distance(Position, e.Position)))
            .Where(x => x.Dist <= eatRange)
            .OrderBy(x => x.Dist)
            .Take(maxTargets)
            .Select(x => x.Enemy)
            .ToList();

        if (targets.Count == 0)
            return false;

        foreach (var target in targets)
        {
            eatenPositions.Add(target.Position);
            enemies.Remove(target);
        }

        YoshiCharge = 0;
        return true;
    }
}