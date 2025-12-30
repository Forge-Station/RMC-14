using Content.Shared._Forge.Crafting.Prototypes;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._Forge.Crafting.Components;

/// <summary>
/// Component for smelting furnace workbench entities that melt materials and cast items.
/// Uses internal temperature tracking (not atmospheric) to determine reagent states.
/// Contains containers for: input items, fuel, and molten solution.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class CFSmeltingFurnaceComponent : Component
{
    #region Containers

    [DataField]
    public string InputContainerId = "cf_furnace_input";

    [DataField]
    public string FuelContainerId = "cf_furnace_fuel";

    [DataField]
    public string LiquidFuelSolutionId = "cf_furnace_liquid_fuel";

    [DataField]
    public string CrucibleSolutionId = "cf_furnace_crucible";

    #endregion

    #region Temperature

    [DataField, AutoNetworkedField]
    public float CurrentTemperature = 293.15f;

    [DataField]
    public float AmbientTemperature = 293.15f;

    [DataField]
    public float MaxTemperature = 3000f;

    [DataField, AutoNetworkedField]
    public float HeatingRate = 50f;

    [DataField, AutoNetworkedField]
    public float CoolingRate = 50f;

    [DataField]
    public float ExtinguishedCoolingMultiplier = 4f;

    #endregion

    #region Fuel Consumption

    [DataField, AutoNetworkedField]
    public bool IsLit;

    [DataField]
    public float LiquidFuelConsumptionRate = 0.5f;

    [DataField, AutoNetworkedField]
    public float SolidFuelBurnTimeRemaining;

    [DataField, AutoNetworkedField]
    public float CurrentHeatMultiplier = 1f;

    [DataField]
    public List<ProtoId<ReagentPrototype>>? LiquidFuelWhitelist;

    [DataField]
    public EntityWhitelist? SolidFuelWhitelist;

    #endregion

    #region Casting

    [DataField]
    public float CrucibleMaxVolume = 1000f;

    [DataField]
    public float CastTime = 3f;

    [DataField]
    public SoundSpecifier? SmeltSound;

    [DataField]
    public SoundSpecifier? CastSound;

    [DataField]
    public SoundSpecifier? IgniteSound;

    #endregion

    #region Continuous Smelting

    [DataField]
    public float SmeltRatePerSecond = 5f;

    #endregion

    #region State

    [DataField, AutoNetworkedField]
    public bool IsCasting;

    [DataField, AutoNetworkedField]
    public ProtoId<CFSmeltingRecipePrototype>? SelectedRecipe;

    [DataField, AutoNetworkedField]
    public ProtoId<CFSmeltingRecipePrototype>? CastingRecipeId;

    #endregion

    #region Optimization

    public float AccumulatedTime;

    public float LastSyncedTemperature;

    public int LastSyncedInputCount;

    public float LastSyncedCrucibleVolume;

    public bool LastSyncedIsLit;

    public float LastSyncedFuelTime;

    #endregion

    #region Whitelists

    [DataField]
    public EntityWhitelist? InputWhitelist;

    #endregion
}
