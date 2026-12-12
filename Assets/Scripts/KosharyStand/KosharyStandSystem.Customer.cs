using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Customer part of the Koshary Chef role: the line of customers in front of the counter.
/// During a shift a new customer joins the line every KosharyLevels.Shift.arrivalSeconds, up to one
/// per queue spot (3). Only the customer at the front (queueSpots[0]) orders; the ticket shows
/// their order. Clicking the front customer while a plate is on the counter serves it:
///  - right plate: pays the price + a tip (up to +50%, more patience left = bigger tip),
///  - wrong plate: the customer leaves angry and pays nothing.
/// Every customer has patience (the bar beside the head). It starts draining when they reach their
/// spot; people further back drain at half speed. At zero they walk out ('Too slow!'): no pay, and
/// it counts as a mistake but not as served (KosharyStandSystem.Shifts.cs).
/// When the front customer leaves, everyone behind steps forward.
/// The tutorial uses one customer with no patience.
/// </summary>
public partial class KosharyStandSystem
{
    [Header("Customers")]
    [Tooltip("Assets/Prefabs/Koshary/KosharyCustomer.prefab")]
    [SerializeField] KosharyCustomer customerPrefab;
    [Tooltip("Character models a customer can look like (Hodaart characters).")]
    [SerializeField] GameObject[] customerModels;
    [Tooltip("Where customers appear and walk in from.")]
    [SerializeField] Transform customerEnter;
    [Tooltip("Where customers walk to after being served, then disappear.")]
    [SerializeField] Transform customerExit;
    [Tooltip("Seconds before a new customer comes when the line is empty.")]
    [SerializeField] float nextCustomerDelay = 3f;

    [Header("Orders and prices")]
    [Tooltip("Chance (0..1) that an order includes 3ads, and separately 7omos (when no shift sets it).")]
    [Range(0f, 1f)] [SerializeField] float extraChance = 0.5f;
    [Tooltip("Chance (0..1) for each topping (salsa, da2a, fried onions) when no shift sets it.")]
    [Range(0f, 1f)] [SerializeField] float toppingChance = 0.35f;
    [SerializeField] int basePrice = 15;
    [SerializeField] int extraPrice = 5;
    [Tooltip("Biggest tip, as a share of the price, for a customer served with full patience.")]
    [Range(0f, 1f)] [SerializeField] float maxTipShare = 0.5f;
    [Tooltip("Customers behind the front one lose patience this much slower (0.5 = half speed).")]
    [Range(0f, 1f)] [SerializeField] float waitingPatienceRate = 0.5f;
    [SerializeField] float resultSeconds = 2.5f;

    /// <summary>One customer in the line and what they want.</summary>
    class QueuedCustomer
    {
        public KosharyCustomer person;
        public KosharyOrder order;
        public float patience;     // seconds left
        public float maxPatience;  // 0 = no patience (tutorial)
        public bool started;       // reached their spot once, so patience is draining
    }

    readonly List<QueuedCustomer> line = new List<QueuedCustomer>();
    float nextCustomerAt;
    float resultUntil;
    bool ticketShown;

    /// <summary>The customer at the front of the line (the one who orders), or null.</summary>
    KosharyCustomer customer { get { return line.Count > 0 ? line[0].person : null; } }
    /// <summary>The front customer's order, or null.</summary>
    KosharyOrder order { get { return line.Count > 0 ? line[0].order : null; } }

    void StartCustomers()
    {
        nextCustomerAt = Time.time + 1f;
        ShowTicket(false);
        ShowResult("", Color.white);
    }

    void UpdateCustomers()
    {
        if (!tutorialActive && shiftRunning && Time.time >= nextCustomerAt && CanAddToLine())
        {
            SpawnCustomer();
            nextCustomerAt = Time.time + shift.arrivalSeconds;
        }

        UpdatePatience();

        // show the ticket once the front customer reaches the counter
        if (customer != null && customer.Arrived && !ticketShown)
        {
            ShowTicket(true);
            RefreshTicket();
        }

        if (resultUntil > 0f && Time.unscaledTime > resultUntil)
            ShowResult("", Color.white);
    }

    /// <summary>Room in the line, and not more people than the shift still needs.</summary>
    bool CanAddToLine()
    {
        if (queueSpots == null || line.Count >= queueSpots.Length)
            return false;
        return shift == null || line.Count < shift.customers - shiftServed;
    }

    /// <param name="forcedOrder">Order to use (the tutorial asks for everything); null = random.</param>
    void SpawnCustomer(KosharyOrder forcedOrder = null)
    {
        if (customerPrefab == null || queueSpots == null || queueSpots.Length == 0)
        {
            Debug.LogWarning("KosharyStandSystem: customer prefab or queue spots missing.");
            nextCustomerAt = Time.time + 999f;
            return;
        }

        Transform from = customerEnter != null ? customerEnter : queueSpots[0];
        KosharyCustomer person = Instantiate(customerPrefab, from.position, from.rotation, transform);
        person.name = "Customer";
        GameObject model = null;
        if (customerModels != null && customerModels.Length > 0)
            model = customerModels[Random.Range(0, customerModels.Length)];
        person.Setup(model);

        QueuedCustomer q = new QueuedCustomer();
        q.person = person;
        q.order = forcedOrder != null ? forcedOrder : KosharyOrder.CreateRandom(shift != null ? shift.extraChance : extraChance, shift != null ? shift.toppingChance : toppingChance);
        q.maxPatience = tutorialActive || shift == null ? 0f : shift.patienceSeconds;
        q.patience = q.maxPatience;
        line.Add(q);

        int spot = Mathf.Min(line.Count - 1, queueSpots.Length - 1);
        person.WalkToSpot(queueSpots[spot], spot == 0);
        Debug.Log("Koshary: new customer in line (" + line.Count + "), 3ads=" + q.order.wantsAdas + " 7omos=" + q.order.wantsHummus +
            " salsa=" + q.order.wantsSalsa + " da2a=" + q.order.wantsDa2a + " onions=" + q.order.wantsOnions);
    }

    /// <summary>Patience drains for everyone who has reached their spot; at zero they walk out.</summary>
    void UpdatePatience()
    {
        for (int i = line.Count - 1; i >= 0; i--)
        {
            QueuedCustomer q = line[i];
            if (q.maxPatience <= 0f || q.person == null)
                continue;
            if (!q.started)
            {
                if (!q.person.Arrived) continue;
                q.started = true;
            }
            q.patience -= Time.deltaTime * (i == 0 ? 1f : waitingPatienceRate);
            q.person.SetPatience(q.patience / q.maxPatience);
            if (q.patience <= 0f)
            {
                WalkOut(i); // may end the shift and clear the line, so stop here (one per frame)
                return;
            }
        }
    }

    void WalkOut(int index)
    {
        QueuedCustomer q = line[index];
        line.RemoveAt(index);
        Vector3 exit = customerExit != null ? customerExit.position : q.person.transform.position;
        q.person.Leave(exit, false, "Too slow!", new Color(0.8f, 0.1f, 0.1f));
        ShowResult("A customer got tired of waiting!", ResultBadColor);
        Debug.Log("Koshary: customer walked out");
        LineMoved(index == 0);
        OnShiftWalkout();   // KosharyStandSystem.Shifts.cs
        CheckShiftEnd();
    }

    /// <summary>Everyone behind a customer who left steps forward.</summary>
    void LineMoved(bool frontChanged)
    {
        for (int i = 0; i < line.Count; i++)
            line[i].person.WalkToSpot(queueSpots[Mathf.Min(i, queueSpots.Length - 1)], i == 0);
        if (frontChanged)
            ShowTicket(false); // shown again when the new front customer reaches the counter
        if (line.Count == 0)
            nextCustomerAt = Mathf.Min(nextCustomerAt, Time.time + nextCustomerDelay);
    }

    void Serve()
    {
        if (tutorialActive && tutorialStep != TutorialStep.Serve)
        {
            ShowHint("Follow the arrow");
            return;
        }
        if (hoveredCustomer != null && customer != null && hoveredCustomer != customer)
        {
            ShowHint("Serve the customer at the front of the line first");
            return;
        }
        if (customer == null || !customer.Arrived || order == null)
        {
            ShowHint("Wait for the customer to reach the counter");
            return;
        }
        if (plate == null)
        {
            ShowHint("Present a plate first: click the clean plates");
            return;
        }

        QueuedCustomer front = line[0];
        KosharyDish served = TakePlate();
        string problem;
        bool right = front.order.Check(served, out problem);
        Vector3 exit = customerExit != null ? customerExit.position : front.person.transform.position;
        line.RemoveAt(0);

        if (tutorialActive)
        {
            // practice round: nobody pays and nothing is taken away
            front.person.Leave(exit, true, "Shukran!", new Color(0.15f, 0.6f, 0.15f));
            ShowResult("Well done! (practice, no money)", ResultGoodColor);
            LineMoved(true);
            OnTutorialServed();
            return;
        }

        if (right)
        {
            int price = PlatePrice(front.order);
            int tip = front.maxPatience > 0f
                ? Mathf.RoundToInt(price * maxTipShare * Mathf.Clamp01(front.patience / front.maxPatience))
                : 0;
            if (MoneyManager.Instance != null)
                MoneyManager.Instance.AddMoney(price + tip);
            front.person.Leave(exit, true, "Yum!", new Color(0.15f, 0.6f, 0.15f));
            ShowResult("Happy customer!  +" + price + (tip > 0 ? "  (+" + tip + " tip)" : ""), ResultGoodColor);
            Debug.Log("Koshary: served right, +" + price + " tip " + tip);
            OnShiftPlate(true, price + tip);
        }
        else
        {
            front.person.Leave(exit, false, "Wrong order!", new Color(0.8f, 0.1f, 0.1f));
            ShowResult("Angry customer: " + problem, ResultBadColor);
            Debug.Log("Koshary: served wrong (" + problem + ")");
            OnShiftPlate(false, 0);
        }

        LineMoved(true);
        CheckShiftEnd(); // KosharyStandSystem.Shifts.cs: complete or failed?
    }

    /// <summary>Sends everyone in the line away without serving (tutorial start / skip, end of a shift).</summary>
    void SendCustomerAway()
    {
        foreach (QueuedCustomer q in line)
        {
            if (q.person == null) continue;
            Vector3 exit = customerExit != null ? customerExit.position : q.person.transform.position;
            q.person.Leave(exit, false, "", Color.white);
        }
        line.Clear();
        ShowTicket(false);
    }

    // ---------- HUD ----------

    void ShowTicket(bool on)
    {
        ticketShown = on;
        if (hud != null && hud.orderTicket != null)
            hud.orderTicket.SetActive(on);
    }

    /// <summary>
    /// Fills in the ticket lines for the front customer. A line turns green once that item is in the
    /// pot (or on the plate if one is on the counter); an extra the customer did NOT ask for shows as
    /// "No 3ads" and turns red if it was added anyway.
    /// </summary>
    void RefreshTicket()
    {
        if (hud == null || order == null || !ticketShown)
            return;
        KosharyDish dish = plate != null ? plate : pot;
        SetTicketLine(hud.riceLine, KosharyItem.Rice, dish);
        SetTicketLine(hud.macaronaLine, KosharyItem.Macarona, dish);
        SetTicketLine(hud.adasLine, KosharyItem.Adas, dish);
        SetTicketLine(hud.hummusLine, KosharyItem.Hummus, dish);
        SetTicketLine(hud.salsaLine, KosharyItem.SalsaBowl, dish);
        SetTicketLine(hud.da2aLine, KosharyItem.Da2aBowl, dish);
        SetTicketLine(hud.onionsLine, KosharyItem.Onions, dish);
        if (hud.priceLine != null)
            hud.priceLine.text = tutorialActive ? "Practice: free" : "Pays " + PlatePrice(order) + " + tip";
    }

    void SetTicketLine(TMPro.TMP_Text ticketLine, KosharyItem item, KosharyDish dish)
    {
        if (ticketLine == null) return;
        bool wanted = order.Wants(item);
        bool added = dish.Has(item);
        string name = ItemName(item);

        if (wanted)
        {
            ticketLine.text = added ? name + "  - done" : name;
            ticketLine.color = added ? new Color(0.15f, 0.55f, 0.15f) : new Color(0.15f, 0.15f, 0.15f);
            ticketLine.fontStyle = TMPro.FontStyles.Normal;
        }
        else
        {
            ticketLine.text = added ? "No " + name + "  - oops!" : "No " + name;
            ticketLine.color = added ? new Color(0.8f, 0.1f, 0.1f) : new Color(0.5f, 0.5f, 0.5f);
            ticketLine.fontStyle = added ? TMPro.FontStyles.Normal : TMPro.FontStyles.Strikethrough;
        }
    }

    // Result line colours for the paper-style ResultBox (esra's picks): ink #1E2427 for good, red #D9534A for bad.
    static readonly Color ResultGoodColor = new Color32(0x1E, 0x24, 0x27, 0xFF);
    static readonly Color ResultBadColor = new Color32(0xD9, 0x53, 0x4A, 0xFF);

    void ShowResult(string text, Color color)
    {
        resultUntil = text.Length > 0 ? Time.unscaledTime + resultSeconds : 0f;
        if (hud == null) return;
        if (hud.resultLabel != null)
        {
            hud.resultLabel.text = text;
            hud.resultLabel.color = color;
        }
        if (hud.resultBox != null) hud.resultBox.SetActive(text.Length > 0);
    }
}
