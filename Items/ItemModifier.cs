namespace DungeonCrawlerMVP.Items;

public record ItemModifier(
    string Key,
    string DisplayName,
    float SpeedMultiplier = 1.0f,
    float DamageMultiplier = 1.0f,
    float RadiusMultiplier = 1.0f,
    int ProjectileCount = 1,
    bool IsActiveItem = false,
    int MaxKillCharge = 0
);