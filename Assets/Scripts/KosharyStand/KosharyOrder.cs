using UnityEngine;

/// <summary>
/// What is in a pot or on a plate. The pot fills up step by step, and presenting a plate copies
/// the pot onto the plate.
/// </summary>
[System.Serializable]
public class KosharyDish
{
    public bool rice;
    public bool macarona;
    public bool adas;    // 3ads
    public bool hummus;  // 7omos
    // toppings: they go on the plate, after it is presented
    public bool salsa;
    public bool da2a;
    public bool onions;  // fried (caramelised) onions

    public bool IsEmpty { get { return !rice && !macarona && !adas && !hummus && !salsa && !da2a && !onions; } }

    /// <summary>A plate can only be made once the two bases are in.</summary>
    public bool HasBases { get { return rice && macarona; } }

    public bool Has(KosharyItem item)
    {
        switch (item)
        {
            case KosharyItem.Rice: return rice;
            case KosharyItem.Macarona: return macarona;
            case KosharyItem.Adas: return adas;
            case KosharyItem.Hummus: return hummus;
            case KosharyItem.SalsaBowl: return salsa;
            case KosharyItem.Da2aBowl: return da2a;
            case KosharyItem.Onions: return onions;
            default: return false;
        }
    }

    public void Add(KosharyItem item)
    {
        switch (item)
        {
            case KosharyItem.Rice: rice = true; break;
            case KosharyItem.Macarona: macarona = true; break;
            case KosharyItem.Adas: adas = true; break;
            case KosharyItem.Hummus: hummus = true; break;
            case KosharyItem.SalsaBowl: salsa = true; break;
            case KosharyItem.Da2aBowl: da2a = true; break;
            case KosharyItem.Onions: onions = true; break;
        }
    }

    public void Clear()
    {
        rice = macarona = adas = hummus = salsa = da2a = onions = false;
    }

    public KosharyDish Copy()
    {
        return (KosharyDish)MemberwiseClone();
    }
}

/// <summary>
/// One customer's order. Rice and macarona are always in it; 3ads, 7omos and the toppings (salsa,
/// da2a, fried onions) are each optional.
/// A plate is right only when it has both bases and exactly the extras and toppings that were asked for
/// (a missing extra or an extra nobody asked for both make it wrong).
/// </summary>
[System.Serializable]
public class KosharyOrder
{
    public bool wantsAdas;
    public bool wantsHummus;
    public bool wantsSalsa;
    public bool wantsDa2a;
    public bool wantsOnions;

    /// <param name="extraChance">Chance (0..1) that 3ads, and separately 7omos, is in the order.</param>
    /// <param name="toppingChance">Chance (0..1) for each topping (salsa, da2a, onions).</param>
    public static KosharyOrder CreateRandom(float extraChance, float toppingChance)
    {
        KosharyOrder order = new KosharyOrder();
        order.wantsAdas = Random.value < extraChance;
        order.wantsHummus = Random.value < extraChance;
        order.wantsSalsa = Random.value < toppingChance;
        order.wantsDa2a = Random.value < toppingChance;
        order.wantsOnions = Random.value < toppingChance;
        return order;
    }

    /// <summary>An order with everything in it (the tutorial customer).</summary>
    public static KosharyOrder Everything()
    {
        KosharyOrder order = new KosharyOrder();
        order.wantsAdas = order.wantsHummus = order.wantsSalsa = order.wantsDa2a = order.wantsOnions = true;
        return order;
    }

    public bool Wants(KosharyItem item)
    {
        switch (item)
        {
            case KosharyItem.Rice:
            case KosharyItem.Macarona: return true;
            case KosharyItem.Adas: return wantsAdas;
            case KosharyItem.Hummus: return wantsHummus;
            case KosharyItem.SalsaBowl: return wantsSalsa;
            case KosharyItem.Da2aBowl: return wantsDa2a;
            case KosharyItem.Onions: return wantsOnions;
            default: return false;
        }
    }

    public int Price(int basePrice, int extraPrice)
    {
        int price = basePrice;
        if (wantsAdas) price += extraPrice;
        if (wantsHummus) price += extraPrice;
        if (wantsSalsa) price += extraPrice;
        if (wantsDa2a) price += extraPrice;
        if (wantsOnions) price += extraPrice;
        return price;
    }

    /// <summary>Returns true when the plate matches. 'problem' explains what was wrong, for the result text.</summary>
    public bool Check(KosharyDish plate, out string problem)
    {
        problem = "";
        if (plate == null || !plate.HasBases) { problem = "the plate was not finished"; return false; }
        if (wantsAdas && !plate.adas) { problem = "no 3ads"; return false; }
        if (!wantsAdas && plate.adas) { problem = "I didn't want 3ads"; return false; }
        if (wantsHummus && !plate.hummus) { problem = "no 7omos"; return false; }
        if (!wantsHummus && plate.hummus) { problem = "I didn't want 7omos"; return false; }
        if (wantsSalsa && !plate.salsa) { problem = "no salsa"; return false; }
        if (!wantsSalsa && plate.salsa) { problem = "I didn't want salsa"; return false; }
        if (wantsDa2a && !plate.da2a) { problem = "no da2a"; return false; }
        if (!wantsDa2a && plate.da2a) { problem = "I didn't want da2a"; return false; }
        if (wantsOnions && !plate.onions) { problem = "no fried onions"; return false; }
        if (!wantsOnions && plate.onions) { problem = "I didn't want onions"; return false; }
        return true;
    }
}
