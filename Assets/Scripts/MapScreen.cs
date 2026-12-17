using TMPro;
using UnityEngine;
using UnityEngine.UI;

// map of Almaty: buy the next location or go back to a bought one
public class MapScreen : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private ShopManager shop;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private Image[] pictures;        // one card for each location
    [SerializeField] private TMP_Text[] names;
    [SerializeField] private TMP_Text[] statuses;
    [SerializeField] private Button[] buttons;

    private SaveData data;

    public void Open()
    {
        data = SaveSystem.Data;
        panel.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        panel.SetActive(false);
    }

    // card button, number = location
    public void Choose(int index)
    {
        int price = shop.GetLocation(index).moveCost;

        if (index <= data.unlockedLocation)
        {
            data.location = index;   // already bought, just go there
        }
        else if (index == data.unlockedLocation + 1 && data.coins >= price)
        {
            data.coins -= price;     // buy the next location and go there
            data.unlockedLocation = index;
            data.location = index;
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
        coinsText.text = "Coins: " + data.coins;

        for (int i = 0; i < shop.GetLocationCount(); i++)
        {
            LocationData location = shop.GetLocation(i);
            names[i].text = location.displayName;
            pictures[i].sprite = location.background;
            TMP_Text buttonText = buttons[i].GetComponentInChildren<TMP_Text>();

            if (i == data.location)
            {
                statuses[i].text = "You are here";
                buttonText.text = "Here";
                buttons[i].interactable = false;
            }
            else if (i <= data.unlockedLocation)
            {
                statuses[i].text = "Your shop";
                buttonText.text = "Go";
                buttons[i].interactable = true;
            }
            else if (i == data.unlockedLocation + 1)
            {
                statuses[i].text = "Price: " + location.moveCost;
                buttonText.text = "Buy";
                buttons[i].interactable = data.coins >= location.moveCost;
            }
            else
            {
                statuses[i].text = "Locked";
                buttonText.text = "Locked";
                buttons[i].interactable = false;
            }
        }
    }
}
