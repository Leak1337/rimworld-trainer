using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class OdysseyPanel
{
    public const string RefillAction = "Refill gravship fuel";
    public const string StatusAction = "Check launch status";
    public const string FuelHelp = "Fills connected, functioning tanks on your gravship. Only installed tanks receive fuel.";
    public const string StatusHelp = "Shows what blocks a gravship launch, including missing equipment, chemfuel, cooldown, and pilot access.";
    private const float FuelHeight = 126f;
    public const float MinimumHeight = 424f;

    private Map? checkedMap;
    private Building_GravEngine? checkedEngine;
    private Vector2 blockerScroll;

    public void Draw(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        Building_GravEngine? engine = map?.listerBuildings.AllBuildingsColonistOfClass<Building_GravEngine>()
            .FirstOrDefault(candidate => candidate.Spawned && candidate.Faction == Faction.OfPlayer);
        if (map is not null && engine is null)
        {
            engine = map.listerThings.ThingsOfDef(ThingDefOf.GravEngine).OfType<Building_GravEngine>().FirstOrDefault()
                ?? GravshipUtility.GetPlayerGravEngine_NewTemp(map);
            if (engine?.Destroyed == true) engine = null;
        }

        if (map != checkedMap || engine != checkedEngine)
        {
            blockerScroll = Vector2.zero;
            checkedMap = map;
            checkedEngine = engine;
        }

        if (engine is not { Spawned: true } || engine.Faction != Faction.OfPlayer)
        {
            string requirement = map is null ? "Open a map to inspect its gravship."
                : engine is null ? "Install a grav engine on this map."
                : !engine.Spawned ? "Install the packed grav engine on this map."
                : !Find.ResearchManager.gravEngineInspected ? "Inspect the grav engine to claim it for your colony."
                : "Claim the grav engine for your colony.";
            DrawLaunchStatus(new Rect(panel.x, panel.y, panel.width, 156f), controls,
                [new("Grav engine", requirement)], engineMissing: true);
            return;
        }

        CompGravshipFacility[] facilities = engine.GravshipComponents.Where(component => IsAttached(component, engine)).ToArray();
        float fuel = engine.TotalFuel;
        float capacity = engine.MaxFuel;
        float launchHeight = Math.Min(400f, panel.height - FuelHeight - TrainerUi.Gap);
        var blockers = GravshipLaunchStatus.Check(engine, facilities, fuel, capacity);
        DrawLaunchStatus(new Rect(panel.x, panel.y, panel.width, launchHeight), controls, blockers);
        DrawFuel(new Rect(panel.x, panel.y + launchHeight + TrainerUi.Gap, panel.width, FuelHeight), controls,
            engine, facilities, fuel, capacity);
    }

    private static void DrawFuel(Rect card, ActionControls controls, Building_GravEngine engine, CompGravshipFacility[] facilities,
        float fuel, float capacity)
    {
        var tanks = facilities
            .Where(component => component.Props.providesFuel && component.CanBeActive)
            .Select(component => component.parent.GetComp<CompRefuelable>())
            .OfType<CompRefuelable>()
            .ToArray();
        bool canRefill = tanks.Any(tank => tank.Fuel < tank.Props.fuelCapacity && tank.Props.FuelMultiplierCurrentDifficulty > 0f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 23f), "Fuel");
        string tankStatus = tanks.Length == 0 ? "Connect a functioning fuel tank to the gravship."
            : fuel >= capacity ? "Connected tanks are full."
            : !canRefill ? "Refueling is unavailable at the current difficulty settings."
            : $"Gravship fuel {fuel:0.##}/{capacity:0.##}  ·  Connected tanks {tanks.Length}";
        TrainerUi.StatusLine(new Rect(area.x, area.y + 28f, area.width, 22f), tankStatus,
            warning: tanks.Length == 0 || !canRefill && fuel < capacity);
        if (capacity > 0f)
            TrainerUi.Meter(new Rect(area.x, area.y + 55f, area.width, 5f), fuel / capacity, TrainerUi.Accent);
        float buttonWidth = Math.Min(224f, area.width);
        if (controls.Button(ActionIds.RefillGravship, new Rect(area.xMax - buttonWidth, area.yMax - TrainerUi.ControlHeight,
                buttonWidth, TrainerUi.ControlHeight),
                RefillAction, FuelHelp, canRefill, primary: true))
        {
            foreach (CompRefuelable tank in tanks)
            {
                float missing = tank.Props.fuelCapacity - tank.Fuel;
                float multiplier = tank.Props.FuelMultiplierCurrentDifficulty;
                if (missing > 0f && multiplier > 0f)
                {
                    // Refuel applies the difficulty multiplier before clamping to capacity.
                    tank.Refuel(tank.Props.fuelCapacity / multiplier);
                }
            }

            if (engine.TotalFuel > fuel) DashboardSession.Record("Refilled gravship fuel.");
            Messages.Message($"Gravship fuel: {engine.TotalFuel:0.##}/{engine.MaxFuel:0.##}.",
                engine, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private void DrawLaunchStatus(Rect card, ActionControls controls, List<GravshipLaunchStatus.Blocker> blockers,
        bool engineMissing = false)
    {
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        Rect heading = new(area.x, area.y, area.width, 23f);
        TrainerUi.GroupHeading(heading, "Launch readiness");
        controls.Highlight(ActionIds.GravshipStatus, heading);
        if (engineMissing) controls.Highlight(ActionIds.RefillGravship, heading);
        TrainerUi.RegisterTooltip(heading, StatusHelp);

        Rect summary = new(area.x, heading.yMax + 6f, area.width, 25f);
        if (blockers.Count == 0)
        {
            TrainerUi.TextAt(summary, "Ready to plan a launch.", TrainerUi.Accent);
            TrainerUi.TextAt(new Rect(area.x, summary.yMax + 4f, area.width, 50f),
                "Choose a pilot and destination at the pilot console. RimWorld checks range and fuel for that route.",
                TrainerUi.TextMuted, anchor: TextAnchor.UpperLeft, wrap: true);
            return;
        }

        TrainerUi.StatusLine(summary, blockers.Count == 1 ? "1 launch blocker" : $"{blockers.Count} launch blockers", warning: true);
        Rect viewport = new(area.x, summary.yMax + 4f, area.width, area.yMax - summary.yMax - 4f);
        float width = Math.Max(1f, viewport.width - TrainerUi.ScrollbarSpace);
        using var text = new TextBlock(GameFont.Small, TextAnchor.UpperLeft, newWordWrap: true);
        float[] heights = blockers.Select(blocker => 28f + Text.CalcHeight(blocker.Detail, Math.Max(1f, width - 16f))).ToArray();
        float height = heights.Sum();
        blockerScroll.y = Math.Clamp(blockerScroll.y, 0f, Math.Max(0f, height - viewport.height));
        Widgets.BeginScrollView(viewport, ref blockerScroll, new Rect(0f, 0f, width, height));
        float y = 0f;
        for (int i = 0; i < blockers.Count; i++)
        {
            var blocker = blockers[i];
            TrainerUi.DrawRow(new Rect(0f, y, width, heights[i] - 3f), i);
            TrainerUi.TextAt(new Rect(8f, y + 2f, width - 16f, 20f), blocker.Name, TrainerUi.TextWarning);
            TrainerUi.TextAt(new Rect(8f, y + 22f, width - 16f, heights[i] - 25f), blocker.Detail,
                TrainerUi.Ink, anchor: TextAnchor.UpperLeft, wrap: true);
            y += heights[i];
        }
        TrainerUi.EndScrollView(viewport, blockerScroll, height);
    }

    private static bool IsAttached(CompGravshipFacility component, Building_GravEngine engine) =>
        component.engine == engine && component.parent.Spawned && component.parent.Map == engine.Map
        && component.parent.Faction == Faction.OfPlayer;
}
