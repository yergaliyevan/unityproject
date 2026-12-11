using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Flower types. Add new ones at the end of the list,
// and add their icons to "Flower Icons" in the same order.
public enum FlowerType { Rose, Tulip, Daisy, Sunflower, Lily, Peony }

// Shop day: several customers queue at the counter with orders (icons or riddles).
// The player builds a bouquet and clicks the customer who should get it.
public class ShopManager : MonoBehaviour
{
    [Header("Location")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private LocationData[] locations;     // 0 Green Bazaar, 1 Arbat, 2 Dostyk

    [Header("Customers")]
    [SerializeField] private CustomerSlot[] slots;         // places at the counter, left to right
    [SerializeField] private CustomerProfile[] customers;
    [SerializeField] private float customerInterval = 8f;      // seconds between new customers on day 1
    [SerializeField] private float customerIntervalDropPerDay = 0.3f;
    [SerializeField] private float minCustomerInterval = 5f;

    [Header("Bouquet on the counter")]
    [SerializeField] private Transform bouquetIconsParent;
    [SerializeField] private int maxBouquetSize = 6;

    [Header("Flowers")]
    [SerializeField] private Sprite[] flowerIcons;         // same order as FlowerType
    [SerializeField] private GameObject[] flowerButtons;   // same order as FlowerType; locked ones are hidden
    [SerializeField] private float bouquetIconSize = 110f;

    [Header("Wrapping (from Arbat on)")]
    [SerializeField] private GameObject wrapPanel;         // the three paper buttons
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
    [SerializeField] private float patienceBase = 10f;        // seconds every customer waits...
    [SerializeField] private float patiencePerFlower = 3.5f;  // ...plus time for each flower in the order
    [SerializeField] private float patienceDropPerDay = 0.03f; // customers get 3% less patient every day
    [SerializeField] private float maxPatienceDrop = 0.25f;   // but never more than 25% less
    [SerializeField] private int minFlowers = 2;
    [SerializeField] private int maxFlowers = 4;              // grows by 1 every 3 days
    [SerializeField] private int baseReward = 8;
    [SerializeField] private int rewardPerFlower = 3;
    [SerializeField] private int maxTip = 10;
    [SerializeField] private float riddleChance = 0.35f;      // from day 2 on
    [SerializeField] private float riddlePatienceBonus = 1.4f;
    [SerializeField] private float riddleRewardBonus = 1.3f;
    [SerializeField] private float ratingForCorrect = 0.2f;
    [SerializeField] private float ratingForMiss = 0.4f;

    [Header("Scenes")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Testing")]
    [Tooltip("M = +500 coins. Always works in the editor; tick this to make it work in a build too (e.g. for a demo).")]
    [SerializeField] private bool allowCheatsInBuild = false;

    // slot used first: the middle one, then left, then right
    private static readonly int[] SlotOrder = { 1, 0, 2 };

    private readonly List<FlowerType> bouquet = new();
    private WrapType bouquetWrap = WrapType.None;
    private float dayTimeLeft;
    private float spawnTimer;
    private bool isOpen;

    // stats of the current day
    private int dayServed;
    private int dayMissed;
    private int dayEarned;

    private SaveData Data => SaveSystem.Data;

    public int LocationCount => locations != null ? locations.Length : 0;

    public LocationData GetLocation(int index) => locations[index];

    private LocationData CurrentLocation =>
        LocationCount > 0 ? locations[Mathf.Clamp(Data.location, 0, LocationCount - 1)] : null;

    // bigger orders give more time; later days a bit less; the "Comfy bench" upgrade adds seconds
    private float PatienceFor(int flowerCount)
    {
        float dayFactor = 1f - Mathf.Min(maxPatienceDrop, (Data.day - 1) * patienceDropPerDay);
        return (patienceBase + patiencePerFlower * flowerCount) * dayFactor
               + Data.patienceLevel * Upgrades.PatiencePerLevel;
    }

    private float CurrentSpawnInterval =>
        Mathf.Max(minCustomerInterval, customerInterval - (Data.day - 1) * customerIntervalDropPerDay);

    private int CurrentMaxFlowers => Mathf.Min(maxFlowers + (Data.day - 1) / 3, maxBouquetSize);

    // day 1: one customer at a time, days 2-3: two, then three
    private bool WrappingAvailable => Data.location >= 1;

    private Sprite WrapIcon(WrapType wrap) =>
        wrap != WrapType.None && wrapIcons != null && wrapIcons.Length >= (int)wrap ? wrapIcons[(int)wrap - 1] : null;

    private int ActiveSlotCount => Mathf.Min(slots.Length, Data.day <= 1 ? 1 : Data.day <= 3 ? 2 : 3);

    private void Start()
    {
        Time.timeScale = 1f;
        ApplySave();
        if (summaryPanel != null) summaryPanel.SetActive(false);
        StartDay();
    }

    private void Update()
    {
        if ((Application.isEditor || allowCheatsInBuild) && CheatPressed())
        {
            Data.coins += 500;                  // quick money for testing and the defense
            SaveSystem.Save();
            Debug.Log("Cheat (M): +500 coins");
        }
        UpdateHud();
        if (!isOpen) return;

        dayTimeLeft -= Time.deltaTime;
        if (dayTimeLeft <= 0f)
        {
            EndDay();
            return;
        }

        // new customers come regularly; nobody at the counter -> next one comes quickly
        spawnTimer -= Time.deltaTime;
        if (WaitingCount() == 0) spawnTimer = Mathf.Min(spawnTimer, 1f);
        if (spawnTimer <= 0f)
        {
            TrySpawnCustomer();
            spawnTimer = CurrentSpawnInterval;
        }

        foreach (CustomerSlot slot in slots)
        {
            if (slot.Tick(Time.deltaTime))
            {
                CustomerLeft(slot, "Too slow...");
            }
        }
    }

    // Shows the current location and the bought flowers (called on start and after buying)
    public void ApplySave()
    {
        if (backgroundImage != null && CurrentLocation != null && CurrentLocation.background != null)
        {
            backgroundImage.sprite = CurrentLocation.background;
        }

        if (wrapPanel != null) wrapPanel.SetActive(WrappingAvailable);

        if (flowerButtons != null)
        {
            for (int i = 0; i < flowerButtons.Length; i++)
            {
                if (flowerButtons[i] != null) flowerButtons[i].SetActive(Upgrades.IsUnlocked((FlowerType)i));
            }
        }
    }

    // ---------- day cycle ----------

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
        PlaySound(a => a.PlaySuccess());

        if (summaryPanel != null)
        {
            summaryTitle.text = $"Day {Data.day} complete";
            summaryStats.text =
                $"Served: {dayServed}\n" +
                $"Missed: {dayMissed}\n" +
                $"Earned: {dayEarned} coins\n" +
                $"Rating: {Data.rating:0.0} / 5";
            summaryPanel.SetActive(true);
        }
    }

    // "Next day" button on the summary panel
    public void NextDay()
    {
        Data.day++;
        SaveSystem.Save();
        summaryPanel.SetActive(false);
        StartDay();
    }

    // "Main menu" button on the summary panel
    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SaveSystem.Save();
        SceneManager.LoadScene(mainMenuScene);
    }

    // ---------- player actions ----------

    // Flower button: OnClick -> ShopManager.AddFlower, value = flower number (0 = Rose ...)
    public void AddFlower(int type)
    {
        if (!isOpen || bouquet.Count >= maxBouquetSize) return;
        bouquet.Add((FlowerType)type);
        ShowBouquet();
    }

    // Paper button: OnClick -> ShopManager.SelectWrap, value 1 = Kraft, 2 = Pink, 3 = White.
    // Clicking the same paper again removes it.
    public void SelectWrap(int wrap)
    {
        if (!isOpen || !WrappingAvailable) return;
        bouquetWrap = bouquetWrap == (WrapType)wrap ? WrapType.None : (WrapType)wrap;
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
        UiIcons.Show(bouquetIconsParent, bouquet, flowerIcons, bouquetIconSize, WrapIcon(bouquetWrap));
    }

    // Click on a customer (or their bubble): give them the bouquet
    public void ServeCustomer(int slotIndex)
    {
        if (!isOpen || bouquet.Count == 0) return;
        CustomerSlot slot = slots[slotIndex];
        if (!slot.IsWaiting) return;

        if (slot.Order.Matches(bouquet, bouquetWrap))
        {
            int flowerCount = slot.Order.IsRiddle ? slot.Order.count : slot.Order.flowers.Count;
            int tip = Mathf.CeilToInt(slot.Patience01 * maxTip); // faster = bigger tip
            float multiplier = (CurrentLocation != null ? CurrentLocation.priceMultiplier : 1f)
                               * (1f + Data.tipsLevel * Upgrades.TipsPerLevel)
                               * slot.Profile.rewardMultiplier
                               * (slot.Order.IsRiddle ? riddleRewardBonus : 1f);
            int wrapExtra = slot.Order.wrap != WrapType.None ? wrapBonus : 0;
            int reward = Mathf.RoundToInt((baseReward + rewardPerFlower * flowerCount + tip + wrapExtra) * multiplier);

            Data.coins += reward;
            dayEarned += reward;
            dayServed++;
            ChangeRating(ratingForCorrect);
            SaveSystem.Save();
            PlaySound(a => a.PlaySuccess());
            PlaySound(a => a.PlayCoin());
            slot.Leave($"Thank you!\n<b>+{reward}</b>");
        }
        else
        {
            CustomerLeft(slot, "That's not\nwhat I asked!");
        }
        ClearBouquet();
    }

    // ---------- customers ----------

    private void TrySpawnCustomer()
    {
        for (int i = 0; i < ActiveSlotCount; i++)
        {
            CustomerSlot slot = slots[SlotOrder[i] < slots.Length ? SlotOrder[i] : i];
            if (!slot.IsEmpty) continue;

            CustomerProfile profile = PickCustomer();
            if (profile == null) return;
            Order order = CreateOrder(profile);
            int flowerCount = order.IsRiddle ? order.count : order.flowers.Count;
            float patience = PatienceFor(flowerCount) * profile.patienceMultiplier * (order.IsRiddle ? riddlePatienceBonus : 1f);
            slot.Arrive(profile, order, patience, flowerIcons, WrapIcon(order.wrap));
            return;
        }
    }

    // A random customer who can visit this location and is not already at the counter
    private CustomerProfile PickCustomer()
    {
        var candidates = new List<CustomerProfile>();
        foreach (CustomerProfile profile in customers)
        {
            if (profile.minLocation > Data.location) continue;
            bool alreadyHere = false;
            foreach (CustomerSlot slot in slots)
            {
                if (!slot.IsEmpty && slot.Profile == profile) alreadyHere = true;
            }
            if (!alreadyHere) candidates.Add(profile);
        }
        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    private Order CreateOrder(CustomerProfile profile)
    {
        var available = new List<FlowerType>();
        foreach (FlowerType flower in System.Enum.GetValues(typeof(FlowerType)))
        {
            if (Upgrades.IsUnlocked(flower)) available.Add(flower);
        }

        int max = Mathf.Min(CurrentMaxFlowers + profile.extraFlowers, maxBouquetSize);
        int count = Random.Range(Mathf.Min(minFlowers + profile.extraFlowers, max), max + 1);
        var order = new Order();
        if (WrappingAvailable && Random.value < wrapChance)
        {
            order.wrap = (WrapType)Random.Range(1, 4); // Kraft, Pink or White
        }

        // from day 2 some customers describe what they want instead of showing it
        Riddle riddle = Data.day >= 2 && Random.value < riddleChance ? PickRiddle() : null;
        if (riddle != null)
        {
            order.riddle = riddle;
            order.count = Mathf.Min(count, 4);
            return order;
        }

        for (int i = 0; i < count; i++)
        {
            order.flowers.Add(available[Random.Range(0, available.Count)]);
        }
        order.flowers.Sort(); // same flowers stand next to each other in the bubble
        return order;
    }

    // Only riddles the player can solve with the flowers they have
    private static Riddle PickRiddle()
    {
        var possible = new List<Riddle>();
        foreach (Riddle riddle in Riddle.All)
        {
            bool solvable = true;
            foreach (FlowerType flower in riddle.allowed)
            {
                if (!Upgrades.IsUnlocked(flower)) solvable = false;
            }
            if (solvable) possible.Add(riddle);
        }
        return possible.Count > 0 ? possible[Random.Range(0, possible.Count)] : null;
    }

    private void CustomerLeft(CustomerSlot slot, string reaction)
    {
        dayMissed++;
        ChangeRating(-ratingForMiss);
        PlaySound(a => a.PlayError());
        slot.Leave(reaction);
    }

    // Sounds work even if the scene was started without the AudioManager
    private static void PlaySound(System.Action<AudioManager> play)
    {
        if (AudioManager.Instance != null) play(AudioManager.Instance);
    }

    private void ChangeRating(float delta)
    {
        Data.rating = Mathf.Clamp(Data.rating + delta, 0f, 5f);
    }

    private int WaitingCount()
    {
        int count = 0;
        foreach (CustomerSlot slot in slots)
        {
            if (!slot.IsEmpty) count++;
        }
        return count;
    }

    // ---------- UI ----------

    private void UpdateHud()
    {
        if (coinsText != null) coinsText.text = Data.coins.ToString();
        if (dayText != null) dayText.text = $"Day {Data.day}";
        if (ratingText != null) ratingText.text = Data.rating.ToString("0.0");
        if (timerText != null)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt(dayTimeLeft));
            timerText.text = $"{seconds / 60}:{seconds % 60:00}";
        }
    }

    private static bool CheatPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && keyboard.mKey.wasPressedThisFrame;   // M = money
#else
        return Input.GetKeyDown(KeyCode.M);
#endif
    }
}
