using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class PopulationLoader
{
    public static bool TryLoadGrid(out PopulationGrid grid)
    {
        grid = null;

        if (!TryLoad(out var data))
            return false;

        try
        {
            grid = new PopulationGrid(data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"人口索引建立失敗：{exception.Message}");
            return false;
        }
    }
    public static bool TryLoad(out JObject data)
    {
        data = null;
        if (!PopulationFileResolver.TryFind(out string path))
            return false;

        try
        {
            JObject root = JObject.Parse(File.ReadAllText(path));
            JArray columns = root["columns"] as JArray;
            JArray cells = root["cells"] as JArray;
            string[] expectedColumns = { "row", "col", "lat", "lon", "population" };

            if ((string)root["format"] != "compact_arrays" ||
                !JToken.DeepEquals(columns, JArray.FromObject(expectedColumns)) ||
                cells == null || root["grid"] is not JObject ||
                root["bbox_wgs84"] is not JObject)
            {
                Debug.LogWarning($"人口資料格式不符：{path}");
                return false;
            }

            data = root;
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"無法載入人口資料：{path}\n{exception.Message}");
            return false;
        }
    }
}