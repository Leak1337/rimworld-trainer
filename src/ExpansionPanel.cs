using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ExpansionPanel
{
    private const int HonorGrant = 5;
    public const string HonorHelp = "Adds 5 honor with the Empire. The game applies its usual title and promotion rules.";
    public const string PsyfocusHelp = "Restores psyfocus to 100% for a colonist with a psylink. Neural heat stays the same.";
    public const string CertaintyHelp = "Restores certainty in the colonist's current ideoligion to 100%. Their ideoligion stays the same.";
    public const string DevelopmentHelp =
        "Adds the points needed for the colony's next fluid ideoligion reform. Start the reform in the Ideology tab.";

    private Map? targetMap;
    private Pawn? selectedPawn;

    public void DrawRoyalty(Rect panel, ActionControls controls)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            DrawBlocked(panel, controls, "Open a colony map to use Royalty tools.");
            return;
        }

        Pawn? pawn = DrawTarget(panel, map, controls, highlightMissingTarget: true);
        if (pawn is null)
        {
            DrawLine(panel, 45f, "Choose a colonist on this map.");
            return;
        }

        Faction? empire = Find.FactionManager.OfEmpire;
        Pawn_RoyaltyTracker? royalty = pawn.royalty;
        bool hasHonor = empire is { defeated: false } && royalty is not null;
        int honor = hasHonor ? royalty!.GetFavor(empire!) : 0;
        panel = DrawToolCards(panel);
        DrawGroup(panel, 44f, "Empire honor");
        bool canGrant = hasHonor && honor <= int.MaxValue - HonorGrant;
        string honorStatus = !hasHonor ? "Requires an active Empire faction and a colonist eligible for honor."
            : !canGrant ? "Empire honor is at its maximum." : $"{honor} unspent Empire honor";
        DrawLine(panel, 73f, honorStatus);
        if (controls.Button(ActionIds.GrantHonor, ActionRect(panel, 104f), $"Grant {HonorGrant} honor", HonorHelp,
                canGrant) && empire is not null && royalty is not null)
        {
            TrainerUi.ConfirmChange(
                $"Grant {HonorGrant} Empire honor to {pawn.LabelShortCap}?\n\n" +
                $"Current unspent honor is {honor}. RimWorld may spend some of the grant on a title.",
                () => GrantHonor(pawn, map, empire, honor));
        }

        Pawn_PsychicEntropyTracker? psyfocus = pawn.HasPsylink ? pawn.psychicEntropy : null;
        DrawGroup(panel, 157f, "Psylink");
        DrawLine(panel, 186f, psyfocus is null ? "This colonist needs a psylink."
            : psyfocus.CurrentPsyfocus >= 1f ? "Psyfocus is already full." : $"Psyfocus: {psyfocus.CurrentPsyfocus:P0}");
        if (controls.Button(ActionIds.RefillPsyfocus, ActionRect(panel, 217f), "Refill psyfocus", PsyfocusHelp,
                psyfocus is { CurrentPsyfocus: < 1f }) && psyfocus is not null)
        {
            psyfocus.RechargePsyfocus();
            DashboardSession.Record($"Refilled psyfocus for {pawn.LabelShortCap}.");
            Messages.Message($"Refilled psyfocus for {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private static void GrantHonor(Pawn pawn, Map map, Faction empire, int previewedHonor)
    {
        if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map)
            || Find.FactionManager.OfEmpire != empire || empire.defeated
            || pawn.royalty is not { } royalty || royalty.GetFavor(empire) != previewedHonor)
        {
            Messages.Message("The colonist or their Empire honor has changed. Review the action again.",
                MessageTypeDefOf.RejectInput, false);
            return;
        }

        royalty.GainFavor(empire, HonorGrant);
        DashboardSession.Record($"Granted {HonorGrant} Empire honor to {pawn.LabelShortCap}.");
        Messages.Message($"{pawn.LabelShortCap} now has {royalty.GetFavor(empire)} unspent Empire honor.",
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    public void DrawIdeology(Rect panel, ActionControls controls)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            DrawBlocked(panel, controls, "Open a colony map to use Ideology tools.");
            return;
        }

        if (Find.IdeoManager.classicMode)
        {
            DrawBlocked(panel, controls, "Ideoligions are disabled in this game.");
            return;
        }

        Pawn? pawn = DrawTarget(panel, map, controls, controls.IsSelected(ActionIds.RestoreCertainty));
        panel = DrawToolCards(panel);
        Pawn_IdeoTracker? belief = pawn is not null && !pawn.DevelopmentalStage.Baby() ? pawn.ideo : null;
        Ideo? personal = belief?.Ideo;
        DrawGroup(panel, 44f, "Colonist certainty");
        DrawLine(panel, 73f, personal is not null && belief is not null
            ? belief.Certainty >= 1f ? "Certainty is already full." : $"{personal.name}  ·  Certainty: {belief.Certainty:P0}"
            : pawn is null ? "Choose a colonist to restore their certainty." : "This colonist has no active ideoligion.");
        if (controls.Button(ActionIds.RestoreCertainty, ActionRect(panel, 104f), "Restore certainty", CertaintyHelp,
                personal is not null && belief is { Certainty: < 1f }) && pawn is not null && belief is not null)
        {
            belief.OffsetCertainty(1f);
            DashboardSession.Record($"Restored certainty for {pawn.LabelShortCap}.");
            Messages.Message($"{pawn.LabelShortCap}'s certainty is now {belief.Certainty:P0}.",
                pawn, MessageTypeDefOf.PositiveEvent, false);
        }

        Ideo? primary = Faction.OfPlayer.ideos?.PrimaryIdeo;
        IdeoDevelopmentTracker? development = primary is { Fluid: true } ? primary.development : null;
        int remaining = development is null ? 0 : development.NextReformationDevelopmentPoints - development.Points;
        DrawGroup(panel, 157f, "Fluid ideoligion");
        DrawLine(panel, 186f, development is null || primary is null
            ? "The colony's primary ideoligion needs to be fluid."
            : remaining <= 0 ? "Enough points for the next reform." :
                $"{primary.name}  ·  Development points: {development.Points}/{development.NextReformationDevelopmentPoints}");
        if (controls.Button(ActionIds.FillDevelopment, ActionRect(panel, 217f), "Fill development points", DevelopmentHelp, remaining > 0) &&
            development is not null && development.TryAddDevelopmentPoints(remaining))
        {
            DashboardSession.Record("Filled ideoligion development points.");
            Messages.Message("Ready to reform in the Ideology tab.", MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private Pawn? DrawTarget(Rect panel, Map map, ActionControls controls, bool highlightMissingTarget)
    {
        if (targetMap != map)
        {
            targetMap = map;
            selectedPawn = TrainerUi.SelectedColonist(map);
        }

        if (selectedPawn is { } pawn && !ColonistActions.IsAvailable(pawn, map)) selectedPawn = null;
        Rect picker = new(panel.x, panel.y, panel.width, 32f);
        if (selectedPawn is null && highlightMissingTarget) controls.HighlightPrerequisite(picker);
        TrainerUi.DrawColonistPicker(picker, map, selectedPawn, pawn =>
        {
            selectedPawn = pawn;
            controls.RequestReveal();
        });
        return selectedPawn;
    }

    private static Rect DrawToolCards(Rect panel)
    {
        TrainerUi.DrawCard(new Rect(panel.x, panel.y + 38f, panel.width, 109f));
        TrainerUi.DrawCard(new Rect(panel.x, panel.y + 151f, panel.width, 109f));
        return new Rect(panel.x + 12f, panel.y, panel.width - 24f, panel.height);
    }

    private static void DrawLine(Rect panel, float offset, string text)
    {
        Rect line = new(panel.x, panel.y + offset, panel.width, 28f);
        TrainerUi.TextAt(line, text, TrainerUi.TextMuted);
        TrainerUi.RegisterTooltip(line, text);
    }

    private static void DrawBlocked(Rect panel, ActionControls controls, string message)
    {
        Rect reason = TrainerUi.StatusCard(panel, message);
        controls.HighlightPrerequisite(reason);
    }

    private static void DrawGroup(Rect panel, float offset, string heading) =>
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y + offset, panel.width, 23f), heading);

    private static Rect ActionRect(Rect panel, float offset)
    {
        float width = Math.Min(224f, panel.width);
        return new Rect(panel.xMax - width, panel.y + offset, width, 34f);
    }
}
