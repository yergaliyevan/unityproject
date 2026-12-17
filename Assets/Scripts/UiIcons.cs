using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// shows a row of flower icons (parent has a Horizontal Layout Group)
public static class UiIcons
{
    public static void Show(Transform parent, Image iconPrefab, List<FlowerType> flowers, Sprite[] icons, float size, Sprite extra = null)
    {
        Clear(parent);

        int total = flowers.Count;
        if (extra != null) total++;
        if (total == 0) return;

        // make icons smaller if they don't fit
        RectTransform parentRect = parent.GetComponent<RectTransform>();
        float spacing = parent.GetComponent<HorizontalLayoutGroup>().spacing;
        float fitWidth = (parentRect.rect.width - spacing * (total - 1)) / total;
        size = Mathf.Min(size, fitWidth, parentRect.rect.height);

        foreach (FlowerType flower in flowers)
        {
            CreateIcon(parent, iconPrefab, icons[(int)flower], size);
        }
        if (extra != null) CreateIcon(parent, iconPrefab, extra, size);
    }

    // removes all old icons
    public static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.Destroy(parent.GetChild(i).gameObject);
        }
    }

    private static void CreateIcon(Transform parent, Image iconPrefab, Sprite sprite, float size)
    {
        Image icon = Object.Instantiate(iconPrefab, parent);
        icon.sprite = sprite;
        icon.rectTransform.sizeDelta = new Vector2(size, size);
    }
}
