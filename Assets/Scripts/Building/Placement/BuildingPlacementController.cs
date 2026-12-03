using UnityEngine;
using System;

public sealed partial class BuildingPlacementController : MonoBehaviour
{
    [SerializeField] private ProductionSystem productionSystem;
    [SerializeField] private BuildingDefinition selectedBuilding;
    [SerializeField] private BuildingDemolitionController demolitionController;

    public BuildingDefinition SelectedBuilding => selectedBuilding;
    private int nextBuildingInstanceIndex = 1;
    public int NextBuildingInstanceIndex => nextBuildingInstanceIndex;

    private bool isPlacementMode;

    public bool IsPlacementMode => isPlacementMode;
    public event Action<BuildingDefinition> SelectedBuildingChanged;
    public event Action<bool> PlacementModeChanged;
    public event Action<BuildingInstance> BuildingPlaced;
    public event Action<string> PlacementFailed;

    private void Awake()
    {
        if (productionSystem == null)
        {
            Debug.LogError($"{nameof(BuildingPlacementController)} requires {nameof(ProductionSystem)}.", this);
            enabled = false;
            return;
        }

        if (demolitionController == null)
        {
            Debug.LogError($"{nameof(BuildingPlacementController)} requires {nameof(BuildingDemolitionController)}.", this);
            enabled = false;
        }
    }


    public void SelectBuilding(BuildingDefinition building)
    {
        if (selectedBuilding == building)
        {
            return;
        }

        selectedBuilding = building;
        SelectedBuildingChanged?.Invoke(selectedBuilding);

        if (selectedBuilding == null)
        {
            Debug.Log("Building selected: none");
            return;
        }

        Debug.Log(
            $"Building selected: {selectedBuilding.displayName}"
        );
    }

    public void EnterPlacementMode()
    {
        if (selectedBuilding == null)
        {
            Debug.Log(
                "Cannot enter placement mode: no building selected."
            );

            return;
        }

        if (isPlacementMode)
        {
            return;
        }

        if (demolitionController != null &&
            demolitionController.IsDemolitionMode)
        {
            demolitionController.ExitDemolitionMode();
        }

        isPlacementMode = true;
        PlacementModeChanged?.Invoke(true);

        Debug.Log(
            $"Placement mode entered: " +
            $"{selectedBuilding.displayName}"
        );
    }
    public void ExitPlacementMode()
    {
        if (!isPlacementMode)
        {
            return;
        }

        isPlacementMode = false;
        PlacementModeChanged?.Invoke(false);

        Debug.Log("Placement mode exited.");
    }

    public void TogglePlacementMode()
    {
        if (isPlacementMode)
            ExitPlacementMode();
        else
            EnterPlacementMode();
    }
    public bool CanPlaceSelectedBuilding()
    {
        return isPlacementMode && selectedBuilding != null;
    }

    public ResourceAmount[] GetSelectedConstructionCosts(double longitude, double latitude)
    {
        return productionSystem.GetConstructionCosts(selectedBuilding, longitude, latitude);
    }
    public ResourceAmount[] GetSelectedConstructionCosts(double longitude, double latitude, out float? landScore)
    {
        return productionSystem.GetConstructionCosts(selectedBuilding, longitude, latitude, out landScore);
    }

}