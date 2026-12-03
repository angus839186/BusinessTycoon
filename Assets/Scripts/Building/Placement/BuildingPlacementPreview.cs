using UnityEngine;
using System.Text;
using TMPro;
using System.Collections.Generic;

public sealed class BuildingPlacementPreview : MonoBehaviour
{
    [SerializeField] private float previewSize = 0.18f;
    [SerializeField] private Color validColor = new Color(0f, 1f, 0.2f, 0.65f);
    [SerializeField] private Color invalidColor = new Color(1f, 0.1f, 0.1f, 0.65f);
    [SerializeField] private int sortingOrder = 500;

    [SerializeField] private TMP_Text costText;

    [SerializeField] private LocationValueEvaluator locationValueEvaluator;
    [SerializeField] private GeoJsonMapProjection projection;
    [SerializeField] private LineRenderer populationRangeLine;
    private bool showPopulationTiles;

    private readonly Vector3[] populationRangePoints = new Vector3[48];

    private readonly List<(double Lat, double Lon, double Population)> nearbyCells = new();
    private readonly List<SpriteRenderer> populationTiles = new();

    private BuildingDefinition quotedBuilding;
    private double quotedLongitude;
    private double quotedLatitude;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = CreateSprite();
        spriteRenderer.sortingOrder = sortingOrder;
        transform.localScale = Vector3.one * previewSize;
        Hide();
    }

    public void Show(Vector3 worldPosition, bool canBuild)
    {
        worldPosition.z = -1f;
        transform.position = worldPosition;
        spriteRenderer.color = canBuild ? validColor : invalidColor;
        spriteRenderer.enabled = true;
    }

    public void Hide()
    {
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
        HideCost();
    }

    private Sprite CreateSprite()
    {
        Texture2D texture = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];

        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, 16, 16),
            new Vector2(0.5f, 0.5f),
            16f
        );
    }
    public void ShowCost(BuildingPlacementController placement, double longitude, double latitude)
    {
        if (costText == null)
            return;

        BuildingDefinition building = placement.SelectedBuilding;

        if (quotedBuilding != building || quotedLongitude != longitude || quotedLatitude != latitude)
        {
            ResourceAmount[] costs = placement.GetSelectedConstructionCosts(longitude, latitude, out float? landScore);
            UpdatePopulationRange(longitude, latitude, landScore);
            UpdatePopulationTiles(longitude, latitude, landScore);
            var text = new StringBuilder("預估造價：");

            for (int i = 0; i < costs.Length; i++)
            {
                if (i > 0)
                    text.Append("、");

                text.Append($"{costs[i].resource.displayName} × {costs[i].amount:N0}");
            }

            if (costs.Length == 0)
                text.Append("免費");

            if (landScore is float score)
                text.Append($"　｜　地價：{score:N1} 分");
            costText.text = text.ToString();
            quotedBuilding = building;
            quotedLongitude = longitude;
            quotedLatitude = latitude;
        }

        costText.enabled = true;
        if (populationRangeLine != null)
            populationRangeLine.enabled = populationRangeLine.positionCount > 0;
    }

    public void HideCost()
    {
        if (costText != null)
            costText.enabled = false;
        if (populationRangeLine != null)
            populationRangeLine.enabled = false;
        foreach (SpriteRenderer tile in populationTiles)
            tile.enabled = false;

        quotedBuilding = null;
    }

    private void UpdatePopulationRange(double longitude, double latitude, float? landScore)
    {
        if (populationRangeLine == null)
            return;

        populationRangeLine.positionCount = 0;

        if (!landScore.HasValue || locationValueEvaluator == null || projection == null)
            return;

        const double radiansPerDegree = System.Math.PI / 180d;
        const double metersPerLatitudeDegree = 6371000d * radiansPerDegree;

        double radius = locationValueEvaluator.PopulationRadiusMeters;
        double latitudeRadius = radius / metersPerLatitudeDegree;
        double longitudeRadius = latitudeRadius / System.Math.Cos(latitude * radiansPerDegree);

        for (int i = 0; i < populationRangePoints.Length; i++)
        {
            double angle = 2d * System.Math.PI * i / populationRangePoints.Length;
            double lon = longitude + System.Math.Cos(angle) * longitudeRadius;
            double lat = latitude + System.Math.Sin(angle) * latitudeRadius;

            if (!projection.TryLonLatToWorldPosition(lon, lat, out Vector3 point))
                return;

            point.z = -1f;
            populationRangePoints[i] = point;
        }

        populationRangeLine.positionCount = populationRangePoints.Length;
        populationRangeLine.SetPositions(populationRangePoints);
    }

    private void UpdatePopulationTiles(double longitude, double latitude, float? landScore)
    {
        int shown = 0;

        if (showPopulationTiles && landScore.HasValue && locationValueEvaluator != null && projection != null &&
            locationValueEvaluator.TryGetPopulationCells(longitude, latitude, nearbyCells))
        {
            double area = locationValueEvaluator.PopulationCellAreaKm2;
            double halfSizeMeters = System.Math.Sqrt(area) * 500d;
            const double radiansPerDegree = System.Math.PI / 180d;
            const double metersPerDegree = 6371000d * radiansPerDegree;

            foreach (var cell in nearbyCells)
            {
                double halfLat = halfSizeMeters / metersPerDegree;
                double halfLon = halfLat / System.Math.Cos(cell.Lat * radiansPerDegree);

                if (!projection.TryLonLatToWorldPosition(cell.Lon - halfLon, cell.Lat - halfLat, out Vector3 min) ||
                    !projection.TryLonLatToWorldPosition(cell.Lon + halfLon, cell.Lat + halfLat, out Vector3 max))
                    continue;

                if (shown == populationTiles.Count)
                {
                    var tileObject = new GameObject("PopulationTile");
                    tileObject.transform.SetParent(transform, false);
                    var renderer = tileObject.AddComponent<SpriteRenderer>();
                    renderer.sprite = spriteRenderer.sprite;
                    renderer.sortingOrder = sortingOrder - 1;
                    populationTiles.Add(renderer);
                }

                SpriteRenderer tile = populationTiles[shown++];
                Vector3 center = (min + max) * 0.5f;
                center.z = -1f;
                tile.transform.position = center;
                tile.transform.localScale = new Vector3(
                    (max.x - min.x) / transform.lossyScale.x,
                    (max.y - min.y) / transform.lossyScale.y,
                    1f
                );

                float intensity = Mathf.Clamp01((float)(cell.Population / area / 20000d));
                tile.color = new Color(1f, 0.85f, 0.25f, Mathf.Lerp(0.12f, 0.55f, intensity));
            }
        }

        for (int i = 0; i < populationTiles.Count; i++)
            populationTiles[i].enabled = i < shown;
    }
    public void SetShowPopulationTiles(bool show)
    {
        if (showPopulationTiles == show)
            return;

        showPopulationTiles = show;
        quotedBuilding = null;

        if (!show)
        {
            foreach (SpriteRenderer tile in populationTiles)
                tile.enabled = false;
        }
    }
}