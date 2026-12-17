using System.Collections.Generic;

// wrapping paper (from Arbat)
public enum WrapType { None, Kraft, Pink, White }

// what a customer wants: exact flowers (icons) or a riddle + number of flowers
public class Order
{
    public List<FlowerType> flowers = new List<FlowerType>();
    public RiddleData riddle;               // null = normal order with icons
    public int count;                       // number of flowers for a riddle
    public WrapType wrap = WrapType.None;   // None = any paper is ok

    public int GetFlowerCount()
    {
        if (riddle != null) return count;
        return flowers.Count;
    }

    // checks if the bouquet is what the customer asked for
    public bool Matches(List<FlowerType> bouquet, WrapType bouquetWrap)
    {
        if (wrap != WrapType.None && bouquetWrap != wrap) return false;
        if (bouquet.Count != GetFlowerCount()) return false;

        if (riddle != null)
        {
            // every flower must be one of the allowed flowers
            foreach (FlowerType flower in bouquet)
            {
                if (!IsAllowed(flower)) return false;
            }
            return true;
        }

        // the same flowers in any order
        foreach (FlowerType flower in flowers)
        {
            if (CountFlower(bouquet, flower) != CountFlower(flowers, flower)) return false;
        }
        return true;
    }

    private bool IsAllowed(FlowerType flower)
    {
        foreach (FlowerType allowed in riddle.allowed)
        {
            if (allowed == flower) return true;
        }
        return false;
    }

    private int CountFlower(List<FlowerType> list, FlowerType flower)
    {
        int result = 0;
        foreach (FlowerType f in list)
        {
            if (f == flower) result++;
        }
        return result;
    }
}
