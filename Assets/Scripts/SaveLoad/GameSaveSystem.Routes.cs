using System.Collections.Generic;
using UnityEngine;

public sealed partial class GameSaveSystem
{
    private void RestoreRoutes(
        GameSaveData saveData,
        HashSet<string> restoredBuildingIds
    )
    {
        List<TransportRouteDefinition> restoredRoutes =
            new List<TransportRouteDefinition>();

        if (saveData.transportRoutes != null)
        {
            foreach (
                TransportRouteSaveData savedRoute
                in saveData.transportRoutes
            )
            {
                if (
                    savedRoute == null ||
                    !restoredBuildingIds.Contains(
                        savedRoute.sourceBuildingId
                    ) ||
                    !restoredBuildingIds.Contains(
                        savedRoute.targetBuildingId
                    )
                )
                {
                    continue;
                }

                ResourceDefinition resource = null;

                if (!string.IsNullOrWhiteSpace(savedRoute.resourceId))
                {
                    resource = definitionCatalog.FindResource(
                        savedRoute.resourceId
                    );

                    if (resource == null)
                    {
                        Debug.LogWarning(
                            $"Route resource not found: {savedRoute.resourceId}"
                        );
                    }
                }

                restoredRoutes.Add(new TransportRouteDefinition
                {
                    routeId = savedRoute.routeId,
                    displayName = savedRoute.displayName,
                    sourceBuildingId = savedRoute.sourceBuildingId,
                    targetBuildingId = savedRoute.targetBuildingId,
                    resource = resource,
                    amountPerTransfer =
                        Mathf.Max(1, savedRoute.amountPerTransfer),
                    enabled = savedRoute.enabled
                });
            }
        }

        transportSystem.RestoreState(
            restoredRoutes,
            saveData.nextRouteIndex,
            saveData.lastTransportGameMinutes
        );
    }
    private bool ValidateSavedRouteResources(List<TransportRouteSaveData> routes)
    {
        if (routes == null)
            return true;

        foreach (TransportRouteSaveData route in routes)
        {
            if (route == null || string.IsNullOrWhiteSpace(route.resourceId))
                continue;

            if (definitionCatalog.FindResource(route.resourceId) != null)
                continue;

            LastLoadError = $"讀取失敗：路線「{route.routeId}」缺少商品「{route.resourceId}」的資料。";
            Debug.LogError(LastLoadError, this);
            return false;
        }

        return true;
    }
}