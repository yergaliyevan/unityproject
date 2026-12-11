using UnityEngine;

// A type of customer: picture + how they behave
[System.Serializable]
public class CustomerProfile
{
    public string name = "Customer";
    public Sprite sprite;
    public float patienceMultiplier = 1f; // < 1 = hurried
    public float rewardMultiplier = 1f;   // > 1 = pays more
    public int extraFlowers = 0;          // bigger orders
    public int minLocation = 0;           // 1 = appears from Arbat on
}
