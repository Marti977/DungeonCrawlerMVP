namespace DungeonCrawlerMVP.Items;

public enum ItemType
{
    Passive,
    Active
}

public record ItemModifier(
    string Key,
    string DisplayName,
    ItemType Type,
    float SpeedBonusPerStack = 0f,
    float DamageBonusPerStack = 0f,
    float RadiusBonusPerStack = 0f,
    int ExtraProjectilesPerStack = 0,
    int BaseKillCharge = 0
);

public class AcquiredItem
{
    public ItemModifier Definition { get; }
    public int Stacks { get; set; }

    public AcquiredItem(ItemModifier definition, int stacks = 1)
    {
        Definition = definition;
        Stacks = stacks;
    }

    public float EffectiveSpeedMultiplier => 1.0f + Definition.SpeedBonusPerStack * Stacks;
    public float EffectiveDamageMultiplier => 1.0f + Definition.DamageBonusPerStack * Stacks;
    public float EffectiveRadiusMultiplier => 1.0f + Definition.RadiusBonusPerStack * Stacks;
    public int EffectiveProjectileCount => 1 + Definition.ExtraProjectilesPerStack * Stacks;

    // Stacks 1..4 reduce cooldown: 4 -> 3 -> 2 -> 1 kill
    public int EffectiveKillCharge => Definition.BaseKillCharge > 0
        ? Math.Max(1, Definition.BaseKillCharge - (Stacks - 1))
        : 0;

    // Stacks 5+ increase enemies eaten per activation: 1 -> 2 -> 3...
    public int EffectiveYoshiTargets => Definition.BaseKillCharge > 0
        ? 1 + Math.Max(0, Stacks - Definition.BaseKillCharge)
        : 0;
}