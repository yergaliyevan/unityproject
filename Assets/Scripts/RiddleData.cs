using UnityEngine;

// riddle: the customer describes the bouquet, any allowed flower is ok
// (Create > Bloom Shop > Riddle)
[CreateAssetMenu(fileName = "Riddle", menuName = "Bloom Shop/Riddle")]
public class RiddleData : ScriptableObject
{
    [TextArea] public string text = "Something red to say I love you";
    public FlowerType[] allowed = { FlowerType.Rose };
}
