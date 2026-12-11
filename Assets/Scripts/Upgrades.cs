// Prices and effects of everything that can be bought between days
public static class Upgrades
{
    public const int MaxPatienceLevel = 3;
    public const float PatiencePerLevel = 1.5f;  // seconds added per level
    public const int MaxTipsLevel = 2;
    public const float TipsPerLevel = 0.25f;     // +25% reward per level

    public static readonly FlowerType[] UnlockableFlowers = { FlowerType.Sunflower, FlowerType.Lily, FlowerType.Peony };
    public static readonly int[] FlowerCosts = { 150, 250, 400 };

    public static int PatienceCost(int level) => 100 * (level + 1);
    public static int TipsCost(int level) => 150 * (level + 1);

    // Rose, Tulip and Daisy are available from the start
    public static bool IsUnlocked(FlowerType flower)
    {
        return (int)flower < 3 || SaveSystem.Data.unlockedFlowers.Contains(flower.ToString());
    }
}
