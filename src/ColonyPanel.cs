using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ColonyPanel
{
    public const string RepairAction = "Repair selected buildings";
    public const string ChargeAction = "Recharge batteries";
    public const string CleanAction = "Clean Home area";
    public const string RepairHelp = "Restores the selected player-owned buildings to full hit points. Mechanical breakdowns still require repair.";
    public const string ChargeHelp = "Fills player-owned batteries on the current map, including disconnected batteries.";
    public const string CleanHelp = "Removes filth inside the Home area on this map. Items and filth outside the area stay in place.";

    public void Draw(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        if (map is null)
        {
            Rect reason = new(panel.x, panel.y, panel.width, 36f);
            controls.HighlightPrerequisite(reason);
            Widgets.Label(reason, "Switch to a colony map to use these tools.");
            return;
        }

        Rect overview = new(panel.x, panel.y, panel.width, 66f);
        TrainerUi.DrawCard(overview);
        string mapName = map.Parent?.LabelCap.ToString() ?? "Current map";
        int colonists = map.mapPawns.FreeColonistsSpawned.Count();
        int selected = Find.Selector.NumSelected;
        TrainerUi.Label(new Rect(overview.x + 14f, overview.y + 8f, overview.width - 28f, 26f),
            mapName, Color.white);
        TrainerUi.LabelMuted(new Rect(overview.x + 14f, overview.y + 34f, overview.width - 28f, 24f),
            $"{colonists} free colonists on map  ·  {selected} selected");

        Building[] repairs = Find.Selector.SelectedObjectsListForReading.OfType<Building>()
            .Where(building => CanRepair(building, map)).ToArray();
        CompPowerBattery[] batteries = map.listerBuildings.AllBuildingsColonistOfClass<Building>()
            .Select(building => building.GetComp<CompPowerBattery>()).OfType<CompPowerBattery>()
            .Where(battery => CanCharge(battery, map)).ToArray();
        Filth[] filth = map.listerFilthInHomeArea.FilthInHomeArea.OfType<Filth>()
            .Where(spot => CanClean(spot, map)).ToArray();

        string repairStatus = repairs.Length == 0 ? "Select damaged player-owned buildings on the map."
            : $"{repairs.Length} damaged buildings selected";
        if (DrawTool(panel, 78f, controls, ActionIds.RepairBuildings, RepairAction, RepairHelp, repairStatus, repairs.Length > 0))
        {
            TrainerUi.ConfirmChange($"Restore {repairs.Length} selected buildings to full hit points?\n\n" +
                "Mechanical breakdowns still require repair.", () => Apply(map, repairs, Repair, "Repaired", "buildings"));
        }

        string chargeStatus = batteries.Length == 0 ? "No player-owned batteries need charging."
            : $"{batteries.Length} batteries below full charge";
        if (DrawTool(panel, 184f, controls, ActionIds.RechargeBatteries, ChargeAction, ChargeHelp, chargeStatus, batteries.Length > 0))
        {
            TrainerUi.ConfirmChange($"Fill {batteries.Length} player-owned batteries on this map?\n\n" +
                "This includes disconnected batteries.", () => Apply(map, batteries, Charge, "Recharged", "batteries"));
        }

        string cleanStatus = filth.Length == 0 ? "There is no filth inside the Home area."
            : $"{filth.Length} filth spots inside the Home area";
        if (DrawTool(panel, 290f, controls, ActionIds.CleanHome, CleanAction, CleanHelp, cleanStatus, filth.Length > 0))
        {
            TrainerUi.ConfirmChange($"Remove {filth.Length} filth spots inside the Home area on this map?",
                () => Apply(map, filth, Clean, "Removed", "filth spots"));
        }
    }

    private static bool DrawTool(Rect panel, float offset, ActionControls controls, string id, string name, string help,
        string status, bool available)
    {
        Rect card = new(panel.x, panel.y + offset, panel.width, 94f);
        TrainerUi.DrawCard(card);
        TrainerUi.LabelMuted(new Rect(card.x + 14f, card.y + 10f, card.width - 28f, 27f), status);
        return controls.Button(id, new Rect(card.x + 14f, card.y + 43f, Math.Min(248f, card.width - 28f), 34f),
            name, help, available);
    }

    private static bool OwnedBuilding(Building building, Map map) =>
        building.Spawned && building.Map == map && building.Faction == Faction.OfPlayer;

    private static bool CanRepair(Building building, Map map) =>
        OwnedBuilding(building, map) && building is not Frame && building.def.useHitPoints &&
        building.HitPoints < building.MaxHitPoints;

    private static bool CanCharge(CompPowerBattery battery, Map map) =>
        battery.parent is Building building && OwnedBuilding(building, map) &&
        battery.Props.storedEnergyMax > 0f && battery.StoredEnergyPct < 1f;

    private static bool CanClean(Filth filth, Map map) =>
        filth.Spawned && filth.Map == map && map.areaManager.Home[filth.Position];

    private static bool Repair(Building building, Map map)
    {
        if (!CanRepair(building, map)) return false;
        building.HitPoints = building.MaxHitPoints;
        return building.HitPoints == building.MaxHitPoints;
    }

    private static bool Charge(CompPowerBattery battery, Map map)
    {
        if (!CanCharge(battery, map)) return false;
        battery.SetStoredEnergyPct(1f);
        return battery.StoredEnergyPct >= 1f;
    }

    private static bool Clean(Filth filth, Map map)
    {
        if (!CanClean(filth, map)) return false;
        filth.Destroy(DestroyMode.Vanish);
        return filth.Destroyed;
    }

    private static void Apply<T>(Map map, T[] targets, Func<T, Map, bool> effect, string verb, string units)
    {
        if (TrainerUi.CurrentMap != map)
        {
            Messages.Message("The original map is no longer active.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        int applied = targets.Count(target => effect(target, map));
        Messages.Message($"{verb} {applied} of {targets.Length} {units}.",
            applied > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }
}
