using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public sealed class PopulationGrid
{
    private readonly Dictionary<(int Row, int Col), (double Lat, double Lon, double Population)> cells = new();
    private readonly (double Lat, double Lon, double Population)[] cellsByLatitude;
    private readonly double west;
    private readonly double south;
    private readonly double east;
    private readonly double north;

    public int Rows { get; }
    public int Columns { get; }
    public double CellAreaKm2 { get; }
    public int CellCount => cells.Count;

    public PopulationGrid(JObject data)
    {
        JToken bounds = data["bbox_wgs84"];
        west = bounds.Value<double>("west");
        south = bounds.Value<double>("south");
        east = bounds.Value<double>("east");
        north = bounds.Value<double>("north");

        if (!IsFinite(west) || !IsFinite(south) || !IsFinite(east) || !IsFinite(north) ||
            west < -180 || east > 180 || south < -90 || north > 90 ||
            west >= east || south >= north)
            throw new FormatException("人口資料覆蓋範圍無效。");
        JToken grid = data["grid"];
        Rows = grid.Value<int>("row_count");
        Columns = grid.Value<int>("column_count");
        CellAreaKm2 = grid.Value<double>("cell_area_km2");

        if (Rows <= 0 || Columns <= 0 || !IsFinite(CellAreaKm2) || CellAreaKm2 <= 0)
            throw new FormatException("人口網格尺寸或單格面積無效。");

        foreach (JToken token in (JArray)data["cells"])
        {
            if (token is not JArray cell || cell.Count != 5 ||
                cell[0].Type != JTokenType.Integer || cell[1].Type != JTokenType.Integer)
                throw new FormatException($"人口格子欄位無效：{token.Path}");

            int row = cell[0].Value<int>();
            int col = cell[1].Value<int>();
            double lat = cell[2].Value<double>();
            double lon = cell[3].Value<double>();
            double population = cell[4].Value<double>();

            if (row < 0 || row >= Rows || col < 0 || col >= Columns ||
                !IsFinite(lat) || lat < -90 || lat > 90 ||
                !IsFinite(lon) || lon < -180 || lon > 180 ||
                !IsFinite(population) || population < 0)
                throw new FormatException($"人口格子數值無效：{token.Path}");

            if (!cells.TryAdd((row, col), (lat, lon, population)))
                throw new FormatException($"人口格子重複：row={row}, col={col}");
        }
        cellsByLatitude = new (double Lat, double Lon, double Population)[cells.Count];
        cells.Values.CopyTo(cellsByLatitude, 0);
        Array.Sort(cellsByLatitude, (left, right) => left.Lat.CompareTo(right.Lat));
    }

    public bool TryGetCell(int row, int col, out (double Lat, double Lon, double Population) cell)
    {
        return cells.TryGetValue((row, col), out cell);
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
    public bool TryGetDensity(double longitude, double latitude, double radiusMeters, out double densityPerKm2)
    {
        return TryGetDensity(longitude, latitude, radiusMeters, out densityPerKm2, null);
    }

    public bool TryGetDensity(
    double longitude, double latitude, double radiusMeters,
    out double densityPerKm2,
    List<(double Lat, double Lon, double Population)> nearbyCells)
    {
        densityPerKm2 = 0d;
        nearbyCells?.Clear();
        if (!IsFinite(longitude) || !IsFinite(latitude) || !IsFinite(radiusMeters) ||
            radiusMeters <= 0d || latitude <= -90d || latitude >= 90d)
            return false;

        const double radiansPerDegree = Math.PI / 180d;
        const double metersPerLatitudeDegree = 6371000d * radiansPerDegree;

        double metersPerLongitudeDegree = metersPerLatitudeDegree * Math.Cos(latitude * radiansPerDegree);
        double latitudeMargin = radiusMeters / metersPerLatitudeDegree;
        double longitudeMargin = radiusMeters / metersPerLongitudeDegree;

        if (longitude - longitudeMargin < west || longitude + longitudeMargin > east ||
            latitude - latitudeMargin < south || latitude + latitudeMargin > north)
            return false;

        double radiusSquared = radiusMeters * radiusMeters;
        double population = 0d;

        double minLatitude = latitude - latitudeMargin;
        double maxLatitude = latitude + latitudeMargin;
        int firstIndex = FindFirstLatitudeIndex(minLatitude);

        for (int i = firstIndex; i < cellsByLatitude.Length; i++)
        {
            var cell = cellsByLatitude[i];
            if (cell.Lat > maxLatitude)
                break;

            double dx = (cell.Lon - longitude) * metersPerLongitudeDegree;
            double dy = (cell.Lat - latitude) * metersPerLatitudeDegree;

            if (dx * dx + dy * dy <= radiusSquared)
            {
                population += cell.Population;
                nearbyCells?.Add(cell);
            }
        }

        double radiusKm = radiusMeters / 1000d;
        densityPerKm2 = population / (Math.PI * radiusKm * radiusKm);

        return true;
    }

    private int FindFirstLatitudeIndex(double minLatitude)
    {
        int low = 0;
        int high = cellsByLatitude.Length;

        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (cellsByLatitude[middle].Lat < minLatitude)
                low = middle + 1;
            else
                high = middle;
        }

        return low;
    }
}