using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Flower types. Add new ones at the end of the list.
public enum FlowerType { Rose, Tulip, Daisy }

// Core loop: customer -> order -> build bouquet -> serve -> coins.
public class ShopManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text orderText;
    [SerializeField] private TMP_Text bouquetText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text timerText;

    [Header("Balance")]
    [SerializeField] private float patienceSeconds = 20f;
    [SerializeField] private int minFlowers = 2;
    [SerializeField] private int maxFlowers = 4;
    [SerializeField] private int baseReward = 10;

    private const string CoinsKey = "coins";

    private readonly Dictionary<FlowerType, int> order = new();
    private readonly Dictionary<FlowerType, int> bouquet = new();
    private int coins;
    private float timeLeft;

    private void Start()
    {
        coins = PlayerPrefs.GetInt(CoinsKey, 0); // progress saved between sessions
        NewCustomer();
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Debug.Log("Customer left: too late");
            NewCustomer();
        }
        UpdateUI();
    }

    // Call from a flower Button: OnClick -> ShopManager.AddFlower, value 0 = Rose, 1 = Tulip, 2 = Daisy
    public void AddFlower(int type)
    {
        var flower = (FlowerType)type;
        bouquet[flower] = bouquet.GetValueOrDefault(flower) + 1;
    }

    // Call from a "Clear" Button
    public void ClearBouquet()
    {
        bouquet.Clear();
    }

    // Call from a "Serve" Button
    public void Serve()
    {
        if (BouquetMatchesOrder())
        {
            int tip = Mathf.CeilToInt(timeLeft); // faster = bigger tip
            coins += baseReward + tip;
            PlayerPrefs.SetInt(CoinsKey, coins);
            PlayerPrefs.Save();
            Debug.Log($"Correct! +{baseReward + tip} coins");
        }
        else
        {
            Debug.Log("Wrong bouquet, customer left");
        }
        NewCustomer();
    }

    private void NewCustomer()
    {
        order.Clear();
        bouquet.Clear();

        int typeCount = System.Enum.GetValues(typeof(FlowerType)).Length;
        int count = Random.Range(minFlowers, maxFlowers + 1);
        for (int i = 0; i < count; i++)
        {
            var flower = (FlowerType)Random.Range(0, typeCount);
            order[flower] = order.GetValueOrDefault(flower) + 1;
        }
        timeLeft = patienceSeconds;
    }

    private bool BouquetMatchesOrder()
    {
        if (order.Count != bouquet.Count) return false;
        foreach (var pair in order)
        {
            if (bouquet.GetValueOrDefault(pair.Key) != pair.Value) return false;
        }
        return true;
    }

    private void UpdateUI()
    {
        orderText.text = "Order: " + Describe(order);
        bouquetText.text = "Bouquet: " + Describe(bouquet);
        coinsText.text = $"Coins: {coins}";
        timerText.text = $"Time: {Mathf.CeilToInt(timeLeft)}";
    }

    private static string Describe(Dictionary<FlowerType, int> flowers)
    {
        if (flowers.Count == 0) return "-";
        var sb = new StringBuilder();
        foreach (var pair in flowers)
        {
            if (sb.Length > 0) sb.Append(", ");
            sb.Append($"{pair.Value}x {pair.Key}");
        }
        return sb.ToString();
    }
}
