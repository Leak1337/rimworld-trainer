using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class OdysseyPanel
{
    public const string RefillAction = "Refill gravship fuel";
    public const string StatusAction = "Check launch status";
    public const string FuelHelp = "Fills connected, functioning tanks on your gravship. Only installed tanks receive fuel.";
    public const string StatusHelp = "Checks whether the connected pilot console can begin launch. Pilot and route selection are required separately.";

    public void Draw(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        Building_GravEngine? engine = map is null ? null : GravshipUtility.GetPlayerGravEngine_NewTemp(map);
        if (engine is not { Spawned: true } || engine.Faction != Faction.OfPlayer)
        {
            Rect reason = TrainerUi.StatusCard(panel, "Open a map with a player-owned grav engine.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        var tanks = engine.GravshipComponents
            .Where(component => component.Props.providesFuel && IsAttached(component, engine) && component.CanBeActive)
            .Select(component => component.parent.GetComp<CompRefuelable>())
            .OfType<CompRefuelable>()
            .ToArray();
        bool canRefill = tanks.Any(tank => tank.Fuel < tank.Props.fuelCapacity && tank.Props.FuelMultiplierCurrentDifficulty > 0f);
        TrainerUi.DrawCard(new Rect(panel.x, panel.y, panel.width, 126f));
        Rect area = new(panel.x + 12f, panel.y + 9f, panel.width - 24f, 105f);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 23f), "Fuel");
        string tankStatus = tanks.Length == 0 ? "Connect a functioning fuel tank to the gravship."
            : engine.TotalFuel >= engine.MaxFuel ? "Connected tanks are full."
            : !canRefill ? "Refueling is unavailable at the current difficulty settings."
            : $"Gravship fuel: {engine.TotalFuel:0.##}/{engine.MaxFuel:0.##}  ·  Connected tanks: {tanks.Length}";
        TrainerUi.TextAt(new Rect(area.x, area.y + 28f, area.width, 22f), tankStatus, TrainerUi.TextMuted);
        if (engine.MaxFuel > 0f)
            TrainerUi.Meter(new Rect(area.x, area.y + 55f, area.width, 5f), engine.TotalFuel / engine.MaxFuel, TrainerUi.Accent);
        float buttonWidth = Math.Min(224f, area.width);
        if (controls.Button(ActionIds.RefillGravship, new Rect(area.xMax - buttonWidth, area.yMax - 32f, buttonWidth, 32f),
                RefillAction, FuelHelp, canRefill, primary: true))
        {
            float previousFuel = engine.TotalFuel;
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

            if (engine.TotalFuel > previousFuel) DashboardSession.Record("Refilled gravship fuel.");
            Messages.Message($"Gravship fuel: {engine.TotalFuel:0.##}/{engine.MaxFuel:0.##}.",
                engine, MessageTypeDefOf.PositiveEvent, false);
        }

        DrawLaunchStatus(panel, engine, controls);
    }

    private static void DrawLaunchStatus(Rect panel, Building_GravEngine engine, ActionControls controls)
    {
        CompPilotConsole[] consoles = engine.GravshipComponents.OfType<CompPilotConsole>()
            .Where(console => IsAttached(console, engine)).ToArray();
        string status = "Connect a pilot console to the gravship.";
        if (consoles.Length > 0)
        {
            CompPilotConsole console = consoles.FirstOrDefault(candidate => candidate.CanBeActive) ?? consoles[0];
            AcceptanceReport report = engine.CanLaunch(console);
            status = report.Accepted ? "Ready for pilot and route selection at the pilot console."
                : report.Reason ?? "The gravship cannot launch from this map.";
        }

        Rect card = new(panel.x, panel.y + 138f, panel.width, 100f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(12f);
        Rect heading = new(area.x, area.y, area.width, 23f);
        TrainerUi.GroupHeading(heading, "Launch readiness");
        TrainerUi.RegisterTooltip(heading, StatusHelp);
        Rect details = new(area.x, area.y + 30f, area.width, 36f);
        controls.Highlight(ActionIds.GravshipStatus, details);
        TrainerUi.TextAt(details, status, TrainerUi.TextMuted);
        TrainerUi.RegisterTooltip(details, status);
    }

    private static bool IsAttached(CompGravshipFacility component, Building_GravEngine engine) =>
        component.engine == engine && component.parent.Spawned && component.parent.Map == engine.Map
        && component.parent.Faction == Faction.OfPlayer;
}
