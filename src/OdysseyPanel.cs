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
            Rect reason = new(panel.x, panel.y, panel.width, 36f);
            controls.HighlightPrerequisite(reason);
            Widgets.Label(reason, "Open a map with a player-owned grav engine.");
            return;
        }

        var tanks = engine.GravshipComponents
            .Where(component => component.Props.providesFuel && IsAttached(component, engine) && component.CanBeActive)
            .Select(component => component.parent.GetComp<CompRefuelable>())
            .OfType<CompRefuelable>()
            .ToArray();
        bool canRefill = tanks.Any(tank => tank.Fuel < tank.Props.fuelCapacity && tank.Props.FuelMultiplierCurrentDifficulty > 0f);
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y, panel.width, 23f), "Fuel");
        string tankStatus = tanks.Length == 0 ? "Connect a functioning fuel tank to the gravship."
            : engine.TotalFuel >= engine.MaxFuel ? "Connected tanks are full."
            : !canRefill ? "Refueling is unavailable at the current difficulty settings."
            : $"Gravship fuel: {engine.TotalFuel:0.##}/{engine.MaxFuel:0.##}  ·  Connected tanks: {tanks.Length}";
        Widgets.LabelEllipses(new Rect(panel.x, panel.y + 29f, panel.width, 28f), tankStatus);
        if (controls.Button(ActionIds.RefillGravship, new Rect(panel.x, panel.y + 61f, 224f, 34f), RefillAction, FuelHelp, canRefill))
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

        Rect heading = new(panel.x, panel.y + 115f, panel.width, 23f);
        TrainerUi.GroupHeading(heading, "Launch readiness");
        TrainerUi.RegisterTooltip(heading, StatusHelp);
        Rect details = new(panel.x, panel.y + 144f, panel.width, 56f);
        controls.Highlight(ActionIds.GravshipStatus, details);
        Widgets.Label(details, status);
    }

    private static bool IsAttached(CompGravshipFacility component, Building_GravEngine engine) =>
        component.engine == engine && component.parent.Spawned && component.parent.Map == engine.Map
        && component.parent.Faction == Faction.OfPlayer;
}
