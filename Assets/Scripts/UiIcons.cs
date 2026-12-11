using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Shows a row of flower icons inside a parent with a Horizontal Layout Group
public static class UiIcons
{
    // extra: optional picture shown after the flowers (e.g. wrapping paper)
    public static void Show(Transform parent, List<FlowerType> flowers, Sprite[] icons, float size, Sprite extra = null)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Object.Destroy(parent.GetChild(i).gameObject);
        }
        int total = flowers.Count + (extra != null ? 1 : 0);
        if (total == 0) return;

        // shrink icons if they don't fit into the parent
        var parentRect = (RectTransform)parent;
        var row = parent.GetComponent<HorizontalLayoutGroup>();
        float spacing = row != null ? row.spacing : 0f;
        float fitWidth = (parentRect.rect.width - spacing * (total - 1)) / total;
        size = Mathf.Min(size, fitWidth, parentRect.rect.height);

        foreach (FlowerType flower in flowers)
        {
            CreateIcon(parent, flower.ToString(), icons[(int)flower], size);
        }
        if (extra != null) CreateIcon(parent, "Extra", extra, size);
    }

    private static void CreateIcon(Transform parent, string name, Sprite sprite, float size)
    {
        var icon = new GameObject(name, typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(parent, false);
        ((RectTransform)icon.transform).sizeDelta = new Vector2(size, size);

        var image = icon.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false; // icons should not block clicks
    }
}
