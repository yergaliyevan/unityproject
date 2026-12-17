using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// one place at the counter: shows a customer, their order and a patience bar
public class CustomerSlot : MonoBehaviour
{
    [SerializeField] private GameObject content;      // customer + bubble + bar, hidden when the place is empty
    [SerializeField] private Image customerImage;
    [SerializeField] private Transform orderIcons;
    [SerializeField] private TMP_Text bubbleText;     // riddle text or "Thank you!"
    [SerializeField] private GameObject patienceBar;
    [SerializeField] private Image patienceFill;
    [SerializeField] private Image iconPrefab;        // FlowerIcon prefab
    [SerializeField] private float iconSize = 60f;
    [SerializeField] private float reactionSeconds = 2f;  // how long the customer talks before leaving
    [SerializeField] private Color lowPatienceColor = new Color(0.9f, 0.4f, 0.4f);   // red
    [SerializeField] private Color fullPatienceColor = new Color(0.55f, 0.8f, 0.6f); // green

    private CustomerProfile profile;
    private Order order;
    private float patience;   // all patience in seconds
    private float timeLeft;
    private bool isEmpty = true;
    private bool isWaiting = false;

    private void Awake()
    {
        Clear();
    }

    public bool IsEmpty()
    {
        return isEmpty;
    }

    public bool IsWaiting()
    {
        return isWaiting;
    }

    public CustomerProfile GetProfile()
    {
        return profile;
    }

    public Order GetOrder()
    {
        return order;
    }

    // 1 = just came, 0 = no time left
    public float GetPatiencePercent()
    {
        if (patience <= 0f) return 0f;
        return Mathf.Clamp01(timeLeft / patience);
    }

    // a new customer comes to this place
    public void Arrive(CustomerProfile newProfile, Order newOrder, float patienceSeconds, Sprite[] flowerIcons, Sprite wrapIcon)
    {
        StopAllCoroutines();
        profile = newProfile;
        order = newOrder;
        patience = patienceSeconds;
        timeLeft = patienceSeconds;
        isEmpty = false;
        isWaiting = true;

        content.SetActive(true);
        patienceBar.SetActive(true);
        customerImage.sprite = profile.sprite;

        if (order.riddle != null)
        {
            // riddle: text instead of flower icons
            UiIcons.Clear(orderIcons);
            bubbleText.text = order.riddle.text + "\n<b>x" + order.count + "</b>";
            if (order.wrap != WrapType.None)
            {
                bubbleText.text += "  <i>in " + order.wrap.ToString().ToLower() + " paper</i>";
            }
            bubbleText.gameObject.SetActive(true);
        }
        else
        {
            bubbleText.gameObject.SetActive(false);
            UiIcons.Show(orderIcons, iconPrefab, order.flowers, flowerIcons, iconSize, wrapIcon);
        }
        UpdatePatienceBar();
    }

    // called every frame, returns true when the customer has no time left
    public bool Tick(float deltaTime)
    {
        if (!isWaiting) return false;
        timeLeft -= deltaTime;
        UpdatePatienceBar();
        return timeLeft <= 0f;
    }

    // the customer says something and leaves after a short time
    public void Leave(string reaction)
    {
        isWaiting = false;
        patienceBar.SetActive(false);
        UiIcons.Clear(orderIcons);
        bubbleText.text = reaction;
        bubbleText.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(ClearAfterDelay());
    }

    public void Clear()
    {
        StopAllCoroutines();
        isEmpty = true;
        isWaiting = false;
        profile = null;
        order = null;
        content.SetActive(false);
    }

    private IEnumerator ClearAfterDelay()
    {
        yield return new WaitForSeconds(reactionSeconds);
        Clear();
    }

    // the bar gets shorter and changes from green to red
    private void UpdatePatienceBar()
    {
        float percent = GetPatiencePercent();
        patienceFill.fillAmount = percent;
        patienceFill.color = Color.Lerp(lowPatienceColor, fullPatienceColor, percent);
    }
}
