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
            Rect reason = TrainerUi.StatusCard(panel, "Switch to a colony map to use these tools.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        Rect overview = new(panel.x, panel.y, panel.width, 66f);
        TrainerUi.DrawCard(overview);
        int colonists = map.mapPawns.FreeColonistsSpawned.Count();
        int selected = Find.Selector.NumSelected;
        DrawCount(overview.x + 14f, "Free colonists", colonists);
        DrawCount(overview.center.x + 8f, "Selected on map", selected);

        Building[] repairs = RepairTargets(map);
        CompPowerBattery[] batteries = ChargeTargets(map);
        Filth[] filth = CleanTargets(map);

        string repairStatus = repairs.Length == 0 ? "Select damaged player-owned buildings on the map."
            : $"{repairs.Length} damaged buildings selected";
        if (DrawTool(ToolCard(0), controls, ActionIds.RepairBuildings, "Repairs", "Repair selected", RepairHelp, repairStatus, repairs.Length > 0))
        {
            ConfirmRepair(map, repairs);
        }

        string chargeStatus = batteries.Length == 0 ? "No player-owned batteries need charging."
            : $"{batteries.Length} batteries below full charge";
        if (DrawTool(ToolCard(1), controls, ActionIds.RechargeBatteries, "Battery storage", "Recharge batteries", ChargeHelp, chargeStatus, batteries.Length > 0))
        {
            ConfirmCharge(map, batteries);
        }

        string cleanStatus = filth.Length == 0 ? "There is no filth inside the Home area."
            : $"{filth.Length} filth spots inside the Home area";
        if (DrawTool(ToolCard(2), controls, ActionIds.CleanHome, "Home area", "Clean Home area", CleanHelp, cleanStatus, filth.Length > 0))
        {
            ConfirmClean(map, filth);
        }

        void DrawCount(float x, string label, int count)
        {
            float width = overview.width / 2f - 22f;
            TrainerUi.TextAt(new Rect(x, overview.y + 6f, width, 20f), label, TrainerUi.TextMuted, GameFont.Tiny);
            TrainerUi.TextAt(new Rect(x, overview.y + 25f, width, 31f), count.ToString("N0"), TrainerUi.Ink, GameFont.Medium);
        }

        Rect ToolCard(int index)
        {
            const float gap = 11f;
            float top = overview.yMax + gap;
            if (panel.width < 535f) return new Rect(panel.x, top + index * 108f, panel.width, 97f);
            float width = (panel.width - gap * 2f) / 3f;
            return new Rect(panel.x + index * (width + gap), top, width, 116f);
        }
    }

    internal static Building[] RepairTargets(Map map) => Find.Selector.SelectedObjectsListForReading
        .OfType<Building>().Where(building => CanRepair(building, map)).ToArray();

    internal static CompPowerBattery[] ChargeTargets(Map map) => map.listerBuildings.AllBuildingsColonistOfClass<Building>()
        .Select(building => building.GetComp<CompPowerBattery>()).OfType<CompPowerBattery>()
        .Where(battery => CanCharge(battery, map)).ToArray();

    internal static Filth[] CleanTargets(Map map) => map.listerFilthInHomeArea.FilthInHomeArea.OfType<Filth>()
        .Where(spot => CanClean(spot, map)).ToArray();

    internal static void ConfirmRepair(Map map, Building[] repairs) =>
        TrainerUi.ConfirmChange($"Restore {repairs.Length} selected buildings to full hit points?\n\n" +
            "Mechanical breakdowns still require repair.", () => Apply(map, repairs, Repair, "Repaired", "buildings"));

    internal static void ConfirmCharge(Map map, CompPowerBattery[] batteries) =>
        TrainerUi.ConfirmChange($"Fill {batteries.Length} player-owned batteries on this map?\n\n" +
            "This includes disconnected batteries.", () => Apply(map, batteries, Charge, "Recharged", "batteries"));

    internal static void ConfirmClean(Map map, Filth[] filth) =>
        TrainerUi.ConfirmChange($"Remove {filth.Length} filth spots inside the Home area on this map?",
            () => Apply(map, filth, Clean, "Removed", "filth spots"));

    private static bool DrawTool(Rect card, ActionControls controls, string id, string title, string name, string help,
        string status, bool available)
    {
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(11f);
        bool wide = card.width >= 435f;
        TrainerUi.TextAt(new Rect(area.x, area.y, area.width, 24f), title, TrainerUi.Ink);
        Rect answer = new(area.x, area.y + 25f, Math.Max(0f, area.width - (wide ? 185f : 0f)), 24f);
        TrainerUi.TextAt(answer, status, available ? TrainerUi.Accent : TrainerUi.TextMuted, GameFont.Tiny);
        TrainerUi.RegisterTooltip(answer, status);
        float buttonWidth = wide ? 164f : area.width;
        return controls.Button(id, new Rect(wide ? area.xMax - buttonWidth : area.x, area.yMax - 30f, buttonWidth, 30f),
            name, help, available, primary: true);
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

    internal static bool Charge(CompPowerBattery battery, Map map)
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
        string result = $"{verb} {applied} of {targets.Length} {units}.";
        if (applied > 0) DashboardSession.Record(result);
        Messages.Message(result,
            applied > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
    }
}
