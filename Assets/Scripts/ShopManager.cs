using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Flower types. Add new ones at the end of the list,
// and add their icons to "Flower Icons" in the same order.
public enum FlowerType { Rose, Tulip, Daisy }

// Shop day: customers come with orders, the player builds bouquets.
// When the day ends, a summary is shown and progress is saved.
public class ShopManager : MonoBehaviour
{
    [Header("Customer")]
    [SerializeField] private Image customerImage;
    [SerializeField] private Sprite[] customerSprites;

    [Header("Order bubble")]
    [SerializeField] private Transform orderIconsParent;
    [SerializeField] private Image patienceFill;

    [Header("Bouquet on the counter")]
    [SerializeField] private Transform bouquetIconsParent;
    [SerializeField] private int maxBouquetSize = 6;

    [Header("Flowers")]
    [SerializeField] private Sprite[] flowerIcons;         // same order as FlowerType
    [SerializeField] private float orderIconSize = 75f;
    [SerializeField] private float bouquetIconSize = 110f;

    [Header("HUD")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text timerText;           // time left in the day
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text ratingText;

    [Header("Day summary")]
    [SerializeField] private GameObject summaryPanel;
    [SerializeField] private TMP_Text summaryTitle;
    [SerializeField] private TMP_Text summaryStats;

    [Header("Balance")]
    [SerializeField] private float dayLengthSeconds = 90f;
    [SerializeField] private float patienceSeconds = 12f;     // patience on day 1
    [SerializeField] private float patienceDropPerDay = 0.5f; // customers get less patient every day
    [SerializeField] private float minPatienceSeconds = 7f;
    [SerializeField] private int minFlowers = 2;
    [SerializeField] private int maxFlowers = 4;              // grows by 1 every 3 days
    [SerializeField] private int baseReward = 10;
    [SerializeField] private float ratingForCorrect = 0.2f;
    [SerializeField] private float ratingForMiss = 0.4f;

    [Header("Scenes")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private readonly List<FlowerType> order = new();
    private readonly List<FlowerType> bouquet = new();
    private float timeLeft;
    private float dayTimeLeft;
    private bool isOpen;
    private int lastCustomerIndex = -1;

    // stats of the current day
    private int dayServed;
    private int dayMissed;
    private int dayEarned;

    private SaveData Data => SaveSystem.Data;

    private float CurrentPatience => Mathf.Max(minPatienceSeconds, patienceSeconds - (Data.day - 1) * patienceDropPerDay);
    private int CurrentMaxFlowers => Mathf.Min(maxFlowers + (Data.day - 1) / 3, maxBouquetSize);

    private void Start()
    {
        Time.timeScale = 1f;
        if (summaryPanel != null) summaryPanel.SetActive(false);
        StartDay();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (CheatPressed())
        {
            Data.coins += 500;                  // editor only: quick money for testing and the defense
            SaveSystem.Save();
            Debug.Log("Cheat: +500 coins");
        }
#endif
        UpdateHud();
        if (!isOpen) return;

        dayTimeLeft -= Time.deltaTime;
        if (dayTimeLeft <= 0f)
        {
            EndDay();
            return;
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            CustomerLeft("too late");
        }
    }

    // ---------- day cycle ----------

    private void StartDay()
    {
        dayServed = 0;
        dayMissed = 0;
        dayEarned = 0;
        dayTimeLeft = dayLengthSeconds;
        isOpen = true;
        NewCustomer();
    }

    private void EndDay()
    {
        isOpen = false;
        order.Clear();
        bouquet.Clear();
        ShowIcons(order, orderIconsParent, orderIconSize);
        ShowIcons(bouquet, bouquetIconsParent, bouquetIconSize);
        SaveSystem.Save();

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

    // Flower button: OnClick -> ShopManager.AddFlower, value 0 = Rose, 1 = Tulip, 2 = Daisy
    public void AddFlower(int type)
    {
        if (!isOpen || bouquet.Count >= maxBouquetSize) return;
        bouquet.Add((FlowerType)type);
        ShowIcons(bouquet, bouquetIconsParent, bouquetIconSize);
    }

    // "Clear" button
    public void ClearBouquet()
    {
        bouquet.Clear();
        ShowIcons(bouquet, bouquetIconsParent, bouquetIconSize);
    }

    // "Serve" button
    public void Serve()
    {
        if (!isOpen) return;

        if (BouquetMatchesOrder())
        {
            int tip = Mathf.CeilToInt(timeLeft); // faster = bigger tip
            int reward = baseReward + tip;
            Data.coins += reward;
            dayEarned += reward;
            dayServed++;
            ChangeRating(ratingForCorrect);
            SaveSystem.Save();
            Debug.Log($"Correct! +{reward} coins");
            NewCustomer();
        }
        else
        {
            CustomerLeft("wrong bouquet");
        }
    }

    // ---------- customers ----------

    private void CustomerLeft(string reason)
    {
        dayMissed++;
        ChangeRating(-ratingForMiss);
        Debug.Log("Customer left: " + reason);
        NewCustomer();
    }

    private void ChangeRating(float delta)
    {
        Data.rating = Mathf.Clamp(Data.rating + delta, 0f, 5f);
    }

    private void NewCustomer()
    {
        order.Clear();
        bouquet.Clear();

        int typeCount = System.Enum.GetValues(typeof(FlowerType)).Length;
        int count = Random.Range(minFlowers, CurrentMaxFlowers + 1);
        for (int i = 0; i < count; i++)
        {
            order.Add((FlowerType)Random.Range(0, typeCount));
        }
        order.Sort(); // same flowers stand next to each other in the bubble

        ShowRandomCustomer();
        ShowIcons(order, orderIconsParent, orderIconSize);
        ShowIcons(bouquet, bouquetIconsParent, bouquetIconSize);
        timeLeft = CurrentPatience;
    }

    private void ShowRandomCustomer()
    {
        if (customerImage == null || customerSprites == null || customerSprites.Length == 0) return;

        int index = Random.Range(0, customerSprites.Length);
        if (customerSprites.Length > 1 && index == lastCustomerIndex)
        {
            index = (index + 1) % customerSprites.Length; // don't show the same person twice in a row
        }
        lastCustomerIndex = index;
        customerImage.sprite = customerSprites[index];
    }

    // Order and bouquet match if they have the same flowers in the same amounts
    private bool BouquetMatchesOrder()
    {
        if (order.Count != bouquet.Count) return false;
        var sortedBouquet = new List<FlowerType>(bouquet);
        sortedBouquet.Sort();
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i] != sortedBouquet[i]) return false;
        }
        return true;
    }

    // ---------- UI ----------

    // Removes old icons from the parent and creates one icon per flower
    private void ShowIcons(List<FlowerType> flowers, Transform parent, float size)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }

        // shrink icons if they don't fit into the parent
        if (flowers.Count > 0)
        {
            var parentRect = (RectTransform)parent;
            var row = parent.GetComponent<HorizontalLayoutGroup>();
            float spacing = row != null ? row.spacing : 0f;
            float fitWidth = (parentRect.rect.width - spacing * (flowers.Count - 1)) / flowers.Count;
            size = Mathf.Min(size, fitWidth, parentRect.rect.height);
        }

        foreach (FlowerType flower in flowers)
        {
            var icon = new GameObject(flower.ToString(), typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(parent, false);
            ((RectTransform)icon.transform).sizeDelta = new Vector2(size, size);

            var image = icon.GetComponent<Image>();
            image.sprite = flowerIcons[(int)flower];
            image.preserveAspect = true;
            image.raycastTarget = false; // icons should not block clicks
        }
    }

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

        if (patienceFill != null)
        {
            float t = isOpen ? Mathf.Clamp01(timeLeft / CurrentPatience) : 0f;
            patienceFill.fillAmount = t;
            patienceFill.color = Color.Lerp(new Color(0.9f, 0.4f, 0.4f), new Color(0.55f, 0.8f, 0.6f), t); // red -> green
        }
    }

#if UNITY_EDITOR
    private static bool CheatPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return keyboard != null && keyboard.f9Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F9);
#endif
    }
#endif
}
