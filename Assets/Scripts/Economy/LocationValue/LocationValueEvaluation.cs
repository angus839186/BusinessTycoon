public readonly struct LocationValueEvaluation
{
    public readonly double? populationDensity;
    public readonly float? landScore;
    public readonly float population01;
    public readonly string areaName;
    public readonly LocationValueModifiers modifiers;

    public LocationValueEvaluation(
        float population01,
        string areaName,
        LocationValueModifiers modifiers,
        double? populationDensity = null, float? landScore = null
    )
    {
        this.population01 = population01;
        this.areaName = areaName;
        this.modifiers = modifiers;
        this.populationDensity = populationDensity;
        this.landScore = landScore;
    }
}