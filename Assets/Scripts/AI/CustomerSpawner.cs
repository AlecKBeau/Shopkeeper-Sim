using System.Collections.Generic;
using UnityEngine;

// Difficulty for one level - harder levels let more customers into the shop at once
[System.Serializable]
public class SpawnLevel
{
    public int maxCustomers = 1;
    public float patienceSeconds = 30f; // How long a customer waits to be helped before leaving
    public float minSpawnDelay = 5f;    // Gap before the next customer comes in
    public float maxSpawnDelay = 10f;
}

// Spawns up to 3 customers from 3 prefabs, routing the first left of the fruit stand
// and additional customers right of the fruit stand into a left-to-right register line
public class CustomerSpawner : MonoBehaviour
{
    private const int MaxRegisterLineSize = 3;

    [Header("Spawning")]
    [SerializeField] private Customer[] customerPrefabs;     // Assign your 3 customer prefabs here - each one's Sprite Gender decides who it can play
    [SerializeField] private string[] characterIds;        // Leave empty for random characters from the server

    [Header("Levels")]
    [SerializeField] private int currentLevel;             // Index into levels, can be changed during Play
    [SerializeField] private SpawnLevel[] levels =
    {
        new SpawnLevel { maxCustomers = 1 },
        new SpawnLevel { maxCustomers = 2 },
        new SpawnLevel { maxCustomers = 3, patienceSeconds = 25f, minSpawnDelay = 4f, maxSpawnDelay = 8f },
    };

    [Header("Door & Register Paths")]
    [SerializeField] private Transform exitPoint;          // Where customers enter/leave - defaults to this object
    [SerializeField] private Transform[] leftOfStandWaypoints;
    [SerializeField] private Transform[] rightOfStandWaypoints;
    // Order these 3 transforms from LEFT to RIGHT along the cash register
    [SerializeField] private Transform[] registerLineSlots;

    private readonly List<Customer> customers = new List<Customer>();
    private float spawnTimer;
    private bool serverReady;
    private bool waitingOnServer;
    private float spawnRateMultiplier = 1f;
    private int maxCustomersOverride;
    private float spawnDelayOverride;

    public int MaxCustomers
    {
        get
        {
            int cap = maxCustomersOverride > 0 ? maxCustomersOverride : Level.maxCustomers;
            return Mathf.Min(cap, MaxRegisterLineSize);
        }
    }

    public SpawnLevel Level => levels[Mathf.Clamp(currentLevel, 0, levels.Length - 1)];

    public void SetLevel(int level) => currentLevel = Mathf.Clamp(level, 0, levels.Length - 1);

    public void SetSpawnRateMultiplier(float multiplier) => spawnRateMultiplier = multiplier > 0f ? multiplier : 1f;

    public void SetMaxCustomers(int max) => maxCustomersOverride = Mathf.Max(0, max);

    public void SetSpawnDelay(float seconds) => spawnDelayOverride = Mathf.Max(0f, seconds);

    public static float ScaleDelay(float delay, float multiplier) => multiplier > 0f ? delay / multiplier : delay;

    private void Awake()
    {
        gameObject.AddComponent<PatienceClockUI>().Init(customers);
    }

    private void Start()
    {
        if (AIServerClient.Instance == null)
        {
            Debug.LogError("[AI] No AIServerClient in the scene - add one to use CustomerSpawner.");
            enabled = false;
            return;
        }
        AIServerClient.Instance.CheckHealth(
            health =>
            {
                AIServerClient.Instance.ResetCustomers(() => serverReady = true);
                if (!health.ollama_reachable) Debug.LogWarning("[AI] Server is up but can't reach Ollama - run `ollama serve`.");
                else if (!health.model_installed) Debug.LogWarning($"[AI] Ollama model missing - run `ollama pull {health.model}`.");
                else Debug.Log($"[AI] Connected to AI server ({health.model}).");
            },
            error => Debug.LogWarning($"[AI] AI server not reachable, customers won't spawn. Start it with `python server.py` in AI-server/. ({error})"));
    }

    private void Update()
    {
        if (!serverReady || waitingOnServer) return;

        int beforeCount = customers.Count;
        customers.RemoveAll(c => c == null);
        if (customers.Count != beforeCount)
        {
            ReassignLineSlots();
        }

        if (customers.Count >= MaxCustomers) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f) SpawnCustomer();
    }

    private void SpawnCustomer()
    {
        string characterId = PickCharacterId();
        if (characterId == null)
        {
            ResetSpawnTimer();
            return;
        }
        ShopItemData[] items = ShopManager.Instance != null ? ShopManager.Instance.GetShopItems() : null;

        waitingOnServer = true;
        AIServerClient.Instance.SpawnCustomer(characterId, items,
            data =>
            {
                waitingOnServer = false;
                customers.RemoveAll(c => c == null);
                if (customers.Count >= MaxCustomers)
                {
                    ResetSpawnTimer();
                    return;
                }

                int lineIndex = customers.Count; // 0 = first customer, 1 = second, 2 = third
                Vector3 doorPos = exitPoint != null ? exitPoint.position : transform.position;
                List<Vector3> route = BuildRouteForSlot(lineIndex);

                Customer prefabToUse = GetPrefabFor(data.gender);
                Customer customer = prefabToUse != null
                    ? Instantiate(prefabToUse, doorPos, Quaternion.identity)
                    : CreatePlaceholderCustomer(doorPos);

                customer.Init(data, route, doorPos, Level.patienceSeconds);
                customers.Add(customer);
                ResetSpawnTimer();
            },
            error =>
            {
                waitingOnServer = false;
                ResetSpawnTimer();
                Debug.LogWarning($"[AI] Couldn't spawn customer: {error}");
            });
    }

    // Slot 0 goes left of the fruit stand; slots 1 and 2 go right of the fruit stand into the line
    private List<Vector3> BuildRouteForSlot(int slotIndex)
    {
        var route = new List<Vector3>();
        Transform[] sidePath = slotIndex == 0 ? leftOfStandWaypoints : rightOfStandWaypoints;

        if (sidePath != null)
        {
            foreach (Transform wp in sidePath)
            {
                if (wp != null) route.Add(wp.position);
            }
        }

        if (registerLineSlots != null && slotIndex < registerLineSlots.Length && registerLineSlots[slotIndex] != null)
        {
            route.Add(registerLineSlots[slotIndex].position);
        }

        return route;
    }

    private void ReassignLineSlots()
    {
        for (int i = 0; i < customers.Count && i < MaxRegisterLineSize; i++)
        {
            if (customers[i] != null && !customers[i].IsLeaving)
            {
                customers[i].SetPath(BuildRouteForSlot(i));
            }
        }
    }

    // Random prefab whose sprite fits the character's gender, falling back to any prefab if none fit
    private Customer GetPrefabFor(string gender)
    {
        if (customerPrefabs == null || customerPrefabs.Length == 0) return null;

        var valid = new List<Customer>();
        var matching = new List<Customer>();
        foreach (Customer prefab in customerPrefabs)
        {
            if (prefab == null) continue;
            valid.Add(prefab);
            if (Customer.SpriteFits(prefab.SpriteGender, gender)) matching.Add(prefab);
        }

        if (matching.Count == 0 && valid.Count > 0)
        {
            Debug.LogWarning($"[AI] No customer prefab fits gender '{gender}' - using a random one. Set Sprite Gender on the prefabs.");
        }

        List<Customer> pool = matching.Count > 0 ? matching : valid;
        return pool.Count > 0 ? pool[Random.Range(0, pool.Count)] : null;
    }

    private void ResetSpawnTimer() =>
        spawnTimer = spawnDelayOverride > 0f
            ? spawnDelayOverride
            : ScaleDelay(Random.Range(Level.minSpawnDelay, Level.maxSpawnDelay), spawnRateMultiplier);

    private string PickCharacterId()
    {
        if (characterIds == null || characterIds.Length == 0) return "";
        var available = new List<string>();
        foreach (string id in characterIds)
        {
            if (!customers.Exists(c => string.Equals(c.Data.character_id, id, System.StringComparison.OrdinalIgnoreCase)))
                available.Add(id);
        }
        return available.Count > 0 ? available[Random.Range(0, available.Count)] : null;
    }

    // Coloured square on the Interactable layer, fallback if no prefabs are assigned
    private Customer CreatePlaceholderCustomer(Vector3 position)
    {
        var go = new GameObject("Customer");
        go.transform.position = position;
        go.layer = LayerMask.NameToLayer("Interactable");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        sr.sortingOrder = 5;

        go.AddComponent<BoxCollider2D>();
        var colInteract = go.AddComponent<CircleCollider2D>();
        colInteract.isTrigger = true;
        colInteract.radius = 1.5f;

        return go.AddComponent<Customer>();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 door = exitPoint != null ? exitPoint.position : transform.position;
        Gizmos.DrawWireSphere(door, 0.3f);

        Gizmos.color = Color.cyan;
        DrawPathGizmo(leftOfStandWaypoints, door);

        Gizmos.color = Color.yellow;
        DrawPathGizmo(rightOfStandWaypoints, door);

        Gizmos.color = Color.magenta;
        if (registerLineSlots != null)
        {
            for (int i = 0; i < registerLineSlots.Length; i++)
            {
                if (registerLineSlots[i] != null)
                    Gizmos.DrawWireSphere(registerLineSlots[i].position, 0.25f);
            }
        }
    }

    private void DrawPathGizmo(Transform[] points, Vector3 start)
    {
        if (points == null || points.Length == 0) return;
        Vector3 prev = start;
        foreach (Transform t in points)
        {
            if (t == null) continue;
            Gizmos.DrawLine(prev, t.position);
            Gizmos.DrawWireSphere(t.position, 0.2f);
            prev = t.position;
        }
    }
}