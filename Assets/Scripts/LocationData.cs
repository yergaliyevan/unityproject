using UnityEngine;

// One shop location (Green Bazaar, Arbat, Dostyk). Create: Assets > Create > Bloom Shop > Location
[CreateAssetMenu(fileName = "Location", menuName = "Bloom Shop/Location")]
public class LocationData : ScriptableObject
{
    public string displayName = "Green Bazaar";
    public Sprite background;
    public int moveCost = 0;              // coins needed to move here
    public float priceMultiplier = 1f;    // orders pay more in better locations
}
