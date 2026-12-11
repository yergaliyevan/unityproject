using System.Collections.Generic;

// Wrapping paper (available from Arbat on)
public enum WrapType { None, Kraft, Pink, White }

// A riddle: the customer describes the bouquet in words, any of the allowed flowers fit
public class Riddle
{
    public readonly string text;
    public readonly FlowerType[] allowed;

    public Riddle(string text, params FlowerType[] allowed)
    {
        this.text = text;
        this.allowed = allowed;
    }

    public static readonly Riddle[] All =
    {
        new Riddle("Something red to say I love you", FlowerType.Rose, FlowerType.Tulip),
        new Riddle("My grandma loves white flowers", FlowerType.Daisy, FlowerType.Lily),
        new Riddle("A little spring, like in the mountains", FlowerType.Tulip),
        new Riddle("Elegant flowers for my boss", FlowerType.Lily, FlowerType.Rose),
        new Riddle("Simple field flowers for a picnic", FlowerType.Daisy, FlowerType.Sunflower),
        new Riddle("I need to say sorry...", FlowerType.Rose),
        new Riddle("Bright and sunny, please!", FlowerType.Sunflower),
        new Riddle("Soft and pink, for a birthday", FlowerType.Peony),
    };
}

// What a customer wants: either exact flowers (shown as icons) or a riddle + number of flowers
public class Order
{
    public readonly List<FlowerType> flowers = new();
    public Riddle riddle;
    public int count;
    public WrapType wrap = WrapType.None;   // None = the customer doesn't care

    public bool IsRiddle => riddle != null;

    public bool Matches(List<FlowerType> bouquet, WrapType bouquetWrap)
    {
        if (wrap != WrapType.None && bouquetWrap != wrap) return false;

        if (IsRiddle)
        {
            if (bouquet.Count != count) return false;
            foreach (FlowerType flower in bouquet)
            {
                if (System.Array.IndexOf(riddle.allowed, flower) < 0) return false;
            }
            return true;
        }

        if (bouquet.Count != flowers.Count) return false;
        var sortedBouquet = new List<FlowerType>(bouquet);
        sortedBouquet.Sort();
        var sortedOrder = new List<FlowerType>(flowers);
        sortedOrder.Sort();
        for (int i = 0; i < sortedOrder.Count; i++)
        {
            if (sortedOrder[i] != sortedBouquet[i]) return false;
        }
        return true;
    }
}
