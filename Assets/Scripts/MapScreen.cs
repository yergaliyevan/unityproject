using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Map of Almaty with all shop locations: buy the next one or go back to any bought one
public class MapScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private ShopManager shop;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private Image[] pictures;        // one card per location
    [SerializeField] private TMP_Text[] names;
    [SerializeField] private TMP_Text[] statuses;
    [SerializeField] private Button[] buttons;

    private SaveData Data => SaveSystem.Data;

    private void Start()
    {
        panel.SetActive(false);
    }

    public void Open()
    {
        panel.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        panel.SetActive(false);
    }

    // Card button: OnClick -> MapScreen.Choose, value = location number
    public void Choose(int index)
    {
        if (index <= Data.unlockedLocation)
        {
            Data.location = index;                 // already bought: just go there
        }
        else if (index == Data.unlockedLocation + 1 && Data.coins >= shop.GetLocation(index).moveCost)
        {
            Data.coins -= shop.GetLocation(index).moveCost;
            Data.unlockedLocation = index;         // buy the next location and move there
            Data.location = index;
        }
        else
        {
            return;
        }

        SaveSystem.Save();
        shop.ApplySave();
        Refresh();
    }

    private void Refresh()
    {
        coinsText.text = $"Coins: {Data.coins}";
        for (int i = 0; i < buttons.Length; i++)
        {
            bool exists = i < shop.LocationCount;
            buttons[i].transform.parent.gameObject.SetActive(exists);
            if (!exists) continue;

            LocationData location = shop.GetLocation(i);
            names[i].text = location.displayName;
            pictures[i].sprite = location.background;

            var label = buttons[i].GetComponentInChildren<TMP_Text>();
            if (i == Data.location)
            {
                statuses[i].text = "You are here";
                label.text = "Here";
                buttons[i].interactable = false;
            }
            else if (i <= Data.unlockedLocation)
            {
                statuses[i].text = "Your shop";
                label.text = "Go";
                buttons[i].interactable = true;
            }
            else if (i == Data.unlockedLocation + 1)
            {
                statuses[i].text = $"Price: {location.moveCost}";
                label.text = "Buy";
                buttons[i].interactable = Data.coins >= location.moveCost;
            }
            else
            {
                statuses[i].text = "Locked";
                label.text = "Locked";
                buttons[i].interactable = false;
            }
        }
    }
}
