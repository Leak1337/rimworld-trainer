using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed record TrainerAction(string Id, string Name, string Help, string Keywords);

internal static class ActionIds
{
    public const string SpawnItems = "spawn-items";
    public const string Heal = "heal-injuries";
    public const string RefillNeeds = "refill-needs";
    public const string SetSkill = "set-skill";
    public const string PawnEditor = "pawn-editor";
    public const string SetPassion = "set-passion";
    public const string RepairBuildings = "repair-buildings";
    public const string RechargeBatteries = "recharge-batteries";
    public const string CleanHome = "clean-home";
    public const string FinishResearch = "finish-research";
    public const string FinishConstruction = "finish-construction";
    public const string SaveCheckpoint = "save-checkpoint";
    public const string RoyalTitleProgress = "royal-title-progress";
    public const string GrantHonor = "grant-honor";
    public const string RefillPsyfocus = "refill-psyfocus";
    public const string RestoreCertainty = "restore-certainty";
    public const string ReformProgress = "ideology-reform-progress";
    public const string FillDevelopment = "fill-development";
    public const string MechControlGroups = "mech-control-groups";
    public const string GrantBandwidth = "grant-bandwidth";
    public const string AddXenogene = "add-xenogene";
    public const string RemoveXenogene = "remove-xenogene";
    public const string AnomalyProjects = "anomaly-projects";
    public const string BasicResearch = "basic-anomaly-research";
    public const string AdvancedResearch = "advanced-anomaly-research";
    public const string RefillGravship = "refill-gravship";
    public const string GravshipStatus = "gravship-launch-status";
    public const string KillEnemies = "combat-kill-enemies";
    public const string CaptureEnemies = "combat-capture";
    public const string SetWeather = "world-weather";
    public const string SetTemperature = "world-temperature";
}

internal sealed class ActionControls
{
    private string? target;
    private bool revealRequested;
    private Rect? revealRect;

    public void Select(string? actionId)
    {
        target = actionId;
        RequestReveal();
    }

    public bool IsSelected(string actionId) => target == actionId;

    public void RequestReveal()
    {
        revealRequested = target is not null;
        revealRect = null;
    }

    public bool Button(string actionId, Rect rect, string label, string help,
        bool enabled = true, bool primary = false, bool destructive = false)
    {
        Highlight(actionId, rect);
        TrainerUi.RegisterTooltip(rect, help);
        return TrainerUi.Button(rect, label, active: enabled, primary: primary || IsSelected(actionId), destructive: destructive);
    }

    public void Highlight(string actionId, Rect rect)
    {
        if (IsSelected(actionId)) HighlightPrerequisite(rect);
    }

    public void HighlightPrerequisite(Rect rect)
    {
        if (target is null) return;
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + rect.height, rect.width, 2f), TrainerUi.Accent);
        if (revealRequested) revealRect = rect;
    }

    public float Reveal(float scrollY, float viewportHeight, float contentHeight)
    {
        if (revealRect is not { } rect) return scrollY;
        revealRequested = false;
        revealRect = null;
        return ScrollTo(rect, scrollY, viewportHeight, contentHeight);
    }

    public static float ScrollTo(Rect rect, float scrollY, float viewportHeight, float contentHeight)
    {
        const float margin = 6f;
        float padding = Math.Min(40f, Math.Max(margin, (viewportHeight - rect.height) / 2f));
        if (rect.yMin < scrollY + padding)
        {
            scrollY = rect.yMin - padding;
        }
        else if (rect.yMax > scrollY + viewportHeight - padding)
        {
            scrollY = rect.yMax + padding - viewportHeight;
        }

        return Math.Clamp(scrollY, 0f, Math.Max(0f, contentHeight - viewportHeight));
    }
}
