using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Fuel, clock and speed readouts (RideHUD prefab). Money is the shared tin in GameplayHUD (MoneyHUD).
/// </summary>
public partial class RickshawRideSystem
{
    void RefreshHud()
    {
        // money is shown by the shared tin in the city's GameplayHUD (MoneyHUD), the same one for every role
        if (worldClockText != null)
            worldClockText.text = DayNightSystem.Instance != null ? DayNightSystem.Instance.FormattedTime : "DAY 1";
        UpdateSpeedometer();

        // the top-left fuel box (RideHUD/FuelReadoutPanel) is switched off: fuel is shown once, by the
        // gauge under the minimap. Skip it while it is hidden; this code never switches it back on.
        if (fuelText == null || fuelFill == null || !fuelText.gameObject.activeInHierarchy) return;

        TukTukFuelSystem f = null;
        if (current != null)
        {
            f = current.fuel;
        }
        else
        {
            float d;
            RideVehicle nearest = NearestVehicle(driver.transform.position, out d);
            if (nearest != null) f = nearest.fuel;
        }

        if (f == null)
        {
            fuelText.text = "FUEL  --";
            fuelFill.anchorMax = new Vector2(0f, 1f);
            return;
        }

        float n = f.NormalizedFuel;
        bool low = f.IsLow || f.IsEmpty;
        Color c = low ? new Color(1f, 0.22f, 0.22f, 1f) : new Color(0.96f, 0.77f, 0.24f, 1f);
        fuelFillImage.color = c;
        fuelFill.anchorMax = new Vector2(Mathf.Clamp01(n), 1f);
        fuelText.text = "FUEL  " + Mathf.RoundToInt(n * 100f) + "%" + (f.IsEmpty ? "  EMPTY" : (low ? "  LOW" : ""));
        fuelText.color = low ? c : Color.white;
    }

    void UpdateSpeedometer()
    {
        if (speedPanel == null) return;

        TukTukController car = current != null ? current.driveController as TukTukController : null;
        if (car == null)
        {
            if (speedPanel.activeSelf) speedPanel.SetActive(false);
            shownSpeedKmh = 0f;
            return;
        }
        if (!speedPanel.activeSelf) speedPanel.SetActive(true);

        // smooth the reading so small physics jitter does not make the number flicker
        shownSpeedKmh = Mathf.Lerp(shownSpeedKmh, car.SpeedKmh, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        int kmh = Mathf.RoundToInt(shownSpeedKmh);

        const float radarWarningRange = 60f;
        int limit;
        bool radarAhead = SpeedRadar.TryGetLimitAhead(car.transform.position, FlatForward(car.transform), radarWarningRange, out limit);
        bool over = radarAhead && kmh > limit;
        string colour = over ? "#FF4D42" : (radarAhead ? "#FFD54A" : "#FFFFFF");
        speedText.text = "<size=24>SPEED</size>  <color=" + colour + ">" + kmh + " km/h</color>" +
            (radarAhead ? "  <size=24><color=#FFD54A>RADAR " + limit + "</color></size>" : "");
    }

    /// <summary>Kept for the radar / red-light fines. Nothing to do here any more: the shared tin
    /// (GameplayHUD, MoneyHUD) sees the money go down and plays the rattle and the red "-N" itself.</summary>
    public void ShowCoinDeduction(int amount) { }
}
