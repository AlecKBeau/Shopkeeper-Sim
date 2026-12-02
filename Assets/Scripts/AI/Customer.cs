using System.Collections.Generic;
using UnityEngine;
using TMPro;

// AI-controlled customer: walks in along a path, waits in line, reacts to offers, then walks out
public class Customer : MonoBehaviour, IInteractable
{
    private enum State { WalkingIn, Waiting, WalkingOut }
    public enum Gender { Any, Male, Female }

    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private TextMeshPro speechLabel;
    [SerializeField] private Gender spriteGender = Gender.Any; // Which characters this sprite can play

    public CustomerData Data { get; private set; }
    public Gender SpriteGender => spriteGender;
    public bool IsLeaving => state == State.WalkingOut;
    public bool CanServe => state == State.Waiting;
    public int LastOfferId { get; set; }
    public float PatienceLeft => Mathf.Max(0f, patienceSeconds - waitTimer);
    public bool IsBeingServed => PriceSelectUI.Instance != null && PriceSelectUI.Instance.CurrentCustomer == this;

    private readonly Queue<Vector3> waypoints = new Queue<Vector3>();
    private Animator animator;
    private State state;
    private Vector3 exitPosition;
    private float waitTimer;
    private float patienceSeconds;
    private bool exitRecorded;
    private int startingSatisfaction;
    private bool facingRight;
    private string currentAnimState;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // Called by CustomerSpawner right after the server creates this customer
    public void Init(CustomerData data, IEnumerable<Vector3> routeToRegister, Vector3 exitPos, float patience)
    {
        Data = data;
        patienceSeconds = patience;
        startingSatisfaction = data.satisfaction;
        exitPosition = exitPos;
        state = State.WalkingIn;
        name = $"Customer - {data.name}";

        SetPath(routeToRegister);

        if (speechLabel == null) speechLabel = CreateLabel();
        UpdateLabel();
        UpdateAnimation(isWalking: true);
    }

    // Allows CustomerSpawner to shift a customer forward in the register line when someone leaves
    public void SetPath(IEnumerable<Vector3> points)
    {
        waypoints.Clear();
        if (points == null) return;

        foreach (Vector3 point in points)
        {
            waypoints.Enqueue(point);
        }

        if (waypoints.Count > 0 && state == State.Waiting)
        {
            state = State.WalkingIn;
        }
    }

    // True when this kind of sprite can play a character - "any" (or a blank gender from an older server) fits everything
    public static bool SpriteFits(Gender sprite, string characterGender) =>
        sprite == Gender.Any
        || string.IsNullOrEmpty(characterGender)
        || characterGender.Equals("any", System.StringComparison.OrdinalIgnoreCase)
        || characterGender.Equals(sprite.ToString(), System.StringComparison.OrdinalIgnoreCase);

    // Holding an item opens the price picker, empty hands just repeat the request
    public void Interact(PlayerHands playerHands)
    {
        if (!CanServe || PriceSelectUI.Instance == null) return;

        ItemSO offered = GetOfferedItem(playerHands);
        if (offered == null)
        {
            Say($"I'm looking for a {Data.wants}. Grab one off the shelf!");
            return;
        }
        PriceSelectUI.Instance.Open(this, playerHands, offered);
    }

    public string GetInteractionPrompt() => Data != null ? $"Sell to {Data.name}" : "";

    // Updates local copy of the customer after each server response
    public void UpdateData(CustomerData newData)
    {
        Data.satisfaction = newData.satisfaction;
        Data.status = newData.status;
        Data.offers_left = newData.offers_left;
        waitTimer = 0f;
        if (!string.IsNullOrEmpty(newData.say)) Say(newData.say);
    }

    public void Say(string line)
    {
        Data.say = line;
        UpdateLabel();
    }

    // Walk out of the shop and record how much their mood changed
    public void Leave()
    {
        if (state == State.WalkingOut) return;
        state = State.WalkingOut;
        waypoints.Clear();
        waypoints.Enqueue(exitPosition);

        if (!exitRecorded && ShopManager.Instance != null)
        {
            ShopManager.Instance.RecordCustomerExit(Data.satisfaction - startingSatisfaction);
            exitRecorded = true;
        }
        UpdateLabel();
    }

    private void Update()
    {
        if (Data == null) return;

        switch (state)
        {
            case State.WalkingIn:
                if (FollowWaypoints())
                {
                    state = State.Waiting;
                    UpdateAnimation(isWalking: false);
                }
                break;

            case State.Waiting:
                UpdateAnimation(isWalking: false);
                if (IsBeingServed) break;
                waitTimer += Time.deltaTime;
                if (waitTimer >= patienceSeconds)
                {
                    Data.satisfaction = Mathf.Max(0, Data.satisfaction - 30);
                    Say("Forget it, I've waited long enough!");
                    Leave();
                }
                break;

            case State.WalkingOut:
                if (FollowWaypoints())
                {
                    Destroy(gameObject);
                }
                break;
        }
    }

    private bool FollowWaypoints()
    {
        if (waypoints.Count == 0)
        {
            UpdateAnimation(isWalking: false);
            return true;
        }

        Vector3 target = waypoints.Peek();
        Vector3 delta = target - transform.position;

        if (Mathf.Abs(delta.x) > 0.02f)
        {
            facingRight = delta.x > 0f;
        }

        UpdateAnimation(isWalking: true);
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);

        if (Vector3.Distance(transform.position, target) < 0.02f)
        {
            waypoints.Dequeue();
        }

        return waypoints.Count == 0;
    }

    private void UpdateAnimation(bool isWalking)
    {
        if (animator == null) return;

        string nextState = facingRight
            ? (isWalking ? "WalkRight" : "IdleRight")
            : (isWalking ? "WalkLeft" : "IdleLeft");

        if (nextState == currentAnimState) return;
        currentAnimState = nextState;
        animator.Play(nextState, 0, 0f);
    }

    // Prefers the item the customer asked for if the player is holding it
    private ItemSO GetOfferedItem(PlayerHands playerHands)
    {
        ItemSO fallback = null;
        foreach (ItemSO item in playerHands.hands)
        {
            if (item == null) continue;
            if (string.Equals(item.itemName, Data.wants, System.StringComparison.OrdinalIgnoreCase)) return item;
            if (fallback == null) fallback = item;
        }
        return fallback;
    }

    // Tell the server to forget this customer once they're gone
    private void OnDestroy()
    {
        if (Data != null && AIServerClient.Instance != null)
        {
            AIServerClient.Instance.RemoveCustomer(Data.session_id);
        }
    }

    private void UpdateLabel()
    {
        if (speechLabel == null || Data == null) return;
        string header = IsLeaving ? $"<b>{Data.name}</b>" : $"<b>{Data.name}</b> <size=85%>(wants {Data.wants})</size>";
        speechLabel.text = string.IsNullOrEmpty(Data.say) ? header : $"<size=85%>\"{Data.say}\"</size>\n{header}";
    }

    // Counter-scales against parent scale (such as 2x characters) so text stays readable
    private TextMeshPro CreateLabel()
    {
        var go = new GameObject("Speech Label");
        go.transform.SetParent(transform, false);

        Vector3 parentScale = transform.lossyScale;
        float invX = Mathf.Approximately(parentScale.x, 0f) ? 1f : 1f / parentScale.x;
        float invY = Mathf.Approximately(parentScale.y, 0f) ? 1f : 1f / parentScale.y;

        go.transform.localScale = new Vector3(invX, invY, 1f);
        go.transform.localPosition = new Vector3(0f, 2f * invY, 0f);

        var label = go.AddComponent<TextMeshPro>();
        label.fontSize = 3f;
        label.alignment = TextAlignmentOptions.Bottom;
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.rectTransform.sizeDelta = new Vector2(5f, 2f);
        label.sortingOrder = 100;
        return label;
    }
}