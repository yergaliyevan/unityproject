using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// all flower types (same order as the icons in "Flower Icons")
public enum FlowerType { Rose, Tulip, Daisy, Sunflower, Lily, Peony }

// main script of the shop: day timer, customers, bouquet and money
public class ShopManager : MonoBehaviour
{
    [Header("Location")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private LocationData[] locations;     // 0 Green Bazaar, 1 Arbat, 2 Dostyk

    [Header("Customers")]
    [SerializeField] private CustomerSlot[] slots;         // 3 places at the counter
    [SerializeField] private CustomerProfile[] customers;
    [SerializeField] private float customerInterval = 8f;  // seconds between customers
    [SerializeField] private float customerIntervalDropPerDay = 0.3f;
    [SerializeField] private float minCustomerInterval = 5f;
    [SerializeField] private float groupChance = 0.35f;    // from day 2: chance that two customers come together

    [Header("Bouquet on the counter")]
    [SerializeField] private Transform bouquetIconsParent;
    [SerializeField] private int maxBouquetSize = 6;

    [Header("Flowers")]
    [SerializeField] private Sprite[] flowerIcons;
    [SerializeField] private GameObject[] flowerButtons;
    [SerializeField] private float bouquetIconSize = 110f;
    [SerializeField] private Image iconPrefab;             // FlowerIcon prefab

    [Header("Riddles")]
    [SerializeField] private RiddleData[] riddles;

    [Header("Wrapping (from Arbat)")]
    [SerializeField] private GameObject wrapPanel;
    [SerializeField] private Sprite[] wrapIcons;           // Kraft, Pink, White
    [SerializeField] private float wrapChance = 0.5f;
    [SerializeField] private int wrapBonus = 5;

    [Header("HUD")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text ratingText;

    [Header("Day summary")]
    [SerializeField] private GameObject summaryPanel;
    [SerializeField] private TMP_Text summaryTitle;
    [SerializeField] private TMP_Text summaryStats;

    [Header("Balance")]
    [SerializeField] private float dayLengthSeconds = 90f;
    [SerializeField] private float patienceBase = 10f;         // every customer waits this long
    [SerializeField] private float patiencePerFlower = 3.5f;   // plus this for each flower
    [SerializeField] private float patienceDropPerDay = 0.03f; // 3% less patience every day
    [SerializeField] private float maxPatienceDrop = 0.25f;    // but not more than 25%
    [SerializeField] private int minFlowers = 2;
    [SerializeField] private int maxFlowers = 4;               // +1 every 3 days
    [SerializeField] private int baseReward = 8;
    [SerializeField] private int rewardPerFlower = 3;
    [SerializeField] private int maxTip = 10;
    [SerializeField] private float riddleChance = 0.35f;       // from day 2
    [SerializeField] private float riddlePatienceBonus = 1.4f;
    [SerializeField] private float riddleRewardBonus = 1.3f;
    [SerializeField] private float ratingForCorrect = 0.2f;
    [SerializeField] private float ratingForMiss = 0.4f;

    [Header("Scenes")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Cheat for testing (M = +500 coins)")]
    [SerializeField] private InputActionReference cheatAction;
    [SerializeField] private bool allowCheatsInBuild = false;

    // the middle place is used first, then left, then right
    private int[] slotOrder = { 1, 0, 2 };

    private SaveData data;
    private List<FlowerType> bouquet = new List<FlowerType>();
    private WrapType bouquetWrap = WrapType.None;
    private float dayTimeLeft;
    private float spawnTimer;
    private bool isOpen;

    // stats of the current day
    private int dayServed;
    private int dayMissed;
    private int dayEarned;

    private void Awake()
    {
        data = SaveSystem.Data;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        ApplySave();
        StartDay();
    }

    private void OnEnable()
    {
        if (cheatAction != null)
        {
            cheatAction.action.performed += OnCheat;
            cheatAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (cheatAction != null)
        {
            cheatAction.action.performed -= OnCheat;
            cheatAction.action.Disable();
        }
    }

    // M key: +500 coins (always in the editor, in a build only if the checkbox is on)
    private void OnCheat(InputAction.CallbackContext context)
    {
        if (Application.isEditor || allowCheatsInBuild)
        {
            data.coins += 500;
            SaveSystem.Save();
        }
    }

    private void Update()
    {
        UpdateHud();
        if (!isOpen) return;

        dayTimeLeft -= Time.deltaTime;
        if (dayTimeLeft <= 0f)
        {
            EndDay();
            return;
        }

        // if nobody is at the counter, the next customer comes faster
        spawnTimer -= Time.deltaTime;
        if (CustomersAtCounter() == 0 && spawnTimer > 1f) spawnTimer = 1f;
        if (spawnTimer <= 0f)
        {
            SpawnCustomer();

            // sometimes a second customer comes at the same time
            if (data.day >= 2 && Random.value < groupChance) SpawnCustomer();

            spawnTimer = GetSpawnInterval();
        }

        // customers lose patience
        foreach (CustomerSlot slot in slots)
        {
            bool timeIsUp = slot.Tick(Time.deltaTime);
            if (timeIsUp) CustomerLeft(slot, "Too slow...");
        }
    }

    // shows the background of the current location and the bought flowers
    public void ApplySave()
    {
        backgroundImage.sprite = GetCurrentLocation().background;
        wrapPanel.SetActive(data.location >= 1);

        for (int i = 0; i < flowerButtons.Length; i++)
        {
            flowerButtons[i].SetActive(Upgrades.IsUnlocked((FlowerType)i));
        }
    }

    public int GetLocationCount()
    {
        return locations.Length;
    }

    public LocationData GetLocation(int index)
    {
        return locations[index];
    }

    private LocationData GetCurrentLocation()
    {
        return locations[data.location];
    }

    // ---------- day ----------

    private void StartDay()
    {
        dayServed = 0;
        dayMissed = 0;
        dayEarned = 0;
        dayTimeLeft = dayLengthSeconds;
        spawnTimer = 0.5f;
        isOpen = true;
        foreach (CustomerSlot slot in slots) slot.Clear();
        ClearBouquet();
    }

    private void EndDay()
    {
        isOpen = false;
        foreach (CustomerSlot slot in slots) slot.Clear();
        ClearBouquet();
        SaveSystem.Save();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySuccess();

        summaryTitle.text = "Day " + data.day + " complete";
        summaryStats.text = "Served: " + dayServed + "\n"
                          + "Missed: " + dayMissed + "\n"
                          + "Earned: " + dayEarned + " coins\n"
                          + "Rating: " + data.rating.ToString("0.0") + " / 5";
        summaryPanel.SetActive(true);
    }

    // "Next day" button
    public void NextDay()
    {
        data.day++;
        SaveSystem.Save();
        summaryPanel.SetActive(false);
        StartDay();
    }

    // "Main menu" button
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SaveSystem.Save();
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---------- buttons ----------

    // flower button, number: 0 Rose, 1 Tulip, 2 Daisy, 3 Sunflower, 4 Lily, 5 Peony
    public void AddFlower(int type)
    {
        if (!isOpen || bouquet.Count >= maxBouquetSize) return;
        bouquet.Add((FlowerType)type);
        ShowBouquet();
    }

    // paper button, number: 1 Kraft, 2 Pink, 3 White
    public void SelectWrap(int wrap)
    {
        if (!isOpen || data.location < 1) return;

        // clicking the same paper again takes it off
        if (bouquetWrap == (WrapType)wrap) bouquetWrap = WrapType.None;
        else bouquetWrap = (WrapType)wrap;
        ShowBouquet();
    }

    // "Clear" button
    public void ClearBouquet()
    {
        bouquet.Clear();
        bouquetWrap = WrapType.None;
        ShowBouquet();
    }

    private void ShowBouquet()
    {
        UiIcons.Show(bouquetIconsParent, iconPrefab, bouquet, flowerIcons, bouquetIconSize, GetWrapIcon(bouquetWrap));
    }

    private Sprite GetWrapIcon(WrapType wrap)
    {
        if (wrap == WrapType.None) return null;
        return wrapIcons[(int)wrap - 1];
    }

    // click on a customer: give them the bouquet
    public void ServeCustomer(int slotIndex)
    {
        if (!isOpen || bouquet.Count == 0) return;
        CustomerSlot slot = slots[slotIndex];
        if (!slot.IsWaiting()) return;

        if (slot.GetOrder().Matches(bouquet, bouquetWrap))
        {
            int reward = GetReward(slot);
            data.coins += reward;
            dayEarned += reward;
            dayServed++;
            ChangeRating(ratingForCorrect);
            SaveSystem.Save();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySuccess();
                AudioManager.Instance.PlayCoin();
            }
            slot.Leave("Thank you!\n<b>+" + reward + "</b>");
        }
        else
        {
            CustomerLeft(slot, "That's not\nwhat I asked!");
        }
        ClearBouquet();
    }

    private int GetReward(CustomerSlot slot)
    {
        Order order = slot.GetOrder();

        float money = baseReward + rewardPerFlower * order.GetFlowerCount();
        money += Mathf.CeilToInt(slot.GetPatiencePercent() * maxTip);   // faster = bigger tip
        if (order.wrap != WrapType.None) money += wrapBonus;

        money *= GetCurrentLocation().priceMultiplier;
        money *= 1f + data.tipsLevel * Upgrades.TipsPerLevel;            // "Pretty showcase" upgrade
        money *= slot.GetProfile().rewardMultiplier;
        if (order.riddle != null) money *= riddleRewardBonus;

        return Mathf.RoundToInt(money);
    }

    // ---------- customers ----------

    private void SpawnCustomer()
    {
        for (int i = 0; i < GetOpenPlaces(); i++)
        {
            CustomerSlot slot = slots[slotOrder[i]];
            if (!slot.IsEmpty()) continue;

            CustomerProfile profile = PickCustomer();
            if (profile == null) return;
            Order order = CreateOrder(profile);

            float patience = GetPatience(order.GetFlowerCount()) * profile.patienceMultiplier;
            if (order.riddle != null) patience *= riddlePatienceBonus;

            slot.Arrive(profile, order, patience, flowerIcons, GetWrapIcon(order.wrap));
            return;
        }
    }

    // day 1: one customer at a time, days 2-3: two, then three
    private int GetOpenPlaces()
    {
        if (data.day == 1) return 1;
        if (data.day <= 3) return 2;
        return 3;
    }

    private float GetSpawnInterval()
    {
        float interval = customerInterval - (data.day - 1) * customerIntervalDropPerDay;
        interval = Mathf.Max(interval, minCustomerInterval);
        return interval * Random.Range(0.7f, 1.3f);   // a bit random, so it's not always the same
    }

    // bigger orders give more time, later days give a bit less
    private float GetPatience(int flowerCount)
    {
        float drop = (data.day - 1) * patienceDropPerDay;
        if (drop > maxPatienceDrop) drop = maxPatienceDrop;

        float patience = (patienceBase + patiencePerFlower * flowerCount) * (1f - drop);
        return patience + data.patienceLevel * Upgrades.PatiencePerLevel;   // "Comfy bench" upgrade
    }

    // random customer who can come to this location and is not at the counter yet
    private CustomerProfile PickCustomer()
    {
        List<CustomerProfile> candidates = new List<CustomerProfile>();
        foreach (CustomerProfile profile in customers)
        {
            if (profile.minLocation <= data.location && !IsAtCounter(profile))
            {
                candidates.Add(profile);
            }
        }

        if (candidates.Count == 0) return null;
        return candidates[Random.Range(0, candidates.Count)];
    }

    private bool IsAtCounter(CustomerProfile profile)
    {
        foreach (CustomerSlot slot in slots)
        {
            if (slot.GetProfile() == profile) return true;
        }
        return false;
    }

    private Order CreateOrder(CustomerProfile profile)
    {
        Order order = new Order();

        // from Arbat some customers want wrapping paper
        if (data.location >= 1 && Random.value < wrapChance)
        {
            order.wrap = (WrapType)Random.Range(1, 4);   // 1 Kraft, 2 Pink, 3 White
        }

        // number of flowers: more every 3 days, some customers want more
        int max = maxFlowers + (data.day - 1) / 3 + profile.extraFlowers;
        if (max > maxBouquetSize) max = maxBouquetSize;
        int min = minFlowers + profile.extraFlowers;
        if (min > max) min = max;
        int count = Random.Range(min, max + 1);

        // from day 2 some customers tell a riddle instead of showing flowers
        if (data.day >= 2 && Random.value < riddleChance)
        {
            RiddleData riddle = PickRiddle();
            if (riddle != null)
            {
                order.riddle = riddle;
                order.count = Mathf.Min(count, 4);
                return order;
            }
        }

        for (int i = 0; i < count; i++)
        {
            order.flowers.Add(RandomUnlockedFlower());
        }
        order.flowers.Sort();   // same flowers stand together in the bubble
        return order;
    }

    private FlowerType RandomUnlockedFlower()
    {
        List<FlowerType> unlocked = new List<FlowerType>();
        for (int i = 0; i < flowerIcons.Length; i++)
        {
            if (Upgrades.IsUnlocked((FlowerType)i)) unlocked.Add((FlowerType)i);
        }
        return unlocked[Random.Range(0, unlocked.Count)];
    }

    // only riddles the player can solve with the flowers they have
    private RiddleData PickRiddle()
    {
        List<RiddleData> possible = new List<RiddleData>();
        foreach (RiddleData riddle in riddles)
        {
            bool canSolve = true;
            foreach (FlowerType flower in riddle.allowed)
            {
                if (!Upgrades.IsUnlocked(flower)) canSolve = false;
            }
            if (canSolve) possible.Add(riddle);
        }

        if (possible.Count == 0) return null;
        return possible[Random.Range(0, possible.Count)];
    }

    private void CustomerLeft(CustomerSlot slot, string reaction)
    {
        dayMissed++;
        ChangeRating(-ratingForMiss);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
        slot.Leave(reaction);
    }

    // rating is from 0 to 5 stars
    private void ChangeRating(float amount)
    {
        data.rating = Mathf.Clamp(data.rating + amount, 0f, 5f);
    }

    private int CustomersAtCounter()
    {
        int count = 0;
        foreach (CustomerSlot slot in slots)
        {
            if (!slot.IsEmpty()) count++;
        }
        return count;
    }

    private void UpdateHud()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, dayTimeLeft));
        coinsText.text = data.coins.ToString();
        dayText.text = "Day " + data.day;
        ratingText.text = data.rating.ToString("0.0");
        timerText.text = seconds / 60 + ":" + (seconds % 60).ToString("00");
    }
}
