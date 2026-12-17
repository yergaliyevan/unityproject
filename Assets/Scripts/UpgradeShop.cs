using TMPro;
using UnityEngine;
using UnityEngine.UI;

// shop panel: upgrades, new flowers and the map
// rows: 0 bench, 1 showcase, 2 sunflower, 3 lily, 4 peony, 5 map
public class UpgradeShop : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text[] rowLabels;
    [SerializeField] private Button[] rowButtons;
    [SerializeField] private ShopManager shop;
    [SerializeField] private MapScreen map;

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

    // row button, number = row
    public void Buy(int row)
    {
        if (row == 5)
        {
            map.Open();
            return;
        }

        int cost = GetCost(row);
        if (cost < 0 || data.coins < cost) return;

        data.coins -= cost;
        if (row == 0) data.patienceLevel++;
        if (row == 1) data.tipsLevel++;
        if (row >= 2 && row <= 4) data.unlockedFlowers.Add(Upgrades.UnlockableFlowers[row - 2].ToString());

        SaveSystem.Save();
        shop.ApplySave();   // show new flower buttons right away
        Refresh();
    }

    private void Refresh()
    {
        coinsText.text = "Coins: " + data.coins;

        for (int row = 0; row < rowLabels.Length; row++)
        {
            int cost = GetCost(row);
            if (row == 5)
            {
                rowLabels[row].text = GetTitle(row);
                rowButtons[row].interactable = true;
            }
            else if (cost < 0)
            {
                rowLabels[row].text = GetTitle(row) + " - done";
                rowButtons[row].interactable = false;
            }
            else
            {
                rowLabels[row].text = GetTitle(row) + " - " + cost;
                rowButtons[row].interactable = data.coins >= cost;
            }
        }
    }

    // price of a row, -1 if it is already bought
    private int GetCost(int row)
    {
        if (row == 0)
        {
            if (data.patienceLevel >= Upgrades.MaxPatienceLevel) return -1;
            return Upgrades.PatienceCost(data.patienceLevel);
        }
        if (row == 1)
        {
            if (data.tipsLevel >= Upgrades.MaxTipsLevel) return -1;
            return Upgrades.TipsCost(data.tipsLevel);
        }
        if (row >= 2 && row <= 4)
        {
            if (Upgrades.IsUnlocked(Upgrades.UnlockableFlowers[row - 2])) return -1;
            return Upgrades.FlowerCosts[row - 2];
        }
        return 0;
    }

    private string GetTitle(int row)
    {
        if (row == 0) return "Comfy bench " + data.patienceLevel + "/" + Upgrades.MaxPatienceLevel + " (+patience)";
        if (row == 1) return "Pretty showcase " + data.tipsLevel + "/" + Upgrades.MaxTipsLevel + " (+25% pay)";
        if (row >= 2 && row <= 4) return "New flower: " + Upgrades.UnlockableFlowers[row - 2];
        return "Locations: open the map";
    }
}
