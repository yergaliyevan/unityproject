using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One place at the counter. Shows a customer, their order bubble and patience bar.
public class CustomerSlot : MonoBehaviour
{
    private enum State { Empty, Waiting, Leaving }

    [SerializeField] private GameObject content;      // everything visible; hidden when the slot is empty
    [SerializeField] private Image customerImage;
    [SerializeField] private Transform orderIcons;
    [SerializeField] private TMP_Text bubbleText;     // riddle text or reaction ("Thank you!")
    [SerializeField] private GameObject patienceBar;
    [SerializeField] private Image patienceFill;
    [SerializeField] private float iconSize = 60f;
    [SerializeField] private float reactionSeconds = 2f;  // how long "Thank you!" stays before the customer leaves

    private State state = State.Empty;
    private float patience;

    public bool IsEmpty => state == State.Empty;
    public bool IsWaiting => state == State.Waiting;
    public CustomerProfile Profile { get; private set; }
    public Order Order { get; private set; }
    public float TimeLeft { get; private set; }
    public float Patience01 => patience > 0f ? Mathf.Clamp01(TimeLeft / patience) : 0f;

    private void Awake()
    {
        Clear();
    }

    public void Arrive(CustomerProfile profile, Order order, float patienceSeconds, Sprite[] flowerIcons, Sprite wrapIcon)
    {
        StopAllCoroutines();
        state = State.Waiting;
        Profile = profile;
        Order = order;
        patience = patienceSeconds;
        TimeLeft = patienceSeconds;

        content.SetActive(true);
        customerImage.sprite = profile.sprite;
        patienceBar.SetActive(true);

        if (order.IsRiddle)
        {
            UiIcons.Show(orderIcons, new List<FlowerType>(), flowerIcons, iconSize);
            string wrapLine = order.wrap != WrapType.None ? $"  <i>in {order.wrap.ToString().ToLower()} paper</i>" : "";
            bubbleText.text = $"\"{order.riddle.text}\"\n<b>x{order.count}</b>{wrapLine}";
            bubbleText.gameObject.SetActive(true);
        }
        else
        {
            bubbleText.gameObject.SetActive(false);
            UiIcons.Show(orderIcons, order.flowers, flowerIcons, iconSize, wrapIcon);
        }
        UpdatePatienceBar();
    }

    // Returns true when the customer has run out of patience
    public bool Tick(float deltaTime)
    {
        if (state != State.Waiting) return false;
        TimeLeft -= deltaTime;
        UpdatePatienceBar();
        return TimeLeft <= 0f;
    }

    // Customer reacts and walks away after a short delay
    public void Leave(string reaction)
    {
        state = State.Leaving;
        patienceBar.SetActive(false);
        UiIcons.Show(orderIcons, new List<FlowerType>(), null, iconSize);
        bubbleText.text = reaction;
        bubbleText.gameObject.SetActive(true);
        StopAllCoroutines();
        StartCoroutine(ClearAfterDelay());
    }

    public void Clear()
    {
        StopAllCoroutines();
        state = State.Empty;
        Profile = null;
        Order = null;
        if (content != null) content.SetActive(false);
    }

    private IEnumerator ClearAfterDelay()
    {
        yield return new WaitForSeconds(reactionSeconds);
        Clear();
    }

    private void UpdatePatienceBar()
    {
        float t = Patience01;
        patienceFill.fillAmount = t;
        patienceFill.color = Color.Lerp(new Color(0.9f, 0.4f, 0.4f), new Color(0.55f, 0.8f, 0.6f), t); // red -> green
    }
}
