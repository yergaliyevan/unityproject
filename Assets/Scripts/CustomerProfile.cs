using UnityEngine;

// type of customer: picture and how they behave
[System.Serializable]
public class CustomerProfile
{
    public string name = "Customer";
    public Sprite sprite;
    public float patienceMultiplier = 1f; // less than 1 = in a hurry
    public float rewardMultiplier = 1f;   // more than 1 = pays more
    public int extraFlowers = 0;          // wants bigger bouquets
    public int minLocation = 0;           // 1 = comes only from Arbat
}
