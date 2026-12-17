// prices and effects of the upgrades
public static class Upgrades
{
    public const int MaxPatienceLevel = 3;
    public const float PatiencePerLevel = 1.5f;  // +1.5 seconds of patience per level
    public const int MaxTipsLevel = 2;
    public const float TipsPerLevel = 0.25f;     // +25% money per level

    // Rose, Tulip and Daisy are free, these must be bought
    public static FlowerType[] UnlockableFlowers = { FlowerType.Sunflower, FlowerType.Lily, FlowerType.Peony };
    public static int[] FlowerCosts = { 150, 250, 400 };

    public static int PatienceCost(int level)
    {
        return 100 * (level + 1);
    }

    public static int TipsCost(int level)
    {
        return 150 * (level + 1);
    }

    public static bool IsUnlocked(FlowerType flower)
    {
        if (flower == FlowerType.Rose || flower == FlowerType.Tulip || flower == FlowerType.Daisy) return true;
        return SaveSystem.Data.unlockedFlowers.Contains(flower.ToString());
    }
}
