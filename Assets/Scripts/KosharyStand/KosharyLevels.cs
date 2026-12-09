using UnityEngine;

/// <summary>
/// Shift data for the Koshary Chef role, the chef's version of RickshawLevels.
/// A shift = serve N customers before the time runs out, with at most maxMistakes mistakes
/// (wrong plates and customers who walk out because they waited too long).
/// GenerateOffers(kosharyLevelsCompleted) makes 3 offers that get harder as the chef rank rises.
/// Change the numbers here to tune difficulty; KosharyStandSystem.Shifts.cs runs the shift.
/// </summary>
public static class KosharyLevels
{
    public class Shift
    {
        public string title;
        public int customers;
        public float timeLimit;          // seconds
        public int maxMistakes;          // wrong plates allowed; 0 = every plate must be right
        public float payMultiplier = 1f; // multiplies the price of every plate
        public int bonus;                // paid once when the shift is completed
        public float extraChance = 0.5f; // chance an order wants 3ads, and separately 7omos
        public float toppingChance = 0.35f; // chance for each topping (salsa, da2a, fried onions)
        public float patienceSeconds = 75f; // how long a customer waits before walking out
        public float arrivalSeconds = 20f;  // a new customer joins the line this often (max 3 in line)

        public string Rules()
        {
            string text = "Serve " + customers + " customers in " + FormatTime(timeLimit);
            text += "\nCustomers wait up to " + Mathf.RoundToInt(patienceSeconds) + " s";
            text += maxMistakes == 0 ? "\nNo mistakes (wrong order or walk-out)" : "\nUp to " + maxMistakes + " mistake" + (maxMistakes == 1 ? "" : "s") + " (wrong order or walk-out)";
            if (payMultiplier > 1.001f) text += "\n" + payMultiplier.ToString("0.0#") + "x pay";
            text += "\nBonus: " + bonus;
            return text;
        }
    }

    // Rank titles: the title is picked by how many shifts are completed (first column).
    static readonly int[] RankAt = { 0, 2, 4, 7, 10 };
    static readonly string[] RankNames = { "Apprentice", "Kitchen Helper", "Line Cook", "Head Cook", "Koshary Master" };

    /// <summary>Chef rank title for a number of completed shifts.</summary>
    public static string RankTitle(int completed)
    {
        string title = RankNames[0];
        for (int i = 0; i < RankAt.Length; i++)
            if (completed >= RankAt[i]) title = RankNames[i];
        return title;
    }

    /// <summary>Three offers: Standard, Rush Hour and Perfect Service.</summary>
    public static Shift[] GenerateOffers(int completed)
    {
        // one customer takes about 30-40 s at the start (walk in, cook, plate, serve),
        // so the time per customer starts generous and shrinks with rank
        int customers = Mathf.Clamp(3 + completed / 2, 3, 8);

        Shift standard = Make(completed == 0 ? "First Shift" : "Standard Shift", customers,
            30f + customers * Mathf.Max(38f, 60f - completed * 2.5f),
            completed < 3 ? 2 : 1);
        standard.payMultiplier = 1f + Mathf.Min(0.5f, completed * 0.05f);
        standard.bonus = 20 + completed * 5;
        standard.extraChance = 0.4f;
        standard.toppingChance = 0.3f;
        standard.patienceSeconds = Mathf.Max(45f, 75f - completed * 3f);
        standard.arrivalSeconds = Mathf.Max(12f, 20f - completed * 0.8f);

        int rushCustomers = Mathf.Min(10, customers + 2);
        Shift rush = Make("Rush Hour", rushCustomers,
            20f + rushCustomers * Mathf.Max(32f, 48f - completed * 1.5f), 2);
        rush.payMultiplier = 1.5f + Mathf.Min(0.5f, completed * 0.05f);
        rush.bonus = 30 + completed * 6;
        rush.extraChance = 0.5f;
        rush.toppingChance = 0.3f;
        rush.patienceSeconds = Mathf.Max(40f, 60f - completed * 2.5f);
        rush.arrivalSeconds = Mathf.Max(8f, 12f - completed * 0.5f);

        int perfectCustomers = Mathf.Max(2, customers - 1);
        Shift perfect = Make("Perfect Service", perfectCustomers,
            40f + perfectCustomers * Mathf.Max(42f, 66f - completed * 2f), 0);
        perfect.payMultiplier = 1.2f + Mathf.Min(0.3f, completed * 0.03f);
        perfect.bonus = 60 + completed * 10;
        perfect.extraChance = 0.7f; // more extras = more chances to get it wrong
        perfect.toppingChance = 0.5f;
        perfect.patienceSeconds = Mathf.Max(60f, 90f - completed * 3f);
        perfect.arrivalSeconds = Mathf.Max(15f, 25f - completed * 1f);

        return new[] { standard, rush, perfect };
    }

    static Shift Make(string title, int customers, float timeLimit, int maxMistakes)
    {
        Shift s = new Shift();
        s.title = title;
        s.customers = customers;
        s.timeLimit = timeLimit;
        s.maxMistakes = maxMistakes;
        return s;
    }

    public static string FormatTime(float seconds)
    {
        int value = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return (value / 60) + ":" + (value % 60).ToString("00");
    }
}
