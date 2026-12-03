using System.IO;
using UnityEngine;

public static class PopulationFileResolver
{
    public static bool TryFind(out string fullPath)
    {
        MapConfig config = MapConfigLoader.Config;
        string path = Path.Combine(Application.streamingAssetsPath, config.mapFolder, "Population", $"{config.mapId}_Population.json");

        if (File.Exists(path))
        {
            fullPath = path;
            return true;
        }

        fullPath = null;
        Debug.LogWarning($"找不到人口資料：{path}");
        return false;
    }
}