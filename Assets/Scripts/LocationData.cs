using UnityEngine;

// one shop location (Create > Bloom Shop > Location)
[CreateAssetMenu(fileName = "Location", menuName = "Bloom Shop/Location")]
public class LocationData : ScriptableObject
{
    public string displayName = "Green Bazaar";
    public Sprite background;
    public int moveCost = 0;              // price to move here
    public float priceMultiplier = 1f;    // customers pay more in better places
}
