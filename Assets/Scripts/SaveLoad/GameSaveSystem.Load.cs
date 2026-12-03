using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Newtonsoft.Json.Linq;

public sealed partial class GameSaveSystem
{
    public string LastLoadError { get; private set; }

    [ContextMenu("Load Game")]
    public void LoadGame()
    {
        TryLoadGame();
    }

    public bool TryLoadGame()
    {
        LastLoadError = null;
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Load Game can only run in Play Mode.");
            return false;
        }
        string loadPath = LoadPath;

        if (!File.Exists(loadPath))
        {
            Debug.LogWarning(
                $"Save file not found: {loadPath}"
            );

            return false;
        }

        if (
            productionSystem == null ||
            transportSystem == null ||
            gameClock == null ||
            buildingPlacement == null ||
            definitionCatalog == null
        )
        {
            Debug.LogError("GameSaveSystem has missing references.");
            return false;
        }

        GameSaveData saveData;

        try
        {
            string json = File.ReadAllText(loadPath, Encoding.UTF8);
            saveData = ParseSaveData(json);
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to read save file: {exception.Message}");
            return false;
        }

        if (saveData == null)
        {
            Debug.LogError("Save data is empty.");
            return false;
        }

        if (!TryMigrateSaveData(saveData))
        {
            Debug.LogError(
                $"Unsupported save version: {saveData.saveVersion}"
            );
            return false;
        }

        definitionCatalog.Reload();
        if (!ValidateSavedResources(saveData.globalResources))
            return false;
        foreach (BuildingSaveData building in saveData.buildings)
        {
            if (building == null || string.IsNullOrWhiteSpace(building.instanceId))
                continue;

            if (definitionCatalog.FindBuilding(building.buildingId) == null)
            {
                LastLoadError = $"讀取失敗：缺少建築「{building.buildingId}」的資料。";
                Debug.LogError(LastLoadError, this);
                return false;
            }
            if (!ValidateSavedResources(building.inventory) ||
    !ValidateSavedResources(building.constructionCostSnapshot))
                return false;
        }
        if (!ValidateSavedRouteResources(saveData.transportRoutes))
            return false;
        productionSystem.PrepareForLoad();

        bool loadSucceeded = false;

        try
        {
            RestoreGameState(saveData);
            loadSucceeded = true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"Failed to restore save: {exception}");
        }
        finally
        {
            productionSystem.CompleteLoad();
        }

        if (!loadSucceeded)
            return false;

        Debug.Log(
            $"Game loaded: {loadPath}, " +
            $"Buildings={productionSystem.Buildings.Count}, " +
            $"Routes={transportSystem.Routes.Count}"
            );

        return true;
    }

    private void RestoreGameState(GameSaveData saveData)
    {
        gameClock.RestoreState(
            saveData.totalGameMinutes,
            saveData.speedMultiplier
        );

        buildingPlacement.PrepareForLoad(
            saveData.nextBuildingInstanceIndex
        );

        RestoreGlobalResources(saveData.globalResources);

        HashSet<string> restoredBuildingIds =
            RestoreBuildings(saveData.buildings);

        RestoreFinance(saveData);
        RestoreRoutes(saveData, restoredBuildingIds);
    }

    private void RestoreGlobalResources(
        List<ResourceStackSaveData> savedResources
    )
    {
        if (savedResources == null)
            return;

        foreach (ResourceStackSaveData savedResource in savedResources)
        {
            ResourceDefinition resource = ResolveResource(savedResource);

            if (resource != null)
            {
                productionSystem.RestoreGlobalResource(
                    resource,
                    savedResource.amount
                );
            }
        }
    }


    private ResourceDefinition ResolveResource(
        ResourceStackSaveData savedResource
    )
    {
        if (savedResource == null || savedResource.amount <= 0)
            return null;

        ResourceDefinition resource =
            definitionCatalog.FindResource(savedResource.resourceId);

        if (resource == null)
        {
            Debug.LogWarning(
                $"Resource definition not found: " +
                $"{savedResource.resourceId}"
            );
        }

        return resource;
    }

    public static GameSaveData ParseSaveData(string json)
    {
        JObject root = JObject.Parse(json);

        if (root["saveVersion"]?.Type != JTokenType.Integer)
            throw new FormatException("存檔缺少有效的版本欄位。");

        if (root["buildings"] is not JArray)
            throw new FormatException("存檔缺少有效的建築清單。");

        return JsonUtility.FromJson<GameSaveData>(json);
    }

    private bool ValidateSavedResources(List<ResourceStackSaveData> resources)
    {
        if (resources == null)
            return true;

        foreach (ResourceStackSaveData resource in resources)
        {
            if (resource == null || resource.amount <= 0)
                continue;

            if (definitionCatalog.FindResource(resource.resourceId) != null)
                continue;

            string id = string.IsNullOrWhiteSpace(resource.resourceId) ? "空白 ID" : resource.resourceId;
            LastLoadError = $"讀取失敗：缺少資源「{id}」的資料。";
            Debug.LogError(LastLoadError, this);
            return false;
        }

        return true;
    }
}