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

        var customer = GetOrCreateImage(canvas, "Customer");
        SetRect(customer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 290), new Vector2(500, 590));
        customer.sprite = customerSprites[0];
        customer.preserveAspect = true;
        customer.raycastTarget = false;
        var background = FindChild(canvas, "Background");
        int baseIndex = background != null ? background.GetSiblingIndex() + 1 : 0;
        customer.transform.SetSiblingIndex(baseIndex);

        // 3. Order bubble with icons and patience bar
        var bubble = GetOrCreateImage(canvas, "OrderBubble");
        SetRect(bubble.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(470, 580), new Vector2(420, 360));
        bubble.sprite = LoadSprite("UI/OrderBubble");
        bubble.preserveAspect = true;
        bubble.raycastTarget = false;
        bubble.transform.SetSiblingIndex(baseIndex + 1);

        var orderIcons = GetOrCreateRect(bubble.transform, "OrderIcons");
        orderIcons.anchorMin = Vector2.zero; orderIcons.anchorMax = Vector2.one;
        orderIcons.offsetMin = new Vector2(70, 130); orderIcons.offsetMax = new Vector2(-55, -75);
        AddRowLayout(orderIcons.gameObject, 5);

        var patienceBar = GetOrCreateImage(bubble.transform, "PatienceBar");
        SetRect(patienceBar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 105), new Vector2(260, 18));
        patienceBar.color = new Color(0.85f, 0.82f, 0.78f);
        patienceBar.raycastTarget = false;

        var patienceFill = GetOrCreateImage(patienceBar.transform, "PatienceFill");
        var fillRect = patienceFill.rectTransform;
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        patienceFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        patienceFill.type = Image.Type.Filled;
        patienceFill.fillMethod = Image.FillMethod.Horizontal;
        patienceFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        patienceFill.raycastTarget = false;

        // 4. Bouquet icons on the counter
        var bouquetIcons = GetOrCreateRect(canvas, "BouquetIcons");
        SetRect(bouquetIcons, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 250), new Vector2(700, 120));
        bouquetIcons.pivot = new Vector2(0.5f, 0f);
        AddRowLayout(bouquetIcons.gameObject, 5);
        bouquetIcons.SetSiblingIndex(baseIndex + 2);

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
        so.FindProperty("customerImage").objectReferenceValue = customer;
        SetArray(so.FindProperty("customerSprites"), customerSprites);
        so.FindProperty("orderIconsParent").objectReferenceValue = orderIcons;
        so.FindProperty("patienceFill").objectReferenceValue = patienceFill;
        so.FindProperty("bouquetIconsParent").objectReferenceValue = bouquetIcons;
        SetArray(so.FindProperty("flowerIcons"), new Object[] { rose, tulip, daisy });
        if (coinsTextTr != null) so.FindProperty("coinsText").objectReferenceValue = coinsTextTr.GetComponent<TMP_Text>();
        so.FindProperty("patienceSeconds").floatValue = 12f;
        so.FindProperty("orderIconSize").floatValue = 75f;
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
