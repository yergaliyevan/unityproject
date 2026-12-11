using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel between days: buy upgrades, new flowers and move to a better location
public class UpgradeShop : MonoBehaviour
{
    // row order: 0 patience, 1 tips, 2 sunflower, 3 lily, 4 peony, 5 move
    private const int RowCount = 6;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text[] rowLabels = new TMP_Text[RowCount];
    [SerializeField] private Button[] rowButtons = new Button[RowCount];
    [SerializeField] private ShopManager shop;
    [SerializeField] private MapScreen map;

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

    // Buy button of a row: OnClick -> UpgradeShop.Buy, value = row number
    public void Buy(int row)
    {
        if (row == 5)
        {
            map.Open(); // locations are bought and visited on the map
            return;
        }
        if (!GetOffer(row, out _, out int cost) || Data.coins < cost) return;

        Data.coins -= cost;
        switch (row)
        {
            case 0: Data.patienceLevel++; break;
            case 1: Data.tipsLevel++; break;
            case 2:
            case 3:
            case 4: Data.unlockedFlowers.Add(Upgrades.UnlockableFlowers[row - 2].ToString()); break;
        }
        SaveSystem.Save();
        shop.ApplySave();   // new background / new flower buttons right away
        Refresh();
    }

    private void Refresh()
    {
        coinsText.text = $"Coins: {Data.coins}";
        for (int row = 0; row < RowCount; row++)
        {
            bool available = GetOffer(row, out string title, out int cost);
            if (row == 5)
            {
                rowLabels[row].text = title;
                rowButtons[row].interactable = true;
                continue;
            }
            rowLabels[row].text = available ? $"{title} - {cost}" : $"{title} - done";
            rowButtons[row].interactable = available && Data.coins >= cost;
        }
    }

    // What a row sells now. Returns false if it is already bought / maxed.
    private bool GetOffer(int row, out string title, out int cost)
    {
        cost = 0;
        switch (row)
        {
            case 0:
                title = $"Comfy bench {Data.patienceLevel}/{Upgrades.MaxPatienceLevel} (+patience)";
                if (Data.patienceLevel >= Upgrades.MaxPatienceLevel) return false;
                cost = Upgrades.PatienceCost(Data.patienceLevel);
                return true;
            case 1:
                title = $"Pretty showcase {Data.tipsLevel}/{Upgrades.MaxTipsLevel} (+25% pay)";
                if (Data.tipsLevel >= Upgrades.MaxTipsLevel) return false;
                cost = Upgrades.TipsCost(Data.tipsLevel);
                return true;
            case 2:
            case 3:
            case 4:
                FlowerType flower = Upgrades.UnlockableFlowers[row - 2];
                title = $"New flower: {flower}";
                if (Upgrades.IsUnlocked(flower)) return false;
                cost = Upgrades.FlowerCosts[row - 2];
                return true;
            default:
                title = "Locations: open the map";
                return true;
        }
    }
}
