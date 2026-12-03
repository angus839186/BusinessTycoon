using System;
using UnityEngine;

public sealed class MarketSystem : MonoBehaviour
{
    [SerializeField] private GameClock gameClock;
    [SerializeField] private ResourceDefinition moneyResource;
    [SerializeField, Min(1)] private int pricePeriodMinutes = 1440;
    [SerializeField, Range(0f, 1f)] private float priceSwing = 0.1f;

    private long lastPricePeriod;

    public event Action PricesChanged;

    private long CurrentPricePeriod => gameClock == null
        ? 0L
        : (long)(gameClock.TotalGameMinutes / Mathf.Max(1, pricePeriodMinutes));

    private void OnEnable()
    {
        lastPricePeriod = CurrentPricePeriod;

        if (gameClock != null)
            gameClock.TimeChanged += HandleTimeChanged;
    }

    private void OnDisable()
    {
        if (gameClock != null)
            gameClock.TimeChanged -= HandleTimeChanged;
    }

    public int GetUnitPrice(ResourceDefinition resource)
    {
        if (resource == null)
            return 0;

        if (resource == moneyResource)
            return 1;

        double swing = Mathf.Clamp01(priceSwing);
        double multiplier = (CurrentPricePeriod % 4) switch
        {
            1 => 1d + swing,
            3 => 1d - swing,
            _ => 1d
        };

        double price = Math.Max(0, resource.basePrice) * multiplier;
        return (int)Math.Min(int.MaxValue, Math.Round(price, MidpointRounding.AwayFromZero));
    }

    private void HandleTimeChanged()
    {
        long period = CurrentPricePeriod;
        if (period == lastPricePeriod)
            return;

        lastPricePeriod = period;
        MarkPricesChanged();
    }

    private void MarkPricesChanged()
    {
        PricesChanged?.Invoke();
    }
}