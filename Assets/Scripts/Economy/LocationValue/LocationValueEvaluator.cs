using UnityEngine;
using System.Collections.Generic;

public sealed class LocationValueEvaluator : MonoBehaviour
{
    [SerializeField] private bool useLocationModifiers = true;

    [Header("Multiplier Range")]
    [SerializeField] private float lowPopulationCostMultiplier = 0.5f;
    [SerializeField] private float highPopulationCostMultiplier = 2f;
    [SerializeField] private float lowPopulationCommercialPriceMultiplier = 0.7f;
    [SerializeField] private float highPopulationCommercialPriceMultiplier = 2f;
    [SerializeField] private float lowPopulationResourceSpeedMultiplier = 2f;
    [SerializeField] private float highPopulationResourceSpeedMultiplier = 0.8f;

    [SerializeField] private LocationValueArea[] areas;
    [SerializeField] private float fallbackPopulation01 = 0.2f;
    [SerializeField] private LandValueConfig landValueConfig;
    [SerializeField, Min(1f)] private float populationRadiusMeters = 1000f;
    public float PopulationRadiusMeters => populationRadiusMeters;
    public double PopulationCellAreaKm2 => populationGrid?.CellAreaKm2 ?? 0d;
    private PopulationGrid populationGrid;

    private void Awake()
    {
        if (!useLocationModifiers || landValueConfig == null)
            return;

        if (PopulationLoader.TryLoadGrid(out populationGrid))
            Debug.Log($"人口網格已載入：{populationGrid.CellCount:N0} 格", this);
    }

    public LocationValueModifiers Evaluate(double longitude, double latitude)
    {
        if (!useLocationModifiers)
            return LocationValueModifiers.Default;

        float population01 = CalculatePopulation01(longitude, latitude, out _, out _);
        return CreateModifiers(population01);
    }
    private LocationValueModifiers CreateModifiers(float population01)
    {
        float costMultiplier = Mathf.Lerp(lowPopulationCostMultiplier, highPopulationCostMultiplier, population01);
        float commercialPriceMultiplier = Mathf.Lerp(lowPopulationCommercialPriceMultiplier, highPopulationCommercialPriceMultiplier, population01);
        float resourceSpeedMultiplier = Mathf.Lerp(lowPopulationResourceSpeedMultiplier, highPopulationResourceSpeedMultiplier, population01);

        return new LocationValueModifiers(
            costMultiplier,
            costMultiplier,
            commercialPriceMultiplier,
            resourceSpeedMultiplier
        );
    }

    private float CalculatePopulation01(
    double longitude, double latitude, out string areaName, out double? populationDensity)
    {
        populationDensity = null;
        if (useLocationModifiers && populationGrid != null && landValueConfig != null &&
    populationGrid.TryGetDensity(longitude, latitude, populationRadiusMeters, out double density))
        {
            areaName = "人口網格";
            populationDensity = density;
            return LandValueCalculator.Calculate01(density, landValueConfig);
        }
        areaName = "Fallback";

        if (areas == null || areas.Length == 0)
            return Mathf.Clamp01(fallbackPopulation01);

        float highestPopulation = 0f;

        foreach (LocationValueArea area in areas)
        {
            if (area == null || area.radiusDegrees <= 0)
                continue;

            double dx = longitude - area.longitude;
            double dy = latitude - area.latitude;
            double distance = System.Math.Sqrt(dx * dx + dy * dy);

            float influence01 = Mathf.Clamp01(
                1f - (float)(distance / area.radiusDegrees)
            );

            float weightedPopulation = Mathf.Clamp01(area.population01) * influence01;

            if (weightedPopulation > highestPopulation)
            {
                highestPopulation = weightedPopulation;
                areaName = string.IsNullOrWhiteSpace(area.displayName)
                    ? area.areaId
                    : area.displayName;
            }
        }

        float fallback = Mathf.Clamp01(fallbackPopulation01);

        if (highestPopulation < fallback)
            areaName = "Fallback";

        return Mathf.Max(highestPopulation, fallback);
    }
    public LocationValueEvaluation EvaluateDetailed(double longitude, double latitude)
    {
        float population01 = CalculatePopulation01(longitude, latitude, out string areaName, out double? populationDensity);
        LocationValueModifiers modifiers = useLocationModifiers
            ? CreateModifiers(population01)
            : LocationValueModifiers.Default;

        float? landScore = populationDensity.HasValue ? population01 * landValueConfig.maxScore : null;
        return new LocationValueEvaluation(population01, areaName, modifiers, populationDensity, landScore);
    }

    [ContextMenu("Check Population File")]
    private void CheckPopulationFile()
    {
        if (!PopulationLoader.TryLoadGrid(out var grid))
            return;
        var nearbyCells = new System.Collections.Generic.List<(double Lat, double Lon, double Population)>();

        if (grid.TryGetDensity(121.564468, 25.033964, 1000d, out double density, nearbyCells))
            Debug.Log($"圈內格子：{nearbyCells.Count} 格｜人口密度：{density:N1} 人／km²", this);

        if (grid.TryGetDensity(118.32, 24.43, 1000d, out _, nearbyCells) || nearbyCells.Count != 0)
            Debug.LogWarning("範圍外的查詢應失敗，並清空上次的格子清單。", this);
    }
    public bool TryGetPopulationCells(
    double longitude, double latitude,
    List<(double Lat, double Lon, double Population)> cells)
    {
        cells.Clear();

        return populationGrid != null &&
            populationGrid.TryGetDensity(longitude, latitude, populationRadiusMeters, out _, cells);
    }
}