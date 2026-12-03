using System.Collections.Generic;
public sealed partial class ProductionSystem
{
    private readonly Dictionary<BuildingInstance, LocationValueEvaluation> locationEvaluations = new();
    public LocationValueEvaluation GetEconomyEvaluation(BuildingInstance building)
    {
        if (building == null)
            return new LocationValueEvaluation(0f, "None", LocationValueModifiers.Default);

        if (!locationEvaluations.TryGetValue(building, out LocationValueEvaluation evaluation))
        {
            evaluation = locationEconomyEvaluator.EvaluateDetailed(building.Longitude, building.Latitude);
            locationEvaluations.Add(building, evaluation);
        }

        return evaluation;
    }

    private LocationValueModifiers GetLocationModifiers(BuildingInstance building)
    {
        return GetEconomyEvaluation(building).modifiers;
    }
    private float GetConstructionCostMultiplier(double longitude, double latitude, out float? landScore)
    {
        LocationValueEvaluation evaluation = locationEconomyEvaluator.EvaluateDetailed(longitude, latitude);
        landScore = evaluation.landScore;
        return gameRules.ConstructionCostMultiplier * evaluation.modifiers.constructionCostMultiplier;
    }
}