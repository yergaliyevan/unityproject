using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Editor helper: builds the customer / order bubble / bouquet UI in the Shop scene
// and connects everything to ShopManager. Menu: Tools > Bloom Shop > Setup Shop Scene
public static class ShopSceneSetup
{
    private const string SpritesPath = "Assets/Sprites/";

    [MenuItem("Tools/Bloom Shop/Setup Shop Scene")]
    public static void Setup()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (canvasGo == null || manager == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene first (it needs a Canvas and a ShopManager).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // 1. Remove old text placeholders
        foreach (string oldName in new[] { "OrderText", "Order Text", "BouquetText", "TimerText" })
        {
            var old = FindChild(canvas, oldName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        // 2. Customer behind the counter
        string[] customerNames = { "Customer_Girl", "Customer_Student", "Customer_Grandpa", "Customer_Guy", "Customer_Hurried", "Customer_VIP" };
        var customerSprites = new Sprite[customerNames.Length];
        for (int i = 0; i < customerNames.Length; i++) customerSprites[i] = LoadSprite("Customers/" + customerNames[i]);

        var background = canvas.Find("Background");
        int baseIndex = background != null ? background.GetSiblingIndex() + 1 : 0;

        // 4. Bouquet icons on the counter
        var bouquetIcons = GetOrCreateRect(canvas, "BouquetIcons");
        SetRect(bouquetIcons, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(700, 120));
        bouquetIcons.pivot = new Vector2(0.5f, 0f);
        AddRowLayout(bouquetIcons.gameObject, 5);
        bouquetIcons.SetSiblingIndex(baseIndex);

        // 5. Flower buttons get flower pictures
        var rose = LoadSprite("Flowers/Rose");
        var tulip = LoadSprite("Flowers/Tulip");
        var daisy = LoadSprite("Flowers/Daisy");
        SetButtonIcon(canvas, "RoseButton", rose);
        SetButtonIcon(canvas, "TulipButton", tulip);
        SetButtonIcon(canvas, "DaisyButton", daisy);
        SetWoodButton(canvas, "ServeButton");
        SetWoodButton(canvas, "ClearButton");

        // 6. Coins counter: cream plaque + coin icon + number, drawn on top of the background
        var coinsTextTr = FindChild(canvas, "CoinsText");
        if (coinsTextTr != null)
        {
            var hudParent = coinsTextTr.parent;
            var plaque = GetOrCreateImage(hudParent, "CoinsPanel");
            SetRect(plaque.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190, -70), new Vector2(300, 100));
            plaque.sprite = RoundedSprite(); plaque.type = Image.Type.Sliced; plaque.color = Cream; plaque.raycastTarget = false;
            AddOutline(plaque.gameObject);

            var coinIcon = GetOrCreateImage(hudParent, "CoinIcon");
            SetRect(coinIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90, -70), new Vector2(80, 80));
            coinIcon.sprite = LoadSprite("UI/Coin");
            coinIcon.preserveAspect = true;
            coinIcon.raycastTarget = false;

            var coinsRect = (RectTransform)coinsTextTr;
            SetRect(coinsRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240, -70), new Vector2(180, 80));
            var tmp = coinsTextTr.GetComponent<TMP_Text>();
            if (tmp != null) { Undo.RecordObject(tmp, "Setup"); tmp.text = "0"; tmp.alignment = TextAlignmentOptions.MidlineLeft; tmp.color = Brown; tmp.fontSize = 52; tmp.fontStyle = FontStyles.Bold; }

            plaque.transform.SetAsLastSibling();
            coinIcon.transform.SetAsLastSibling();
            coinsTextTr.SetAsLastSibling();
        }

        // 7. Connect everything to ShopManager
        var so = new SerializedObject(manager);
        SetCustomers(so, customerSprites);
        so.FindProperty("bouquetIconsParent").objectReferenceValue = bouquetIcons;
        SetArray(so.FindProperty("flowerIcons"), new Object[] { rose, tulip, daisy, LoadSprite("Flowers/Sunflower"), LoadSprite("Flowers/Lily"), LoadSprite("Flowers/Peony") });
        if (coinsTextTr != null) so.FindProperty("coinsText").objectReferenceValue = coinsTextTr.GetComponent<TMP_Text>();
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: Shop scene set up. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Day, HUD and Pause")]
    public static void SetupDayUi()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (canvasGo == null || manager == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene first (it needs a Canvas and a ShopManager).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // --- HUD: day + clock (top center) ---
        var dayPlaque = CreatePlaque(canvas, "DayPanel", new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(440, 100));
        var clockIcon = GetOrCreateImage(canvas, "ClockIcon");
        SetRect(clockIcon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-165, -70), new Vector2(70, 70));
        clockIcon.sprite = LoadSprite("UI/Clock"); clockIcon.preserveAspect = true; clockIcon.raycastTarget = false;
        var dayText = CreateText(canvas, "DayText", "Day 1", new Vector2(0.5f, 1f), new Vector2(-30, -70), new Vector2(190, 80), 44, TextAlignmentOptions.Center);
        var timerText = CreateText(canvas, "DayTimerText", "1:30", new Vector2(0.5f, 1f), new Vector2(130, -70), new Vector2(140, 80), 44, TextAlignmentOptions.Center);
        clockIcon.transform.SetAsLastSibling(); dayText.transform.SetAsLastSibling(); timerText.transform.SetAsLastSibling();

        // --- HUD: rating (top left, under coins) ---
        CreatePlaque(canvas, "RatingPanel", new Vector2(0f, 1f), new Vector2(190, -185), new Vector2(300, 100));
        var starIcon = GetOrCreateImage(canvas, "StarIcon");
        SetRect(starIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90, -185), new Vector2(75, 75));
        starIcon.sprite = LoadSprite("UI/Star"); starIcon.preserveAspect = true; starIcon.raycastTarget = false;
        var ratingText = CreateText(canvas, "RatingText", "3.0", new Vector2(0f, 1f), new Vector2(240, -185), new Vector2(180, 80), 52, TextAlignmentOptions.MidlineLeft);
        starIcon.transform.SetAsLastSibling(); ratingText.transform.SetAsLastSibling();

        // --- Pause button (top right) ---
        var pauseButton = CreateWoodButton(canvas, "PauseButton", "II", new Vector2(1f, 1f), new Vector2(-90, -70), new Vector2(120, 100));

        // --- Day summary panel ---
        var summary = CreateOverlay(canvas, "SummaryPanel");
        var summaryCard = CreatePlaque(summary.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 640));
        var summaryTitle = CreateText(summaryCard.transform, "Title", "Day 1 complete", new Vector2(0.5f, 0.5f), new Vector2(0, 225), new Vector2(680, 100), 64, TextAlignmentOptions.Center);
        var summaryStats = CreateText(summaryCard.transform, "Stats", "Served: 0", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(620, 280), 42, TextAlignmentOptions.Center);
        summaryStats.fontStyle = FontStyles.Normal;
        var nextDayButton = CreateWoodButton(summaryCard.transform, "NextDayButton", "Next day", new Vector2(0.5f, 0.5f), new Vector2(170, -220), new Vector2(310, 110));
        var summaryMenuButton = CreateWoodButton(summaryCard.transform, "MainMenuButton", "Main menu", new Vector2(0.5f, 0.5f), new Vector2(-170, -220), new Vector2(310, 110));

        // --- Pause panel ---
        var pause = CreateOverlay(canvas, "PausePanel");
        var pauseCard = CreatePlaque(pause.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 520));
        CreateText(pauseCard.transform, "Title", "Pause", new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(560, 100), 64, TextAlignmentOptions.Center);
        var resumeButton = CreateWoodButton(pauseCard.transform, "ResumeButton", "Resume", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(360, 110));
        var pauseMenuButton = CreateWoodButton(pauseCard.transform, "MainMenuButton", "Main menu", new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(360, 110));

        summary.transform.SetAsLastSibling();
        pause.transform.SetAsLastSibling();

        // --- PauseMenu component ---
        var pauseManagerGo = GameObject.Find("PauseManager");
        if (pauseManagerGo == null)
        {
            pauseManagerGo = new GameObject("PauseManager");
            Undo.RegisterCreatedObjectUndo(pauseManagerGo, "Setup");
        }
        if (!pauseManagerGo.TryGetComponent(out PauseMenu pauseMenu)) pauseMenu = Undo.AddComponent<PauseMenu>(pauseManagerGo);
        var pauseSo = new SerializedObject(pauseMenu);
        pauseSo.FindProperty("pausePanel").objectReferenceValue = pause;
        pauseSo.ApplyModifiedProperties();

        // --- Connect ShopManager ---
        var so = new SerializedObject(manager);
        so.FindProperty("timerText").objectReferenceValue = timerText;
        so.FindProperty("dayText").objectReferenceValue = dayText;
        so.FindProperty("ratingText").objectReferenceValue = ratingText;
        so.FindProperty("summaryPanel").objectReferenceValue = summary;
        so.FindProperty("summaryTitle").objectReferenceValue = summaryTitle;
        so.FindProperty("summaryStats").objectReferenceValue = summaryStats;
        so.FindProperty("dayLengthSeconds").floatValue = 90f;
        so.ApplyModifiedProperties();

        // --- Button clicks ---
        SetClick(nextDayButton, manager.NextDay);
        SetClick(summaryMenuButton, manager.GoToMainMenu);
        SetClick(pauseButton, pauseMenu.Pause);
        SetClick(resumeButton, pauseMenu.Resume);
        SetClick(pauseMenuButton, pauseMenu.GoToMainMenu);

        summary.SetActive(false);
        pause.SetActive(false);

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: day, HUD and pause set up. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Upgrades and Locations")]
    public static void SetupUpgrades()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (canvasGo == null || manager == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene first (it needs a Canvas and a ShopManager).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // --- 1. Location assets ---
        var backgroundTr = canvas.Find("Background");
        var bazaarSprite = backgroundTr != null ? backgroundTr.GetComponent<Image>().sprite : null;
        var locations = new[]
        {
            CreateLocation("GreenBazaar", "Green Bazaar", bazaarSprite, 0, 1f),
            CreateLocation("Arbat", "Arbat", LoadSprite("Environment/Arbat"), 500, 1.5f),
            CreateLocation("Dostyk", "Dostyk", LoadSprite("Environment/Dostyk"), 1500, 2.5f),
        };

        // --- 2. Six flower buttons (new ones are copies of the daisy button) ---
        var daisyButton = FindChild(canvas, "DaisyButton");
        if (daisyButton == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "DaisyButton not found. Run 'Setup Shop Scene' first.", "OK");
            return;
        }
        Transform flowerPanel = daisyButton.parent;
        string[] flowerNames = { "Rose", "Tulip", "Daisy", "Sunflower", "Lily", "Peony" };
        var flowerButtons = new GameObject[flowerNames.Length];
        for (int i = 0; i < flowerNames.Length; i++)
        {
            var buttonTr = FindChild(flowerPanel, flowerNames[i] + "Button");
            if (buttonTr == null)
            {
                var clone = Object.Instantiate(daisyButton.gameObject, flowerPanel);
                clone.name = flowerNames[i] + "Button";
                Undo.RegisterCreatedObjectUndo(clone, "Setup");
                buttonTr = clone.transform;
            }
            var rect = (RectTransform)buttonTr;
            Undo.RecordObject(rect, "Setup");
            rect.sizeDelta = new Vector2(175, 175);
            SetButtonIcon(flowerPanel, buttonTr.name, LoadSprite("Flowers/" + flowerNames[i]));
            SetIntClick(buttonTr.GetComponent<Button>(), manager.AddFlower, i);
            flowerButtons[i] = buttonTr.gameObject;
        }
        if (flowerPanel.TryGetComponent(out HorizontalLayoutGroup flowerRow))
        {
            Undo.RecordObject(flowerRow, "Setup");
            flowerRow.spacing = 18;
        }
        var flowerPanelRect = (RectTransform)flowerPanel;
        Undo.RecordObject(flowerPanelRect, "Setup");
        flowerPanelRect.sizeDelta = new Vector2(1250, flowerPanelRect.sizeDelta.y);

        // --- 3. Upgrades panel ---
        var upgrades = CreateOverlay(canvas, "UpgradesPanel");
        var card = CreatePlaque(upgrades.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 900));
        CreateText(card.transform, "Title", "Upgrades", new Vector2(0.5f, 0.5f), new Vector2(0, 375), new Vector2(900, 90), 60, TextAlignmentOptions.Center);
        var coinsLine = CreateText(card.transform, "Coins", "Coins: 0", new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(900, 60), 40, TextAlignmentOptions.Center);
        var labels = new TMP_Text[6];
        var buyButtons = new Button[6];
        for (int i = 0; i < 6; i++)
        {
            float y = 205 - i * 95;
            labels[i] = CreateText(card.transform, "Row" + i, "...", new Vector2(0.5f, 0.5f), new Vector2(-140, y), new Vector2(720, 80), 32, TextAlignmentOptions.MidlineLeft);
            labels[i].fontStyle = FontStyles.Normal;
            buyButtons[i] = CreateWoodButton(card.transform, "BuyButton" + i, "Buy", new Vector2(0.5f, 0.5f), new Vector2(370, y), new Vector2(200, 80));
        }
        var backButton = CreateWoodButton(card.transform, "BackButton", "Back", new Vector2(0.5f, 0.5f), new Vector2(0, -385), new Vector2(300, 95));

        // --- 4. Summary card gets an "Upgrades" button ---
        var summary = FindChild(canvas, "SummaryPanel");
        Button openUpgradesButton = null;
        if (summary != null)
        {
            var summaryCard = FindChild(summary, "Card");
            SetRect((RectTransform)summaryCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 780));
            MoveChild(summaryCard, "Title", new Vector2(0, 300));
            MoveChild(summaryCard, "Stats", new Vector2(0, 90));
            MoveChild(summaryCard, "NextDayButton", new Vector2(170, -295));
            MoveChild(summaryCard, "MainMenuButton", new Vector2(-170, -295));
            openUpgradesButton = CreateWoodButton(summaryCard, "UpgradesButton", "Upgrades", new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(380, 110));
        }

        // upgrades panel must be above the summary, pause above everything
        upgrades.transform.SetAsLastSibling();
        var pausePanel = FindChild(canvas, "PausePanel");
        if (pausePanel != null) pausePanel.SetAsLastSibling();

        // --- 5. UpgradeShop component ---
        var upgradeGo = GameObject.Find("UpgradeManager");
        if (upgradeGo == null)
        {
            upgradeGo = new GameObject("UpgradeManager");
            Undo.RegisterCreatedObjectUndo(upgradeGo, "Setup");
        }
        if (!upgradeGo.TryGetComponent(out UpgradeShop shop)) shop = Undo.AddComponent<UpgradeShop>(upgradeGo);
        var shopSo = new SerializedObject(shop);
        shopSo.FindProperty("panel").objectReferenceValue = upgrades;
        shopSo.FindProperty("coinsText").objectReferenceValue = coinsLine;
        SetArray(shopSo.FindProperty("rowLabels"), labels);
        SetArray(shopSo.FindProperty("rowButtons"), buyButtons);
        shopSo.FindProperty("shop").objectReferenceValue = manager;
        shopSo.ApplyModifiedProperties();

        for (int i = 0; i < 6; i++) SetIntClick(buyButtons[i], shop.Buy, i);
        SetClick(backButton, shop.Close);
        if (openUpgradesButton != null) SetClick(openUpgradesButton, shop.Open);

        // --- 6. ShopManager ---
        var so = new SerializedObject(manager);
        if (backgroundTr != null) so.FindProperty("backgroundImage").objectReferenceValue = backgroundTr.GetComponent<Image>();
        SetArray(so.FindProperty("locations"), locations);
        SetArray(so.FindProperty("flowerButtons"), flowerButtons);
        SetArray(so.FindProperty("flowerIcons"), new Object[] {
            LoadSprite("Flowers/Rose"), LoadSprite("Flowers/Tulip"), LoadSprite("Flowers/Daisy"),
            LoadSprite("Flowers/Sunflower"), LoadSprite("Flowers/Lily"), LoadSprite("Flowers/Peony") });
        string[] customerNames = { "Customer_Girl", "Customer_Student", "Customer_Grandpa", "Customer_Guy", "Customer_Hurried", "Customer_VIP" };
        var customerSprites = new Sprite[customerNames.Length];
        for (int i = 0; i < customerNames.Length; i++) customerSprites[i] = LoadSprite("Customers/" + customerNames[i]);
        SetCustomers(so, customerSprites);
        so.ApplyModifiedProperties();

        upgrades.SetActive(false);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Bloom Shop: upgrades, customers and locations set up. Press Cmd+S to save the scene.");
    }

    // Regular customers everywhere; the hurried one is impatient but pays more; VIP comes from Arbat on
    private static void SetCustomers(SerializedObject so, Sprite[] sprites)
    {
        string[] names = { "Girl", "Student", "Grandpa", "Guy", "Hurried", "VIP" };
        float[] patience = { 1f, 1f, 1.2f, 1f, 0.75f, 1.1f };
        float[] reward = { 1f, 1f, 1f, 1f, 1.5f, 2f };
        int[] extra = { 0, 0, 0, 0, 0, 1 };
        int[] minLocation = { 0, 0, 0, 0, 0, 1 };

        var prop = so.FindProperty("customers");
        prop.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            var c = prop.GetArrayElementAtIndex(i);
            c.FindPropertyRelative("name").stringValue = names[i];
            c.FindPropertyRelative("sprite").objectReferenceValue = sprites[i];
            c.FindPropertyRelative("patienceMultiplier").floatValue = patience[i];
            c.FindPropertyRelative("rewardMultiplier").floatValue = reward[i];
            c.FindPropertyRelative("extraFlowers").intValue = extra[i];
            c.FindPropertyRelative("minLocation").intValue = minLocation[i];
        }
    }

    private static LocationData CreateLocation(string fileName, string displayName, Sprite background, int cost, float multiplier)
    {
        const string folder = "Assets/Data/Locations";
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Data", "Locations");

        string path = $"{folder}/{fileName}.asset";
        var location = AssetDatabase.LoadAssetAtPath<LocationData>(path);
        if (location == null)
        {
            location = ScriptableObject.CreateInstance<LocationData>();
            location.displayName = displayName;
            location.background = background;
            location.moveCost = cost;
            location.priceMultiplier = multiplier;
            AssetDatabase.CreateAsset(location, path);
        }
        return location;
    }

    private static void MoveChild(Transform parent, string name, Vector2 pos)
    {
        var child = FindChild(parent, name);
        if (child == null) return;
        var r = (RectTransform)child;
        Undo.RecordObject(r, "Setup");
        r.anchoredPosition = pos;
    }

    private static void SetIntClick(Button button, UnityAction<int> action, int value)
    {
        Undo.RecordObject(button, "Setup");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddIntPersistentListener(button.onClick, action, value);
        EditorUtility.SetDirty(button);
    }

    [MenuItem("Tools/Bloom Shop/Setup Customer Queue")]
    public static void SetupQueue()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (canvasGo == null || manager == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene first (it needs a Canvas and a ShopManager).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // old single customer is replaced by three slots
        foreach (string oldName in new[] { "Customer", "OrderBubble" })
        {
            var old = canvas.Find(oldName);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        var background = canvas.Find("Background");
        int index = background != null ? background.GetSiblingIndex() + 1 : 0;
        var bubbleSprite = LoadSprite("UI/OrderBubble");
        var firstCustomer = LoadSprite("Customers/Customer_Girl");
        float[] slotX = { -470f, 0f, 470f };
        var slots = new CustomerSlot[3];

        for (int i = 0; i < 3; i++)
        {
            var root = GetOrCreateRect(canvas, "CustomerSlot" + i);
            SetRect(root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(slotX[i], 0), new Vector2(420, 1000));
            root.SetSiblingIndex(index + i);

            var content = GetOrCreateRect(root, "Content");
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;

            // customer picture, clickable
            var person = GetOrCreateImage(content, "Customer");
            SetRect(person.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 270), new Vector2(380, 450));
            person.sprite = firstCustomer; person.preserveAspect = true; person.raycastTarget = true;
            if (!person.TryGetComponent(out Button personButton)) personButton = Undo.AddComponent<Button>(person.gameObject);
            SetButtonColors(personButton);
            SetIntClick(personButton, manager.ServeCustomer, i);

            // order bubble, also clickable
            var bubble = GetOrCreateImage(content, "Bubble");
            SetRect(bubble.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(160, 700), new Vector2(300, 255));
            bubble.sprite = bubbleSprite; bubble.preserveAspect = true; bubble.raycastTarget = true;
            if (!bubble.TryGetComponent(out Button bubbleButton)) bubbleButton = Undo.AddComponent<Button>(bubble.gameObject);
            SetButtonColors(bubbleButton);
            SetIntClick(bubbleButton, manager.ServeCustomer, i);

            var icons = GetOrCreateRect(bubble.transform, "OrderIcons");
            icons.anchorMin = Vector2.zero; icons.anchorMax = Vector2.one;
            icons.offsetMin = new Vector2(45, 95); icons.offsetMax = new Vector2(-35, -50);
            AddRowLayout(icons.gameObject, 3);

            var text = CreateText(bubble.transform, "BubbleText", "", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220, 130), 24, TextAlignmentOptions.Center);
            var tr = text.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(40, 85); tr.offsetMax = new Vector2(-30, -42);
            text.fontStyle = FontStyles.Normal;
            text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = 26;
            text.textWrappingMode = TextWrappingModes.Normal;

            var bar = GetOrCreateImage(bubble.transform, "PatienceBar");
            SetRect(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 66), new Vector2(180, 14));
            bar.color = new Color(0.85f, 0.82f, 0.78f); bar.raycastTarget = false;
            var fill = GetOrCreateImage(bar.transform, "PatienceFill");
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = Vector2.zero; fr.offsetMax = Vector2.zero;
            fill.sprite = RoundedSprite(); fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.raycastTarget = false;

            if (!root.TryGetComponent(out CustomerSlot slot)) slot = Undo.AddComponent<CustomerSlot>(root.gameObject);
            var slotSo = new SerializedObject(slot);
            slotSo.FindProperty("content").objectReferenceValue = content.gameObject;
            slotSo.FindProperty("customerImage").objectReferenceValue = person;
            slotSo.FindProperty("orderIcons").objectReferenceValue = icons;
            slotSo.FindProperty("bubbleText").objectReferenceValue = text;
            slotSo.FindProperty("patienceBar").objectReferenceValue = bar.gameObject;
            slotSo.FindProperty("patienceFill").objectReferenceValue = fill;
            slotSo.ApplyModifiedProperties();
            slots[i] = slot;
        }

        // bouquet icons drawn over the customers
        var bouquetIcons = FindChild(canvas, "BouquetIcons");
        if (bouquetIcons != null) bouquetIcons.SetSiblingIndex(index + 3);

        // customers are clicked directly, so "Serve" is not needed; "Clear" moves to the bottom right
        var serve = FindChild(canvas, "ServeButton");
        if (serve != null) { Undo.RecordObject(serve.gameObject, "Setup"); serve.gameObject.SetActive(false); }
        var clear = FindChild(canvas, "ClearButton");
        if (clear != null)
        {
            SetRect((RectTransform)clear, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-170, 110), new Vector2(250, 95));
        }

        var so = new SerializedObject(manager);
        SetArray(so.FindProperty("slots"), slots);
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: customer queue set up. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Update Customer Types")]
    public static void UpdateCustomerTypes()
    {
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (manager == null) return;
        var so = new SerializedObject(manager);
        var prop = so.FindProperty("customers");
        var sprites = new Sprite[prop.arraySize];
        for (int i = 0; i < sprites.Length; i++)
            sprites[i] = (Sprite)prop.GetArrayElementAtIndex(i).FindPropertyRelative("sprite").objectReferenceValue;
        SetCustomers(so, sprites);
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: customer types updated. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Map")]
    public static void SetupMap()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        var upgradeShop = Object.FindFirstObjectByType<UpgradeShop>();
        if (canvasGo == null || manager == null || upgradeShop == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene and run 'Setup Upgrades and Locations' first.", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // --- map panel with a card for every location ---
        var map = CreateOverlay(canvas, "MapPanel");
        var board = CreatePlaque(map.transform, "Board", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1560, 860));
        CreateText(board.transform, "Title", "Almaty", new Vector2(0.5f, 0.5f), new Vector2(0, 360), new Vector2(900, 90), 64, TextAlignmentOptions.Center);
        var coinsLine = CreateText(board.transform, "Coins", "Coins: 0", new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(900, 60), 40, TextAlignmentOptions.Center);

        float[] cardX = { -490f, 0f, 490f };
        var pictures = new Image[3];
        var names = new TMP_Text[3];
        var statuses = new TMP_Text[3];
        var buttons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            var card = CreatePlaque(board.transform, "LocationCard" + i, new Vector2(0.5f, 0.5f), new Vector2(cardX[i], -40), new Vector2(450, 540));
            card.color = Color.white;
            var picture = GetOrCreateImage(card.transform, "Picture");
            SetRect(picture.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 115), new Vector2(410, 231));
            picture.preserveAspect = true; picture.raycastTarget = false;
            names[i] = CreateText(card.transform, "Name", "Location", new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(410, 70), 44, TextAlignmentOptions.Center);
            statuses[i] = CreateText(card.transform, "Status", "", new Vector2(0.5f, 0.5f), new Vector2(0, -105), new Vector2(410, 60), 32, TextAlignmentOptions.Center);
            statuses[i].fontStyle = FontStyles.Normal;
            buttons[i] = CreateWoodButton(card.transform, "GoButton", "Go", new Vector2(0.5f, 0.5f), new Vector2(0, -195), new Vector2(260, 90));
            pictures[i] = picture;
        }
        var backButton = CreateWoodButton(board.transform, "BackButton", "Back", new Vector2(0.5f, 0.5f), new Vector2(0, -370), new Vector2(300, 90));

        // --- MapScreen component ---
        var mapGo = GameObject.Find("MapManager");
        if (mapGo == null)
        {
            mapGo = new GameObject("MapManager");
            Undo.RegisterCreatedObjectUndo(mapGo, "Setup");
        }
        if (!mapGo.TryGetComponent(out MapScreen mapScreen)) mapScreen = Undo.AddComponent<MapScreen>(mapGo);
        var mapSo = new SerializedObject(mapScreen);
        mapSo.FindProperty("panel").objectReferenceValue = map;
        mapSo.FindProperty("shop").objectReferenceValue = manager;
        mapSo.FindProperty("coinsText").objectReferenceValue = coinsLine;
        SetArray(mapSo.FindProperty("pictures"), pictures);
        SetArray(mapSo.FindProperty("names"), names);
        SetArray(mapSo.FindProperty("statuses"), statuses);
        SetArray(mapSo.FindProperty("buttons"), buttons);
        mapSo.ApplyModifiedProperties();
        for (int i = 0; i < 3; i++) SetIntClick(buttons[i], mapScreen.Choose, i);
        SetClick(backButton, mapScreen.Close);

        // --- upgrades: the last row opens the map ---
        var upSo = new SerializedObject(upgradeShop);
        upSo.FindProperty("map").objectReferenceValue = mapScreen;
        upSo.ApplyModifiedProperties();
        var openRow = FindChild(canvas, "BuyButton5");
        if (openRow != null)
        {
            var label = openRow.GetComponentInChildren<TMP_Text>(true);
            if (label != null) { Undo.RecordObject(label, "Setup"); label.text = "Open"; }
        }

        // --- summary: "Upgrades" and "Map" side by side ---
        var summary = FindChild(canvas, "SummaryPanel");
        if (summary != null)
        {
            var summaryCard = FindChild(summary, "Card");
            MoveChild(summaryCard, "UpgradesButton", new Vector2(-170, -160));
            var upgradesRect = FindChild(summaryCard, "UpgradesButton") as RectTransform;
            if (upgradesRect != null) { Undo.RecordObject(upgradesRect, "Setup"); upgradesRect.sizeDelta = new Vector2(310, 110); }
            var mapButton = CreateWoodButton(summaryCard, "MapButton", "Map", new Vector2(0.5f, 0.5f), new Vector2(170, -160), new Vector2(310, 110));
            SetClick(mapButton, mapScreen.Open);
        }

        // map above summary and upgrades, pause above everything
        map.transform.SetAsLastSibling();
        var pausePanel = FindChild(canvas, "PausePanel");
        if (pausePanel != null) pausePanel.SetAsLastSibling();
        map.SetActive(false);

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: map set up. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Main Menu")]
    public static void SetupMainMenu()
    {
        var canvasGo = GameObject.Find("Canvas");
        var menu = Object.FindFirstObjectByType<MainMenu>();
        if (canvasGo == null || menu == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the MainMenu scene first (it needs a Canvas and the MainMenu script).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // --- repair: an older version of this tool put the menu picture on the volume slider ---
        var slider = canvas.GetComponentInChildren<Slider>(true);
        if (slider != null)
        {
            var sliderBg = slider.transform.Find("Background");
            if (sliderBg != null && sliderBg.TryGetComponent(out Image sliderBgImage))
            {
                var r = (RectTransform)sliderBg;
                Undo.RecordObject(r, "Setup");
                Undo.RecordObject(sliderBgImage, "Setup");
                r.anchorMin = new Vector2(0f, 0.25f); r.anchorMax = new Vector2(1f, 0.75f);
                r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
                sliderBgImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
                sliderBgImage.type = Image.Type.Sliced;
                sliderBgImage.color = new Color(0.85f, 0.82f, 0.78f);
                sliderBgImage.raycastTarget = true;
            }
        }

        // --- background (direct child of the Canvas only!) ---
        Image background;
        var bgTransform = canvas.Find("Background");
        if (bgTransform != null && bgTransform.TryGetComponent(out Image existingBg))
        {
            background = existingBg;
            Undo.RecordObject(background, "Setup");
        }
        else
        {
            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(bgGo, "Setup");
            bgGo.transform.SetParent(canvas, false);
            background = bgGo.GetComponent<Image>();
        }
        var bgRect = background.rectTransform;
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one; bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;
        background.sprite = LoadSprite("Environment/MenuBackground");
        background.color = Color.white; background.raycastTarget = false;
        background.transform.SetAsFirstSibling();

        // --- title on a cream plaque ---
        var plaque = CreatePlaque(canvas, "TitlePlaque", new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(860, 230));
        plaque.transform.SetSiblingIndex(1);
        var title = FindChild(canvas, "Title");
        if (title != null)
        {
            var titleText = title.GetComponent<TMP_Text>();
            Undo.RecordObject(titleText, "Setup");
            SetRect(titleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -165), new Vector2(820, 140));
            titleText.text = "Bloom Shop"; titleText.fontSize = 110; titleText.fontStyle = FontStyles.Bold;
            titleText.color = Brown; titleText.alignment = TextAlignmentOptions.Center;
            title.SetSiblingIndex(2);
        }
        var subtitle = CreateText(canvas, "Subtitle", "a cozy flower shop in Almaty", new Vector2(0.5f, 1f), new Vector2(0, -255), new Vector2(820, 50), 36, TextAlignmentOptions.Center);
        subtitle.fontStyle = FontStyles.Italic;
        subtitle.transform.SetSiblingIndex(3);

        // --- buttons: Continue / New Game / Settings / Quit ---
        var panel = FindChild(canvas, "ButtonsPanel");
        Button continueButton = null;
        if (panel != null)
        {
            SetRect((RectTransform)panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(440, 520));
            panel.SetSiblingIndex(4);

            var play = FindChild(panel, "PlayButton");
            if (play != null)
            {
                SetWoodButton(panel, "PlayButton");
                var label = play.GetComponentInChildren<TMP_Text>(true);
                if (label != null) { Undo.RecordObject(label, "Setup"); label.text = "Continue"; }
                continueButton = play.GetComponent<Button>();
            }
            var newGame = CreateWoodButton(panel, "NewGameButton", "New Game", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440, 110));
            newGame.transform.SetSiblingIndex(play != null ? play.GetSiblingIndex() + 1 : 0);
            SetClick(newGame, menu.NewGame);
            SetWoodButton(panel, "SettingsButton");
            SetWoodButton(panel, "QuitButton");
            var quit = FindChild(panel, "QuitButton");
            if (quit != null) quit.SetAsLastSibling();
        }

        // --- decoration ---
        var decor = GetOrCreateImage(canvas, "BouquetDecor");
        SetRect(decor.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(260, 40), new Vector2(340, 520));
        decor.sprite = LoadSprite("UI/BouquetDecor"); decor.preserveAspect = true; decor.raycastTarget = false;
        decor.transform.SetSiblingIndex(5);

        // --- settings panel in the same style ---
        var settings = FindChild(canvas, "SettingsPanel");
        if (settings != null)
        {
            var overlay = settings.GetComponent<Image>();
            if (overlay != null) { Undo.RecordObject(overlay, "Setup"); overlay.sprite = null; overlay.color = new Color(0f, 0f, 0f, 0.55f); }
            var card = CreatePlaque(settings, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 680));
            card.transform.SetAsFirstSibling();

            foreach (var tmp in settings.GetComponentsInChildren<TMP_Text>(true))
            {
                Undo.RecordObject(tmp, "Setup");
                tmp.color = Brown;
            }
            foreach (var legacy in settings.GetComponentsInChildren<Text>(true))
            {
                Undo.RecordObject(legacy, "Setup");
                legacy.color = Brown;
            }
            var fill = FindChild(settings, "Fill");
            if (fill != null && fill.TryGetComponent(out Image fillImage))
            {
                Undo.RecordObject(fillImage, "Setup");
                fillImage.color = new Color(0.55f, 0.8f, 0.6f);
            }
            SetWoodButton(settings, "BackButton");
            settings.SetAsLastSibling();
        }

        var so = new SerializedObject(menu);
        if (continueButton != null) so.FindProperty("continueButton").objectReferenceValue = continueButton;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Debug.Log("Bloom Shop: main menu styled. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Wrapping")]
    public static void SetupWrapping()
    {
        var canvasGo = GameObject.Find("Canvas");
        var manager = Object.FindFirstObjectByType<ShopManager>();
        if (canvasGo == null || manager == null)
        {
            EditorUtility.DisplayDialog("Bloom Shop", "Open the Shop scene first (it needs a Canvas and a ShopManager).", "OK");
            return;
        }
        Transform canvas = canvasGo.transform;

        // column of three paper tiles in the bottom-left corner
        var panel = GetOrCreateRect(canvas, "WrapPanel");
        SetRect(panel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(100, 40), new Vector2(130, 420));
        if (!panel.TryGetComponent(out VerticalLayoutGroup column)) column = Undo.AddComponent<VerticalLayoutGroup>(panel.gameObject);
        column.spacing = 12;
        column.childAlignment = TextAnchor.LowerCenter;
        column.childControlWidth = false; column.childControlHeight = false;
        column.childForceExpandWidth = false; column.childForceExpandHeight = false;

        string[] papers = { "PaperKraft", "PaperPink", "PaperWhite" };
        var sprites = new Sprite[papers.Length];
        for (int i = 0; i < papers.Length; i++)
        {
            sprites[i] = LoadSprite("Wrapping/" + papers[i]);
            var tile = GetOrCreateImage(panel, papers[i] + "Button");
            ((RectTransform)tile.transform).sizeDelta = new Vector2(120, 120);
            if (!tile.TryGetComponent(out Button button)) button = Undo.AddComponent<Button>(tile.gameObject);
            SetButtonIcon(panel, tile.name, sprites[i]);
            SetIntClick(button, manager.SelectWrap, i + 1);   // 1 = Kraft, 2 = Pink, 3 = White
        }

        var flowerPanel = FindChild(canvas, "DaisyButton");
        panel.SetSiblingIndex(flowerPanel != null ? flowerPanel.parent.GetSiblingIndex() + 1 : canvas.childCount - 1);

        var so = new SerializedObject(manager);
        so.FindProperty("wrapPanel").objectReferenceValue = panel.gameObject;
        SetArray(so.FindProperty("wrapIcons"), sprites);
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Bloom Shop: wrapping set up. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Setup Audio (run in both scenes)")]
    public static void SetupAudio()
    {
        // --- AudioManager object with all clips ---
        var audioGo = GameObject.Find("AudioManager");
        if (audioGo == null)
        {
            audioGo = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(audioGo, "Setup");
        }
        if (!audioGo.TryGetComponent(out AudioManager audio)) audio = Undo.AddComponent<AudioManager>(audioGo);
        var audioSo = new SerializedObject(audio);
        audioSo.FindProperty("music").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/BackgroundMusic.mp3");
        audioSo.FindProperty("click").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Click.mp3");
        audioSo.FindProperty("coin").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Coin.mp3");
        audioSo.FindProperty("success").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Success.mp3");
        audioSo.FindProperty("error").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Error.mp3");
        audioSo.ApplyModifiedProperties();

        // --- main menu: "Music" + "Sounds" sliders instead of one "Volume" ---
        var menu = Object.FindFirstObjectByType<MainMenu>();
        if (menu != null)
        {
            var menuSo = new SerializedObject(menu);
            var musicSlider = menuSo.FindProperty("volumeSlider").objectReferenceValue as Slider;
            if (musicSlider != null)
            {
                Transform container = musicSlider.transform.parent;
                Transform musicLabel = FindChild(container, "VolumeLabel");
                if (musicLabel != null && musicLabel.TryGetComponent(out TMP_Text musicLabelText))
                {
                    Undo.RecordObject(musicLabelText, "Setup");
                    musicLabelText.text = "Music";
                }
                Undo.RecordObject(musicSlider, "Setup");
                musicSlider.value = 0.35f;

                // copy label + slider for sound effects, placed right after the music slider
                var soundSliderTr = FindChild(container, "SoundSlider");
                if (soundSliderTr == null)
                {
                    int index = musicSlider.transform.GetSiblingIndex() + 1;
                    if (musicLabel != null)
                    {
                        var labelCopy = Object.Instantiate(musicLabel.gameObject, container);
                        labelCopy.name = "SoundLabel";
                        Undo.RegisterCreatedObjectUndo(labelCopy, "Setup");
                        labelCopy.GetComponent<TMP_Text>().text = "Sounds";
                        labelCopy.transform.SetSiblingIndex(index++);
                    }
                    var sliderCopy = Object.Instantiate(musicSlider.gameObject, container);
                    sliderCopy.name = "SoundSlider";
                    Undo.RegisterCreatedObjectUndo(sliderCopy, "Setup");
                    sliderCopy.transform.SetSiblingIndex(index);
                    soundSliderTr = sliderCopy.transform;
                }
                var soundSlider = soundSliderTr.GetComponent<Slider>();
                Undo.RecordObject(soundSlider, "Setup");
                soundSlider.value = 1f;
                for (int i = soundSlider.onValueChanged.GetPersistentEventCount() - 1; i >= 0; i--)
                    UnityEventTools.RemovePersistentListener(soundSlider.onValueChanged, i);
                UnityEventTools.AddPersistentListener(soundSlider.onValueChanged, menu.SetSoundVolume);
                EditorUtility.SetDirty(soundSlider);

                menuSo.FindProperty("soundSlider").objectReferenceValue = soundSlider;
                menuSo.ApplyModifiedProperties();

                // the settings card gets a bit taller for the extra slider
                var card = FindChild(container.root, "Card");
                if (card != null && card.parent != null && card.parent.name == "SettingsPanel")
                {
                    var cardRect = (RectTransform)card;
                    Undo.RecordObject(cardRect, "Setup");
                    cardRect.sizeDelta = new Vector2(cardRect.sizeDelta.x, 820);
                }
                var containerRect = (RectTransform)container;
                Undo.RecordObject(containerRect, "Setup");
                containerRect.sizeDelta = new Vector2(containerRect.sizeDelta.x, Mathf.Max(containerRect.sizeDelta.y, 600));
            }
        }

        EditorSceneManager.MarkSceneDirty(audioGo.scene);
        Debug.Log("Bloom Shop: audio set up in this scene. Press Cmd+S to save the scene.");
    }

    [MenuItem("Tools/Bloom Shop/Reset Save")]
    public static void ResetSave()
    {
        if (EditorUtility.DisplayDialog("Bloom Shop", "Delete saved progress (day, coins, rating)?", "Delete", "Cancel"))
        {
            SaveSystem.ResetProgress();
            Debug.Log("Bloom Shop: progress reset.");
        }
    }

    private static Image CreatePlaque(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var plaque = GetOrCreateImage(parent, name);
        SetRect(plaque.rectTransform, anchor, anchor, pos, size);
        plaque.sprite = RoundedSprite(); plaque.type = Image.Type.Sliced; plaque.color = Cream;
        AddOutline(plaque.gameObject);
        plaque.transform.SetAsLastSibling();
        return plaque;
    }

    private static GameObject CreateOverlay(Transform canvas, string name)
    {
        var overlay = GetOrCreateImage(canvas, name);
        var r = overlay.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        overlay.sprite = null; overlay.color = new Color(0f, 0f, 0f, 0.55f);
        overlay.raycastTarget = true; // blocks clicks on the shop behind it
        overlay.gameObject.SetActive(true);
        return overlay.gameObject;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var existing = FindChild(parent, name);
        TextMeshProUGUI tmp;
        if (existing != null && existing.TryGetComponent(out tmp)) Undo.RecordObject(tmp, "Setup");
        else
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            Undo.RegisterCreatedObjectUndo(go, "Setup");
            go.transform.SetParent(parent, false);
            tmp = go.GetComponent<TextMeshProUGUI>();
        }
        SetRect(tmp.rectTransform, anchor, anchor, pos, size);
        if (tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = text; tmp.fontSize = fontSize; tmp.alignment = alignment;
        tmp.color = Brown; tmp.fontStyle = FontStyles.Bold; tmp.raycastTarget = false;
        tmp.transform.SetAsLastSibling();
        return tmp;
    }

    private static Button CreateWoodButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var img = GetOrCreateImage(parent, name);
        SetRect(img.rectTransform, anchor, anchor, pos, size);
        if (!img.TryGetComponent(out Button button)) button = Undo.AddComponent<Button>(img.gameObject);
        if (img.GetComponentInChildren<TMP_Text>(true) == null)
        {
            var text = CreateText(img.transform, "Text", label, new Vector2(0.5f, 0.5f), Vector2.zero, size, 40, TextAlignmentOptions.Center);
            var tr = text.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
        }
        img.transform.SetAsLastSibling();
        SetWoodButton(parent, name);
        return button;
    }

    private static void SetClick(Button button, UnityAction action)
    {
        Undo.RecordObject(button, "Setup");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    // ---------- helpers ----------

    private static Sprite LoadSprite(string relativePath)
    {
        string path = SpritesPath + relativePath + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("Bloom Shop: sprite not found: " + path);
        return sprite;
    }

    private static Transform FindChild(Transform root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    private static Image GetOrCreateImage(Transform parent, string name)
    {
        var existing = FindChild(parent, name);
        if (existing != null && existing.TryGetComponent(out Image img)) { Undo.RecordObject(img, "Setup"); return img; }
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Setup");
        go.transform.SetParent(parent, false);
        return go.GetComponent<Image>();
    }

    private static RectTransform GetOrCreateRect(Transform parent, string name)
    {
        var existing = FindChild(parent, name);
        if (existing != null) return (RectTransform)existing;
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Setup");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        Undo.RecordObject(rt, "Setup");
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, anchorMin.y == 0f && anchorMax.y == 0f ? 0f : 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static void AddRowLayout(GameObject go, float spacing)
    {
        if (!go.TryGetComponent(out HorizontalLayoutGroup row)) row = Undo.AddComponent<HorizontalLayoutGroup>(go);
        row.spacing = spacing;
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = false; row.childControlHeight = false;
        row.childForceExpandWidth = false; row.childForceExpandHeight = false;
    }

    private static readonly Color Cream = new Color(1f, 0.96f, 0.88f);
    private static readonly Color Brown = new Color32(0x6B, 0x42, 0x26, 0xFF);

    private static Sprite RoundedSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

    private static void AddOutline(GameObject go)
    {
        if (!go.TryGetComponent(out Outline outline)) outline = Undo.AddComponent<Outline>(go);
        outline.effectColor = Brown;
        outline.effectDistance = new Vector2(3, -3);
    }

    private static void SetButtonColors(Button button)
    {
        Undo.RecordObject(button, "Setup");
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.90f, 0.84f);
        colors.pressedColor = new Color(0.85f, 0.77f, 0.66f);
        colors.selectedColor = Color.white;
        button.colors = colors;
    }

    // Flower button = cream rounded tile with the flower picture inside
    private static void SetButtonIcon(Transform canvas, string buttonName, Sprite sprite)
    {
        var button = FindChild(canvas, buttonName);
        if (button == null || sprite == null) return;
        var img = button.GetComponent<Image>();
        Undo.RecordObject(img, "Setup");
        img.sprite = RoundedSprite(); img.type = Image.Type.Sliced; img.preserveAspect = false; img.color = Cream;
        AddOutline(button.gameObject);
        SetButtonColors(button.GetComponent<Button>());

        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) Undo.DestroyObjectImmediate(label.gameObject);

        var icon = GetOrCreateImage(button, "Icon");
        var r = icon.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(18, 18); r.offsetMax = new Vector2(-18, -18);
        icon.sprite = sprite; icon.preserveAspect = true; icon.raycastTarget = false;
    }

    // Serve / Clear = wooden plank button with brown text
    private static void SetWoodButton(Transform canvas, string buttonName)
    {
        var button = FindChild(canvas, buttonName);
        if (button == null) return;
        string path = SpritesPath + "UI/ButtonWood.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.spriteBorder == Vector4.zero)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteBorder = new Vector4(50, 50, 50, 50); // keeps rounded corners when stretched
            importer.SaveAndReimport();
        }
        var img = button.GetComponent<Image>();
        Undo.RecordObject(img, "Setup");
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path); img.type = Image.Type.Sliced; img.color = Color.white;
        SetButtonColors(button.GetComponent<Button>());
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) { Undo.RecordObject(label, "Setup"); label.color = Brown; label.fontSize = 40; label.fontStyle = FontStyles.Bold; }
    }

    private static void SetArray(SerializedProperty prop, Object[] values)
    {
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
